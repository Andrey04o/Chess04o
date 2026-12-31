#if !COMPILER_UDONSHARP && UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UdonSharpEditor;
using TMPro;
namespace Andrey04o.Chess {
    [CustomEditor(typeof(ChessBot), true)]
    public class ChessBotEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(target)) return;
            DrawDefaultInspector();

            ChessBot myTarget = (ChessBot)target;

            EditorGUILayout.Space();
            if (GUILayout.Button("Create score texts")) {
                CreateScoreTexts(myTarget);
            }
        }
        void CreateScoreTexts(ChessBot chessBot) {
            GameField gameField = chessBot.gameField;
            if (gameField == null) return;
            Undo.RecordObject(chessBot, "Create score texts");
            if (chessBot.textsScore != null) {
                foreach (TextMeshPro text in chessBot.textsScore) {
                    if (text == null) continue;
                    Undo.DestroyObjectImmediate(text.gameObject);
                }
            }
            TextMeshPro[] texts = new TextMeshPro[gameField.cells.Length];
            float yaw = 0f;
            Player player = gameField.pieces.players[0];
            if (player.station != null) yaw = player.station.transform.eulerAngles.y;
            foreach (Cell cell in gameField.cells) {
                if (cell == null) continue;
                GameObject go = new GameObject("TextScore");
                Undo.RegisterCreatedObjectUndo(go, "Create score texts");
                go.transform.SetParent(cell.transform, false);
                go.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                go.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
                TextMeshPro text = go.AddComponent<TextMeshPro>();
                text.rectTransform.sizeDelta = new Vector2(0.22f, 0.22f);
                text.fontSize = 1f;
                text.alignment = TextAlignmentOptions.Center;
                text.enableWordWrapping = false;
                text.fontStyle = FontStyles.Bold;
                text.outlineWidth = 0.25f;
                text.outlineColor = Color.black;
                text.text = "0";
                go.SetActive(false);
                texts[cell.position] = text;
            }
            chessBot.textsScore = texts;
            EditorUtility.SetDirty(chessBot);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(chessBot.gameObject.scene);
            Debug.Log("Created score texts " + texts.Length);
        }
    }
}
#endif
