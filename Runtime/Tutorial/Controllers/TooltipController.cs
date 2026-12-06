using System.Collections.Generic;
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    [RequireComponent(typeof(CalloutGazeController))]
    public class TooltipController : MonoBehaviour
    {
        public Handedness handSide;

        CalloutGazeController calloutGazeController;
        TutorialManager tutorialManager;

        void Awake()
        {
            calloutGazeController = GetComponent<CalloutGazeController>();
        }

        void Start()
        {
            tutorialManager = TutorialManager.Instance;
            if (tutorialManager == null) return;
            tutorialManager.OnTutorialStepChanged += OnTutorialStepChanged;
            UpdateTooltips();
        }

        void OnDestroy()
        {
            if (tutorialManager != null)
            {
                tutorialManager.OnTutorialStepChanged -= OnTutorialStepChanged;
            }
        }

        void OnTutorialStepChanged(bool stepCompleted)
        {
            UpdateTooltips();
        }

        void UpdateTooltips()
        {
            var step = tutorialManager.GetCurrentStep();
            if (step == null) return;

            List<GameObject> prefabs = null;
            if (handSide == Handedness.Left)
            {
                prefabs = step.leftTooltipPrefabs;
            }
            else if (handSide == Handedness.Right)
            {
                prefabs = step.rightTooltipPrefabs;
            }

            if (prefabs != null && prefabs.Count > 0)
            {
                ReplaceTooltip(prefabs);
            }
            else
            {
                RemoveAllTooltips();
            }
        }

        void AddTooltip(GameObject tooltipPrefab)
        {
            var instance = Instantiate(tooltipPrefab, transform);
            Callout callout = instance.GetComponent<Callout>();
            if (callout == null)
            {
                Debug.LogWarning($"[TooltipController] The tooltip prefab on '{name}' has no Callout component.", this);
                return;
            }
            callout.SetHandSide(handSide);

            // Attach GazeHoverStart and GazeHoverEnd to the CalloutGazeController events
            if (calloutGazeController != null)
            {
                calloutGazeController.facingEntered.AddListener(callout.GazeHoverStart);
                calloutGazeController.facingExited.AddListener(callout.GazeHoverEnd);
            }
        }

        public void AddTooltips(List<GameObject> tooltipPrefabs)
        {
            if (tooltipPrefabs == null)
                return;

            foreach (var prefab in tooltipPrefabs)
            {
                AddTooltip(prefab);
            }
        }

        public void RemoveAllTooltips()
        {
            foreach (Transform child in transform)
            {
                Callout callout = child.GetComponent<Callout>();
                if (callout != null && calloutGazeController != null)
                {
                    calloutGazeController.facingEntered.RemoveListener(callout.GazeHoverStart);
                    calloutGazeController.facingExited.RemoveListener(callout.GazeHoverEnd);
                }
                Destroy(child.gameObject);
            }
        }

        public void ReplaceTooltip(List<GameObject> tooltipPrefabs)
        {
            RemoveAllTooltips();
            AddTooltips(tooltipPrefabs);
        }
    }
}