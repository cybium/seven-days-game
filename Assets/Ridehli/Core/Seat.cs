using System;

namespace Ridehli.Core
{
    /// <summary>
    /// One fixed chair for the whole run. A seat owns the survivor id it was opened with; only the
    /// controller may change while the night is running, so a person who drops can hand over to a
    /// bot (or take the chair back) without changing who is alive or where that survivor stands.
    /// Life state and position live on <see cref="Survivor"/>, never here.
    /// </summary>
    public sealed class Seat
    {
        public Seat(int seatId, int survivorId)
        {
            if (seatId < 0)
                throw new ArgumentOutOfRangeException("seatId");
            if (survivorId < 0)
                throw new ArgumentOutOfRangeException("survivorId");
            SeatId = seatId;
            SurvivorId = survivorId;
            Controller = SeatController.Human;
            Connected = true;
        }

        public int SeatId { get; private set; }

        /// <summary>The survivor this seat is bound to. Fixed for the run.</summary>
        public int SurvivorId { get; private set; }

        public SeatController Controller { get; private set; }

        /// <summary>False when the person on this seat has dropped; the host may hand it to a bot.</summary>
        public bool Connected { get; private set; }

        public bool IsBot
        {
            get { return Controller == SeatController.Bot; }
        }

        /// <summary>Hand the chair to a person or a bot. The survivor id and its fate do not change.</summary>
        public void SetController(SeatController controller)
        {
            if (controller != SeatController.Human && controller != SeatController.Bot)
                throw new ArgumentOutOfRangeException("controller");
            Controller = controller;
        }

        public void SetConnected(bool connected)
        {
            Connected = connected;
        }

        public override string ToString()
        {
            return "seat " + SeatId + " -> survivor " + SurvivorId + " (" + Controller +
                   (Connected ? ", connected)" : ", dropped)");
        }
    }
}
