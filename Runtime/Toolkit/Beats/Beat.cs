using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace ECDA.VRTutorialKit
{
    public abstract class Beat : MonoBehaviour
    {
        [SerializeField] private Beat next;

        [Tooltip("Tick on the final beat. A missing next without this is reported as an authoring mistake.")]
        [FormerlySerializedAs("endsStory")]
        [SerializeField] private bool isEnd = false;

        [Header("Active During Beat")]
        [Tooltip("Turned off when the director starts, on when this beat is entered. Use for the step's teleport pads, interactables and guidance.")]
        [SerializeField] private List<GameObject> activeDuringBeat = new List<GameObject>();

        [Tooltip("Turn the objects above off again when the beat is exited. Untick to leave them on once the beat is done.")]
        [SerializeField] private bool deactivateOnExit = true;

        [Header("Locked During Beat")]
        [Tooltip("Locked when this beat is entered and unlocked when it is exited. The beat locks in its own name, so it never lifts a lock the group has from elsewhere (Locked On Start, Lock()).")]
        [SerializeField] private List<GrabbableGroup> lockedDuringBeat = new List<GrabbableGroup>();

        [Header("Events")]
        [Tooltip("Raised when the beat is entered, after Active During Beat is turned on and before the beat starts waiting.")]
        [SerializeField] private UnityEvent onEnter;

        [Tooltip("Raised once, when the beat completes.")]
        [SerializeField] private UnityEvent onCompleted;

        [Tooltip("Raised when the director leaves the beat, before Active During Beat is turned off.")]
        [SerializeField] private UnityEvent onExit;

        public virtual Beat Next => next;
        public bool IsEnd => isEnd;
        protected Beat RawNext => next;
        public virtual bool IsPassthrough => false;

        public virtual IEnumerable<Beat> PossibleNext
        {
            get { if (next != null) yield return next; }
        }

        public virtual IEnumerable<Beat> Parts
        {
            get { yield break; }
        }

        public bool Completed { get; private set; } = false;
        public event Action OnCompleted;

        public static event Action<Beat> AnyEntered;
        public static event Action<Beat> AnyCompleted;
        public static event Action<Beat> AnyExited;

        public abstract void OnEnter();
        public virtual void OnExit() { }

        public void Prepare()
        {
            SetActiveDuringBeat(false);
        }

        public void Enter()
        {
            AnyEntered?.Invoke(this);
            SetActiveDuringBeat(true);
            SetLockedDuringBeat(true);
            onEnter.Invoke();
            OnEnter();
        }

        public void Exit()
        {
            OnExit();
            onExit.Invoke();
            if (deactivateOnExit) SetActiveDuringBeat(false);
            SetLockedDuringBeat(false);
            AnyExited?.Invoke(this);
        }

        [ContextMenu("Complete Beat")]
        public void Complete()
        {
            if (Completed) return;
            Completed = true;
            onCompleted.Invoke();
            AnyCompleted?.Invoke(this);
            OnCompleted?.Invoke();
        }

        private void SetActiveDuringBeat(bool active)
        {
            for (int i = 0; i < activeDuringBeat.Count; i++)
            {
                if (activeDuringBeat[i] != null) activeDuringBeat[i].SetActive(active);
            }
        }

        private void SetLockedDuringBeat(bool locked)
        {
            for (int i = 0; i < lockedDuringBeat.Count; i++)
            {
                if (lockedDuringBeat[i] == null) continue;
                if (locked) lockedDuringBeat[i].Lock(this);
                else lockedDuringBeat[i].Unlock(this);
            }
        }

#if UNITY_EDITOR
        internal void EditorSetNext(Beat nextBeat, bool end)
        {
            next = nextBeat;
            isEnd = end;
        }
#endif
    }
}
