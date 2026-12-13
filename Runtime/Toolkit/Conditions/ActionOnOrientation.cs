using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class ActionOnOrientation : ConditionSourceBase, IProgressProvider
    {
        [Header("Orientation Settings")]
        [SerializeField] private Vector3 worldDirection = Vector3.up;
        [SerializeField, Range(0f, 180f)] private float degreeLeniency = 15f;
        [SerializeField] private bool evaluateContinuously = true;

        [Header("Gizmos")]
        [SerializeField] private float gizmoRayLength = 0.5f;
        [SerializeField] private float currentDirectionLengthMultiplier = 1.15f;
        [SerializeField] private bool drawWhenNotSelected = false;
        [SerializeField] private Color currentUpColor = Color.cyan;
        [SerializeField] private Color targetDirectionColor = Color.yellow;
        [SerializeField] private Color toleranceConeColor = new Color(1f, 1f, 0f, 0.2f);

        public float Progress => IsConditionMet ? 1f : 0f;


        private void Update()
        {
            if (!evaluateContinuously) return;

            Evaluate();
        }

        public void Evaluate()
        {
            bool newState = CalculateOrientationMatch();
            bool wasConditionMet = IsConditionMet;
            SetConditionState(newState);

            if (!wasConditionMet && newState)
            {
                InvokeConditionAction();
            }
        }

        public void SetWorldDirection(Vector3 direction)
        {
            worldDirection = direction;
            Evaluate();
        }

        private bool CalculateOrientationMatch()
        {
            Vector3 normalizedWorldDirection = worldDirection.normalized;
            if (normalizedWorldDirection.sqrMagnitude < Mathf.Epsilon)
            {
                normalizedWorldDirection = Vector3.up;
            }

            float angle = Vector3.Angle(transform.up, normalizedWorldDirection);
            return angle <= degreeLeniency;
        }

        private void OnDrawGizmos()
        {
            if (drawWhenNotSelected)
            {
                DrawGizmoVisualization();
            }
        }

        private void OnDrawGizmosSelected()
        {
            DrawGizmoVisualization();
        }

        // Shows this object's current up and the cone it must point into: within Degree Leniency of World Direction.
        private void DrawGizmoVisualization()
        {
            Vector3 origin = transform.position;
            Vector3 normalizedWorldDirection = worldDirection.normalized;

            if (normalizedWorldDirection.sqrMagnitude < Mathf.Epsilon)
            {
                normalizedWorldDirection = Vector3.up;
            }

            float currentDirectionLength = gizmoRayLength * Mathf.Max(1f, currentDirectionLengthMultiplier);
            KitGizmos.Line(origin, origin + transform.up * currentDirectionLength, currentUpColor);

            // KitGizmos.Line(origin, origin + normalizedWorldDirection * gizmoRayLength, targetDirectionColor);

            KitGizmos.Cone(origin, normalizedWorldDirection, degreeLeniency, gizmoRayLength, toleranceConeColor);
        }

    }
}