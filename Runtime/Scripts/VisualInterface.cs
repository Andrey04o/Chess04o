using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UdonSharp;
using TMPro;
using Andrey04o.Chess.RaycastButton;
namespace Andrey04o.Chess {
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]

    public class VisualInterface : UdonSharpBehaviour
    {
        public GameField gameField;
        public GameObject winnerWindow;
        public TextMeshProUGUI textMeshWinner;
        public Transform[] arrowsTurn;
        public MeshRenderer[] renderersArrow;
        public TextMeshPro[] textMeshesTurn;
        public DesktopControls desktopControls;
        byte stalemateCurrent = 0;
        public void ShowTurn(byte side, string nameSide) {
            desktopControls.ChandeSide(side, nameSide);
            if (arrowsTurn.Length == 0) return;
            byte sidePoint = side;
            if (stalemateCurrent == 2) sidePoint = gameField.sideWinner;
            if (sidePoint >= arrowsTurn.Length) sidePoint = 0;
            Vector3 target = gameField.pieces.players[sidePoint].station.transform.position;
            for (int i = 0; i < arrowsTurn.Length; i++) {
                arrowsTurn[i].gameObject.SetActive(stalemateCurrent != 1 && gameField.pieces.players[i].IsAlive());
                Vector3 direction = target - arrowsTurn[i].position;
                direction.y = 0;
                arrowsTurn[i].rotation = Quaternion.LookRotation(direction, Vector3.up);
                renderersArrow[i].sharedMaterial = gameField.pieces.colorSides[sidePoint].material;
                textMeshesTurn[i].text = GetTurnText((byte)i, side, nameSide);
            }
        }
        string GetTurnText(byte sideText, byte side, string nameSide) {
            if (stalemateCurrent == 1) return "Stalemate";
            if (stalemateCurrent == 2) {
                if (sideText == gameField.sideWinner) return "You won";
                return gameField.GetSideName(gameField.sideWinner) + " won";
            }
            if (gameField.pieces.players[sideText].IsAlive() == false) return "Out";
            if (sideText == side) return "Your turn";
            return nameSide + " turn";
        }
        public void ShowWinnerWindow(byte stalemate, string nameWinner) {
            stalemateCurrent = stalemate;
            switch (stalemate)
            {
                case 0:
                    winnerWindow.SetActive(false);
                    desktopControls.winnerWindow.SetActive(false);
                    return;
                case 1:
                    winnerWindow.SetActive(true);
                    desktopControls.winnerWindow.SetActive(true);
                    textMeshWinner.text = "Stalemate";
                    desktopControls.textMeshWinner.text = "Stalemate";
                    return;
                case 2:
                    winnerWindow.SetActive(true);
                    desktopControls.winnerWindow.SetActive(true);
                    textMeshWinner.text = nameWinner + " won";
                    desktopControls.textMeshWinner.text = nameWinner + " won";
                    return;
                default:
                    return;
            }
        }
    }
}
