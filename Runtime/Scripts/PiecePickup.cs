using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UdonSharp;
using VRC.SDKBase;
namespace Andrey04o.Chess {
    public class PiecePickup : UdonSharpBehaviour
    {
        public Piece piece;
        public RaycastButton.Cell cellCurrent;
        public bool isGrab;
        public override void OnPickup()
        {
            base.OnPickup();
            piece.gameField.GrabPiece(piece, true);
            isGrab = true;
            if (Networking.LocalPlayer.IsUserInVR() == false)
                piece.gameField.ShowPieceColliders(false);
            if (piece.gameField.isRaycastDown) {
                piece.gameField.piecePickupUpdate.StartRaycast(this);
            }
            //piece.StartGrab(true);
        }
        public override void OnDrop()
        {
            base.OnDrop();
            piece.gameField.DropPiece();
            piece.gameField.ShowPieceColliders(true);
            if (piece.gameField.isRaycastDown) {
                piece.gameField.piecePickupUpdate.StopRaycast();
            }
            isGrab = false;
            /*
            if (cellCurrent != null) {
                piece.StopGrab(cellCurrent.cell);
            } else {
                piece.StopGrab(null);
            }
            */
            
        }
        public void AddCell(RaycastButton.Cell cell) {
            if (piece.gameField.isRaycastDown) return;
            AddCellRaycast(cell);
        }
        public void RemoveCell() {
            if (piece.gameField.isRaycastDown) return;
            RemoveCellRaycast();
        }
        public void AddCellRaycast(RaycastButton.Cell cell) {
            if (!isGrab) return;
            RemoveCellRaycast();
            cellCurrent = cell;
            cell.OnRaycastEnter();
        }
        public void RemoveCellRaycast() {
            if (!isGrab) return;
            if (cellCurrent != null) {
                cellCurrent.OnRaycastExit();
            }
            cellCurrent = null;
        }
    }
}
