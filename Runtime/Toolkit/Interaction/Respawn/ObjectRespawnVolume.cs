using UnityEngine;
using UnityEngine.Serialization;
using System.Collections.Generic;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ECDA.VRTutorialKit
{
    /// <summary>
    /// Respawns tagged objects that have been outside this volume for <see cref="respawnDelay"/> seconds.
    /// An object is registered the first time it enters and stays registered until it is destroyed;
    /// whether it is inside is checked every frame against its colliders, so missed trigger exits
    /// (volume toggled, colliders disabled or reparented) cannot lose it.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ObjectRespawnVolume : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("m_RespawnDelay")] private float respawnDelay = 3.0f;
        [SerializeField] private TargetTag targetTag;

        private class Tracked
        {
            public Collider[] colliders;
            public XRGrabInteractable grab;
            public float outsideSince = -1f; // -1 while inside
            public bool checkAfterRespawn;
            public bool warnedSpawnOutside;
        }

        private Collider volume;
        private readonly Dictionary<RespawnableObject, Tracked> tracked = new Dictionary<RespawnableObject, Tracked>();
        private readonly List<RespawnableObject> scratch = new List<RespawnableObject>();

        private void Awake()
        {
            volume = GetComponent<Collider>();
            if (!volume.isTrigger)
            {
                KitLog.Warn(this, "collider is not a trigger; setting isTrigger.");
                volume.isTrigger = true;
            }
        }

        private void OnEnable() => RespawnableObject.AnyRespawned += OnAnyRespawned;
        private void OnDisable() => RespawnableObject.AnyRespawned -= OnAnyRespawned;

        private void OnTriggerEnter(Collider other)
        {
            var respawnable = other.GetComponentInParent<RespawnableObject>();
            if (respawnable == null || respawnable.targetTag != targetTag) return;

            if (!tracked.TryGetValue(respawnable, out var entry))
            {
                entry = new Tracked { grab = respawnable.GetComponentInParent<XRGrabInteractable>() };
                tracked.Add(respawnable, entry);
            }

            // Collider set can change after registration (children added); refresh when an unknown one shows up.
            if (entry.colliders == null || System.Array.IndexOf(entry.colliders, other) < 0)
                entry.colliders = CollectColliders(respawnable);
        }

        private void Update()
        {
            scratch.Clear();
            scratch.AddRange(tracked.Keys);

            foreach (var respawnable in scratch)
            {
                if (respawnable == null) { tracked.Remove(respawnable); continue; }
                if (!respawnable.gameObject.activeInHierarchy) continue;

                var entry = tracked[respawnable];
                bool? inside = IsInside(entry);
                if (inside == null) continue; // no usable colliders right now; can't tell

                if (inside.Value)
                {
                    entry.outsideSince = -1f;
                    entry.checkAfterRespawn = false;
                    continue;
                }

                if (entry.checkAfterRespawn)
                {
                    entry.checkAfterRespawn = false;
                    if (!entry.warnedSpawnOutside)
                    {
                        entry.warnedSpawnOutside = true;
                        KitLog.Warn(this, $"'{respawnable.name}' respawned outside this volume; its spawn point should be inside.", respawnable);
                    }
                }

                if (entry.outsideSince < 0f)
                {
                    entry.outsideSince = Time.time;
                    continue;
                }

                if (Time.time - entry.outsideSince < respawnDelay) continue;
                if (entry.grab != null && entry.grab.isSelected) continue; // wait for release

                entry.outsideSince = -1f;
                respawnable.Respawn(RespawnableObject.Cause.LeftVolume);
            }
        }

        private void OnAnyRespawned(RespawnableObject respawnable, RespawnableObject.Cause cause)
        {
            if (!tracked.TryGetValue(respawnable, out var entry)) return;
            entry.outsideSince = -1f;
            entry.checkAfterRespawn = true;
        }

        private bool? IsInside(Tracked entry)
        {
            Transform vt = volume.transform;
            bool anyUsable = false;

            foreach (var col in entry.colliders)
            {
                if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;
                anyUsable = true;

                Transform ct = col.transform;
                if (Physics.ComputePenetration(volume, vt.position, vt.rotation,
                                               col, ct.position, ct.rotation, out _, out _))
                    return true;
            }

            return anyUsable ? false : (bool?)null;
        }

        // The object's own colliders, excluding any that belong to a nested RespawnableObject.
        private static Collider[] CollectColliders(RespawnableObject respawnable)
        {
            var all = respawnable.GetComponentsInChildren<Collider>(true);
            var own = new List<Collider>(all.Length);
            foreach (var col in all)
                if (col.GetComponentInParent<RespawnableObject>() == respawnable) own.Add(col);
            return own.ToArray();
        }
    }
}
