using UnityEngine;

namespace ECDA.VRTutorialKit
{
    [RequireComponent(typeof(Collider))]
    public class ActionOnPlayerInVolume : ConditionSourceBase, IProgressProvider
    {
        [Header("Volume Settings")]
        [Tooltip("The player's head. Leave empty to use the main camera.")]
        [SerializeField] private Transform head;
        [Tooltip("How far, in metres, the head must go past the volume's edge before the player counts as having left. " +
                 "Stops leaning across the edge from flickering the state.")]
        [SerializeField, Min(0f)] private float exitMargin = 0.15f;

        // ClosestPoint returns the point itself when it is inside; allow for float error on the surface.
        private const float InsideTolerance = 0.0001f;

        private Collider volume;
        private bool warnedNoHead;

        public float Progress => IsConditionMet ? 1f : 0f;

        private void Awake()
        {
            volume = GetComponent<Collider>();
            if (!volume.isTrigger)
            {
                KitLog.Warn(this, "collider is not a trigger; setting isTrigger.");
                volume.isTrigger = true;
            }

            if (volume is MeshCollider mesh && !mesh.convex)
                KitLog.Error(this, "needs a box, sphere, capsule or convex mesh collider; a non-convex mesh can't be checked.");
        }

        private void Update()
        {
            bool inside = IsHeadInside();
            if (inside == IsConditionMet) return;

            SetConditionState(inside);
            if (inside) InvokeConditionAction();
        }

        private void OnDisable() => SetConditionState(false);

        private bool IsHeadInside()
        {
            if (!volume.enabled) return false;

            Transform headTransform = ResolveHead();
            if (headTransform == null) return false;

            Vector3 point = headTransform.position;
            float distance = Vector3.Distance(volume.ClosestPoint(point), point);
            return distance <= (IsConditionMet ? exitMargin : 0f) + InsideTolerance;
        }

        // Resolved lazily: the rig can come in after this wakes up (spawned, or loaded with another scene).
        private Transform ResolveHead()
        {
            if (head != null) return head;

            Camera main = Camera.main;
            if (main != null) return main.transform;

            if (!warnedNoHead)
            {
                warnedNoHead = true;
                KitLog.Warn(this, "no head assigned and no main camera in the scene; the player counts as outside.");
            }
            return null;
        }
    }
}
