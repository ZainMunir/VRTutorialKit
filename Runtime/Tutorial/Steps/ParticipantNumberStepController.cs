using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class ParticipantNumberStepController : MonoBehaviour
    {
        [SerializeField] private NumberPad numberPad;
        [SerializeField] private Beat beat;

        void OnEnable()
        {
            numberPad.onSubmitted.AddListener(OnSubmitted);
        }

        void OnDisable()
        {
            numberPad.onSubmitted.RemoveListener(OnSubmitted);
        }

        // Submitting again while the step is open replaces the number, so a typo can be corrected.
        void OnSubmitted(string number)
        {
            if (ParticipantProfile.Instance != null)
            {
                ParticipantProfile.Instance.SetParticipantNumber(number);
            }
            else
            {
                KitLog.Error(this, "no ParticipantProfile in the scene; the participant number was not recorded.");
            }

            beat.Complete();
        }
    }
}
