using UnityEngine;

namespace ECDA.VRTutorialKit
{
    // The kit's only route to the console; KitLogUsageTests fails on any direct Debug.Log.
    public static class KitLog
    {
        [HideInCallstack, System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("KITLOG_INFO")]
        public static void Info(Object source, string message, Object context = null) =>
            Debug.Log(Format(source, message), ContextOf(source, context));

        [HideInCallstack]
        public static void Warn(Object source, string message, Object context = null) =>
            Debug.LogWarning(Format(source, message), ContextOf(source, context));

        [HideInCallstack]
        public static void Error(Object source, string message, Object context = null) =>
            Debug.LogError(Format(source, message), ContextOf(source, context));

        [HideInCallstack, System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("KITLOG_INFO")]
        public static void Info(string tag, string message, Object context = null) =>
            Debug.Log($"[{tag}] {message}", context);

        [HideInCallstack]
        public static void Warn(string tag, string message, Object context = null) =>
            Debug.LogWarning($"[{tag}] {message}", context);

        [HideInCallstack]
        public static void Error(string tag, string message, Object context = null) =>
            Debug.LogError($"[{tag}] {message}", context);

        private static string Format(Object source, string message)
        {
            if (source is null) return message;
            string name = source != null ? source.name : "(destroyed)";
            return $"[{source.GetType().Name}] {name}: {message}";
        }

        private static Object ContextOf(Object source, Object context) => context != null ? context : source;
    }
}
