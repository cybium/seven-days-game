using System;

namespace Ridehli.Core
{
    /// <summary>
    /// Everything a living bot is allowed to know: its own body, the team's rooms, what the team has
    /// already searched, the floor plan, and the last cue it personally heard. It deliberately has
    /// no field for the evidence item's room, the answer, or the entity's live position, so a bot
    /// policy cannot tell the difference between "the item is here" and "the item is elsewhere".
    /// </summary>
    public struct LivingBotView
    {
        public readonly int SurvivorId;

        /// <summary>Room the body stands in, or -1 before the first placement.</summary>
        public readonly int Zone;

        public readonly float X;
        public readonly float Z;
        public readonly bool Hidden;

        public readonly NightPhase Phase;

        /// <summary>Seconds left in the current phase.</summary>
        public readonly float TimeLeft;

        public readonly int SafeRoomZone;

        /// <summary>Living teammates' survivor ids, parallel to <see cref="TeammateZones"/>.</summary>
        public readonly int[] TeammateIds;

        /// <summary>Living teammates' rooms, parallel to <see cref="TeammateIds"/>.</summary>
        public readonly int[] TeammateZones;

        /// <summary>Rooms the team has already searched this night, indexed by zone id.</summary>
        public readonly bool[] SearchedZones;

        /// <summary>Room the bot itself heard a cue from, or -1 when it heard nothing.</summary>
        public readonly int HeardZone;

        /// <summary>Seconds since that cue. Large when nothing has been heard.</summary>
        public readonly float HeardSecondsAgo;

        /// <summary>True once anybody on the team has picked the item up.</summary>
        public readonly bool EvidenceFound;

        /// <summary>Survivor carrying the item, or -1. Humans can see this too.</summary>
        public readonly int EvidenceCarrierId;

        /// <summary>Public floor plan: geometry, doors and hiding spots only.</summary>
        public readonly Flat Floor;

        public LivingBotView(
            int survivorId, int zone, float x, float z, bool hidden,
            NightPhase phase, float timeLeft, int safeRoomZone,
            int[] teammateIds, int[] teammateZones, bool[] searchedZones,
            int heardZone, float heardSecondsAgo,
            bool evidenceFound, int evidenceCarrierId, Flat floor)
        {
            if (teammateIds == null)
                throw new ArgumentNullException("teammateIds");
            if (teammateZones == null)
                throw new ArgumentNullException("teammateZones");
            if (teammateIds.Length != teammateZones.Length)
                throw new ArgumentException("Teammate ids and rooms must line up.");
            if (searchedZones == null)
                throw new ArgumentNullException("searchedZones");
            if (floor == null)
                throw new ArgumentNullException("floor");

            SurvivorId = survivorId;
            Zone = zone;
            X = x;
            Z = z;
            Hidden = hidden;
            Phase = phase;
            TimeLeft = timeLeft;
            SafeRoomZone = safeRoomZone;
            TeammateIds = (int[])teammateIds.Clone();
            TeammateZones = (int[])teammateZones.Clone();
            SearchedZones = (bool[])searchedZones.Clone();
            HeardZone = heardZone;
            HeardSecondsAgo = heardSecondsAgo;
            EvidenceFound = evidenceFound;
            EvidenceCarrierId = evidenceCarrierId;
            Floor = floor;
        }

        public int TeammateCount
        {
            get { return TeammateZones.Length; }
        }

        /// <summary>How many living teammates stand in a room.</summary>
        public int TeammatesIn(int zone)
        {
            int count = 0;
            for (int i = 0; i < TeammateZones.Length; ++i)
            {
                if (TeammateZones[i] == zone)
                    ++count;
            }
            return count;
        }

        public bool IsSearched(int zone)
        {
            if (zone < 0 || zone >= SearchedZones.Length)
                return false;
            return SearchedZones[zone];
        }
    }
}
