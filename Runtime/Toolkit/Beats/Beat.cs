using System;
using System.Collections.Generic;
using UnityEngine;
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
        public abstract void OnExit();
        protected virtual void OnComplete() { }

        public void Prepare()
        {
            SetActiveDuringBeat(false);
        }

        public void Enter()
        {
            SetActiveDuringBeat(true);
            AnyEntered?.Invoke(this);
            OnEnter();
        }

        public void Exit()
        {
            OnExit();
            if (deactivateOnExit) SetActiveDuringBeat(false);
            AnyExited?.Invoke(this);
        }

        [ContextMenu("Complete Beat")]
        public void Complete()
        {
            if (Completed)
            {
                Debug.Log($"[Beat] '{name}' already completed.", this);
                return;
            }
            Completed = true;
            OnComplete();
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

#if UNITY_EDITOR
        internal void EditorSetNext(Beat nextBeat, bool end)
        {
            next = nextBeat;
            isEnd = end;
        }
#endif
    }
}
