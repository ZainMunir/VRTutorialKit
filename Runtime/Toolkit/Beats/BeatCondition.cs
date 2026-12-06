using System;
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public abstract class BeatCondition : MonoBehaviour
    {
        [Tooltip("Flip the result, so the branch's true side is taken when the condition is NOT met.")]
        [SerializeField] private bool invert;

        public bool IsMet => invert ^ Evaluate();

        public event Action Changed;

        public static event Action<BeatCondition> AnyChanged;

        protected void RaiseChanged()
        {
            Changed?.Invoke();
            AnyChanged?.Invoke(this);
        }

        protected abstract bool Evaluate();

        [ContextMenu("Log Is Met")]
        private void LogIsMet() => Debug.Log($"[{GetType().Name}] '{name}' = {IsMet}", this);
    }
}
