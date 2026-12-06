using System.Collections.Generic;
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class AllOfBeat : Beat
    {
        [SerializeField] private List<Beat> parts = new List<Beat>();

        private readonly HashSet<Beat> pending = new HashSet<Beat>();
        private readonly List<Beat> scratch = new List<Beat>();

        public override IEnumerable<Beat> Parts => parts;

        public override void OnEnter()
        {
            pending.Clear();

            // Subscribe to all parts before entering any, so one completing on enter can't finish this beat early.
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                if (part == null || part == this || part.Completed || !pending.Add(part)) continue;
                part.OnCompleted += HandlePartCompleted;
            }

            if (pending.Count == 0)
            {
                Complete();
                return;
            }

            scratch.Clear();
            scratch.AddRange(pending);
            for (int i = 0; i < scratch.Count; i++)
            {
                if (pending.Contains(scratch[i])) scratch[i].Enter();
            }
        }

        public override void OnExit()
        {
            scratch.Clear();
            scratch.AddRange(pending);
            pending.Clear();
            for (int i = 0; i < scratch.Count; i++)
            {
                scratch[i].OnCompleted -= HandlePartCompleted;
                scratch[i].Exit();
            }
        }

        private void HandlePartCompleted()
        {
            scratch.Clear();
            foreach (var part in pending)
            {
                if (part.Completed) scratch.Add(part);
            }

            for (int i = 0; i < scratch.Count; i++)
            {
                pending.Remove(scratch[i]);
                scratch[i].OnCompleted -= HandlePartCompleted;
                scratch[i].Exit();
            }

            if (pending.Count == 0 && !Completed) Complete();
        }
    }
}
