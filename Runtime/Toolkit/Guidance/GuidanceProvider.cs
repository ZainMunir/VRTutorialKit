using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public abstract class GuidanceProvider : MonoBehaviour
    {
        [Tooltip("Seconds to wait after the previous level of a GuidanceEscalation before this one turns on.")]
        [SerializeField] private float delayAfterPrevious = 10f;

        public float DelayAfterPrevious => delayAfterPrevious;

        public abstract void EnableGuidance();
        public abstract void DisableGuidance();
    }
}
