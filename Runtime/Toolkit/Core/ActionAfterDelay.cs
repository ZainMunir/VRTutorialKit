using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace ECDA.VRTutorialKit
{
    public class ActionAfterDelay : MonoBehaviour
    {
        public float delay = 5f;
        public bool startOnEnable = false;
        [FormerlySerializedAs("actions")] public UnityEvent onDelayElapsed;
        private Coroutine actionCoroutine;

        void OnEnable()
        {
            if (startOnEnable)
            {
                StartAction();
            }
        }

        IEnumerator DelayedAction()
        {
            yield return new WaitForSeconds(delay);
            onDelayElapsed?.Invoke();
            actionCoroutine = null;
        }

        void OnDestroy()
        {
            if (actionCoroutine != null)
            {
                StopCoroutine(actionCoroutine);
            }
        }

        public void CancelAction()
        {
            if (actionCoroutine != null)
            {
                StopCoroutine(actionCoroutine);
                actionCoroutine = null;
            }
        }

        public void RestartTimer()
        {
            CancelAction();
            actionCoroutine = StartCoroutine(DelayedAction());
        }

        public void StartAction()
        {
            if (actionCoroutine == null)
            {
                KitLog.Info(this, $"starting a {delay}s delay.");
                actionCoroutine = StartCoroutine(DelayedAction());
            }
        }
    }
}
