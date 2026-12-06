using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class ConditionBeat : Beat
    {
        [Tooltip("The beat completes once this is met, straight away if it already is when the beat is entered.")]
        [SerializeField] private ConditionSourceBase condition;

        public override void OnEnter()
        {
            if (condition == null)
            {
                Debug.LogError($"[ConditionBeat] '{name}' has no condition assigned; it will never complete.", this);
                return;
            }

            if (condition.IsConditionMet)
            {
                Complete();
                return;
            }

            condition.ConditionStateChanged += OnConditionStateChanged;
        }

        public override void OnExit()
        {
            if (condition != null) condition.ConditionStateChanged -= OnConditionStateChanged;
        }

        private void OnConditionStateChanged(bool met)
        {
            if (met) Complete();
        }
    }
}
