using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class BouncingArrowHandler : GuidanceProvider
    {
        [SerializeField] private GameObject bouncingArrowPrefab;
        [SerializeField] private TargetTag targetTag;
        [SerializeField] private float size = 1;

        [Tooltip("Show the arrow here instead of searching the scene for an ArrowTarget with the tag.")]
        [SerializeField] private ArrowTarget overrideTarget;

        private BouncingArrow activeArrow;

        public override void EnableGuidance() => FindTargetAndShowArrow();
        public override void DisableGuidance() => HideArrow();

        [ContextMenu("Find Target and Show Arrow")]
        public void FindTargetAndShowArrow()
        {
            var target = overrideTarget != null ? overrideTarget : FindTarget();
            if (target == null)
            {
                Debug.LogWarning($"[BouncingArrowHandler] '{name}' found no ArrowTarget tagged '{(targetTag != null ? targetTag.name : "none")}'.", this);
                return;
            }
            ShowArrowAt(target.transform);
        }

        [ContextMenu("Hide Arrow")]
        public void HideArrow()
        {
            if (activeArrow == null) return;
            activeArrow.StopBouncing();
            Destroy(activeArrow.gameObject);
            activeArrow = null;
        }

        private ArrowTarget FindTarget()
        {
            foreach (var target in FindObjectsByType<ArrowTarget>(FindObjectsSortMode.None))
            {
                if (target.ValidTarget(targetTag)) return target;
            }
            return null;
        }

        private void ShowArrowAt(Transform target)
        {
            HideArrow();
            var arrow = Instantiate(bouncingArrowPrefab, target);
            arrow.transform.localPosition = Vector3.zero;
            activeArrow = arrow.GetComponent<BouncingArrow>();
            activeArrow.SetSize(size);
            activeArrow.StartBouncing();
        }
    }
}
