using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace ECDA.VRTutorialKit
{
    public abstract class ConditionSourceBase : MonoBehaviour
    {
        public bool IsConditionMet { get; private set; }
        public event Action<bool> ConditionStateChanged;

        public static event Action<ConditionSourceBase, bool> AnyConditionStateChanged;

        [FormerlySerializedAs("onButtonPressed")] public UnityEvent onAction;
        [SerializeField] protected bool triggerOnce = false;
        protected bool hasTriggered = false;

        protected void SetConditionState(bool conditionMet)
        {
            if (IsConditionMet == conditionMet) return;

            IsConditionMet = conditionMet;
            ConditionStateChanged?.Invoke(conditionMet);
            AnyConditionStateChanged?.Invoke(this, conditionMet);
        }

        protected void InvokeConditionAction()
        {
            if (triggerOnce)
            {
                if (hasTriggered) return;
                hasTriggered = true;
            }

            onAction?.Invoke();
        }

        protected void ResetConditionActionGate()
        {
            hasTriggered = false;
        }
    }
}
