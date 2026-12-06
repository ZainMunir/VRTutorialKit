using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    // One-off: moves the tutorial's interaction prefabs from TutorialSubStep / TutorialStepController lists onto beats.
    // Delete together with TutorialSubStep once the migration is committed.
    public static class TutorialBeatMigration
    {
        private const string PackageRoot = "Packages/com.ecda.vrtutorialkit";

        private static readonly string OldSubStepTypePrefix = typeof(TutorialSubStep).FullName + ",";
        private static string EventBeatTypeName => $"{typeof(EventBeat).FullName}, {typeof(EventBeat).Assembly.GetName().Name}";

        private class Context
        {
            public string assetPath;
            public bool changed;
            public readonly List<string> log = new List<string>();
            public void Note(string message) => log.Add(message);
        }

        [MenuItem("Tools/VRTutorialKit/Preview Tutorial Beat Migration")]
        private static void Preview() => Run(save: false);

        [MenuItem("Tools/VRTutorialKit/Migrate Tutorial Steps To Beats")]
        private static void Migrate()
        {
            if (!EditorUtility.DisplayDialog("Migrate tutorial steps to beats",
                    "Rewrites the kit's tutorial prefabs. Make sure the kit has no uncommitted changes you want to keep separate.",
                    "Migrate", "Cancel"))
                return;
            Run(save: true);
        }

        private static void Run(bool save)
        {
            // Bases before the prefabs that nest or vary them, so each prefab sees its bases already migrated.
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { PackageRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => AssetDatabase.GetDependencies(p, true).Count(d => d.EndsWith(".prefab")))
                .ThenBy(p => p)
                .ToList();

            var report = new StringBuilder();
            int changedPrefabs = 0;

            foreach (var path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var ctx = new Context { assetPath = path };
                    MigratePrefab(root, ctx);
                    if (!ctx.changed) continue;

                    changedPrefabs++;
                    report.AppendLine(path);
                    foreach (var line in ctx.log) report.AppendLine("  " + line);

                    if (save) PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            string verb = save ? "Migrated" : "Would migrate";
            Debug.Log($"[TutorialBeatMigration] {verb} {changedPrefabs} of {paths.Count} prefabs.\n{report}");
        }

        private static void MigratePrefab(GameObject root, Context ctx)
        {
            foreach (var subStep in root.GetComponentsInChildren<TutorialSubStep>(true))
                MigrateSubStep(subStep, ctx);

            foreach (var controller in root.GetComponentsInChildren<TutorialStepController>(true))
                MigrateStepController(controller, ctx);

            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null || behaviour is TutorialSubStep || behaviour is TutorialStepController) continue;
                RetargetReferences(behaviour, ctx);
            }
        }

        private static void MigrateSubStep(TutorialSubStep subStep, Context ctx)
        {
            var beat = subStep.GetComponent<EventBeat>();
            if (beat == null)
            {
                beat = subStep.gameObject.AddComponent<EventBeat>();
                ctx.changed = true;
                ctx.Note($"{PathOf(subStep)}: added EventBeat");
            }

            var src = new SerializedObject(subStep);
            var dst = new SerializedObject(beat);

            CopyCalls(src.FindProperty("OnSubStepActive.m_PersistentCalls.m_Calls"), dst.FindProperty("onEnter.m_PersistentCalls.m_Calls"), ctx);
            CopyCalls(src.FindProperty("OnSubStepCompleted.m_PersistentCalls.m_Calls"), dst.FindProperty("onCompleted.m_PersistentCalls.m_Calls"), ctx);

            var activeDuringBeat = dst.FindProperty("activeDuringBeat");
            if (src.FindProperty("manageGameObjectActiveState").boolValue)
            {
                SetSize(activeDuringBeat, 1, ctx);
                SetObject(activeDuringBeat.GetArrayElementAtIndex(0), subStep.gameObject, ctx);
                SetBool(dst.FindProperty("deactivateOnExit"), false, ctx);
            }
            else
            {
                SetSize(activeDuringBeat, 0, ctx);
            }

            if (dst.ApplyModifiedPropertiesWithoutUndo())
                ctx.Note($"{PathOf(subStep)}: EventBeat events and active state set from TutorialSubStep");
        }

        private static void MigrateStepController(TutorialStepController controller, Context ctx)
        {
            var director = controller.GetComponent<BeatDirector>();
            if (director == null)
            {
                director = controller.gameObject.AddComponent<BeatDirector>();
                ctx.changed = true;
                ctx.Note($"{PathOf(controller)}: added BeatDirector");
            }
            else if (PrefabUtility.GetCorrespondingObjectFromSource(controller) == null && !AssetContainsScript(ctx.assetPath, director))
            {
                // RequireComponent added it on load; save so the base prefab keeps it.
                ctx.changed = true;
                ctx.Note($"{PathOf(controller)}: kept the BeatDirector RequireComponent added");
            }

            var subSteps = controller.subSteps.Where(s => s != null).ToList();
            if (subSteps.Count == 0) return;

            var beats = new List<Beat>();
            foreach (var subStep in subSteps)
            {
                var beat = subStep.GetComponent<EventBeat>();
                if (beat == null)
                {
                    ctx.Note($"WARNING {PathOf(controller)}: substep '{PathOf(subStep)}' has no EventBeat; skipped");
                    continue;
                }
                beats.Add(beat);
            }
            if (beats.Count == 0) return;

            Beat start;
            if (controller.isOrdered)
            {
                for (int i = 0; i < beats.Count; i++)
                {
                    bool last = i == beats.Count - 1;
                    var so = new SerializedObject(beats[i]);
                    SetObject(so.FindProperty("next"), last ? null : beats[i + 1], ctx);
                    SetBool(so.FindProperty("isEnd"), last, ctx);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                start = beats[0];
                ctx.Note($"{PathOf(controller)}: ordered chain {string.Join(" -> ", beats.Select(b => b.name))}");
            }
            else
            {
                var allOf = controller.GetComponent<AllOfBeat>();
                if (allOf == null)
                {
                    allOf = controller.gameObject.AddComponent<AllOfBeat>();
                    ctx.changed = true;
                }

                var so = new SerializedObject(allOf);
                var parts = so.FindProperty("parts");
                SetSize(parts, beats.Count, ctx);
                for (int i = 0; i < beats.Count; i++)
                    SetObject(parts.GetArrayElementAtIndex(i), beats[i], ctx);
                SetBool(so.FindProperty("isEnd"), true, ctx);
                so.ApplyModifiedPropertiesWithoutUndo();

                start = allOf;
                ctx.Note($"{PathOf(controller)}: AllOfBeat with {string.Join(", ", beats.Select(b => b.name))}");
            }

            var directorSo = new SerializedObject(director);
            SetObject(directorSo.FindProperty("startBeat"), start, ctx);
            directorSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RetargetReferences(MonoBehaviour behaviour, Context ctx)
        {
            var so = new SerializedObject(behaviour);
            var callArrays = new List<string>();
            var otherReferences = new List<string>();

            var it = so.GetIterator();
            while (it.Next(true))
            {
                if (it.propertyType == SerializedPropertyType.Generic && it.isArray && it.propertyPath.EndsWith("m_PersistentCalls.m_Calls"))
                    callArrays.Add(it.propertyPath);
                else if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue is TutorialSubStep
                         && !it.propertyPath.EndsWith("m_Target") && it.name != "tutorialSubStep")
                    otherReferences.Add(it.propertyPath);
            }

            foreach (var path in callArrays)
            {
                var calls = so.FindProperty(path);
                for (int i = 0; i < calls.arraySize; i++)
                {
                    var call = calls.GetArrayElementAtIndex(i);
                    var target = call.FindPropertyRelative("m_Target");
                    var typeName = call.FindPropertyRelative("m_TargetAssemblyTypeName");

                    if (target.objectReferenceValue is TutorialSubStep subStep)
                    {
                        var beat = subStep.GetComponent<EventBeat>();
                        if (beat == null)
                        {
                            ctx.Note($"WARNING {PathOf(behaviour)}.{path}[{i}]: target substep has no EventBeat");
                            continue;
                        }
                        SetObject(target, beat, ctx);
                        SetString(typeName, EventBeatTypeName, ctx);
                        ctx.Note($"{PathOf(behaviour)}.{path}[{i}]: {call.FindPropertyRelative("m_MethodName").stringValue} -> EventBeat on {PathOf(beat)}");
                    }
                    else if (target.objectReferenceValue == null && typeName.stringValue.StartsWith(OldSubStepTypePrefix))
                    {
                        SetString(typeName, EventBeatTypeName, ctx);
                    }
                }
            }

            var oldField = so.FindProperty("tutorialSubStep");
            var newField = so.FindProperty("beat");
            if (oldField != null && newField != null && oldField.objectReferenceValue is TutorialSubStep referenced)
            {
                SetObject(newField, referenced.GetComponent<EventBeat>(), ctx);
                ctx.Note($"{PathOf(behaviour)}: beat set from tutorialSubStep");
            }

            foreach (var path in otherReferences)
                ctx.Note($"WARNING {PathOf(behaviour)}.{path}: references a TutorialSubStep and was not migrated");

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CopyCalls(SerializedProperty src, SerializedProperty dst, Context ctx)
        {
            SetSize(dst, src.arraySize, ctx);
            for (int i = 0; i < src.arraySize; i++)
            {
                var s = src.GetArrayElementAtIndex(i);
                var d = dst.GetArrayElementAtIndex(i);
                SetObject(d.FindPropertyRelative("m_Target"), s.FindPropertyRelative("m_Target").objectReferenceValue, ctx);
                SetString(d.FindPropertyRelative("m_TargetAssemblyTypeName"), s.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue, ctx);
                SetString(d.FindPropertyRelative("m_MethodName"), s.FindPropertyRelative("m_MethodName").stringValue, ctx);
                SetInt(d.FindPropertyRelative("m_Mode"), s.FindPropertyRelative("m_Mode").intValue, ctx);
                SetInt(d.FindPropertyRelative("m_CallState"), s.FindPropertyRelative("m_CallState").intValue, ctx);
                SetObject(d.FindPropertyRelative("m_Arguments.m_ObjectArgument"), s.FindPropertyRelative("m_Arguments.m_ObjectArgument").objectReferenceValue, ctx);
                SetString(d.FindPropertyRelative("m_Arguments.m_ObjectArgumentAssemblyTypeName"), s.FindPropertyRelative("m_Arguments.m_ObjectArgumentAssemblyTypeName").stringValue, ctx);
                SetInt(d.FindPropertyRelative("m_Arguments.m_IntArgument"), s.FindPropertyRelative("m_Arguments.m_IntArgument").intValue, ctx);
                SetFloat(d.FindPropertyRelative("m_Arguments.m_FloatArgument"), s.FindPropertyRelative("m_Arguments.m_FloatArgument").floatValue, ctx);
                SetString(d.FindPropertyRelative("m_Arguments.m_StringArgument"), s.FindPropertyRelative("m_Arguments.m_StringArgument").stringValue, ctx);
                SetBool(d.FindPropertyRelative("m_Arguments.m_BoolArgument"), s.FindPropertyRelative("m_Arguments.m_BoolArgument").boolValue, ctx);
            }
        }

        private static bool AssetContainsScript(string assetPath, MonoBehaviour behaviour)
        {
            var script = MonoScript.FromMonoBehaviour(behaviour);
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(script));
            return System.IO.File.ReadAllText(assetPath).Contains($"guid: {guid}");
        }

        private static void SetSize(SerializedProperty p, int size, Context ctx)
        {
            if (p.arraySize == size) return;
            p.arraySize = size;
            ctx.changed = true;
        }

        private static void SetObject(SerializedProperty p, Object value, Context ctx)
        {
            if (p.objectReferenceValue == value) return;
            p.objectReferenceValue = value;
            ctx.changed = true;
        }

        private static void SetString(SerializedProperty p, string value, Context ctx)
        {
            if (p.stringValue == value) return;
            p.stringValue = value;
            ctx.changed = true;
        }

        private static void SetInt(SerializedProperty p, int value, Context ctx)
        {
            if (p.intValue == value) return;
            p.intValue = value;
            ctx.changed = true;
        }

        private static void SetFloat(SerializedProperty p, float value, Context ctx)
        {
            if (p.floatValue == value) return;
            p.floatValue = value;
            ctx.changed = true;
        }

        private static void SetBool(SerializedProperty p, bool value, Context ctx)
        {
            if (p.boolValue == value) return;
            p.boolValue = value;
            ctx.changed = true;
        }

        private static string PathOf(Component component)
        {
            var names = new List<string>();
            for (var t = component.transform; t != null; t = t.parent) names.Add(t.name);
            names.Reverse();
            return string.Join("/", names);
        }
    }
}
