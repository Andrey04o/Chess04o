using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UdonSharp;
namespace Andrey04o.Chess {
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class PiecePickupUpdate : UdonSharpBehaviour
    {
        public PiecePickup piecePickup;
        public Transform reticle;
        public LayerMask layerMask;
        public float distance = 3f;
        public float heightStart = 0.1f;
        public float heightReticle = 0.003f;
        RaycastButton.Cell cellHit;
        void Update() {
            if (piecePickup == null) return;
            Vector3 origin = piecePickup.transform.position + Vector3.up * heightStart * transform.lossyScale.y;
            RaycastButton.Cell cell = null;
            RaycastHit hit;
            if (Physics.Raycast(origin, Vector3.down, out hit, distance, layerMask, QueryTriggerInteraction.Ignore)) {
                cell = hit.collider.GetComponent<RaycastButton.Cell>();
            }
            if (cell != cellHit) {
                cellHit = cell;
                if (cell == null) {
                    piecePickup.RemoveCellRaycast();
                } else {
                    piecePickup.AddCellRaycast(cell);
                }
            }
            reticle.gameObject.SetActive(cell != null);
            if (cell == null) return;
            reticle.position = hit.point + Vector3.up * heightReticle * transform.lossyScale.y;
        }
        public void StartRaycast(PiecePickup piecePickup) {
            this.piecePickup = piecePickup;
            cellHit = null;
            gameObject.SetActive(true);
        }
        public void StopRaycast() {
            piecePickup = null;
            cellHit = null;
            reticle.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }
    }
}
