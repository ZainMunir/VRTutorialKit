using UnityEngine;

namespace ECDA.VRTutorialKit
{
    [RequireComponent(typeof(RigController))]
    public class TutorialRigController : MonoBehaviour
    {
        private TutorialManager tutorialManager;
        [SerializeField] private RigController rigController;

        void Start()
        {
            tutorialManager = TutorialManager.Instance;
            if (tutorialManager == null) return;
            rigController = GetComponent<RigController>();
            if (rigController == null)
            {
                Debug.LogError($"[TutorialRigController] '{name}' has no RigController.", this);
                return;
            }
            tutorialManager.OnTutorialStepChanged += OnTutorialStepChanged;
            OnTutorialStepChanged(tutorialManager.IsCurrentStepCompleted);
        }

        void OnTutorialStepChanged(bool stepCompleted)
        {
            var step = tutorialManager.GetCurrentStep();
            if (step == null) return;

            rigController.SetEnableSnapTurn(step.enableSnapTurn);
            rigController.SetLeftHandLocomotion(step.leftHandLocomotion);
            rigController.SetRightHandLocomotion(step.rightHandLocomotion);

            rigController.UpdateLocomotionControls();
        }

        void OnDestroy()
        {
            if (tutorialManager != null)
            {
                tutorialManager.OnTutorialStepChanged -= OnTutorialStepChanged;
            }
        }
    }
}