using System;
using System.Collections.Generic;
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class BranchBeat : Beat
    {
        [Tooltip("Evaluated fresh every time this beat is entered. The inherited 'next' field is ignored.")]
        [SerializeField] private BeatCondition condition;
        [SerializeField] private Beat ifTrue;
        [SerializeField] private Beat ifFalse;

        private Beat _resolved;
        private bool _met;
        public override bool IsPassthrough => true;

        public static event Action<BranchBeat, BeatCondition, bool, Beat> AnyResolved;

        public override Beat Next => _resolved;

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
            _resolved = Resolve();
            AnyResolved?.Invoke(this, condition, _met, _resolved);
        }

        public override void OnExit() { }

        private Beat Resolve()
        {
            if (condition == null)
            {
                Debug.LogError($"[BranchBeat] '{name}' has no condition assigned; taking the false branch.", this);
                _met = false;
                return ifFalse;
            }

            bool met = condition.IsMet;
            _met = met;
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
