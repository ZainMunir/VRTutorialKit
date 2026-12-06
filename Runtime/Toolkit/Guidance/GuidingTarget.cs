using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class GuidingTarget : GuidanceProvider
    {
        public override void EnableGuidance() => SetSelfAsTarget();
        public override void DisableGuidance() => RemoveSelfAsTarget();

        public void SetSelfAsTarget()
        {
            var controller = GuidingController.Instance;
            if (controller == null)
            {
                Debug.LogError($"[GuidingTarget] No {nameof(GuidingController)} in the scene to point at '{name}'.", this);
                return;
            }
            controller.SetNewTarget(transform);
        }

        public void RemoveSelfAsTarget()
        {
            var controller = GuidingController.Instance;
            if (controller != null) controller.RemoveTarget(transform);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 0.2f);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 0.5f);
        }
    }
}
