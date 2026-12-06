using System;
using System.Collections.Generic;

namespace Ridehli.Core
{
    /// <summary>
    /// The room's seating plan: one <see cref="Seat"/> per survivor, in join order. Survivors are
    /// added once, before the run; the table then only swaps controllers. A seat's survivor id is
    /// immutable, which is what keeps a mid-night human-to-bot handover invisible to everyone else.
    /// </summary>
    public sealed class SeatTable
    {
        private readonly List<Seat> seats = new List<Seat>();

        public int Count
        {
            get { return seats.Count; }
        }

        /// <summary>Open a seat for a survivor and return it. Seat ids are assigned in order.</summary>
        public Seat Add(int survivorId)
        {
            if (survivorId < 0)
                throw new ArgumentOutOfRangeException("survivorId");
            if (Find(survivorId) != null)
                throw new ArgumentException("Survivor " + survivorId + " already has a seat.", "survivorId");
            Seat seat = new Seat(seats.Count, survivorId);
            seats.Add(seat);
            return seat;
        }

        public Seat GetSeat(int seatId)
        {
            if (seatId < 0 || seatId >= seats.Count)
                throw new ArgumentOutOfRangeException("seatId", "Unknown seat " + seatId + ".");
            return seats[seatId];
        }

        /// <summary>The seat bound to a survivor, or null when that survivor joined elsewhere.</summary>
        public Seat Find(int survivorId)
        {
            for (int i = 0; i < seats.Count; ++i)
            {
                if (seats[i].SurvivorId == survivorId)
                    return seats[i];
            }
            return null;
        }

        /// <summary>Switch a survivor's seat to a person or a bot. Returns the seat.</summary>
        public Seat SetController(int survivorId, SeatController controller)
        {
            Seat seat = Require(survivorId);
            seat.SetController(controller);
            return seat;
        }

        /// <summary>Mark whether the person on this seat is still connected. Bots stay connected.</summary>
        public Seat SetConnected(int survivorId, bool connected)
        {
            Seat seat = Require(survivorId);
            seat.SetConnected(connected);
            return seat;
        }

        public Seat[] All
        {
            get { return seats.ToArray(); }
        }

        public int BotCount
        {
            get
            {
                int bots = 0;
                for (int i = 0; i < seats.Count; ++i)
                {
                    if (seats[i].IsBot)
                        ++bots;
                }
                return bots;
            }
        }

        public int HumanCount
        {
            get { return seats.Count - BotCount; }
        }

        /// <summary>Survivor ids currently driven by a bot, in seat order.</summary>
        public int[] BotSurvivorIds
        {
            get
            {
                List<int> ids = new List<int>();
                for (int i = 0; i < seats.Count; ++i)
                {
                    if (seats[i].IsBot)
                        ids.Add(seats[i].SurvivorId);
                }
                return ids.ToArray();
            }
        }

        private Seat Require(int survivorId)
        {
            Seat seat = Find(survivorId);
            if (seat == null)
                throw new ArgumentException("Survivor " + survivorId + " has no seat.", "survivorId");
            return seat;
        }
    }
}
