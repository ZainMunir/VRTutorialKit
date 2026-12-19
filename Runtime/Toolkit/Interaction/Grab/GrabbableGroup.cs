using System.Collections.Generic;
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    /// <summary>
    /// Locks every GrabbableToggle under this object at once. Toggles join when they wake up, so objects spawned under
    /// it later (instantiated with this as their parent) join too and start locked if the group is. Members stay
    /// members while a hand holds them, even though XRI unparents a held object.
    /// The group is locked while any reason holds it: Lock() / Unlock() from events use the group itself as the
    /// reason; beats lock it in their own name (Locked During Beat), so the two never undo each other.
    /// </summary>
    public class GrabbableGroup : MonoBehaviour
    {
        [Tooltip("Locked from the start, until something calls Unlock().")]
        [SerializeField] private bool lockedOnStart;

        private readonly HashSet<GrabbableToggle> members = new HashSet<GrabbableToggle>();
        private readonly HashSet<Object> reasons = new HashSet<Object>();
        private bool collected;

        public bool IsLocked => reasons.Count > 0;
        public IReadOnlyCollection<GrabbableToggle> Members => members;

        private void Awake()
        {
            Collect();
            if (lockedOnStart) Lock();
        }

        private void OnDestroy()
        {
            foreach (var member in members)
                if (member != null) member.Unlock(this);
        }

        [ContextMenu("Lock")]
        public void Lock() => Lock(this);

        [ContextMenu("Unlock")]
        public void Unlock() => Unlock(this);

        public void SetLocked(bool locked)
        {
            if (locked) Lock();
            else Unlock();
        }

        public void Lock(Object reason)
        {
            if (reason == null || !reasons.Add(reason) || reasons.Count > 1) return;
            Collect();
            Apply();
        }

        public void Unlock(Object reason)
        {
            if (reason == null || !reasons.Remove(reason) || reasons.Count > 0) return;
            Apply();
        }

        /// <summary>Called by a GrabbableToggle under this group when it wakes up.</summary>
        public void Add(GrabbableToggle toggle)
        {
            if (toggle == null || !members.Add(toggle)) return;
            if (IsLocked) toggle.Lock(this);
        }

        // Toggles under an inactive parent haven't woken up yet; picked up here so they lock too.
        private void Collect()
        {
            if (collected) return;
            collected = true;
            foreach (var toggle in GetComponentsInChildren<GrabbableToggle>(true))
                members.Add(toggle);
        }

        private void Apply()
        {
            members.RemoveWhere(member => member == null);
            bool locked = IsLocked;
            foreach (var member in members)
                member.SetLocked(this, locked);
        }
    }
}
