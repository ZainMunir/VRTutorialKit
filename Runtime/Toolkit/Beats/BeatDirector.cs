using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace ECDA.VRTutorialKit
{
    public class BeatDirector : MonoBehaviour
    {
        private const int MaxStepsPerAdvance = 256;

        [SerializeField] private Beat startBeat;

        [Tooltip("Start on Start. Untick to start it from code or an event with Begin().")]
        [SerializeField] private bool autoStart = true;

        [Tooltip("Raised when Begin() is called, before any beat is entered.")]
        [FormerlySerializedAs("beforeStorySetup")]
        public UnityEvent onBeforeStart;

        [Tooltip("Raised once a beat with no next has been exited.")]
        public UnityEvent onFinished;

        public static event Action<BeatDirector> AnyStarted;
        public static event Action<BeatDirector> AnyFinished;

        private static readonly List<BeatDirector> running = new List<BeatDirector>();
        public static IReadOnlyList<BeatDirector> Running => running;

        public Beat StartBeat => startBeat;
        public Beat Current => current;
        public bool HasStarted { get; private set; }
        public bool HasFinished { get; private set; }

        private Beat current;
        private int step;
        private bool advancing;
        private bool advanceRequested;

        void Start()
        {
            if (autoStart) Begin();
        }

        void OnDestroy()
        {
            if (current != null) current.OnCompleted -= HandleBeatCompleted;
            running.Remove(this);
        }

        public void Begin()
        {
            if (HasStarted)
            {
                Debug.LogWarning($"[BeatDirector] '{name}' has already started; ignoring Begin().", this);
                return;
            }
            HasStarted = true;

            foreach (var beat in CollectBeats())
                beat.Prepare();

            onBeforeStart?.Invoke();

            if (startBeat == null)
            {
                Debug.LogError($"[BeatDirector] '{name}' has no start beat assigned; it will not run.", this);
                return;
            }

            running.Add(this);
            AnyStarted?.Invoke(this);

            current = startBeat;
            Advance();
        }

        private HashSet<Beat> CollectBeats()
        {
            var beats = new HashSet<Beat>(GetComponentsInChildren<Beat>(true));
            var reached = new HashSet<Beat>();
            var queue = new Queue<Beat>();
            if (startBeat != null) queue.Enqueue(startBeat);

            while (queue.Count > 0)
            {
                var beat = queue.Dequeue();
                if (beat == null || !reached.Add(beat)) continue;

                beats.Add(beat);
                foreach (var next in beat.PossibleNext) queue.Enqueue(next);
                foreach (var part in beat.Parts) queue.Enqueue(part);
            }

            return beats;
        }

        [ContextMenu("Skip Current Beat")]
        public void SkipCurrent()
        {
            if (current == null)
            {
                Debug.Log($"[BeatDirector] '{name}' has no current beat to skip.", this);
                return;
            }

            Debug.Log($"[BeatDirector] Skipping beat {step}: {current.name}", current);
            current.Complete();
        }

        private void Advance()
        {
            // A beat completed inside its own OnEnter: let the outer Advance continue from here.
            if (advancing)
            {
                advanceRequested = true;
                return;
            }

            advancing = true;
            try
            {
                // Counted across the whole do-loop, so a cycle of beats that complete on enter still trips the limit.
                int steps = 0;

                do
                {
                    advanceRequested = false;

                    while (current != null)
                    {
                        if (++steps > MaxStepsPerAdvance)
                        {
                            Debug.LogError($"[BeatDirector] '{name}' traversed {steps} beats in one advance without pausing (now at '{current.name}'); assuming a cycle in the beat graph. Aborting. Run 'Log Graph' to find it.", current);
                            current = null;
                            running.Remove(this);
                            return;
                        }

                        var beat = current;

                        if (beat.IsPassthrough)
                        {
                            beat.Enter();
                            beat.Exit();
                            current = StepFrom(beat);
                            continue;
                        }

                        if (beat.Completed)
                        {
                            beat.Exit();
                            current = StepFrom(beat);
                            continue;
                        }

                        Debug.Log($"[BeatDirector] '{name}' activating beat {++step}: {beat.name}", beat);
                        beat.OnCompleted += HandleBeatCompleted;
                        beat.Enter();
                        break;
                    }
                }
                while (advanceRequested && current != null);
            }
            finally
            {
                advancing = false;
                advanceRequested = false;
            }

            if (current == null) Finish();
        }

        private void Finish()
        {
            if (HasFinished) return;
            HasFinished = true;
            running.Remove(this);

            Debug.Log($"[BeatDirector] '{name}' finished.", this);
            AnyFinished?.Invoke(this);
            onFinished?.Invoke();
        }

        private void HandleBeatCompleted()
        {
            var completed = current;
            completed.OnCompleted -= HandleBeatCompleted;
            completed.Exit();
            Debug.Log($"[BeatDirector] '{name}' completed beat {step}: {completed.name}", completed);

            current = StepFrom(completed);
            Advance();
        }

        private Beat StepFrom(Beat from)
        {
            var next = from.Next;

            if (next == from)
            {
                Debug.LogError($"[BeatDirector] '{from.name}' points at itself; stopping.", from);
                return null;
            }

            if (next == null && !from.IsEnd)
                Debug.LogError($"[BeatDirector] '{from.name}' has no next beat and is not marked 'Is End'; treating it as the end. This is almost certainly an unwired beat.", from);

            return next;
        }

        [ContextMenu("Log Graph")]
        private void LogGraph()
        {
            var visited = new HashSet<Beat>();
            var queue = new Queue<Beat>();
            var sb = new StringBuilder($"[BeatDirector] '{name}' graph:\n");

            if (startBeat != null) queue.Enqueue(startBeat);
            else sb.AppendLine("  (no start beat assigned)");

            while (queue.Count > 0)
            {
                var beat = queue.Dequeue();
                if (!visited.Add(beat)) continue;

                var parts = beat.Parts.Where(p => p != null).ToList();
                foreach (var part in parts) visited.Add(part);
                string partsText = parts.Count > 0 ? $" [parts: {string.Join(", ", parts.Select(p => p.name))}]" : string.Empty;

                var targets = beat.PossibleNext.ToList();

                if (targets.Count == 0)
                    sb.AppendLine(beat.IsEnd
                        ? $"  {beat.name}{partsText} -> <end>"
                        : $"  {beat.name}{partsText} -> NOTHING (not marked 'Is End', unwired?)");
                else
                    sb.AppendLine($"  {beat.name}{partsText} -> {string.Join(", ", targets.Select(b => b.name))}");

                foreach (var target in targets) queue.Enqueue(target);
            }

            foreach (var beat in GetComponentsInChildren<Beat>(true))
                if (!visited.Contains(beat))
                    sb.AppendLine($"  UNREACHABLE: {beat.name}");

            Debug.Log(sb.ToString(), this);
        }

#if UNITY_EDITOR
        [ContextMenu("Wire Children In Order")]
        private void WireChildrenInOrder()
        {
            var beats = new List<Beat>();
            foreach (Transform child in transform)
            {
                var beat = child.GetComponent<Beat>();
                if (beat != null) beats.Add(beat);
            }

            if (beats.Count == 0)
            {
                Debug.LogWarning($"[BeatDirector] '{name}' has no child beats to wire.", this);
                return;
            }

            UnityEditor.Undo.RecordObject(this, "Wire Children In Order");
            startBeat = beats[0];
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);

            for (int i = 0; i < beats.Count; i++)
            {
                if (beats[i] is BranchBeat) continue;

                bool last = i == beats.Count - 1;
                UnityEditor.Undo.RecordObject(beats[i], "Wire Children In Order");
                beats[i].EditorSetNext(last ? null : beats[i + 1], last);
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(beats[i]);
            }

            Debug.Log($"[BeatDirector] '{name}' wired {beats.Count} child beats in order.", this);
        }
#endif
    }
}
