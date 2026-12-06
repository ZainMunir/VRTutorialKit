using UnityEngine;
using UnityEngine.Serialization;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ECDA.VRTutorialKit
{
    [RequireComponent(typeof(Collider))]
    public class ObjectRespawnVolume : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("m_RespawnDelay")] private float respawnDelay = 3.0f;
        private Dictionary<RespawnableObject, Coroutine> pendingRespawns = new Dictionary<RespawnableObject, Coroutine>();

        [SerializeField] private TargetTag targetTag;

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (!col.isTrigger)
            {
                Debug.LogWarning($"[ObjectRespawnVolume] Collider on '{name}' is not a trigger; setting isTrigger.", this);
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            var respawnable = GetRespawnable(other);
            if (respawnable == null) return;
            if (respawnable.targetTag != targetTag) return;

            if (pendingRespawns.TryGetValue(respawnable, out Coroutine routine))
            {
                if (routine != null) StopCoroutine(routine);
                pendingRespawns.Remove(respawnable);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            RespawnableObject respawnable = GetRespawnable(other);
            if (respawnable == null) return;

            // Only consider objects whose tag matches this volume's tag (including both null)
            if (respawnable.targetTag != targetTag) return;

            if (!pendingRespawns.ContainsKey(respawnable))
            {
                Coroutine routine = StartCoroutine(RespawnRoutine(respawnable));
                pendingRespawns.Add(respawnable, routine);
            }
        }

        private RespawnableObject GetRespawnable(Collider col)
        {
            return col.GetComponentInParent<RespawnableObject>();
        }

        private IEnumerator RespawnRoutine(RespawnableObject target)
        {
            yield return new WaitForSeconds(respawnDelay);

            if (target != null)
            {
                // Check if held
                var interactable = target.GetComponentInParent<XRGrabInteractable>();
                bool isHeld = interactable != null && interactable.isSelected;

                while (isHeld)
                {
                    yield return new WaitForSeconds(1.0f);
                    isHeld = interactable != null && interactable.isSelected;
                }

                target.Respawn(RespawnableObject.Cause.LeftVolume);
            }

            pendingRespawns.Remove(target);
        }
    }
}
