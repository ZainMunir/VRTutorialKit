using System;
using UnityEngine;
using UnityEngine.Events;

namespace ECDA.VRTutorialKit
{
    public class ConditionalEvent : MonoBehaviour
    {
        [Tooltip("Checked every time Evaluate() is called.")]
        [SerializeField] private ConditionSourceBase condition;

        [Tooltip("Fire onTrue when the condition is NOT met.")]
        [SerializeField] private bool invert;

        public UnityEvent onTrue;
        public UnityEvent onFalse;

        public static event Action<ConditionalEvent, ConditionSourceBase, bool> AnyEvaluated;

        public void Evaluate()
        {
            if (condition == null)
            {
                Debug.LogError($"[ConditionalEvent] '{name}' has no condition assigned; firing onFalse.", this);
                AnyEvaluated?.Invoke(this, null, false);
                onFalse.Invoke();
                return;
            }

            bool met = invert ^ condition.IsConditionMet;
            Debug.Log($"[ConditionalEvent] '{name}' -> {(met ? "onTrue" : "onFalse")}", this);
            AnyEvaluated?.Invoke(this, condition, met);
            (met ? onTrue : onFalse).Invoke();
        }

        [ContextMenu("Evaluate")]
        private void EvaluateFromMenu() => Evaluate();
    }
}
