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
        public AudioSource droneSource;

        float stepClock;
        float tilt;
        float tiltTarget;
        float twitch;
        float holdUntil;
        float freezeUntil;
        float nextTwitch;
        float swayPhase;
        int lastHeardZone = -2;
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
            if (droneSource == null)
            {
                droneSource = RiAudio.Source(gameObject, RiAudio.Drone, true, 0.2f, 22f, true);
                droneSource.Play();
            }
            if (stepSource == null) stepSource = RiAudio.Source(gameObject, RiAudio.Creak, false, 0.8f, 18f, true);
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

            // A new sound freezes it for 0.6 s and snaps its head toward the noise: the tell.
            int heard = session.Entity.LastHeardZone;
            if (heard >= 0 && heard != lastHeardZone)
            {
                lastHeardZone = heard;
                holdUntil = Time.time + 0.6f;
                Vector3 centre = ZoneVolume.Centre(heard, transform.position);
                Vector3 to = centre - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    tiltTarget = Mathf.Clamp(Vector3.SignedAngle(transform.forward, to.normalized, Vector3.up), -75f, 75f);
            }
            else if (heard < 0)
            {
                lastHeardZone = -1;
            }

            // Occasional freeze-then-twitch while it walks.
            if (Time.time > nextTwitch)
            {
                nextTwitch = Time.time + Random.Range(4f, 9f);
                freezeUntil = Time.time + Random.Range(0.25f, 0.5f);
                twitch = Random.Range(-12f, 12f);
            }
            bool held = Time.time < holdUntil;
            bool frozen = Time.time < freezeUntil;

            MoveTarget target = session.EntityTarget;
            bool moving = false;
            if (target.HasTarget && !held && !frozen)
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
                    if (stepSource != null) stepSource.PlayOneShot(RiAudio.Creak, 0.7f);
                }
            }

            // Head: a fast snap on a new sound or twitch, a slow creep otherwise.
            float rate = (held || frozen) ? 700f : 24f;
            tilt = Mathf.MoveTowardsAngle(tilt, tiltTarget + (frozen ? twitch : 0f), rate * Time.deltaTime);
            if (head != null)
                head.localRotation = Quaternion.Euler(24f, tilt, 6f + (frozen ? Mathf.Sin(Time.time * 40f) * 4f : 0f));

            // Slow sway while walking, a faint idle drift when still.
            swayPhase += Time.deltaTime * (moving ? 1.5f : 0.55f);
            float sway = Mathf.Sin(swayPhase) * (moving ? 2.6f : 0.7f);
            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, sway);
                visualRoot.localPosition = new Vector3(Mathf.Sin(swayPhase * 0.5f) * 0.008f,
                    Mathf.Abs(Mathf.Sin(swayPhase)) * 0.02f, 0f);
            }
        }
    }
}
