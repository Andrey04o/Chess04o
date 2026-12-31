using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UdonSharp;
namespace Andrey04o.Chess {
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ChessBotUpdate : UdonSharpBehaviour
    {
        public ChessBot chessBot;
        void Update() {
            chessBot.ThinkStep();
        }
    }
}
