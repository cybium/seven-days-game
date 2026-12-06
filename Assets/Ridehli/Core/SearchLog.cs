using System;
using System.Collections.Generic;

namespace Ridehli.Core
{
    /// <summary>
    /// The team's shared search memory: which rooms have been swept, and how long each survivor has
    /// been standing still in a room. A room counts as searched once somebody has held position in
    /// it for <see cref="DwellSeconds"/>; only then can the host ask whether the item was there.
    /// </summary>
    public sealed class SearchLog
    {
        /// <summary>Seconds a survivor must hold position in a room before it is swept.</summary>
        public const float DwellSeconds = 2.5f;

        private bool[] searched = new bool[0];
        private readonly Dictionary<int, float[]> dwell = new Dictionary<int, float[]>();

        public int ZoneCount
        {
            get { return searched.Length; }
        }

        /// <summary>Forget everything for a new night.</summary>
        public void Reset(int zoneCount)
        {
            if (zoneCount < 0)
                throw new ArgumentOutOfRangeException("zoneCount");
            searched = new bool[zoneCount];
            dwell.Clear();
        }

        public bool IsSearched(int zone)
        {
            if (zone < 0 || zone >= searched.Length)
                return false;
            return searched[zone];
        }

        public int SearchedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < searched.Length; ++i)
                {
                    if (searched[i])
                        ++count;
                }
                return count;
            }
        }

        public void MarkSearched(int zone)
        {
            if (zone < 0 || zone >= searched.Length)
                throw new ArgumentOutOfRangeException("zone");
            searched[zone] = true;
        }

        /// <summary>
        /// Add dwell time for a survivor standing in a room. Returns true exactly once, on the tick
        /// the room becomes searched. A partial search in another room is kept, never shared.
        /// </summary>
        public bool Advance(int survivorId, int zone, float dt)
        {
            if (survivorId < 0)
                throw new ArgumentOutOfRangeException("survivorId");
            if (zone < 0 || zone >= searched.Length)
                throw new ArgumentOutOfRangeException("zone");
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
                return false;
            if (searched[zone])
                return false;

            float[] perZone = Slot(survivorId);
            if (perZone[zone] >= DwellSeconds)
                return false;
            perZone[zone] += dt;
            if (perZone[zone] < DwellSeconds)
                return false;

            perZone[zone] = DwellSeconds;
            searched[zone] = true;
            return true;
        }

        /// <summary>Seconds this survivor has held position in a room so far.</summary>
        public float ProgressOf(int survivorId, int zone)
        {
            if (survivorId < 0 || zone < 0 || zone >= searched.Length)
                return 0f;
            float[] perZone;
            if (!dwell.TryGetValue(survivorId, out perZone))
                return 0f;
            return perZone[zone];
        }

        /// <summary>Copy for a bot view; the array is cloned so a view can never edit the log.</summary>
        public bool[] ToArray()
        {
            return (bool[])searched.Clone();
        }

        private float[] Slot(int survivorId)
        {
            float[] perZone;
            if (!dwell.TryGetValue(survivorId, out perZone))
            {
                perZone = new float[searched.Length];
                dwell.Add(survivorId, perZone);
            }
            return perZone;
        }
    }
}
