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
                KitLog.Error(this, $"no {nameof(GuidingController)} in the scene to point here.");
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
            Vector3 position = transform.position;
            KitGizmos.Sphere(position, 0.2f, GizmoColors.Target);
            KitGizmos.Line(position, position + Vector3.up * 0.5f, GizmoColors.Target);
        }
    }
}
