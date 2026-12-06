using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Events;

namespace ECDA.VRTutorialKit
{

    public class RespawnableObject : MonoBehaviour
    {
        public enum Cause { Direct, LeftVolume, Idle }

        public static event Action<RespawnableObject, Cause> AnyRespawned;

        [SerializeField, FormerlySerializedAs("m_SpawnPointOverride")] private Transform spawnPointOverride;
        [SerializeField, FormerlySerializedAs("m_FollowSpawnPoint")] private bool followSpawnPoint;
        [SerializeField, FormerlySerializedAs("m_ResetScale")] private bool resetScale;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;
        private Vector3 spawnScale;
        private Rigidbody body;
        public TargetTag targetTag;

        public UnityEvent onRespawn;

        private bool FollowsSpawnPoint => followSpawnPoint && spawnPointOverride != null;
        public Vector3 SpawnPosition => FollowsSpawnPoint ? spawnPointOverride.position : spawnPosition;
        public Quaternion SpawnRotation => FollowsSpawnPoint ? spawnPointOverride.rotation : spawnRotation;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
        }

        private void Start()
        {
            if (spawnPointOverride != null)
            {
                spawnPosition = spawnPointOverride.position;
                spawnRotation = spawnPointOverride.rotation;
            }
            else
            {
                spawnPosition = transform.position;
                spawnRotation = transform.rotation;
            }

            spawnScale = transform.localScale;
        }

        public void SetSpawnPoint(Transform spawnPoint)
        {
            spawnPointOverride = spawnPoint;

            if (spawnPoint != null)
            {
                spawnPosition = spawnPoint.position;
                spawnRotation = spawnPoint.rotation;
            }
        }

        public void Respawn() => Respawn(Cause.Direct);

        public void Respawn(Cause cause)
        {
            // Reset Physics
            if (body != null && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            // Teleport
            transform.SetPositionAndRotation(SpawnPosition, SpawnRotation);

            if (resetScale)
                transform.localScale = spawnScale;

            onRespawn?.Invoke();
            AnyRespawned?.Invoke(this, cause);
        }
    }
}
