using System.Diagnostics;
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class InspectorDebug : MonoBehaviour
    {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void Log(string message) => KitLog.Info(this, message);

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void LogWarning(string message) => KitLog.Warn(this, message);

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void LogError(string message) => KitLog.Error(this, message);
    }
}
