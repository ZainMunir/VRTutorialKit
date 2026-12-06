using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    // One-off: removes what the tutorial's move to beats left behind. Delete together with TutorialSubStep afterwards.
    public static class TutorialBeatMigration
    {
        private const string PackageRoot = "Packages/com.ecda.vrtutorialkit";
        private const string SubStepScriptGuid = "f7d70ce9bd3b1634ea4d8669c5ec0b2c";
        private const string OldSubStepTypeName = "ECDA.VRTutorialKit.TutorialSubStep, ecda.vrtutorialkit";

        private static readonly string[] Markers =
        {
            SubStepScriptGuid, "TutorialSubStep", "tutorialSubStep", "subSteps", "isOrdered",
        };

        private static string EventBeatTypeName => $"{typeof(EventBeat).FullName}, {typeof(EventBeat).Assembly.GetName().Name}";

        [MenuItem("Tools/VRTutorialKit/Remove Old Tutorial Substeps")]
        private static void Cleanup()
        {
            if (!EditorUtility.DisplayDialog("Remove old tutorial substeps",
                    "Removes TutorialSubStep components and leftover overrides from the kit's prefabs.",
                    "Remove", "Cancel"))
                return;

            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { PackageRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(ContainsMarker)
                .OrderBy(p => AssetDatabase.GetDependencies(p, true).Count(d => d.EndsWith(".prefab")))
                .ThenBy(p => p)
                .ToList();

            var report = new StringBuilder();

            foreach (var path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    int removed = 0;
                    foreach (var subStep in root.GetComponentsInChildren<TutorialSubStep>(true))
                    {
                        if (PrefabUtility.GetCorrespondingObjectFromSource(subStep) != null) continue;
                        Object.DestroyImmediate(subStep);
                        removed++;
                    }

                    var instances = root.GetComponentsInChildren<Transform>(true)
                        .Select(t => t.gameObject)
                        .Where(PrefabUtility.IsAnyPrefabInstanceRoot)
                        .ToArray();
                    if (instances.Length > 0)
                        PrefabUtility.RemoveUnusedOverrides(instances, InteractionMode.AutomatedAction);

                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    report.AppendLine($"{path}: removed {removed} TutorialSubStep, cleaned overrides on {instances.Length} instances");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            foreach (var path in paths)
            {
                string text = File.ReadAllText(path);
                if (!text.Contains(OldSubStepTypeName)) continue;
                File.WriteAllText(path, text.Replace(OldSubStepTypeName, EventBeatTypeName));
                AssetDatabase.ImportAsset(path);
                report.AppendLine($"{path}: renamed leftover TutorialSubStep type names");
            }

            var remaining = paths.Where(ContainsMarker).ToList();
            report.AppendLine(remaining.Count == 0
                ? "No prefab mentions the old substeps any more."
                : "STILL MENTION THE OLD SUBSTEPS:\n  " + string.Join("\n  ", remaining));

            Debug.Log($"[TutorialBeatMigration] Cleaned {paths.Count} prefabs.\n{report}");
        }

        private static bool ContainsMarker(string path)
        {
            string text = File.ReadAllText(path);
            return Markers.Any(text.Contains);
        }
    }
}
