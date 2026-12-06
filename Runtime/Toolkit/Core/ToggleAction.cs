using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace ECDA.VRTutorialKit
{
    public class ToggleAction : MonoBehaviour
    {
        [FormerlySerializedAs("actionOne")] public UnityEvent onFirst;
        [FormerlySerializedAs("actionTwo")] public UnityEvent onSecond;
        [SerializeField] private int index = 0;

        public void DoAction()
        {
            if (index == 0)
                onFirst?.Invoke();
            else onSecond?.Invoke();
            index = (index + 1) % 2;
        }
    }
}
