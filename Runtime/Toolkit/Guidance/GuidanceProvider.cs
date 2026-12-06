using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public abstract class GuidanceProvider : MonoBehaviour
    {
        public abstract void EnableGuidance();
        public abstract void DisableGuidance();

        [Tooltip("Seconds to wait after the previous provider in the escalation before this one activates.")]
        public abstract float DelayAfterPrevious { get; }
    }
}
