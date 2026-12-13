using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class SlidingAnimator : PreviewableAnimator
    {
        [Header("Sliding")]
        public Vector3 openDirection = Vector3.forward;
        [Tooltip("How far the object slides, as a multiple of its own length along Open Direction. Values above 1 slide it past its full length.")]
        [Min(0)] public float openFraction = 0.6f;
        [Tooltip("If above 0, slides exactly this far in the parent's units and Open Fraction is ignored. For small exact travel, like a trigger or a button.")]
        [Min(0)] public float openDistance = 0f;

        private Vector3 closedPosition;
        private Vector3 openPosition;
        private Vector3 startPosition;
        private Vector3 targetPosition;

        protected override string UndoLabel => "Sliding Animator";

        void Start()
        {
            closedPosition = transform.localPosition;
            CalculateOpenPosition();
        }

        private void CalculateOpenPosition()
        {
            if (openDistance > 0f)
            {
                openPosition = closedPosition + openDirection.normalized * openDistance;
                return;
            }

            Renderer renderer = GetComponent<Renderer>();
            float length = 1f; // default
            if (renderer != null)
            {
                Vector3 size = renderer.bounds.size;
                length = Mathf.Abs(Vector3.Dot(size, openDirection.normalized));
            }
            else
            {
                KitLog.Warn(this, "no renderer found; using a length of 1.");
            }
            openPosition = closedPosition + openDirection.normalized * (length * openFraction);
        }

        protected override bool BeginAnimation(bool open)
        {
            // Outside play mode Start() has never run, and the object is sitting at its authored
            // pose, so that pose is the closed one.
            if (!Application.isPlaying) closedPosition = transform.localPosition;

            CalculateOpenPosition();
            startPosition = transform.localPosition;
            targetPosition = open ? openPosition : closedPosition;
            return true;
        }

        protected override void ApplyProgress(float progress)
        {
            float smoothed = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress));
            transform.localPosition = Vector3.Lerp(startPosition, targetPosition, smoothed);
        }

        protected override object CaptureRevertState() => transform.localPosition;

        protected override void ApplyRevertState(object state) => transform.localPosition = (Vector3)state;
    }
}
