using System;

namespace Ridehli.Core
{
    /// <summary>
    /// The dead bot's brain. It reads a <see cref="DeadView"/> (never the session), so it is limited
    /// to exactly what a dead person's screen shows: whose turn it is on the line, the shared
    /// cooldown, whether tonight's clue is still unspent, how many living survivors stand in each
    /// room and the room where the entity last heard something. The first knock of the night carries
    /// the clue into the room where the team is; every later knock is a lure that lands as far from
    /// the team as possible while the entity is sniffing around one of them.
    /// </summary>
    public sealed class DeadBotPolicy
    {
        /// <summary>Same room or one wall: the entity is close enough to be pulled away.</summary>
        public const float NearAllyAttenuation = Flat.EdgeAttenuation + 0.05f;

        private readonly int survivorId;
        private readonly SeededRandom random;

        public DeadBotPolicy(int survivorId, int seed)
        {
            if (survivorId < 0)
                throw new ArgumentOutOfRangeException("survivorId");
            this.survivorId = survivorId;
            random = new SeededRandom(seed);
        }

        public int SurvivorId
        {
            get { return survivorId; }
        }

        public BotIntent Tick(DeadView view, Flat floor, float dt)
        {
            if (floor == null)
                throw new ArgumentNullException("floor");
            if (view.ActiveDeadPlayerId != survivorId)
                return BotIntent.None;
            if (view.CooldownLeft > 0f)
                return BotIntent.None;
            if (!Hunting(view.Phase))
                return BotIntent.None;
            if (view.RelayZones.Length == 0)
                return BotIntent.None;
            if (TotalAllies(view) == 0)
                return BotIntent.None;

            // Tonight's clue is spent by whichever knock comes first, and the Dead Line hands it to
            // the living only if somebody is near enough to hear it: reserve the first knock for it.
            if (!view.ClueDelivered)
            {
                bool reaches;
                int relay = NearestToAllies(view, floor, out reaches);
                return BotIntent.BroadcastRelay(survivorId, relay, !reaches);
            }

            // The clue is gone, so the line is only worth using as a lure: the entity is next door
            // to a teammate, so knock loudly where nobody stands.
            if (EntityNearAlly(view, floor))
                return BotIntent.BroadcastRelay(survivorId, FarthestFromAllies(view, floor), true);

            return BotIntent.None;
        }

        private static bool Hunting(NightPhase phase)
        {
            return phase == NightPhase.PowerCut ||
                   phase == NightPhase.Answering ||
                   phase == NightPhase.PenaltyHunt;
        }

        private static int TotalAllies(DeadView view)
        {
            int total = 0;
            for (int i = 0; i < view.ZoneAllyCounts.Length; ++i)
                total += view.ZoneAllyCounts[i];
            return total;
        }

        /// <summary>True when the entity's last cue came from an ally's room or the wall next to it.</summary>
        public static bool EntityNearAlly(DeadView view, Flat floor)
        {
            if (view.LastHeardZone < 0)
                return false;
            for (int zone = 0; zone < view.ZoneAllyCounts.Length; ++zone)
            {
                if (view.ZoneAllyCounts[zone] <= 0)
                    continue;
                if (zone == view.LastHeardZone)
                    return true;
                if (floor.PathAttenuation(view.LastHeardZone, zone) <= NearAllyAttenuation)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// The relay closest to the team. <paramref name="allyInRoom"/> is true when a teammate
        /// stands in that relay's own room, which is the only way a Soft knock reaches them.
        /// </summary>
        private int NearestToAllies(DeadView view, Flat floor, out bool allyInRoom)
        {
            int best = 0;
            float bestScore = float.NegativeInfinity;
            allyInRoom = false;
            for (int i = 0; i < view.RelayZones.Length; ++i)
            {
                int zone = view.RelayZones[i];
                bool inside = view.AlliesIn(zone) > 0;
                float gap = MinAttenuationToAllies(view, floor, zone);
                float score = (inside ? 1000f : 0f) - gap + 0.1f * random.NextUnit();
                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                    allyInRoom = inside;
                }
            }
            return best;
        }

        /// <summary>The relay nobody is standing near, so a loud knock pulls the entity away from the team.</summary>
        private int FarthestFromAllies(DeadView view, Flat floor)
        {
            int best = 0;
            float bestGap = float.NegativeInfinity;
            for (int i = 0; i < view.RelayZones.Length; ++i)
            {
                float gap = MinAttenuationToAllies(view, floor, view.RelayZones[i]);
                if (gap == float.PositiveInfinity)
                    gap = 100f;
                gap += 0.1f * random.NextUnit();
                if (gap > bestGap)
                {
                    bestGap = gap;
                    best = i;
                }
            }
            return best;
        }

        private static float MinAttenuationToAllies(DeadView view, Flat floor, int zone)
        {
            float best = float.PositiveInfinity;
            for (int other = 0; other < view.ZoneAllyCounts.Length; ++other)
            {
                if (view.ZoneAllyCounts[other] <= 0)
                    continue;
                float path = floor.PathAttenuation(zone, other);
                if (path < best)
                    best = path;
            }
            return best;
        }
    }
}
