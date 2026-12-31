using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UdonSharp;
using VRC.Udon.Common;
using VRC.SDK3.UdonNetworkCalling;
using Andrey04o.Chess.RaycastButton;
using VRC.SDKBase;
using System;
namespace Andrey04o.Chess {
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class GameField : UdonSharpBehaviour
    {
        public Pieces pieces;
        public Line[] lines;
        public Cell[] cells;
        [UdonSynced] public byte indexSideTurn = 0;
        [UdonSynced] byte enPassant = byte.MaxValue;
        [UdonSynced] public byte[] syncData = new byte[512];
        [UdonSynced] public byte isKingCheck = 0;
        [UdonSynced] public byte pieceAttackKing = byte.MaxValue;
        [UdonSynced] public byte isStalemate = 0;
        [UdonSynced] public byte idPreviousPositionMoved;
        [UdonSynced] public byte idPositionMoved;
        [UdonSynced] byte move = 0;
        [UdonSynced] public byte sideWinner = byte.MaxValue;
        byte _move = 0;
        byte[] dirMove = new byte[255];
        public byte dirMoveCount = 0;
        public byte[] syncDataOriginal = new byte[512];
        public Piece enPassantPiece;
        public Cell enPassantCell;
        bool isAttackCalc = false;
        public Cell[] cellChanged = new Cell[50];
        public byte cellChangedCount = 0;
        public Piece[] piecesToRemove = new Piece[10];
        public byte piecesToRemoveCount = 0;
        public Piece[] piecesMove = new Piece[10];
        public Cell[] piecesMoveDestination = new Cell[10];
        public byte piecesMoveCount = 0;
        public Cell[] cellsNeedDefend = new Cell[27];
        public Cell[] cellsNeedDefend2 = new Cell[27];
        public Cell[] cellsNeedDefend2All = new Cell[27];
        public Cell[] cellsInAttack = new Cell[8];
        public byte cellsNeedDefendCount = 0;
        public byte cellsNeedDefendCount2 = 0;
        public byte cellsNeedDefendCount2All = 0;
        public byte cellsInAttackCount = 0;
        public byte promotionPiece = byte.MaxValue;
        public byte promotionDestination = byte.MaxValue;
        byte _promotionId = byte.MaxValue;
        byte _promotionPiece = byte.MaxValue;
        byte _promotionDestination = byte.MaxValue;
        public TileRaycastHandler tileRaycastHandler;
        public TileRaycastHandler tileRaycastHandler2;
        public OwnerManager ownerManager;
        public TouchControls touchControls;
        public bool is2DMode;
        public bool isTouchMode;
        public VisualInterface visualInterface;
        public Piece pieceHolding;
        public Transform hitPosition;
        public RaycastButton.Cell cellHovered;
        bool isPiecePickedUp = false;
        public AudioClip audioPlace;
        public AudioClip audioNext;
        public AudioClip audioCheck;
        public AudioSource audioSource;
        public Settings settings;
        public TimerRepeatMove timerRepeatMove;
        public PiecePickupUpdate piecePickupUpdate;
        public bool isRaycastDown = true;
        public ChessBot chessBot;
        Piece pieceAttackKingPiece;
        Cell cellPreviousPositionMoved;
        Cell cellPositionMoved;
        byte cellRemembered;
        byte pieceRemembered;
        public void GrabPiece(Piece piece, bool isVR = false) {
            Debug.Log("grabpiece");
            if (isPiecePickedUp) return;
            if (pieceHolding != null) pieceHolding.StopGrab(null);
            pieceHolding = piece;
            pieceHolding.StartGrab(false);
            if (!isVR) pieceHolding.pieceGrab.StartGrab(hitPosition);
            else isPiecePickedUp = true;
        }
        public void DropPiece() {
            if (pieceHolding != null) {
                if (cellHovered != null) {
                    pieceHolding.StopGrab(cellHovered.cell);
                }
                else
                    pieceHolding.StopGrab(null);
                SetHoveredCell(null);
                pieceHolding = null;
            }
            isPiecePickedUp = false;
        }
        public void SetHoveredCell(RaycastButton.Cell cell, bool justRemove = false) {
            if (justRemove) {
                if (cellHovered == cell) {
                    cellHovered.VisuallyRemove();
                    cellHovered = null;
                }
                return;
            }
            if (cellHovered != null) {
                cellHovered.VisuallyRemove();
            }
            cellHovered = cell;
        }
        public void RemoveCell() {

        }
        public bool IsCanUse(Piece piece) {
            if (chessBot != null && chessBot.IsBotSide(piece.side)) return false;
            return pieces.players[piece.side].locker.IsCanUse();
        }
        public bool IsHisTurn(Piece piece) {
            return indexSideTurn == piece.side;
        }
        public void ChangeSide() {
            RemoveEnPassant();
            for (int i = 0; i < pieces.players.Length; i++) {
                indexSideTurn++;
                indexSideTurn = (byte)(indexSideTurn % pieces.players.Length);
                if (pieces.players[indexSideTurn].IsAlive()) return;
            }
        }
        public byte CountAlive() {
            byte count = 0;
            foreach (Player player in pieces.players) {
                if (player.IsAlive()) count++;
            }
            return count;
        }
        public Player GetAlive() {
            foreach (Player player in pieces.players) {
                if (player.IsAlive()) return player;
            }
            return null;
        }
        public void CalcAttacks() {
            if (isAttackCalc == true) return;
            isAttackCalc = true;
            foreach (Player player in pieces.players) {
                foreach (Piece piece in player.pieces) {
                    if (piece.isCaptured == 1) continue;
                    piece.GetPiece().CalcAttack(piece);
                }
            }
        }
        public void RecalcAttacks() {
            RemoveAttack();
            foreach (Player player in pieces.players) {
                for (int i = 0; i < player.attackByCount.Length; i++) {
                    player.attackByCount[i] = 0;
                }
            }
            CalcAttacks();
        }
        public void EliminatePlayer(Player player) {
            foreach (Piece piece in player.pieces) {
                if (piece.isCaptured == 1) continue;
                Cell cell = piece.GetCurrentCell();
                if (cell.pieceCurrent == piece) cell.pieceCurrent = null;
                piece.isCaptured = 1;
                piece.PerformCapture(false);
            }
        }
        public bool CheckKingCaptured() {
            bool isCaptured = false;
            for (int i = 0; i < piecesToRemoveCount; i++) {
                Piece piece = piecesToRemove[i];
                if (piece.GetPiece() != pieces.king) continue;
                EliminatePlayer(piece.GetPlayer());
                isCaptured = true;
            }
            return isCaptured;
        }
        public bool IsPieceAttackCell(Piece piece, Cell cell) {
            if (piece.isCaptured == 1) return false;
            Cell cellPiece = piece.GetCurrentCell();
            Vector2Int offset = cellPiece.GetOffsetTo(cell);
            if (offset == Vector2Int.zero) return false;
            MoveSet moveSet = piece.GetPiece();
            int x = Mathf.Abs(offset.x);
            int y = Mathf.Abs(offset.y);
            if (moveSet == pieces.pawn) {
                return offset == piece.forward + piece.left || offset == piece.forward + piece.left * -1;
            }
            if (moveSet == pieces.knight) return (x == 1 && y == 2) || (x == 2 && y == 1);
            if (moveSet == pieces.king) return x <= 1 && y <= 1;
            bool isStraight = x == 0 || y == 0;
            bool isDiagonal = x == y;
            if (moveSet == pieces.rook && isStraight == false) return false;
            if (moveSet == pieces.bishop && isDiagonal == false) return false;
            if (moveSet == pieces.queen && isStraight == false && isDiagonal == false) return false;
            return IsPathClear(cellPiece, cell, offset);
        }
        bool IsPathClear(Cell cellFrom, Cell cellTo, Vector2Int offset) {
            Vector2Int dir = new Vector2Int(Mathf.Clamp(offset.x, -1, 1), Mathf.Clamp(offset.y, -1, 1));
            Cell cell = cellFrom;
            for (;;) {
                cell = cell.GetNeighbourByOffset(dir);
                if (cell == null) return false;
                if (cell == cellTo) return true;
                if (cell.pieceCurrent != null) return false;
            }
        }
        public Piece FindAttacker(Piece king) {
            Cell cellKing = king.GetCurrentCell();
            foreach (Player player in pieces.players) {
                if (player.side == king.side) continue;
                if (player.IsAttackCell(cellKing) == false) continue;
                foreach (Piece piece in player.pieces) {
                    if (IsPieceAttackCell(piece, cellKing)) return piece;
                }
            }
            return null;
        }
        public void RemoveAttack() {
            isAttackCalc = false;
            //foreach (Piece piece in pieces.InTableAll) {
            //    piece.GetPiece().RemoveAttack(piece);
            //}
            foreach (Cell cell in cells) {
                if (cell == null) continue;
                cell.RemoveAttack();
            }
        }
        public void AddMove(Cell cell, bool ignoreKingCheck = false) {
            if (cell.SetMove(true, IsKingCheck(ignoreKingCheck), IsUnderAttack())) {
                dirMove[dirMoveCount] = cell.position;
                dirMoveCount++;
            }
        }
        public void CheckKingSafe(Piece piece) {
            piece.GetCurrentCell().VectorCheckKing();
        }
        public void AddMove(Cell cell, Piece piece, bool ignoreKingCheck = false) {
            //CheckKingSafe(cell, piece);
            //SetCellsToCheck2();
            if (cell.SetMove(piece, IsKingCheck(ignoreKingCheck),IsUnderAttack())) {
                dirMove[dirMoveCount] = cell.position;
                dirMoveCount++;
                //PerformCheckIsKing(cell)
            }
        }
        
        public void AddMove(Cell[] cells, Piece piece) {
            foreach (Cell cell in cells) {
                AddMove(cell, piece);
            }
        }
        public byte GetMoveCell(int index) {
            return dirMove[index];
        }
        public void HideMove() {
            for(int i = 0; i < dirMoveCount; i++) {
                cells[dirMove[i]].RemoveMove();
            }
            dirMoveCount = 0;
        }
        void ShowMove(Piece piece) {
            for(int i = 0; i < dirMoveCount; i++) {
                cells[dirMove[i]].SetMove(piece, IsKingCheck(), false);
            }
        }
        public void SetEnPassant(Piece piece) {
            enPassant = piece.id;
            PerformEnPassant();
        }
        public void RemoveEnPassant() {
            if (enPassant == byte.MaxValue) return;
            enPassantCell.pieceEnPassant = null;
            enPassant = byte.MaxValue;
            PerformEnPassant();
        }
        public bool ShowEnPassant() {
            if (enPassant == byte.MaxValue) return false;
            //enPassantCell.pieceCurrent = enPassantPiece;
            enPassantCell.pieceEnPassant = enPassantPiece;
            return true;
            //AddMove(enPassantCell);
        }
        public void PerformEnPassant() {
            if (enPassant == byte.MaxValue) {
                enPassantPiece = null;
                enPassantCell = null;
                return;
            }
            enPassantPiece = pieces.InTableAll[enPassant];
            enPassantCell = cells[enPassantPiece.position];
            enPassantCell = enPassantCell.GetNeighbour(enPassantPiece.forward * -1);
        }
        void AddCellChangedArray(Cell cell) {
            cellChanged[cellChangedCount] = cell;
            cellChangedCount++;
        }
        public void ResetChangedCell() {
            for (int i = 0; i < cellChangedCount; i++) {
                Piece piece = cellChanged[i].pieceCurrent;
                
                if (piece != null) {
                    piece.isCalculatedAttacks = 0;
                }
            }
            cellChangedCount = 0;
            piecesToRemoveCount = 0;
            piecesMoveCount = 0;
        }
        public void AddChangedCell(Piece piece, Cell cell) {
            cell.VectorGetPieces(piece);
            AddCellChangedArray(cell);
            cell.SetMaterial(0);
        }
        public void AddChangedCell(Cell cell) {
            AddCellChangedArray(cell);
        }
        public void UpdateChangedCells(bool isRemove = false) {
            Piece piece;
            byte isCalculatedAttacks;
            if (isRemove) isCalculatedAttacks = 0;
            else isCalculatedAttacks = 1;
            for (int i = 0; i < cellChangedCount; i++) {
                piece = cellChanged[i].pieceCurrent;
                if (piece != null) {
                    if (piece.isCalculatedAttacks == isCalculatedAttacks) {
                        piece.isCalculatedAttacks++;
                        piece.GetPiece().CalcAttack(piece, isRemove, false);
                    }
                }
                cellChanged[i].UpdateInfo();
                //cellChanged[i].isCalculatedAttacks++;
            }
        }
        public void AddRemovePiece(Piece piece) {
            AddChangedCell(piece, piece.GetCurrentCell());
            piecesToRemove[piecesToRemoveCount] = piece;
            piecesToRemoveCount++;
        }
        public void AddChangePosition(Piece piece, Cell destination) {
            //piecesMove[piecesMoveCount] = new PiecesMove();
            Debug.Log("addchangepost");
            AddChangedCell(piece, piece.GetCurrentCell());
            AddChangedCell(piece, destination);
            piecesMove[piecesMoveCount]= piece;
            piecesMoveDestination[piecesMoveCount] = destination;
            piecesMoveCount++;
        }
        public void SetPreviousPosition(Piece piece) {
            idPreviousPositionMoved = piece.GetCurrentCell().position;
        }
        public void SetPosition(Cell cell) {
            idPositionMoved = cell.position;
        }
        public void UpdateRemovePiece() {
            for (int i = 0; i < piecesToRemoveCount; i++) {
                piecesToRemove[i].GetCurrentCell().isCalculatedAttacks = 1;
                piecesToRemove[i].isCaptured = 1;
                piecesToRemove[i].PerformCapture();
            }
        }
        public void UpdateChangePosition() {
            for (int i = 0; i < piecesMoveCount; i++) {
                Debug.Log("place to " + piecesMoveDestination[i].name);
                piecesMove[i].PlacePiece(piecesMoveDestination[i]);
            }
        }
        public void MakeMove() {
            pieceAttackKing = byte.MaxValue;
            isStalemate = 0;
            UpdateChangedCells(true);
            UpdateRemovePiece();
            UpdateChangePosition();
            UpdatePromotion();
            UpdateChangedCells(false);
            if (CheckKingCaptured()) RecalcAttacks();
            ChangeSide();
            ResetChangedCell();
            CheckTurn();
            PerformShowVisual();
            ResetCellsCheck();
            PackSyncData();
            PlaySound();

            DrawCellPreviousPosition();
            DrawCellPosition();
            DrawCellAttackKing();

            move++;
            move = (byte)(move % 255);
            RequestSerialization();
            CheckBotTurn();
        }
        public void CheckBotTurn() {
            if (chessBot != null) chessBot.CheckTurn();
        }
        
        public void PackSyncData() {
            int offset = 0;
            
            // Pack pieces data
            foreach (Player player in pieces.players) {
                foreach (Piece piece in player.pieces) {
                    syncData[offset++] = piece.indexType;
                    syncData[offset++] = piece.position;
                    syncData[offset++] = piece.isNotMoved;
                    syncData[offset++] = piece.isCaptured;
                }
            }
            
            // Pack cells data
            foreach (Player player in pieces.players) {
                foreach (byte count in player.attackByCount) {
                    syncData[offset++] = count;
                }
            }
            foreach (Cell cell in cells) {
                if (cell == null) {
                    syncData[offset++] = 0;
                    continue;
                }
                syncData[offset++] = cell.attackVector;
            }
        }
        public void UnpackSyncData() {
            int offset = 0;
            tileRaycastHandler.currentPiece = null;
            tileRaycastHandler2.currentPiece = null;
            HideMove();
            foreach (Cell cell in cells) {
                if (cell == null) continue;
                cell.pieceCurrent = null;
                cell.pieceEnPassant = null;
            }
            // Unpack pieces data
            foreach (Player player in pieces.players) {
                foreach (Piece piece in player.pieces) {
                    piece.indexType = syncData[offset++];
                    piece.position = syncData[offset++] ;
                    piece.isNotMoved = syncData[offset++];
                    piece.isCaptured = syncData[offset++];
                    piece.PerformCapture(false);
                    if (piece.isCaptured == 0) {
                        cells[piece.position].PlacePieceLocal(piece);
                        piece.PlaySound();
                        cells[piece.position].pieceCurrent = piece;
                    }
                    piece.ChangeType(piece.indexType);
                }
            }
            
            // Unpack cells data
            foreach (Player player in pieces.players) {
                for (int i = 0; i < player.attackByCount.Length; i++) {
                    player.attackByCount[i] = syncData[offset++];
                }
            }
            foreach (Cell cell in cells) {
                if (cell == null) {
                    offset++;
                    continue;
                }
                cell.attackVector = syncData[offset++];
            }
        }
        public void CheckTurn() {
            sideWinner = byte.MaxValue;
            for (int i = 0; i < pieces.players.Length; i++) {
                ResetCellsCheck();
                isKingCheck = 0;
                isStalemate = 0;
                if (CountAlive() <= 1) {
                    isStalemate = 2;
                    Player player = GetAlive();
                    if (player != null) sideWinner = player.side;
                    return;
                }
                CheckKing();
                CheckStalemate();
                if (isStalemate == 0) return;
                if (CountAlive() <= 2) {
                    PerformGameOver();
                    return;
                }
                EliminatePlayer(pieces.players[indexSideTurn]);
                RecalcAttacks();
                ChangeSide();
            }
        }
        public void CheckStalemate() {
            Player player = pieces.players[indexSideTurn];
            foreach (Piece piece in player.pieces) {
                if (piece.isCaptured == 1) {
                    continue;
                }
                CheckKingSafe(piece);
                SetCellsToCheck2();
                piece.GetPiece().ShowMove(piece);
                ResetCellsCheck2();
                if (dirMoveCount != 0) { // no stalemate
                    HideMove();
                    return;
                }
            }
            isStalemate = 1;
        }
        public void CheckKing() {
            ResetCellsCheck();
            isKingCheck = 0;
            pieceAttackKing = byte.MaxValue;
            Piece king = pieces.players[indexSideTurn].king;
            if (king.isCaptured == 1) return;
            byte attack = king.GetCurrentCell().CountAttack(king);
            if (attack == 0) return;
            isKingCheck = 1;
            Piece attacker = FindAttacker(king);
            if (attacker == null) return;
            pieceAttackKing = attacker.id;
            if (attack > 1) return; // only king moves are possible
            Cell cellAttacker = attacker.GetCurrentCell();
            AddCellCheck(cellAttacker);
            MoveSet moveSet = attacker.GetPiece();
            if (moveSet == pieces.rook || moveSet == pieces.bishop || moveSet == pieces.queen) {
                Vector2Int offset = cellAttacker.GetOffsetTo(king.GetCurrentCell());
                Vector2Int dir = new Vector2Int(Mathf.Clamp(offset.x, -1, 1), Mathf.Clamp(offset.y, -1, 1));
                Cell cell = cellAttacker.GetNeighbourByOffset(dir);
                while (cell != null && cell.pieceCurrent != king) {
                    AddCellCheck(cell);
                    cell = cell.GetNeighbourByOffset(dir);
                }
            }
            SetCellsToCheck();
        }
        public void AddCellCheck(Cell cell) {
            cellsNeedDefend[cellsNeedDefendCount] = cell;
            cellsNeedDefendCount++;
        }
        public void AddCellCheck2(Cell cell) {
            cellsNeedDefend2[cellsNeedDefendCount2] = cell;
            cellsNeedDefendCount2++;
        }
        public void AddCellCheck2All(Cell cell) {
            cellsNeedDefend2All[cellsNeedDefendCount2All] = cell;
            cellsNeedDefendCount2All++;
        }
        public void AddCellInAttack(Cell cell) {
            cellsInAttack[cellsInAttackCount] = cell;
            cellsInAttackCount++;
        }
        public void SetCellsToCheck() {
            for (int i = 0; i < cellsNeedDefendCount; i++) {
                cellsNeedDefend[i].isCheck = true;
            }
        }
        public void SetCellsToCheck2() {
            for (int i = 0; i < cellsNeedDefendCount2; i++) {
                cellsNeedDefend2[i].isCheck2 = true;
            }
        }
        public void SetCellsInAttack() {
            for (int i = 0; i < cellsInAttackCount; i++) {
                cellsInAttack[i].isInAttack = true;
            }
        }
        public void ResetCellsCheck() {
            for (int i = 0; i < cellsNeedDefendCount; i++) {
                cellsNeedDefend[i].isCheck = false;
            }
            cellsNeedDefendCount = 0;
        }
        public void ResetCellsCheck2() {
            for (int i = 0; i < cellsNeedDefendCount2; i++) {
                cellsNeedDefend2[i].isCheck2 = false;
            }
            cellsNeedDefendCount2 = 0;
        }
        
        public void ResetCellsCheck2All() {
            //Debug.Log(cellsNeedDefendCount2);
            //for (int i = 0; i < cellsNeedDefendCount2; i++) {
            //    cellsNeedDefend2[i].isCheck2 = false;
            //}
            cellsNeedDefendCount2All = 0;
        }
        public void AddFromCellCheck2AllToCellCheck2() {
            for (int i = 0; i < cellsNeedDefendCount2All; i++) {
                AddCellCheck2(cellsNeedDefend2All[i]);
            }
        }
        public void ResetCellsInAttack() {
            for (int i = 0; i < cellsInAttackCount; i++) {
                cellsInAttack[i].isInAttack = false;
            }
            cellsInAttackCount = 0;
        }
        public void PerformCheckIsKing(Cell cell, Piece piece) {
            if (cell.pieceCurrent == null) return;
            if (cell.pieceCurrent.GetPiece() == pieces.king) {
                if (cell.pieceCurrent.side != piece.side) {
                    AddAttackPieceKing(piece);
                    Debug.Log(piece.GetCurrentCell().name + "is attacking");
                }
                    
            }
        }
        public bool IsKingCheck(bool ignore = false) {
            if (ignore) return false;
            //if (cellsNeedDefendCount2 > 0) return false;
            if (isKingCheck == 0) return false;
            if (isKingCheck == 1) return true;
            return false;
        }
        public bool IsUnderAttack() {
            if (cellsNeedDefendCount2 > 0) return true;
            return false;
        }
        public void AddAttackPieceKing(Piece piece) {
            pieceAttackKing = piece.id;
        }
        public void PerformGameOver() {
            if (isStalemate == 0) return;
            if (isKingCheck == 0) return;
            isStalemate = 2;
            foreach (Player player in pieces.players) {
                if (player.side == indexSideTurn) continue;
                if (player.IsAlive() == false) continue;
                sideWinner = player.side;
                return;
            }
        }
        public void ShowPromotion() {
            if (promotionPiece != byte.MaxValue) {
                pieces.InTableAll[promotionPiece].promotion.Show();
            }
        }
        public void SetPromotion(Piece piece, byte destination) {
            promotionPiece = piece.id;
            promotionDestination = destination;
        }
        public void CancelPromotion() {
            if (promotionPiece != byte.MaxValue)
            pieces.InTableAll[promotionPiece].CancelPromotion();
            promotionPiece = byte.MaxValue;
        }
        public void ConfirmPromotion(byte id) {
            promotionNewType = id;
            Piece piece = pieces.InTableAll[promotionPiece];
            Cell cell = cells[promotionDestination];
            if (cell.pieceCurrent != null) AddRemovePiece(cell.pieceCurrent);
            AddChangePosition(piece, cell);
            MakeMove();
            promotionPiece = byte.MaxValue;
        }
        byte promotionNewType;
        public void AddPromotion(Piece piece, byte newType) {
            promotionPiece = piece.id;
            promotionNewType = newType;
        }
        public void UpdatePromotion() {
            if (promotionPiece != byte.MaxValue) {
                Piece piece = pieces.InTableAll[promotionPiece];
                piece.ChangeType(promotionNewType);
                piece.ShowPromotion(false, byte.MaxValue);
            }
        }
        public void ShowPieces(Quaternion rotation) {
            foreach(Player player in pieces.players) {
                foreach (Piece piece in player.pieces) {
                    piece.ShowPiece(rotation);
                }
            }
        }
        public void RestartBoard() {
            indexSideTurn = 0;
            enPassant = byte.MaxValue;
            isKingCheck = 0;
            pieceAttackKing = byte.MaxValue;
            isStalemate = 0;
            sideWinner = byte.MaxValue;
            promotionPiece = byte.MaxValue;
            promotionDestination = byte.MaxValue;
            idPreviousPositionMoved = byte.MaxValue;
            idPositionMoved = byte.MaxValue;
            for (int i = 0; i < syncData.Length; i++) {
                syncData[i] = syncDataOriginal[i];
            }
            RequestSerialization();
            UnpackSyncData();
            PerformShowVisual();
            CheckBotTurn();
        }
        public void PerformShowVisual() {
            string nameWinner = "";
            if (sideWinner != byte.MaxValue) nameWinner = GetSideName(sideWinner);
            visualInterface.ShowWinnerWindow(isStalemate, nameWinner);
            visualInterface.ShowTurn(indexSideTurn, GetSideName(indexSideTurn));
        }
        public string GetSideName(byte side) {
            if (side >= pieces.colorSides.Length) return "";
            return pieces.colorSides[side].nameSide;
        }
        public void DrawCellAttackKing() {
            if (pieceAttackKingPiece != null) {
                if (pieceAttackKingPiece != cellPositionMoved)
                    pieceAttackKingPiece.GetCurrentCell().RestoreColor();
            }
            if (pieceAttackKing != byte.MaxValue) {
                pieceAttackKingPiece = pieces.InTableAll[pieceAttackKing];
                pieceAttackKingPiece.GetCurrentCell().SetColorKingAttack();
            }
        }
        public void DrawCellPreviousPosition() {
            if (cellPreviousPositionMoved != null) {
                cellPreviousPositionMoved.RestoreColor();
                cellPreviousPositionMoved = null;
            }
            if (idPreviousPositionMoved != byte.MaxValue) {
                cellPreviousPositionMoved = cells[idPreviousPositionMoved];
                cellPreviousPositionMoved.SetColorPreviousPosition();
            }
        }
        public void DrawCellPosition() {
            if (cellPositionMoved != null) {
                cellPositionMoved.RestoreColor();
                cellPositionMoved = null;
            }
            if (idPositionMoved != byte.MaxValue) {
                cellPositionMoved = cells[idPositionMoved];
                cellPositionMoved.SetColorPreviousPosition();
            }
        }
        public void PlaySound() {
            if (isKingCheck > 0) {
                audioSource.clip = audioCheck;
            } else {
                audioSource.clip = audioNext;
            }
            audioSource.Play();
        }
        public void ShowPieceColliders(bool value) {
            foreach (Player player in pieces.players) {
                foreach (Piece piece in player.pieces) {
                    if (value == false) {
                        piece.meshCollider.enabled = false;
                    } else {
                        piece.ShowCollider();
                    }
                }
            }
        }
        public void RememberMove(byte cell, byte piece) {
            cellRemembered = cell;
            pieceRemembered = piece;
            _move++;
            _move = (byte)(_move % 255);
            timerRepeatMove.StartTimer();
            //SendCustomEventDelayedSeconds()
        }
        public void RememberPromotion(byte id, byte promotionPiece, byte promotionDestination) {
            _promotionId = id;
            //pieceRemembered = id;
            _promotionPiece = promotionPiece;
            _promotionDestination = promotionDestination;
            _move++;
            _move = (byte)(_move % 255);
            timerRepeatMove.StartTimer();
        }
        public void PerformRepeatMove() {
            if (_promotionPiece != byte.MaxValue) {
                PerformRepeatPromotion();
                return;
            }
            if (_move != move) {
                Piece piece = pieces.InTableAll[pieceRemembered];
                Cell cell = cells[cellRemembered];
                piece.GetPiece().PerformMove(cell, piece);
            }
        }
        public void PerformRepeatPromotion() {
            if (_move != move) {
                this.promotionPiece = _promotionPiece;
                this.promotionDestination = _promotionDestination;
                Piece piece = pieces.InTableAll[_promotionPiece];
                piece.ConfirmPromotion(_promotionId);
            }
        }
        [NetworkCallable] public void PerformMoveNetwork(byte cellId, byte pieceId) {
            Cell cell = cells[cellId];
            Piece piece = pieces.InTableAll[pieceId];
            if (IsHisTurn(piece) == false) return;
            piece.GetPiece().PerformMove(cell, piece);
        }
        [NetworkCallable] public void ConfirmPromotionNetwork(byte id, byte promotionPiece, byte promotionDestination) {
            this.promotionPiece = promotionPiece;
            this.promotionDestination = promotionDestination;
            ConfirmPromotion(id);
        }
        [NetworkCallable] public void AskAboutUpdate() {
            RequestSerialization();
        }
        [NetworkCallable] public void RestartBoardRemote() {
            RestartBoard();
        }
        public override bool OnOwnershipRequest(VRCPlayerApi requestingPlayer, VRCPlayerApi requestedOwner)
        {
            VRCPlayerApi owner = Networking.GetOwner(gameObject);
            float ownerLength = Vector3.Distance(owner.GetPosition(), ownerManager.transform.position);
            Debug.Log("owner length " + ownerLength + " < " + ownerManager.transform.lossyScale.x);
            if (ownerLength < ownerManager.transform.lossyScale.x) return false;
            float reqLength = Vector3.Distance(requestedOwner.GetPosition(), ownerManager.transform.position);
            Debug.Log("owner length " + ownerLength + " < reqLength" + reqLength);
            return reqLength < ownerLength;
        }
        public override void OnOwnershipTransferred(VRCPlayerApi player)
        {
            base.OnOwnershipTransferred(player);
            ownerManager.currentOwner = player;
            ownerManager.text1.text = "Current owner " + player.displayName;
            CheckBotTurn();
        }
        public override void OnDeserialization()
        {
            base.OnDeserialization();
            UnpackSyncData();
            PerformEnPassant();
            //UpdatePromotion();
            PerformShowVisual();
            PlaySound();
            
            DrawCellPreviousPosition();
            DrawCellPosition();
            DrawCellAttackKing();

            _move = move;
            promotionPiece = byte.MaxValue;
            timerRepeatMove.StopTimer();
            CheckBotTurn();
        }
    }
}
