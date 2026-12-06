using System;

namespace Ridehli.Core
{
    /// <summary>
    /// The night's evidence item as the host knows it: which room hides it, who found it and who is
    /// carrying it. This is the one secret the bots must never read, so it is kept in its own small
    /// object and never copied into a bot view. Finding it is always a search that finished in the
    /// room, never a lookup of the answer.
    /// </summary>
    public sealed class EvidenceState
    {
        private int zone = -1;
        private int carrierId = -1;
        private bool found;
        private bool delivered;

        /// <summary>Room hiding the item this night, or -1 when the host has not placed it.</summary>
        public int Zone
        {
            get { return zone; }
        }

        public bool HasZone
        {
            get { return zone >= 0; }
        }

        /// <summary>True once a living survivor has picked the item up.</summary>
        public bool Found
        {
            get { return found; }
        }

        /// <summary>True once the item reached the computer in the safe room.</summary>
        public bool Delivered
        {
            get { return delivered; }
        }

        /// <summary>Survivor carrying the item, or -1.</summary>
        public int CarrierId
        {
            get { return carrierId; }
        }

        public bool IsCarried
        {
            get { return carrierId >= 0; }
        }

        /// <summary>Host places the item for the night. Only the authority may call this.</summary>
        public void SetZone(int zoneId)
        {
            if (zoneId < 0)
                throw new ArgumentOutOfRangeException("zoneId", "A placed item needs a real room.");
            if (found)
                throw new InvalidOperationException("The item has already been found this night.");
            zone = zoneId;
        }

        /// <summary>
        /// A search finished in <paramref name="survivorZone"/>. True when that was the item's room,
        /// which makes this survivor the carrier. A search anywhere else always returns false.
        /// </summary>
        public bool TryFind(int survivorId, int survivorZone)
        {
            if (survivorId < 0)
                throw new ArgumentOutOfRangeException("survivorId");
            if (found || !HasZone || survivorZone != zone)
                return false;
            found = true;
            carrierId = survivorId;
            return true;
        }

        /// <summary>The carrier reached the computer; the item is no longer in anybody's hands.</summary>
        public void MarkDelivered()
        {
            if (!found)
                return;
            delivered = true;
            carrierId = -1;
        }

        /// <summary>New night, new hiding place: nothing is known and nothing has been found.</summary>
        public void ResetForNight()
        {
            zone = -1;
            carrierId = -1;
            found = false;
            delivered = false;
        }
    }
}
