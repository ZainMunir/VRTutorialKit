using UnityEngine;


namespace ECDA.VRTutorialKit
{
    public class ArrowTarget : MonoBehaviour
    {
        // Marker class for BouncingArrow
        public TargetTag targetTag;
        // Shows where the arrow appears: a dot here, with an arrow coming down onto it along this object's up.
        void OnDrawGizmos()
        {
            Vector3 position = transform.position;
            KitGizmos.Arrow(position + transform.up * 0.1f, position, GizmoColors.TargetPoint);
            KitGizmos.Sphere(position, 0.01f, GizmoColors.TargetPoint, solid: true);
        }

        public bool ValidTarget(TargetTag tag)
        {
            return targetTag == tag;
        }
    }
}