using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UdonSharp;
namespace Andrey04o.Chess {
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ButtonWorld : UdonSharpBehaviour
    {
        public UdonSharpBehaviour target;
        public string nameEvent = "Press";
        public Transform model;
        public float depthPress = 0.006f;
        public float timePress = 0.15f;
        Vector3 positionOriginal;
        bool isPressed = false;
        bool isPositionSaved = false;
        public override void Interact()
        {
            Press();
        }
        public void Press() {
            if (target != null) target.SendCustomEvent(nameEvent);
            if (model == null) return;
            if (isPressed) return;
            if (isPositionSaved == false) {
                positionOriginal = model.localPosition;
                isPositionSaved = true;
            }
            isPressed = true;
            model.localPosition = positionOriginal - Vector3.up * depthPress;
            SendCustomEventDelayedSeconds(nameof(Release), timePress);
        }
        public void Release() {
            isPressed = false;
            model.localPosition = positionOriginal;
        }
    }
}
