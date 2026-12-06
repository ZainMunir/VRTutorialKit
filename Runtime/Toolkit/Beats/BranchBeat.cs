using System;
using System.Collections.Generic;
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class BranchBeat : Beat
    {
        [Tooltip("Checked every time this beat is entered. The inherited 'next' field is ignored.")]
        [SerializeField] private ConditionSourceBase condition;

        [Tooltip("Take the true branch when the condition is NOT met.")]
        [SerializeField] private bool invert;

        [SerializeField] private Beat ifTrue;
        [SerializeField] private Beat ifFalse;

        private Beat resolved;
        private bool met;
        public override bool IsPassthrough => true;

        public static event Action<BranchBeat, ConditionSourceBase, bool, Beat> AnyResolved;

        public override Beat Next => resolved;

        public override IEnumerable<Beat> PossibleNext
        {
            get
            {
                if (ifTrue != null) yield return ifTrue;
                if (ifFalse != null) yield return ifFalse;
            }
        }

        public override void OnEnter()
        {
            resolved = Resolve();
            AnyResolved?.Invoke(this, condition, met, resolved);
        }

        public override void OnExit() { }

        private Beat Resolve()
        {
            if (condition == null)
            {
                Debug.LogError($"[BranchBeat] '{name}' has no condition assigned; taking the false branch.", this);
                met = false;
                return ifFalse;
            }

            met = invert ^ condition.IsConditionMet;
            var target = met ? ifTrue : ifFalse;
            Debug.Log($"[BranchBeat] '{name}' took the {(met ? "true" : "false")} branch -> {(target != null ? target.name : "<end>")}", this);
            return target;
        }

        [ContextMenu("Evaluate Now")]
        private void EvaluateNow()
        {
            var target = Resolve();
            Debug.Log($"[BranchBeat] '{name}' would go to '{(target != null ? target.name : "<none>")}'.", this);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (RawNext != null)
                Debug.LogWarning($"[BranchBeat] '{name}' has a 'next' assigned; BranchBeat ignores it. Use If True / If False.", this);
        }
#endif
    }
}
