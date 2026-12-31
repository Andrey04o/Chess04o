using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UdonSharp;
using VRC.SDKBase;
namespace Andrey04o.Chess {
    public class King : MoveSet
    {
        Cell cellDanger;
        public override void CalcAttack(Piece piece, bool isRemove = false, bool isVisualMoving = false)
        {
            base.CalcAttack(piece);
            piece.GetCurrentCell().ContinueAttack();
            piece.gameField.SetCellsInAttack();
            KingMove(piece, new Vector2Int(1,1), isRemove, isVisualMoving);
            KingMove(piece, new Vector2Int(-1,1), isRemove, isVisualMoving);
            KingMove(piece, new Vector2Int(1,-1), isRemove, isVisualMoving);
            KingMove(piece, new Vector2Int(-1,-1), isRemove, isVisualMoving);
            KingMove(piece, new Vector2Int(1,0), isRemove, isVisualMoving);
            KingMove(piece, new Vector2Int(-1,0), isRemove, isVisualMoving);
            KingMove(piece, new Vector2Int(0,1), isRemove, isVisualMoving);
            KingMove(piece, new Vector2Int(0,-1), isRemove, isVisualMoving);
            piece.gameField.ResetCellsInAttack();
        }
        void KingMove(Piece piece, Vector2Int dir, bool isRemove, bool isVisualMoving) {
            if (isVisualMoving == false) {
                piece.AddCellAttack(dir, isRemove, isVisualMoving, true);
                return;
            }
            Cell cell = piece.GetCurrentCell().GetNeighbourByOffset(dir);
            if (cell != null) {
                if (cell.IsAttacking(piece) == false) {
                    if (cell.isInAttack == false) {
                        piece.AddCellAttack(dir, isRemove, isVisualMoving, true);
                        piece.countPossibleMoves++;
                    }
                }
            }
        }
        public override void ShowMove(Piece piece)
        {
            piece.countPossibleMoves = 0;
            base.ShowMove(piece);
            // castling
            if (piece.isNotMoved != 0) return;
            if (piece.GetCurrentCell().IsAttacking(piece)) return;
            CheckCastling(piece, piece.left, true);
            CheckCastling(piece, piece.left * -1, true);
        }
        public Piece CheckCastling(Piece piece, Vector2Int dir, bool addMove) {
            Cell cell = piece.GetCurrentCell();
            Cell cellKing = null;
            byte distance = 0;
            for (;;) {
                cell = cell.GetNeighbourByOffset(dir);
                if (cell == null) return null;
                distance++;
                if (cell.pieceCurrent != null) break;
                if (distance <= 2 && cell.IsAttacking(piece)) return null;
                if (distance == 2) cellKing = cell;
            }
            if (distance < 3) return null;
            Piece rook = cell.pieceCurrent;
            if (rook.side != piece.side) return null;
            if (rook.GetPiece() != piece.gameField.pieces.rook) return null;
            if (rook.isNotMoved != 0) return null;
            if (addMove) piece.gameField.AddMove(cellKing);
            return rook;
        }
        public override void PerformMove(Cell cell, Piece piece)
        {
            if (piece.isNotMoved == 0 && Networking.IsOwner(Networking.LocalPlayer, piece.gameField.gameObject)) {
                Vector2Int offset = piece.GetCurrentCell().GetOffsetTo(cell);
                Vector2Int dir = Vector2Int.zero;
                if (offset == piece.left * 2) dir = piece.left;
                if (offset == piece.left * -2) dir = piece.left * -1;
                if (dir != Vector2Int.zero) {
                    Piece rook = CheckCastling(piece, dir, false);
                    if (rook != null) {
                        piece.gameField.AddChangePosition(rook, piece.GetCurrentCell().GetNeighbourByOffset(dir));
                    }
                }
            }
            base.PerformMove(cell, piece);
        }
    }
}
