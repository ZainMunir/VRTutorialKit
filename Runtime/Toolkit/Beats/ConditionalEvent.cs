using System;
using UnityEngine;
using UnityEngine.Events;

namespace ECDA.VRTutorialKit
{
    public class ConditionalEvent : MonoBehaviour
    {
        [Tooltip("Checked fresh every time Evaluate() is called.")]
        [SerializeField] private BeatCondition condition;
        public UnityEvent onTrue;
        public UnityEvent onFalse;

        public static event Action<ConditionalEvent, BeatCondition, bool> AnyEvaluated;

        public void Evaluate()
        {
            if (condition == null)
            {
                Debug.LogError($"[ConditionalEvent] '{name}' has no condition assigned; firing onFalse.", this);
                AnyEvaluated?.Invoke(this, null, false);
                onFalse.Invoke();
                return;
            }

            bool met = condition.IsMet;
            Debug.Log($"[ConditionalEvent] '{name}' -> {(met ? "onTrue" : "onFalse")}", this);
            AnyEvaluated?.Invoke(this, condition, met);
            (met ? onTrue : onFalse).Invoke();
        }

        [ContextMenu("Evaluate")]
        private void EvaluateFromMenu() => Evaluate();
    }
}
