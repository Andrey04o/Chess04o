using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UdonSharp;
using TMPro;
using Andrey04o.Chess;
using UnityEngine.UI;
namespace Andrey04o.Chess.RaycastButton{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class DesktopControls : UdonSharpBehaviour
    {
        public StationDesktopView stationDesktopView;
        public CursorController cursorController;
        public GameObject interfaceWindow;
        public TextMeshProUGUI textMeshMouseSpeed;
        public byte side;
        byte currentTurn = 0;
        public Transform arrowTurn;
        public TextMeshProUGUI textMeshArrow;
        public GameObject interfaceWindowHided;
        public Quaternion lookUp;
        public Quaternion lookDown;
        public GameObject winnerWindow;
        public TextMeshProUGUI textMeshWinner;
        public Settings settings;
        public Locker lockerCurrent;
        public Image imageLock;
        public TextMeshProUGUI textLock;
        void Update()
        {
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.R)) {
                Leave();
            }
            if (Input.GetKeyDown(KeyCode.I)) {
                MouseSpeedDown();
            }
            if (Input.GetKeyDown(KeyCode.P)) {
                MouseSpeedUp();
            }
            if (Input.GetKeyDown(KeyCode.H)) {
                ToggleInterfaceWindow();
            }
        }

        public void MouseSpeedUp() {
            settings.MouseSpeedUp();
            cursorController.sensitivity = settings.sensitivity;
            textMeshMouseSpeed.text = cursorController.sensitivity + "";
        }
        public void MouseSpeedDown() {
            settings.MouseSpeedDown();
            cursorController.sensitivity = settings.sensitivity;
            textMeshMouseSpeed.text = cursorController.sensitivity + "";
        }
        public void Leave() {
            if (lockerCurrent != null)
                lockerCurrent.desktopControls = null;
            stationDesktopView.Leave();
        }
        public void ToggleInterfaceWindow() {
            interfaceWindow.SetActive(!interfaceWindow.activeSelf);
            interfaceWindowHided.SetActive(!interfaceWindow.activeSelf);
        }
        public void Show(bool value, Locker locker, byte side = 0) {
            gameObject.SetActive(value);
            this.side = side;
            ShowSide();
            cursorController.sensitivity = settings.sensitivity;
            textMeshMouseSpeed.text = cursorController.sensitivity + "";
            lockerCurrent = locker;
            lockerCurrent.desktopControls = this;
            lockerCurrent.ShowCurrent(ref textLock, ref imageLock);
        }
        public void Hide() {
            gameObject.SetActive(false);
        }
        string nameTurn = "";
        public void ChandeSide(byte side, string nameTurn) {
            currentTurn = side;
            this.nameTurn = nameTurn;
            ShowSide();
        }
        void ShowSide() {
            if (currentTurn == side) {
                textMeshArrow.text = "Your turn";
                arrowTurn.localRotation = lookDown;
            } else {
                Player[] players = stationDesktopView.gameField.pieces.players;
                float angle = players[currentTurn].station.transform.eulerAngles.y - players[side].station.transform.eulerAngles.y;
                arrowTurn.localRotation = lookUp * Quaternion.Euler(0f, 0f, 180f - angle);
                textMeshArrow.text = nameTurn + " turn";
            }
        }
        public void LockerUse() {
            lockerCurrent.Use();
        }
    }
}
