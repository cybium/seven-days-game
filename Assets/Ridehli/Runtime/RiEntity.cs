using Ridehli.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Ridehli
{
    /// <summary>
    /// Unity motor for the blind entity: follows NightSession.EntityTarget along the baked
    /// navmesh, reports its room/position back, and sells it with breathing, heavy steps and a
    /// procedural head tilt toward the last heard sound.
    /// </summary>
    public sealed class RiEntity : MonoBehaviour
    {
        public RiGame game;
        public NavMeshAgent agent;
        public Transform head;
        public Transform visualRoot;
        public AudioSource voiceSource;
        public AudioSource stepSource;

        float stepClock;
        float tilt;
        float bob;

        void Awake()
        {
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.speed = 0.95f;
                agent.acceleration = 8f;
                agent.angularSpeed = 240f;
                agent.stoppingDistance = 0.25f;
                agent.autoBraking = true;
            }
            RiAudio.Init();
            if (voiceSource == null)
            {
                voiceSource = RiAudio.Source(gameObject, RiAudio.Breath, true, 0.5f, 16f, true);
                voiceSource.Play();
            }
            if (stepSource == null) stepSource = RiAudio.Source(gameObject, RiAudio.EntityStep, false, 0.75f, 18f, true);
        }

        public void TeleportTo(Vector3 position)
        {
            if (agent != null && agent.enabled)
            {
                if (agent.isOnNavMesh) agent.Warp(position);
                else transform.position = position;
            }
            else transform.position = position;
        }

        public void SetMotorEnabled(bool enabledMotor)
        {
            if (agent != null) agent.enabled = enabledMotor;
        }

        public float DistanceTo(Vector3 point)
        {
            return Vector3.Distance(transform.position, point);
        }

        void Update()
        {
            if (game == null || game.Session == null || agent == null) return;
            NightSession session = game.Session;

            int zone = ZoneVolume.IdAt(transform.position);
            if (zone >= 0) session.MoveEntity(zone, transform.position.x, transform.position.z);

            EntityState state = session.Entity.State;
            float baseSpeed = state == EntityState.Chase ? 2.35f : 0.95f;
            agent.speed = baseSpeed * Mathf.Clamp(session.SpeedMultiplier, 0.6f, 1.4f);

            MoveTarget target = session.EntityTarget;
            bool moving = false;
            if (target.HasTarget)
            {
                bool zoneOnly = Mathf.Abs(target.X) < 0.0001f && Mathf.Abs(target.Z) < 0.0001f;
                Vector3 destination = zoneOnly
                    ? ZoneVolume.Centre(target.Zone, transform.position)
                    : new Vector3(target.X, transform.position.y, target.Z);
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = false;
                    agent.SetDestination(destination);
                    moving = agent.velocity.sqrMagnitude > 0.02f;
                }
            }
            else if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
            }

            // Breathing gets louder as it closes in; it also masks its own footsteps slightly.
            float distance = game.PlayerDistance;
            float loudness = Mathf.Clamp01(1.2f - distance / 14f);
            if (voiceSource != null) voiceSource.volume = 0.18f + 0.5f * loudness;

            if (moving)
            {
                stepClock += Time.deltaTime;
                float interval = state == EntityState.Chase ? 0.42f : 0.85f;
                if (stepClock >= interval)
                {
                    stepClock = 0f;
                    if (stepSource != null) stepSource.PlayOneShot(RiAudio.EntityStep, 0.7f);
                }
            }

            // A too-thin figure that tilts its covered head toward the last thing it heard.
            int heard = session.Entity.LastHeardZone;
            if (heard >= 0)
            {
                Vector3 centre = ZoneVolume.Centre(heard, transform.position);
                Vector3 to = centre - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                {
                    float want = Vector3.SignedAngle(transform.forward, to.normalized, Vector3.up);
                    tilt = Mathf.MoveTowardsAngle(tilt, Mathf.Clamp(want, -65f, 65f), 45f * Time.deltaTime);
                }
            }
            else
            {
                tilt = Mathf.MoveTowardsAngle(tilt, 0f, 25f * Time.deltaTime);
            }
            if (head != null)
                head.localRotation = Quaternion.Euler(6f, tilt, 14f + Mathf.Sin(Time.time * 0.7f) * 2f);

            bob += Time.deltaTime * (moving ? (state == EntityState.Chase ? 7f : 3.4f) : 1.2f);
            if (visualRoot != null)
                visualRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(bob)) * 0.035f, 0f);
        }
    }
}
