using System.Globalization;
using System.Text;

namespace Ridehli.Core
{
    /// <summary>
    /// One bot's decision for a single tick: a room to walk to, a point to stand on, a hiding spot,
    /// a teammate to follow, or a relay knock. The core only decides, Unity moves the body and
    /// reports the result back. A bot never sees the survivor's answer, only its allowed view.
    /// </summary>
    public struct BotIntent
    {
        /// <summary>No opinion this tick. Not enqueued by the session.</summary>
        public static readonly BotIntent None = new BotIntent();

        public readonly BotIntentKind Kind;
        public readonly int SurvivorId;

        /// <summary>Room the action belongs to (destination, hiding room, relay room or own room).</summary>
        public readonly int Zone;

        public readonly float X;
        public readonly float Z;

        /// <summary>Living teammate to follow; -1 otherwise.</summary>
        public readonly int TargetSurvivorId;

        /// <summary>Hiding spot index inside <see cref="Zone"/>; -1 when not hiding.</summary>
        public readonly int SpotIndex;

        /// <summary>Dead Line relay index; -1 when not a broadcast.</summary>
        public readonly int RelayIndex;

        /// <summary>True when the relay knock should be loud enough to cross one wall.</summary>
        public readonly bool Loud;

        public readonly BotMoveMode Mode;

        private BotIntent(
            BotIntentKind kind, int survivorId, int zone, float x, float z,
            int targetSurvivorId, int spotIndex, int relayIndex, bool loud, BotMoveMode mode)
        {
            Kind = kind;
            SurvivorId = survivorId;
            Zone = zone;
            X = x;
            Z = z;
            TargetSurvivorId = targetSurvivorId;
            SpotIndex = spotIndex;
            RelayIndex = relayIndex;
            Loud = loud;
            Mode = mode;
        }

        public bool HasIntent
        {
            get { return Kind != BotIntentKind.None; }
        }

        public static BotIntent MoveToZone(int survivorId, int zone, BotMoveMode mode)
        {
            return new BotIntent(BotIntentKind.MoveToZone, survivorId, zone, 0f, 0f, -1, -1, -1, false, mode);
        }

        public static BotIntent MoveToPoint(int survivorId, int zone, float x, float z, BotMoveMode mode)
        {
            return new BotIntent(BotIntentKind.MoveToPoint, survivorId, zone, x, z, -1, -1, -1, false, mode);
        }

        public static BotIntent Hide(int survivorId, int zone, int spotIndex, BotMoveMode mode)
        {
            return new BotIntent(BotIntentKind.Hide, survivorId, zone, 0f, 0f, -1, spotIndex, -1, false, mode);
        }

        public static BotIntent Unhide(int survivorId, int zone)
        {
            return new BotIntent(BotIntentKind.Unhide, survivorId, zone, 0f, 0f, -1, -1, -1, false, BotMoveMode.Walk);
        }

        public static BotIntent ReturnToSafeRoom(int survivorId, int safeZone, BotMoveMode mode)
        {
            return new BotIntent(BotIntentKind.ReturnToSafeRoom, survivorId, safeZone, 0f, 0f, -1, -1, -1, false, mode);
        }

        public static BotIntent FollowSurvivor(int survivorId, int targetSurvivorId, int targetZone, BotMoveMode mode)
        {
            return new BotIntent(BotIntentKind.FollowSurvivor, survivorId, targetZone, 0f, 0f, targetSurvivorId, -1, -1, false, mode);
        }

        public static BotIntent BroadcastRelay(int survivorId, int relayIndex, bool loud)
        {
            return new BotIntent(BotIntentKind.BroadcastRelay, survivorId, -1, 0f, 0f, -1, -1, relayIndex, loud, BotMoveMode.Walk);
        }

        public override string ToString()
        {
            StringBuilder text = new StringBuilder();
            text.Append("bot s=");
            text.Append(SurvivorId.ToString(CultureInfo.InvariantCulture));
            text.Append(' ');
            text.Append(Kind.ToString());
            if (Kind == BotIntentKind.None)
                return text.ToString();

            text.Append(" zone=");
            text.Append(Zone.ToString(CultureInfo.InvariantCulture));
            switch (Kind)
            {
                case BotIntentKind.MoveToPoint:
                    text.Append(" at=");
                    text.Append(X.ToString("0.00", CultureInfo.InvariantCulture));
                    text.Append(',');
                    text.Append(Z.ToString("0.00", CultureInfo.InvariantCulture));
                    break;
                case BotIntentKind.Hide:
                    text.Append(" spot=");
                    text.Append(SpotIndex.ToString(CultureInfo.InvariantCulture));
                    break;
                case BotIntentKind.FollowSurvivor:
                    text.Append(" follow=");
                    text.Append(TargetSurvivorId.ToString(CultureInfo.InvariantCulture));
                    break;
                case BotIntentKind.BroadcastRelay:
                    text.Append(" relay=");
                    text.Append(RelayIndex.ToString(CultureInfo.InvariantCulture));
                    text.Append(Loud ? " loud" : " soft");
                    return text.ToString();
            }
            text.Append(" mode=");
            text.Append(Mode.ToString());
            return text.ToString();
        }
    }
}
