#if !COMPILER_UDONSHARP && UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UdonSharpEditor;
namespace Andrey04o.Chess {
    [CustomEditor(typeof(GameField), true)]
    public class GameFieldEditor : Editor
    {
        Ray ray;
        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;
            DrawDefaultInspector();

            GameField myTarget = (GameField)target;

            EditorGUILayout.Space();
            if (GUILayout.Button("Recalc attacks"))
            {
                myTarget.RemoveAttack();
                myTarget.CalcAttacks();
                foreach (Cell cell in myTarget.cells) {
                    EditorUtility.SetDirty(cell);
                }
                EditorUtility.SetDirty(myTarget);
            }
            if (GUILayout.Button("Prepare board")) {
                PrepareBoard(myTarget);
            }
        }
        void PrepareBoard(GameField gameField) {
            Pieces pieces = gameField.pieces;
            List<Piece> piecesAll = new List<Piece>();
            List<Piece> kings = new List<Piece>();
            foreach (Cell cell in gameField.cells) {
                if (cell == null) continue;
                cell.pieceCurrent = null;
                cell.pieceEnPassant = null;
                cell.gameField = gameField;
            }
            byte id = 0;
            for (byte side = 0; side < pieces.players.Length; side++) {
                Player player = pieces.players[side];
                player.side = side;
                player.gameField = gameField;
                player.attackByCount = new byte[gameField.cells.Length];
                foreach (Piece piece in player.pieces) {
                    piece.id = id;
                    id++;
                    piece.side = side;
                    piece.gameField = gameField;
                    piece.forward = player.forward;
                    piece.left = player.left;
                    piece.isCaptured = 0;
                    piece.isNotMoved = 0;
                    piece.isCalculatedAttacks = 0;
                    piece.originalPosition = piece.position;
                    piece.positionPrevious = piece.position;
                    piece.indexType = piece.originalIndexType;
                    piece.indexTypePrevious = 0;
                    piece.ChangeType(piece.indexType);
                    gameField.cells[piece.position].PlacePieceLocal(piece);
                    EditorUtility.SetDirty(piece.transform);
                    EditorUtility.SetDirty(piece.objectSync.transform);
                    if (piece.GetPiece() == pieces.king) {
                        player.king = piece;
                        kings.Add(piece);
                    }
                    piecesAll.Add(piece);
                    EditorUtility.SetDirty(piece);
                    EditorUtility.SetDirty(piece.spriteRenderer);
                    EditorUtility.SetDirty(piece.meshFilter);
                    EditorUtility.SetDirty(piece.meshCollider);
                }
                EditorUtility.SetDirty(player);
            }
            pieces.InTableAll = piecesAll.ToArray();
            pieces.allKings = kings.ToArray();
            int countCells = gameField.cells.Length;
            gameField.cellChanged = new Cell[countCells];
            gameField.cellsNeedDefend = new Cell[countCells];
            gameField.cellsNeedDefend2 = new Cell[countCells];
            gameField.cellsNeedDefend2All = new Cell[countCells];
            gameField.piecesToRemove = new Piece[pieces.players.Length * 4];
            gameField.piecesMove = new Piece[pieces.players.Length * 4];
            gameField.piecesMoveDestination = new Cell[pieces.players.Length * 4];
            gameField.indexSideTurn = 0;
            gameField.isKingCheck = 0;
            gameField.isStalemate = 0;
            gameField.sideWinner = byte.MaxValue;
            gameField.pieceAttackKing = byte.MaxValue;
            gameField.promotionPiece = byte.MaxValue;
            gameField.idPreviousPositionMoved = byte.MaxValue;
            gameField.idPositionMoved = byte.MaxValue;
            gameField.RecalcAttacks();
            gameField.syncData = new byte[piecesAll.Count * 4 + pieces.players.Length * countCells + countCells];
            gameField.PackSyncData();
            gameField.syncDataOriginal = (byte[])gameField.syncData.Clone();
            foreach (Cell cell in gameField.cells) {
                if (cell == null) continue;
                EditorUtility.SetDirty(cell);
            }
            EditorUtility.SetDirty(pieces);
            EditorUtility.SetDirty(gameField);
            Debug.Log("Prepared board: " + piecesAll.Count + " pieces, " + kings.Count + " kings, sync " + gameField.syncData.Length + " bytes");
        }
    }
}
#endif
