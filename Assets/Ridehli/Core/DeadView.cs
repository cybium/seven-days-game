using System;

namespace Ridehli.Core
{
    /// <summary>
    /// Everything a dead survivor is allowed to know: the floor plan (from the session's Flat),
    /// the relay cooldown and whose turn it is, how many living allies stand in each room, and
    /// the room where the entity last heard something. Never its live position.
    /// </summary>
    public struct DeadView
    {
        public readonly int Night;
        public readonly NightPhase Phase;

        /// <summary>Seconds until the shared relay cooldown expires.</summary>
        public readonly float CooldownLeft;

        /// <summary>Seconds before control auto-passes to the next dead survivor.</summary>
        public readonly float InactivityLeft;

        /// <summary>Id of the dead survivor holding the line, or -1.</summary>
        public readonly int ActiveDeadPlayerId;

        /// <summary>True once this night's single clue-carrying broadcast has been spent.</summary>
        public readonly bool ClueDelivered;

        /// <summary>Room where the entity last heard any sound, or -1.</summary>
        public readonly int LastHeardZone;

        /// <summary>Room id of each relay, in relay order.</summary>
        public readonly int[] RelayZones;

        /// <summary>Living survivors per room, indexed by zone id.</summary>
        public readonly int[] ZoneAllyCounts;

        /// <summary>Ids of every dead survivor, in rotation order.</summary>
        public readonly int[] DeadPlayerIds;

        public DeadView(
            int night, NightPhase phase, float cooldownLeft, float inactivityLeft,
            int activeDeadPlayerId, bool clueDelivered, int lastHeardZone,
            int[] relayZones, int[] zoneAllyCounts, int[] deadPlayerIds)
        {
            if (relayZones == null)
                throw new ArgumentNullException("relayZones");
            if (zoneAllyCounts == null)
                throw new ArgumentNullException("zoneAllyCounts");
            if (deadPlayerIds == null)
                throw new ArgumentNullException("deadPlayerIds");

            Night = night;
            Phase = phase;
            CooldownLeft = cooldownLeft;
            InactivityLeft = inactivityLeft;
            ActiveDeadPlayerId = activeDeadPlayerId;
            ClueDelivered = clueDelivered;
            LastHeardZone = lastHeardZone;
            RelayZones = (int[])relayZones.Clone();
            ZoneAllyCounts = (int[])zoneAllyCounts.Clone();
            DeadPlayerIds = (int[])deadPlayerIds.Clone();
        }

        /// <summary>Convenience: how many living survivors stand in a room.</summary>
        public int AlliesIn(int zone)
        {
            if (zone < 0 || zone >= ZoneAllyCounts.Length)
                return 0;
            return ZoneAllyCounts[zone];
        }
    }
}
