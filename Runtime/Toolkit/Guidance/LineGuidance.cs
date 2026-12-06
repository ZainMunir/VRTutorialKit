using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class LineGuidance : GuidanceProvider
    {
        [SerializeField] private LineRenderer lineRenderer;

        public override void EnableGuidance()
        {
            if (lineRenderer != null) lineRenderer.enabled = true;
        }

        public override void DisableGuidance()
        {
            if (lineRenderer != null) lineRenderer.enabled = false;
        }
    }
}
