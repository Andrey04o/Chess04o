using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UdonSharp;
using VRC.SDKBase;
using TMPro;
namespace Andrey04o.Chess {
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ChessBot : UdonSharpBehaviour
    {
        public GameField gameField;
        public ChessBotUpdate chessBotUpdate;
        public byte sideBot = 1;
        public float timeThink = 1f;
        public int scoreRandom = 3;
        public bool isShowScore = true;
        public TextMeshPro[] textsScore;
        public Color colorScoreGood = Color.green;
        public Color colorScoreBad = Color.red;
        public Color colorScoreBest = Color.yellow;

        public int valuePawn = 10;
        public int valueKnight = 30;
        public int valueBishop = 32;
        public int valueRook = 50;
        public int valueQueen = 90;
        public int valueKing = 1000;

        public int scoreCheck = 4;
        public int scoreAttack = 1;
        public int scoreCastling = 6;
        public int scoreCenter = 2;
        public int scoreDevelop = 3;
        public int scorePawnForward = 1;

        bool isThinking = false;
        int indexPiece = 0;
        byte positionCheck = byte.MaxValue;
        int riskBase = 0;
        byte[] movesPiece = new byte[512];
        byte[] movesCell = new byte[512];
        int[] movesScore = new int[512];
        int movesCount = 0;
        byte[] movesCellPiece = new byte[256];
        Piece[] piecesRisk = new Piece[64];
        int piecesRiskCount = 0;
        int[] valuesAttack = new int[64];
        int[] valuesDefend = new int[64];
        int[] gainsSwap = new int[130];
        int countAttack = 0;
        int countDefend = 0;
        int[] cellsScore;
        bool[] cellsHasScore;

        void Start() {
            CheckTurn();
        }
        public bool IsBotSide(byte side) {
            return side == sideBot;
        }
        public void CheckTurn() {
            if (isThinking) return;
            if (IsCanThink() == false) return;
            isThinking = true;
            SendCustomEventDelayedSeconds(nameof(StartThink), timeThink);
        }
        bool IsCanThink() {
            if (gameField.isStalemate != 0) return false;
            if (gameField.indexSideTurn != sideBot) return false;
            if (gameField.pieces.players[sideBot].IsAlive() == false) return false;
            if (Networking.IsOwner(Networking.LocalPlayer, gameField.gameObject) == false) return false;
            return true;
        }
        public void StartThink() {
            if (IsCanThink() == false) {
                isThinking = false;
                return;
            }
            positionCheck = gameField.idPositionMoved;
            movesCount = 0;
            indexPiece = 0;
            ClearScore();
            CalcRiskBase();
            chessBotUpdate.gameObject.SetActive(true);
        }
        public void ThinkStep() {
            if (IsCanThink() == false || positionCheck != gameField.idPositionMoved) {
                StopThink();
                CheckTurn();
                return;
            }
            Player player = gameField.pieces.players[sideBot];
            if (indexPiece >= player.pieces.Length) {
                FinishThink();
                return;
            }
            Piece piece = player.pieces[indexPiece];
            indexPiece++;
            if (piece.isCaptured == 1) return;
            AddMovesPiece(piece);
        }
        public void StopThink() {
            chessBotUpdate.gameObject.SetActive(false);
            isThinking = false;
        }
        void FinishThink() {
            StopThink();
            if (movesCount == 0) return;
            int scoreBest = int.MinValue;
            for (int i = 0; i < movesCount; i++) {
                if (movesScore[i] > scoreBest) scoreBest = movesScore[i];
            }
            int countGood = 0;
            for (int i = 0; i < movesCount; i++) {
                if (movesScore[i] >= scoreBest - scoreRandom) countGood++;
            }
            int indexGood = Random.Range(0, countGood);
            int indexMove = 0;
            for (int i = 0; i < movesCount; i++) {
                if (movesScore[i] < scoreBest - scoreRandom) continue;
                if (indexGood == 0) {
                    indexMove = i;
                    break;
                }
                indexGood--;
            }
            Piece piece = gameField.pieces.InTableAll[movesPiece[indexMove]];
            Cell cell = gameField.cells[movesCell[indexMove]];
            Debug.Log("bot move " + piece.name + " to " + cell.name + " score " + movesScore[indexMove] + " best " + scoreBest + " good " + countGood);
            ShowScore(cell);
            PerformMove(piece, cell);
        }
        void PerformMove(Piece piece, Cell cell) {
            if (piece.GetPiece() == gameField.pieces.pawn && cell.GetNeighbour(piece.forward) == null) {
                gameField.SetPromotion(piece, cell.position);
                gameField.ConfirmPromotion(gameField.pieces.queen.indexType);
                return;
            }
            piece.GetPiece().PerformMove(cell, piece);
        }
        void AddMovesPiece(Piece piece) {
            gameField.CheckKing();
            gameField.CheckKingSafe(piece);
            gameField.SetCellsToCheck2();
            piece.GetPiece().ShowMove(piece);
            gameField.ResetCellsCheck2();
            int count = gameField.dirMoveCount;
            for (int i = 0; i < count; i++) {
                movesCellPiece[i] = gameField.GetMoveCell(i);
            }
            gameField.HideMove();
            gameField.ResetCellsCheck();
            if (count == 0) return;
            int threatsBefore = CountThreats(piece, GetValue(piece));
            for (int i = 0; i < count; i++) {
                Cell cell = gameField.cells[movesCellPiece[i]];
                int score = ScoreMove(piece, cell, threatsBefore);
                AddMove(piece, cell, score);
            }
        }
        void AddMove(Piece piece, Cell cell, int score) {
            if (movesCount >= movesScore.Length) return;
            movesPiece[movesCount] = piece.id;
            movesCell[movesCount] = cell.position;
            movesScore[movesCount] = score;
            movesCount++;
            if (cellsHasScore[cell.position] == false || score > cellsScore[cell.position]) {
                cellsScore[cell.position] = score;
                cellsHasScore[cell.position] = true;
            }
        }
        int ScoreMove(Piece piece, Cell cell, int threatsBefore) {
            int score = 0;
            Cell cellFrom = piece.GetCurrentCell();
            MoveSet moveSet = piece.GetPiece();
            int valuePiece = GetValue(piece);
            int valueAfter = valuePiece;
            Piece pieceTarget = cell.pieceCurrent;
            Cell cellTarget = cell;
            Vector2Int offsetMove = cellFrom.GetOffsetTo(cell);
            if (moveSet == gameField.pieces.pawn && pieceTarget == null && gameField.enPassantCell == cell && offsetMove.x != 0 && offsetMove.y != 0) {
                pieceTarget = gameField.enPassantPiece;
                cellTarget = pieceTarget.GetCurrentCell();
            }
            if (pieceTarget != null) score += GetValue(pieceTarget);
            if (moveSet == gameField.pieces.pawn && cell.GetNeighbour(piece.forward) == null) {
                valueAfter = valueQueen;
                score += valueQueen - valuePawn;
            }
            score += ScorePosition(piece, moveSet, cellFrom, cell);

            byte positionFrom = piece.position;
            cellFrom.pieceCurrent = null;
            if (pieceTarget != null) {
                pieceTarget.isCaptured = 1;
                cellTarget.pieceCurrent = null;
            }
            cell.pieceCurrent = piece;
            piece.position = cell.position;

            int riskAfter = GetRiskAfter(piece, cell, cellFrom, valueAfter);
            score += riskBase - riskAfter;
            score += CountThreats(piece, valueAfter) - threatsBefore;

            piece.position = positionFrom;
            cell.pieceCurrent = null;
            if (pieceTarget != null) {
                pieceTarget.isCaptured = 0;
                cellTarget.pieceCurrent = pieceTarget;
            }
            cellFrom.pieceCurrent = piece;
            return score;
        }
        int ScorePosition(Piece piece, MoveSet moveSet, Cell cellFrom, Cell cell) {
            int score = 0;
            if (moveSet == gameField.pieces.knight || moveSet == gameField.pieces.bishop || moveSet == gameField.pieces.pawn) {
                score += (GetCentrality(cell) - GetCentrality(cellFrom)) * scoreCenter / 4;
            }
            if (moveSet == gameField.pieces.knight || moveSet == gameField.pieces.bishop) {
                if (piece.isNotMoved == 0) score += scoreDevelop;
            }
            if (moveSet == gameField.pieces.pawn) {
                score += scorePawnForward;
            }
            if (moveSet == gameField.pieces.queen && piece.isNotMoved == 0) {
                score -= scoreDevelop;
            }
            if (moveSet == gameField.pieces.king) {
                Vector2Int offset = cellFrom.GetOffsetTo(cell);
                if (Mathf.Abs(offset.x) == 2 || Mathf.Abs(offset.y) == 2) {
                    score += scoreCastling;
                } else if (gameField.isKingCheck == 0) {
                    score -= scoreDevelop;
                }
            }
            return score;
        }
        int GetCentrality(Cell cell) {
            int width = cell.line.cells.Length;
            int height = gameField.lines.Length;
            int x = cell.index;
            int y = cell.line.index;
            return (width - Mathf.Abs(2 * x - (width - 1))) + (height - Mathf.Abs(2 * y - (height - 1)));
        }
        int CountThreats(Piece piece, int valuePiece) {
            int score = 0;
            foreach (Player player in gameField.pieces.players) {
                if (player.side == piece.side) continue;
                if (player.IsAlive() == false) continue;
                foreach (Piece enemy in player.pieces) {
                    if (enemy.isCaptured == 1) continue;
                    if (gameField.IsPieceAttackCell(piece, enemy.GetCurrentCell()) == false) continue;
                    if (enemy.GetPiece() == gameField.pieces.king) {
                        score += scoreCheck;
                        continue;
                    }
                    score += scoreAttack;
                    int valueEnemy = GetValue(enemy);
                    if (player.attackByCount[enemy.position] == 0 || valueEnemy > valuePiece) {
                        score += valueEnemy / valuePawn;
                    }
                }
            }
            return score;
        }
        void CalcRiskBase() {
            piecesRiskCount = 0;
            riskBase = 0;
            Player player = gameField.pieces.players[sideBot];
            foreach (Piece piece in player.pieces) {
                if (piece.isCaptured == 1) continue;
                if (piece.GetPiece() == gameField.pieces.king) continue;
                if (CountEnemyAttack(piece.GetCurrentCell(), piece.side) == 0) continue;
                piecesRisk[piecesRiskCount] = piece;
                piecesRiskCount++;
                int risk = GetSee(piece.GetCurrentCell(), GetValue(piece), piece.side);
                if (risk > riskBase) riskBase = risk;
            }
        }
        int GetRiskAfter(Piece piece, Cell cell, Cell cellFrom, int valuePiece) {
            int riskMax = 0;
            if (piece.GetPiece() != gameField.pieces.king) {
                if (CountEnemyAttack(cell, piece.side) > 0 || cellFrom.attackVector != 0) {
                    riskMax = GetSee(cell, valuePiece, piece.side);
                }
            }
            for (int i = 0; i < piecesRiskCount; i++) {
                Piece pieceRisk = piecesRisk[i];
                if (pieceRisk == piece) continue;
                int risk = GetSee(pieceRisk.GetCurrentCell(), GetValue(pieceRisk), pieceRisk.side);
                if (risk > riskMax) riskMax = risk;
            }
            return riskMax;
        }
        byte CountEnemyAttack(Cell cell, byte side) {
            byte count = 0;
            foreach (Player player in gameField.pieces.players) {
                if (player.side == side) continue;
                count += player.attackByCount[cell.position];
            }
            return count;
        }
        int GetSee(Cell cell, int valueTarget, byte side) {
            countAttack = 0;
            countDefend = 0;
            foreach (Player player in gameField.pieces.players) {
                if (player.IsAlive() == false) continue;
                foreach (Piece piece in player.pieces) {
                    if (piece.isCaptured == 1) continue;
                    if (piece == cell.pieceCurrent) continue;
                    if (gameField.IsPieceAttackCell(piece, cell) == false) continue;
                    if (piece.side == side) {
                        valuesDefend[countDefend] = GetValue(piece);
                        countDefend++;
                    } else {
                        valuesAttack[countAttack] = GetValue(piece);
                        countAttack++;
                    }
                }
            }
            if (countAttack == 0) return 0;
            SortValues(valuesAttack, countAttack);
            SortValues(valuesDefend, countDefend);
            gainsSwap[0] = valueTarget;
            int valueOnCell = valuesAttack[0];
            int indexAttack = 1;
            int indexDefend = 0;
            int depth = 0;
            bool isDefendTurn = true;
            for (;;) {
                if (isDefendTurn) {
                    if (indexDefend >= countDefend) break;
                    depth++;
                    gainsSwap[depth] = valueOnCell - gainsSwap[depth - 1];
                    valueOnCell = valuesDefend[indexDefend];
                    indexDefend++;
                } else {
                    if (indexAttack >= countAttack) break;
                    depth++;
                    gainsSwap[depth] = valueOnCell - gainsSwap[depth - 1];
                    valueOnCell = valuesAttack[indexAttack];
                    indexAttack++;
                }
                isDefendTurn = !isDefendTurn;
            }
            while (depth > 0) {
                gainsSwap[depth - 1] = -Mathf.Max(-gainsSwap[depth - 1], gainsSwap[depth]);
                depth--;
            }
            return Mathf.Max(0, gainsSwap[0]);
        }
        void SortValues(int[] values, int count) {
            for (int i = 1; i < count; i++) {
                int value = values[i];
                int k = i - 1;
                while (k >= 0 && values[k] > value) {
                    values[k + 1] = values[k];
                    k--;
                }
                values[k + 1] = value;
            }
        }
        public int GetValue(Piece piece) {
            MoveSet moveSet = piece.GetPiece();
            if (moveSet == gameField.pieces.pawn) return valuePawn;
            if (moveSet == gameField.pieces.knight) return valueKnight;
            if (moveSet == gameField.pieces.bishop) return valueBishop;
            if (moveSet == gameField.pieces.rook) return valueRook;
            if (moveSet == gameField.pieces.queen) return valueQueen;
            if (moveSet == gameField.pieces.king) return valueKing;
            return 0;
        }
        void ClearScore() {
            if (cellsScore == null || cellsScore.Length != gameField.cells.Length) {
                cellsScore = new int[gameField.cells.Length];
                cellsHasScore = new bool[gameField.cells.Length];
            }
            for (int i = 0; i < cellsHasScore.Length; i++) {
                cellsHasScore[i] = false;
                cellsScore[i] = 0;
            }
            HideScore();
        }
        public void HideScore() {
            if (textsScore == null) return;
            foreach (TextMeshPro text in textsScore) {
                if (text == null) continue;
                text.gameObject.SetActive(false);
            }
        }
        void ShowScore(Cell cellChosen) {
            if (isShowScore == false) return;
            if (textsScore == null) return;
            for (int i = 0; i < textsScore.Length && i < cellsHasScore.Length; i++) {
                TextMeshPro text = textsScore[i];
                if (text == null) continue;
                if (cellsHasScore[i] == false) {
                    text.gameObject.SetActive(false);
                    continue;
                }
                text.gameObject.SetActive(true);
                text.text = cellsScore[i] + "";
                if (i == cellChosen.position) text.color = colorScoreBest;
                else if (cellsScore[i] >= 0) text.color = colorScoreGood;
                else text.color = colorScoreBad;
            }
        }
        public void ToggleScore() {
            isShowScore = !isShowScore;
            if (isShowScore == false) HideScore();
        }
    }
}
