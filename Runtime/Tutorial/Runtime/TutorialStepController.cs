using UnityEngine;
using UnityEngine.Events;

namespace ECDA.VRTutorialKit
{
    [RequireComponent(typeof(BeatDirector))]
    public class TutorialStepController : MonoBehaviour
    {
        public UnityEvent onStepCompleted;

        private BeatDirector director;

        private void Awake()
        {
            director = GetComponent<BeatDirector>();
            if (director == null)
            {
                KitLog.Error(this, "has no BeatDirector; the step will never complete.");
                return;
            }
            director.onFinished.AddListener(CompleteCurrentStep);
        }

        private void OnDestroy()
        {
            if (director != null) director.onFinished.RemoveListener(CompleteCurrentStep);
        }

        [ContextMenu("Complete Step")]
        public void CompleteCurrentStep()
        {
            onStepCompleted?.Invoke();
            if (TutorialManager.Instance != null)
            {
                TutorialManager.Instance.CompleteStep();
            }
        }
    }
}
