using System.Collections.Generic;
using Ridehli.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Ridehli
{
    /// <summary>
    /// The bots' bodies. The core decides (LivingBotPolicy / DeadBotPolicy) and RiAuthority hands
    /// each decision here; this class only navigates the baked navmesh, reports positions back and
    /// makes the same footstep noise the player makes. Robots are built from primitives at runtime
    /// so the flat scene (binary, baked) never has to be touched.
    /// </summary>
    public sealed class RiBots : MonoBehaviour
    {
        private sealed class Bot
        {
            public int Id;
            public GameObject Root;
            public Transform Visual;
            public NavMeshAgent Agent;
            public AudioSource Voice;
            public bool Dead;
            public bool Hidden;
            public int Zone = -1;
            public BotMoveMode Mode = BotMoveMode.Walk;
            public float Stride;
            public Vector3 HideAnchor;
            public Vector3 HideReturn;
            public Vector3 LastPosition;
        }

        public RiGame game;

        /// <summary>Staging only: freeze every body where it stands (screenshot capture).</summary>
        public bool Frozen;

        readonly List<Bot> bots = new List<Bot>();
        readonly List<HideSpot> hideSpots = new List<HideSpot>();

        public int Count
        {
            get { return bots.Count; }
        }

        public int AliveCount
        {
            get
            {
                int alive = 0;
                for (int i = 0; i < bots.Count; i++)
                    if (!bots[i].Dead) ++alive;
                return alive;
            }
        }

        public int[] BotIds
        {
            get
            {
                int[] ids = new int[bots.Count];
                for (int i = 0; i < bots.Count; i++) ids[i] = bots[i].Id;
                return ids;
            }
        }

        // ---------------------------------------------------------------- lifecycle

        public void Spawn(int[] survivorIds)
        {
            Despawn();
            hideSpots.Clear();
            hideSpots.AddRange(FindObjectsByType<HideSpot>(FindObjectsSortMode.None));

            int safe = game != null && game.Flat != null ? game.Flat.SafeRoomZone : 0;
            Vector3 centre = ZoneVolume.Centre(safe, Vector3.zero);
            for (int i = 0; i < survivorIds.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / Mathf.Max(1, survivorIds.Length) + 0.6f;
                Vector3 spawn = centre + new Vector3(Mathf.Cos(angle) * 1.1f, 0f, Mathf.Sin(angle) * 0.9f);
                bots.Add(Build(survivorIds[i], i, spawn));
            }
            Debug.Log("[RIDEHLI] bots spawned=" + bots.Count);
        }

        public void Despawn()
        {
            for (int i = 0; i < bots.Count; i++)
            {
                if (bots[i].Root != null) Destroy(bots[i].Root);
            }
            bots.Clear();
        }

        private Bot Build(int survivorId, int index, Vector3 spawn)
        {
            var bot = new Bot();
            bot.Id = survivorId;
            bot.Root = new GameObject("Saathi_" + survivorId);
            bot.Root.transform.SetParent(transform, false);

            Vector3 onMesh = spawn;
            NavMeshHit hit;
            if (NavMesh.SamplePosition(spawn, out hit, 2.5f, NavMesh.AllAreas))
                onMesh = hit.position;
            bot.Root.transform.position = onMesh;
            bot.LastPosition = onMesh;

            bot.Agent = bot.Root.AddComponent<NavMeshAgent>();
            bot.Agent.radius = 0.27f;
            bot.Agent.height = 1.62f;
            bot.Agent.speed = 1.5f;
            bot.Agent.acceleration = 10f;
            bot.Agent.angularSpeed = 320f;
            bot.Agent.stoppingDistance = 0.15f;
            bot.Agent.autoBraking = true;
            bot.Agent.baseOffset = 0f;

            bot.Visual = BuildBody(bot.Root.transform, index).transform;
            bot.Voice = bot.Root.AddComponent<AudioSource>();
            bot.Voice.playOnAwake = false;
            bot.Voice.spatialBlend = 1f;
            bot.Voice.rolloffMode = AudioRolloffMode.Linear;
            bot.Voice.minDistance = 1.2f;
            bot.Voice.maxDistance = 12f;
            bot.Voice.dopplerLevel = 0f;
            bot.Voice.volume = 0.5f;
            return bot;
        }

        /// <summary>A simple, flat-shaded humanoid in the prop-kit palette, ~1.65 m tall.</summary>
        GameObject BuildBody(Transform root, int index)
        {
            Color[] kurtas =
            {
                new Color(0.42f, 0.16f, 0.12f), new Color(0.13f, 0.26f, 0.28f),
                new Color(0.45f, 0.33f, 0.12f), new Color(0.25f, 0.22f, 0.35f)
            };
            Color skin = new Color(0.52f, 0.36f, 0.25f);
            Color kurta = kurtas[index % kurtas.Length];

            var visual = new GameObject("Body");
            visual.transform.SetParent(root, false);

            Part(visual.transform, "Torso", PrimitiveType.Capsule, new Vector3(0f, 0.92f, 0f),
                new Vector3(0.38f, 0.43f, 0.26f), kurta);
            Part(visual.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.52f, 0.01f),
                new Vector3(0.23f, 0.25f, 0.23f), skin);
            Part(visual.transform, "Hair", PrimitiveType.Sphere, new Vector3(0f, 1.58f, -0.02f),
                new Vector3(0.235f, 0.16f, 0.235f), new Color(0.05f, 0.04f, 0.035f));
            // Arms and legs: enough silhouette to read as a person at torch distance.
            for (int side = -1; side <= 1; side += 2)
            {
                Part(visual.transform, side < 0 ? "ArmL" : "ArmR", PrimitiveType.Capsule,
                    new Vector3(0.20f * side, 1.00f, 0f), new Vector3(0.10f, 0.30f, 0.10f), skin)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, -14f * side);
                Part(visual.transform, side < 0 ? "LegL" : "LegR", PrimitiveType.Capsule,
                    new Vector3(0.095f * side, 0.36f, 0f), new Vector3(0.12f, 0.34f, 0.12f),
                    new Color(0.16f, 0.15f, 0.14f));
            }
            // A scarf, the one bit of costume the flat's people would actually wear at night.
            Part(visual.transform, "Dupatta", PrimitiveType.Cube, new Vector3(0f, 1.20f, -0.16f),
                new Vector3(0.42f, 0.5f, 0.03f), new Color(0.62f, 0.55f, 0.38f));
            return visual;
        }

        static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 localPosition,
            Vector3 localScale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            var collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = MaterialFor(color);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            return go;
        }

        static readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

        static Material MaterialFor(Color color)
        {
            Material material;
            if (materials.TryGetValue(color, out material) && material != null)
                return material;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader);
            material.color = color;
            material.SetFloat("_Smoothness", 0.12f);
            materials[color] = material;
            return material;
        }

        // ---------------------------------------------------------------- execution

        /// <summary>Execute one core decision. Navigation only: the core owns every rule.</summary>
        public void Execute(BotIntent intent)
        {
            Bot bot = Find(intent.SurvivorId);
            if (bot == null || bot.Dead || Frozen) return;
            bot.Mode = intent.Mode;

            switch (intent.Kind)
            {
                case BotIntentKind.MoveToZone:
                case BotIntentKind.ReturnToSafeRoom:
                    Unhide(bot);
                    WalkTo(bot, ZonePoint(intent.Zone, bot.Id));
                    break;
                case BotIntentKind.MoveToPoint:
                    // Standing still in the target room is the search dwell; stop and hold.
                    Stop(bot);
                    break;
                case BotIntentKind.FollowSurvivor:
                    Unhide(bot);
                    WalkTo(bot, FollowPoint(intent.TargetSurvivorId, bot));
                    break;
                case BotIntentKind.Hide:
                    HideAt(bot, intent.Zone, intent.SpotIndex);
                    break;
                case BotIntentKind.Unhide:
                    Unhide(bot);
                    break;
                case BotIntentKind.BroadcastRelay:
                    // The core already rang it; the BroadcastAccepted event presents the sound.
                    break;
            }
        }

        private Vector3 ZonePoint(int zone, int survivorId)
        {
            Vector3 centre = ZoneVolume.Centre(zone, transform.position);
            float angle = survivorId * 1.7f;
            Vector3 wanted = centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.55f;
            NavMeshHit hit;
            return NavMesh.SamplePosition(wanted, out hit, 2.2f, NavMesh.AllAreas) ? hit.position : centre;
        }

        private Vector3 FollowPoint(int targetSurvivorId, Bot follower)
        {
            if (game != null && game.Session != null)
            {
                Survivor target = game.Session.GetSurvivor(targetSurvivorId);
                if (target != null)
                {
                    Vector3 at = new Vector3(target.X, follower.Root.transform.position.y, target.Z);
                    return at - (at - follower.Root.transform.position).normalized * 1.1f;
                }
            }
            return follower.Root.transform.position;
        }

        private void WalkTo(Bot bot, Vector3 point)
        {
            if (bot.Agent == null || !bot.Agent.isOnNavMesh) return;
            bot.Agent.isStopped = false;
            bot.Agent.speed = bot.Mode == BotMoveMode.Sneak ? 0.85f : 1.5f;
            bot.Agent.SetDestination(point);
        }

        private void Stop(Bot bot)
        {
            if (bot.Agent != null && bot.Agent.isOnNavMesh)
            {
                bot.Agent.isStopped = true;
                bot.Agent.ResetPath();
            }
        }

        private void HideAt(Bot bot, int zone, int spotIndex)
        {
            List<HideSpot> inZone = new List<HideSpot>();
            for (int i = 0; i < hideSpots.Count; i++)
                if (hideSpots[i] != null && hideSpots[i].zoneId == zone)
                    inZone.Add(hideSpots[i]);
            if (inZone.Count == 0)
            {
                Stop(bot);
                return;
            }
            HideSpot spot = inZone[Mathf.Abs(spotIndex) % inZone.Count];
            if (bot.Hidden) return;

            bot.Hidden = true;
            bot.HideReturn = bot.Root.transform.position;
            bot.HideAnchor = spot.Anchor;
            if (bot.Agent != null) bot.Agent.enabled = false;
            bot.Root.transform.position = spot.Anchor - Vector3.up * 1.55f;
            bot.Root.transform.rotation = spot.transform.rotation;
        }

        private void Unhide(Bot bot)
        {
            if (!bot.Hidden) return;
            bot.Hidden = false;
            bot.Root.transform.position = bot.HideReturn;
            if (bot.Agent != null)
            {
                bot.Agent.enabled = true;
                if (bot.Agent.isOnNavMesh) bot.Agent.Warp(bot.HideReturn);
            }
        }

        // ---------------------------------------------------------------- every frame

        void Update()
        {
            if (game == null || game.Session == null) return;
            for (int i = 0; i < bots.Count; i++)
            {
                Bot bot = bots[i];
                Survivor survivor = game.Session.GetSurvivor(bot.Id);
                if (survivor != null && !survivor.Alive && !bot.Dead)
                    OnCaught(bot);

                if (bot.Dead || bot.Hidden) continue;

                Vector3 position = bot.Root.transform.position;
                float moved = Vector3.Distance(position, bot.LastPosition);
                bot.LastPosition = position;

                if (!Frozen && bot.Agent != null && bot.Agent.isOnNavMesh && bot.Agent.velocity.sqrMagnitude > 0.02f)
                {
                    bot.Stride += moved;
                    if (bot.Stride >= 0.62f)
                    {
                        bot.Stride = 0f;
                        float loudness = bot.Mode == BotMoveMode.Sneak ? 0.2f : 0.5f;
                        if (bot.Voice != null)
                        {
                            AudioClip[] set = bot.Mode == BotMoveMode.Sneak ? RiAudio.SneakSteps : RiAudio.WalkSteps;
                            if (set != null && set.Length > 0)
                            {
                                bot.Voice.clip = set[Random.Range(0, set.Length)];
                                bot.Voice.pitch = Random.Range(0.94f, 1.06f);
                                bot.Voice.volume = loudness < 0.3f ? 0.22f : 0.34f;
                                bot.Voice.Play();
                            }
                        }
                        if (game != null) game.BotStepped(bot.Id, loudness, position);
                    }
                }

                int zone = ZoneVolume.IdAt(position);
                if (zone < 0) zone = bot.Zone;
                bot.Zone = zone;
            }
        }

        private void OnCaught(Bot bot)
        {
            bot.Dead = true;
            if (bot.Agent != null) bot.Agent.enabled = false;
            if (bot.Visual != null)
            {
                bot.Visual.localRotation = Quaternion.Euler(-82f, 0f, 0f);
                bot.Visual.localPosition = new Vector3(0f, 0.05f, 0f);
            }
            RiAudio.PlayAt(RiAudio.Sting, bot.Root.transform.position, 0.5f, 14f);
            Debug.Log("[RIDEHLI] bot caught id=" + bot.Id + " zone=" + bot.Zone);
        }

        public void OnBotDead(int survivorId)
        {
            Bot bot = Find(survivorId);
            if (bot != null && !bot.Dead) OnCaught(bot);
        }

        // ---------------------------------------------------------------- reporting

        /// <summary>Push every body's state into the core; called by the authority at 20 Hz.</summary>
        public void ReportPositions(NightSession session)
        {
            if (session == null) return;
            for (int i = 0; i < bots.Count; i++)
            {
                Bot bot = bots[i];
                if (bot.Dead) continue;
                Vector3 position = bot.Root.transform.position;
                int zone = bot.Hidden ? bot.Zone : ZoneVolume.IdAt(position);
                if (zone < 0) zone = bot.Zone;
                if (zone < 0) continue;
                bot.Zone = zone;
                session.MoveSurvivor(bot.Id, zone, position.x, position.z, bot.Hidden);
            }
        }

        public float DistanceTo(int survivorId)
        {
            Bot bot = Find(survivorId);
            if (bot == null || bot.Dead || bot.Root == null) return -1f;
            if (game == null || game.Entity == null) return -1f;
            return Vector3.Distance(game.Entity.transform.position, bot.Root.transform.position);
        }

        /// <summary>Smoke-test staging: put a body somewhere and hold it there.</summary>
        public void TeleportTo(int survivorId, Vector3 position)
        {
            Bot bot = Find(survivorId);
            if (bot == null || bot.Dead || bot.Root == null) return;
            if (game != null && game.Session != null)
            {
                Survivor survivor = game.Session.GetSurvivor(survivorId);
                if (survivor != null && !survivor.Alive) return;
            }
            Unhide(bot);
            Vector3 wanted = position;
            NavMeshHit hit;
            if (NavMesh.SamplePosition(position, out hit, 2f, NavMesh.AllAreas))
                wanted = hit.position;
            if (bot.Agent != null)
            {
                bot.Agent.enabled = true;
                if (bot.Agent.isOnNavMesh) bot.Agent.Warp(wanted);
                else bot.Root.transform.position = wanted;
                bot.Agent.isStopped = true;
                bot.Agent.ResetPath();
            }
            else bot.Root.transform.position = wanted;
            bot.LastPosition = bot.Root.transform.position;
            bot.Zone = ZoneVolume.IdAt(bot.Root.transform.position);
        }

        public Vector3 PositionOf(int survivorId)
        {
            Bot bot = Find(survivorId);
            return bot != null && bot.Root != null ? bot.Root.transform.position : Vector3.zero;
        }

        public bool IsHidden(int survivorId)
        {
            Bot bot = Find(survivorId);
            return bot != null && bot.Hidden;
        }

        /// <summary>A new night starts in the safe room; walk the bodies there too.</summary>
        public void WarpAllToSafeRoom()
        {
            int safe = game != null && game.Flat != null ? game.Flat.SafeRoomZone : 0;
            Vector3 centre = ZoneVolume.Centre(safe, transform.position);
            for (int i = 0; i < bots.Count; i++)
            {
                Bot bot = bots[i];
                if (bot.Dead) continue;
                Unhide(bot);
                Vector3 wanted = centre + new Vector3(0.9f * Mathf.Cos(i * 2.1f), 0f, 0.9f * Mathf.Sin(i * 2.1f));
                if (bot.Agent != null && bot.Agent.isOnNavMesh) bot.Agent.Warp(wanted);
                else bot.Root.transform.position = wanted;
                bot.LastPosition = bot.Root.transform.position;
            }
        }

        private Bot Find(int survivorId)
        {
            for (int i = 0; i < bots.Count; i++)
                if (bots[i].Id == survivorId) return bots[i];
            return null;
        }
    }
}
