using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using UnityEngine.Video;

namespace ECDA.VRTutorialKit
{
    [RequireComponent(typeof(UIDocument))]
    [RequireComponent(typeof(VideoPlayer))]
    public class TutorialUIController : MonoBehaviour
    {
        TutorialManager tutorialManager;

        Label stepTitleLabel;
        Label stepDescriptionLabel;
        VideoPlayer videoPlayer;

        Button previousButton;
        Button nextButton;
        Button finishButton;

        void Awake()
        {
            videoPlayer = GetComponent<VideoPlayer>();
        }

        void Start()
        {

            tutorialManager = TutorialManager.Instance;

            if (tutorialManager == null)
            {
                Debug.LogError("[TutorialUIController] No TutorialManager in the scene.", this);
                return;
            }

            VisualElement root = GetComponent<UIDocument>().rootVisualElement;

            previousButton = root.Q<Button>("PreviousButton");
            nextButton = root.Q<Button>("NextButton");
            finishButton = root.Q<Button>("FinishButton");

            finishButton.SetEnabled(false);

            stepTitleLabel = root.Q<Label>("StepTitle");
            stepDescriptionLabel = root.Q<Label>("StepDescription");


            previousButton.clicked += PreviousStep;
            nextButton.clicked += NextStep;
            finishButton.clicked += FinishTutorial;

            tutorialManager.OnStepCompleted += UpdateStepUI;
            tutorialManager.OnTutorialStepChanged += UpdateStepUI;
            tutorialManager.OnTutorialFinished += EnabledFinishButton;
            LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;

            UpdateStepUI();
        }

        void OnDestroy()
        {
            if (tutorialManager != null)
            {
                tutorialManager.OnStepCompleted -= UpdateStepUI;
                tutorialManager.OnTutorialStepChanged -= UpdateStepUI;
                tutorialManager.OnTutorialFinished -= EnabledFinishButton;
            }

            LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
        }

        void NextStep()
        {
            tutorialManager.NextStep();
        }

        void PreviousStep()
        {
            tutorialManager.PreviousStep();
        }

        void UpdateStepUI(bool ignored) => UpdateStepUI();

        void OnSelectedLocaleChanged(Locale _) => UpdateStepUI();

        void UpdateStepUI()
        {
            TutorialStep step = tutorialManager.GetCurrentStep();
            if (step == null) return;

            stepTitleLabel.text = step.stepTitle.GetLocalizedString();
            stepDescriptionLabel.text = step.stepDescription.GetLocalizedString();

            if (step.videoClip != null)
            {
                if (videoPlayer.clip != step.videoClip)
                {
                    videoPlayer.Stop();
                    videoPlayer.clip = step.videoClip;
                    videoPlayer.Play();
                }
                else if (!videoPlayer.isPlaying)
                {
                    videoPlayer.Play();
                }
            }
            else
            {
                videoPlayer.Stop();
                videoPlayer.clip = null;
            }

            previousButton.SetEnabled(tutorialManager.HasPreviousStep);
            nextButton.SetEnabled(tutorialManager.IsCurrentStepCompleted && tutorialManager.HasNextStep);
        }

        void EnabledFinishButton(bool enabled)
        {
            finishButton.SetEnabled(enabled);
        }

        void FinishTutorial()
        {
            tutorialManager.FinishTutorial();
        }
    }
}