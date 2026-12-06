using UnityEngine;
using UnityEngine.Events;

namespace ECDA.VRTutorialKit
{
    // Superseded by EventBeat. Kept only until the beat migration has read its data; removed after.
    public class TutorialSubStep : MonoBehaviour
    {
        public bool manageGameObjectActiveState = true;

        public UnityEvent OnSubStepActive;
        public UnityEvent OnSubStepCompleted;

        [ContextMenu("Complete SubStep")]
        public void Complete()
        {
            var beat = GetComponent<Beat>();
            if (beat != null) beat.Complete();
            else Debug.LogError($"[TutorialSubStep] '{name}' has no beat to complete; run the beat migration.", this);
        }
    }
}
