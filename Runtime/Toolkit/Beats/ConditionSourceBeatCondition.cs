using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class ConditionSourceBeatCondition : BeatCondition
    {
        [Tooltip("Any VRTutorialKit condition, including ActionOnAllConditions for AND-composition.")]
        [SerializeField] private ConditionSourceBase source;

        private void OnEnable()
        {
            if (source != null) source.ConditionStateChanged += OnSourceChanged;
        }

        private void OnDisable()
        {
            if (source != null) source.ConditionStateChanged -= OnSourceChanged;
        }

        private void OnSourceChanged(bool _) => RaiseChanged();

        protected override bool Evaluate()
        {
            if (source == null)
            {
                Debug.LogError($"[ConditionSourceBeatCondition] No condition source assigned on '{name}'.", this);
                return false;
            }

            return source.IsConditionMet;
        }
    }
}
