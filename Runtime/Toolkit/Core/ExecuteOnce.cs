using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace ECDA.VRTutorialKit
{
    public class ExecuteOnce : MonoBehaviour
    {
        private bool hasExecuted = false;
        [FormerlySerializedAs("onActionExecuted")] public UnityEvent onExecuted;

        public void Execute()
        {
            if (hasExecuted)
            {
                KitLog.Warn(this, "already executed; ignoring.");
                return;
            }

            hasExecuted = true;
            onExecuted?.Invoke();
        }

        public void CancelAction()
        {
            if (hasExecuted) return;
            hasExecuted = true;
        }
    }
}