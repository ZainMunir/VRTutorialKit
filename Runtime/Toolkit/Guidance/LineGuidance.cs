using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class LineGuidance : GuidanceProvider
    {
        [SerializeField] private LineRenderer lineRenderer;

        [SerializeField] private float delayAfterPrevious = 10f;
        public override float DelayAfterPrevious => delayAfterPrevious;

        public override void EnableGuidance()
        {
            lineRenderer.enabled = true;
        }

        public override void DisableGuidance()
        {
            lineRenderer.enabled = false;
        }
    }
}
