using UnityEngine;
using System;


namespace ECDA.VRTutorialKit
{

    public class TutorialManager : SingletonBehaviour<TutorialManager>
    {
        public enum StepChangeReason { Next, Previous, Skip, ConfigChanged }

        public enum ExitReason { Finished, Skipped }

        public TutorialConfig tutorialConfig;

        private int currentStepIndex = 0;

        private bool[] stepsCompleted;

        public event Action<bool> OnStepCompleted;

        public event Action<bool> OnTutorialFinished;

        public event Action<bool> OnTutorialStepChanged;

        // Raised after the new config is set and before its first step can complete.
        public event Action<TutorialConfig> OnTutorialConfigChanged;

        public event Action<ExitReason> OnTutorialExited;

        public int CurrentStepIndex => currentStepIndex;

        // Why the step last changed; read it from an OnTutorialStepChanged handler.
        public StepChangeReason LastStepChangeReason { get; private set; }


        void Start()
        {
            if (tutorialConfig != null)
            {
                stepsCompleted = new bool[TotalSteps()];
                CheckImmediateCompletion();
            }
        }

        public int TotalSteps()
        {
            if (tutorialConfig == null)
                return 0;

            return tutorialConfig.tutorialSteps.Count;
        }

        bool CheckBounds(int index)
        {
            return index >= 0 && index < TotalSteps();
        }

        public TutorialStep GetCurrentStep()
        {
            if (tutorialConfig == null || TotalSteps() == 0)
                return null;

            return tutorialConfig.tutorialSteps[currentStepIndex];
        }

        public bool HasPreviousStep => currentStepIndex > 0;
        public bool HasNextStep => currentStepIndex < TotalSteps() - 1;
        public bool IsCurrentStepCompleted => stepsCompleted != null && CheckBounds(currentStepIndex) && stepsCompleted[currentStepIndex];

        void CheckImmediateCompletion()
        {
            var step = GetCurrentStep();
            if (step != null && step.immediateCompletion)
            {
                CompleteStep();
            }
        }

        [ContextMenu("Complete Step")]
        public void CompleteStep()
        {
            if (CheckBounds(currentStepIndex))
            {
                if (IsCurrentStepCompleted)
                    return;
                stepsCompleted[currentStepIndex] = true;
                OnStepCompleted?.Invoke(true);
                if (!HasNextStep)
                {
                    OnTutorialFinished?.Invoke(true);
                }
            }
        }

        public void PreviousStep()
        {
            if (!HasPreviousStep)
                return;
            currentStepIndex--;
            LastStepChangeReason = StepChangeReason.Previous;
            if (CheckBounds(currentStepIndex))
            {
                OnTutorialStepChanged?.Invoke(IsCurrentStepCompleted);
            }
        }

        public void NextStep()
        {
            if (!HasNextStep)
                return;
            if (!IsCurrentStepCompleted)
                return;
            currentStepIndex++;
            LastStepChangeReason = StepChangeReason.Next;
            if (CheckBounds(currentStepIndex))
            {
                OnTutorialStepChanged?.Invoke(IsCurrentStepCompleted);
                CheckImmediateCompletion();
            }
        }

        [ContextMenu("Finish Tutorial")]
        public void FinishTutorial() => ExitTutorial(ExitReason.Finished);

        public void ExitTutorial(ExitReason reason)
        {
            Debug.Log($"[TutorialManager] Tutorial exited: {reason}.", this);
            OnTutorialExited?.Invoke(reason);
            var transitionController = SceneTransitionController.Instance;
            if (transitionController != null)
            {
                transitionController.GoToScene(tutorialConfig.startingScene);
            }
        }

        [ContextMenu("SkipToNextStep")]
        public void SkipToNextStep()
        {
            if (!HasNextStep)
                return;
            currentStepIndex++;
            LastStepChangeReason = StepChangeReason.Skip;
            if (CheckBounds(currentStepIndex))
            {
                OnTutorialStepChanged?.Invoke(IsCurrentStepCompleted);
                CheckImmediateCompletion();
            }
        }

        public void SetTutorialConfig(TutorialConfig config)
        {
            tutorialConfig = config;
            currentStepIndex = 0;
            LastStepChangeReason = StepChangeReason.ConfigChanged;
            if (tutorialConfig != null)
            {
                stepsCompleted = new bool[TotalSteps()];
                OnTutorialConfigChanged?.Invoke(tutorialConfig);
                CheckImmediateCompletion();
                OnTutorialFinished?.Invoke(false);
                OnTutorialStepChanged?.Invoke(IsCurrentStepCompleted);
            }
        }
    }
}
