using System.Collections.Generic;
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    /// <summary>
    /// Met while at least one of its condition sources is met. The counterpart of ActionOnAllConditions, e.g. for a
    /// task that is done when either of two ways of doing it has finished.
    /// </summary>
    public class ActionOnAnyCondition : ConditionSourceBase
    {
        [SerializeField] private List<ConditionSourceBase> conditionSources = new List<ConditionSourceBase>();

        private void Awake()
        {
            if (conditionSources.Contains(this))
                KitLog.Error(this, "cannot include itself as a condition source.");
        }

        private void OnEnable()
        {
            foreach (var source in conditionSources)
                if (source != null && source != this) source.ConditionStateChanged += OnSourceConditionStateChanged;
            Refresh();
        }

        private void OnDisable()
        {
            foreach (var source in conditionSources)
                if (source != null) source.ConditionStateChanged -= OnSourceConditionStateChanged;
        }

        public void Refresh()
        {
            bool anyMet = false;
            foreach (var source in conditionSources)
            {
                if (source != null && source != this && source.IsConditionMet)
                {
                    anyMet = true;
                    break;
                }
            }

            if (anyMet == IsConditionMet) return;
            SetConditionState(anyMet);
            if (anyMet) InvokeConditionAction();
            else ResetConditionActionGate();
        }

        private void OnSourceConditionStateChanged(bool _) => Refresh();
    }
}
