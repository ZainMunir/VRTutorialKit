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
                KitLog.Error(this, "has no condition assigned; firing onFalse.");
                AnyEvaluated?.Invoke(this, null, false);
                onFalse.Invoke();
                return;
            }

            bool met = invert ^ condition.IsConditionMet;
            KitLog.Info(this, $"-> {(met ? "onTrue" : "onFalse")}");
            AnyEvaluated?.Invoke(this, condition, met);
            (met ? onTrue : onFalse).Invoke();
        }

        [ContextMenu("Evaluate")]
        private void EvaluateFromMenu() => Evaluate();
    }
}
