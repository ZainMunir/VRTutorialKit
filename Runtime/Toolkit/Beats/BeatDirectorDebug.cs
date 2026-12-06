using UnityEngine;
using UnityEngine.InputSystem;

namespace ECDA.VRTutorialKit
{
    public class BeatDirectorDebug : MonoBehaviour
    {
        [Tooltip("Director to skip in. Leave empty to use the most recently started director that is still running.")]
        [SerializeField] private BeatDirector director;

        [SerializeField] private Key skipKey = Key.N;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard[skipKey].wasPressedThisFrame) return;

            var target = director;
            if (target == null && BeatDirector.Running.Count > 0)
                target = BeatDirector.Running[BeatDirector.Running.Count - 1];

            if (target == null)
            {
                Debug.Log("[BeatDirectorDebug] No running director to skip in.", this);
                return;
            }

            target.SkipCurrent();
        }
#endif
    }
}
