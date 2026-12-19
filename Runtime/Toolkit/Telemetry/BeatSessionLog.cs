using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    [DefaultExecutionOrder(-100)]
    public class BeatSessionLog : MonoBehaviour
    {
        [Tooltip("Directors starting and finishing; beats entered, completed and exited.")]
        [SerializeField] private bool logBeats = true;

        [Tooltip("Branches taken and conditional events evaluated. Conditions changing are logged by InteractionSessionLog.")]
        [SerializeField] private bool logConditions = true;

        [Tooltip("Guidance escalations starting, escalating and stopping; nudges playing.")]
        [SerializeField] private bool logGuidance = true;

        private static double Now => Time.realtimeSinceStartupAsDouble;

        private readonly Dictionary<BeatDirector, (double startedAt, int beats)> directors = new Dictionary<BeatDirector, (double, int)>();
        private readonly Dictionary<Beat, double> beatEnteredAt = new Dictionary<Beat, double>();
        private readonly Dictionary<GuidanceEscalation, double> guidanceStartedAt = new Dictionary<GuidanceEscalation, double>();
        private int beatOrder;

        private void OnEnable()
        {
            if (logBeats)
            {
                BeatDirector.AnyStarted += OnDirectorStarted;
                BeatDirector.AnyFinished += OnDirectorFinished;
                Beat.AnyEntered += OnBeatEntered;
                Beat.AnyCompleted += OnBeatCompleted;
                Beat.AnyExited += OnBeatExited;
            }

            if (logConditions)
            {
                BranchBeat.AnyResolved += OnBranchResolved;
                ConditionalEvent.AnyEvaluated += OnConditionalEvaluated;
            }

            if (logGuidance)
            {
                GuidanceEscalation.AnyStarted += OnGuidanceStarted;
                GuidanceEscalation.AnyEscalated += OnGuidanceEscalated;
                GuidanceEscalation.AnyStopped += OnGuidanceStopped;
                Nudge.AnyPlayed += OnNudgePlayed;
            }
        }

        private void OnDisable()
        {
            BeatDirector.AnyStarted -= OnDirectorStarted;
            BeatDirector.AnyFinished -= OnDirectorFinished;
            Beat.AnyEntered -= OnBeatEntered;
            Beat.AnyCompleted -= OnBeatCompleted;
            Beat.AnyExited -= OnBeatExited;
            BranchBeat.AnyResolved -= OnBranchResolved;
            ConditionalEvent.AnyEvaluated -= OnConditionalEvaluated;
            GuidanceEscalation.AnyStarted -= OnGuidanceStarted;
            GuidanceEscalation.AnyEscalated -= OnGuidanceEscalated;
            GuidanceEscalation.AnyStopped -= OnGuidanceStopped;
            Nudge.AnyPlayed -= OnNudgePlayed;
        }

        private void OnDirectorStarted(BeatDirector director)
        {
            directors[director] = (Now, 0);
            Log("director_started", new DirectorInfo { director = director.name, startBeat = NameOf(director.StartBeat) });
        }

        private void OnDirectorFinished(BeatDirector director)
        {
            float seconds = -1f;
            int beats = 0;
            if (directors.TryGetValue(director, out var state))
            {
                seconds = (float)(Now - state.startedAt);
                beats = state.beats;
                directors.Remove(director);
            }
            Log("director_finished", new DirectorEndInfo { director = director.name, beats = beats, seconds = seconds });
        }

        private void OnBeatEntered(Beat beat)
        {
            beatEnteredAt[beat] = Now;

            var director = DirectorOf(beat);
            if (director != null && directors.TryGetValue(director, out var state))
                directors[director] = (state.startedAt, state.beats + 1);

            Log("beat_entered", new BeatInfo
            {
                beat = beat.name,
                type = beat.GetType().Name,
                director = NameOf(director),
                order = ++beatOrder,
                passthrough = beat.IsPassthrough,
            });
        }

        private void OnBeatCompleted(Beat beat) =>
            Log("beat_completed", new BeatTimeInfo { beat = beat.name, seconds = SecondsSince(beatEnteredAt, beat) });

        private void OnBeatExited(Beat beat)
        {
            Log("beat_exited", new BeatExitInfo
            {
                beat = beat.name,
                next = NameOf(beat.Next),
                seconds = SecondsSince(beatEnteredAt, beat),
            });
            beatEnteredAt.Remove(beat);
        }

        private void OnBranchResolved(BranchBeat branch, ConditionSourceBase condition, bool met, Beat next) =>
            Log("beat_branch", new BranchInfo { beat = branch.name, condition = NameOf(condition), met = met, next = NameOf(next) });

        private void OnConditionalEvaluated(ConditionalEvent source, ConditionSourceBase condition, bool met) =>
            Log("conditional_evaluated", new ConditionalInfo { source = source.name, condition = NameOf(condition), met = met });

        private void OnGuidanceStarted(GuidanceEscalation guidance)
        {
            guidanceStartedAt[guidance] = Now;
            Log("guidance_started", new GuidanceInfo { guidance = guidance.name });
        }

        private void OnGuidanceEscalated(GuidanceEscalation guidance, int index, GuidanceProvider provider) =>
            Log("guidance_escalated", new GuidanceLevelInfo
            {
                guidance = guidance.name,
                level = index + 1,
                provider = NameOf(provider),
                seconds = SecondsSince(guidanceStartedAt, guidance),
            });

        private void OnGuidanceStopped(GuidanceEscalation guidance, int level)
        {
            Log("guidance_stopped", new GuidanceStopInfo { guidance = guidance.name, level = level, seconds = SecondsSince(guidanceStartedAt, guidance) });
            guidanceStartedAt.Remove(guidance);
        }

        private void OnNudgePlayed(Nudge nudge) =>
            Log("nudge_played", new NudgeInfo { nudge = nudge.name, plays = nudge.Plays });

        private static BeatDirector DirectorOf(Beat beat)
        {
            foreach (var director in BeatDirector.Running)
            {
                var current = director.Current;
                if (current == null) continue;
                if (current == beat || current.Parts.Contains(beat)) return director;
            }
            return beat.GetComponentInParent<BeatDirector>(true);
        }

        private static float SecondsSince<T>(Dictionary<T, double> startedAt, T key) =>
            key != null && startedAt.TryGetValue(key, out var t) ? (float)(Now - t) : -1f;

        private static string NameOf(UnityEngine.Object obj) => obj != null ? obj.name : string.Empty;

        private void Log(string eventName, object data)
        {
            if (!isActiveAndEnabled) return;
            var logger = SessionLogger.Instance;
            if (logger != null) logger.Log(eventName, data);
        }

        [Serializable]
        private struct DirectorInfo
        {
            public string director, startBeat;
        }

        [Serializable]
        private struct DirectorEndInfo
        {
            public string director;
            public int beats;
            public float seconds;
        }

        [Serializable]
        private struct BeatInfo
        {
            public string beat, type, director;
            public int order;
            public bool passthrough;
        }

        [Serializable]
        private struct BeatTimeInfo
        {
            public string beat;
            public float seconds;
        }

        [Serializable]
        private struct BeatExitInfo
        {
            public string beat, next;
            public float seconds;
        }

        [Serializable]
        private struct BranchInfo
        {
            public string beat, condition, next;
            public bool met;
        }

        [Serializable]
        private struct NudgeInfo
        {
            public string nudge;
            public int plays;
        }

        [Serializable]
        private struct ConditionalInfo
        {
            public string source, condition;
            public bool met;
        }

        [Serializable]
        private struct GuidanceInfo
        {
            public string guidance;
        }

        [Serializable]
        private struct GuidanceLevelInfo
        {
            public string guidance, provider;
            public int level;
            public float seconds;
        }

        [Serializable]
        private struct GuidanceStopInfo
        {
            public string guidance;
            public int level;
            public float seconds;
        }
    }
}
