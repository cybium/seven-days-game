using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Ridehli.Core
{
    /// <summary>Everything the simulation tells the presentation and network layers about.</summary>
    public enum GameEventKind
    {
        PhaseChanged,
        SoundHeard,
        EntityStateChanged,
        PlayerCaught,
        BroadcastAccepted,
        ClueCaption,
        NightResult,
        RunResult
    }

    /// <summary>
    /// One typed notification. Fields that do not apply carry neutral defaults (-1 / 0 / null)
    /// so the struct stays cheap to pass around and easy to log.
    /// </summary>
    public struct GameEvent
    {
        public readonly GameEventKind Kind;
        public readonly int Night;
        public readonly NightPhase Phase;
        public readonly EntityState EntityState;
        public readonly int Zone;
        public readonly int PlayerId;
        public readonly float Value;
        public readonly bool Flag;
        public readonly string Text;
        public readonly string Detail;

        private GameEvent(
            GameEventKind kind, int night, NightPhase phase, EntityState entityState,
            int zone, int playerId, float value, bool flag, string text, string detail)
        {
            Kind = kind;
            Night = night;
            Phase = phase;
            EntityState = entityState;
            Zone = zone;
            PlayerId = playerId;
            Value = value;
            Flag = flag;
            Text = text;
            Detail = detail;
        }

        public static GameEvent PhaseChanged(int night, NightPhase phase)
        {
            return new GameEvent(GameEventKind.PhaseChanged, night, phase, EntityState.Dormant, -1, -1, 0f, false, null, null);
        }

        /// <summary>Value carries the perceived level; Zone is where the noise came from.</summary>
        public static GameEvent SoundHeard(int night, int zone, float perceivedLevel, string sourceId)
        {
            return new GameEvent(GameEventKind.SoundHeard, night, NightPhase.Briefing, EntityState.Dormant, zone, -1, perceivedLevel, true, sourceId, null);
        }

        public static GameEvent EntityStateChanged(int night, int zone, EntityState state)
        {
            return new GameEvent(GameEventKind.EntityStateChanged, night, NightPhase.Briefing, state, zone, -1, 0f, false, null, null);
        }

        public static GameEvent PlayerCaught(int night, int playerId, int zone)
        {
            return new GameEvent(GameEventKind.PlayerCaught, night, NightPhase.Briefing, EntityState.Dormant, zone, playerId, 0f, true, null, null);
        }

        /// <summary>Flag is true for a Loud broadcast, false for Soft. Zone is the relay's room.</summary>
        public static GameEvent BroadcastAccepted(int night, int playerId, int relayIndex, int zone, bool loud)
        {
            return new GameEvent(GameEventKind.BroadcastAccepted, night, NightPhase.Briefing, EntityState.Dormant, zone, playerId, (float)relayIndex, loud, null, null);
        }

        /// <summary>Text is Hinglish, Detail is English, both for living survivors only.</summary>
        public static GameEvent ClueCaption(int night, int playerId, string hinglish, string english)
        {
            return new GameEvent(GameEventKind.ClueCaption, night, NightPhase.Briefing, EntityState.Dormant, -1, playerId, 0f, true, hinglish, english);
        }

        /// <summary>Flag is true when the night was cleared with the correct answer.</summary>
        public static GameEvent NightResult(int night, bool cleared)
        {
            return new GameEvent(GameEventKind.NightResult, night, cleared ? NightPhase.NightCleared : NightPhase.NightEnded, EntityState.Dormant, -1, -1, 0f, cleared, null, null);
        }

        /// <summary>Flag is true when the run was won.</summary>
        public static GameEvent RunResult(bool won)
        {
            return new GameEvent(GameEventKind.RunResult, 0, NightPhase.NightEnded, EntityState.Dormant, -1, -1, 0f, won, null, null);
        }

        public override string ToString()
        {
            StringBuilder text = new StringBuilder();
            text.Append(Kind.ToString());
            text.Append(" night=");
            text.Append(Night.ToString(CultureInfo.InvariantCulture));
            text.Append(" phase=");
            text.Append(Phase.ToString());
            text.Append(" es=");
            text.Append(EntityState.ToString());
            text.Append(" zone=");
            text.Append(Zone.ToString(CultureInfo.InvariantCulture));
            text.Append(" player=");
            text.Append(PlayerId.ToString(CultureInfo.InvariantCulture));
            text.Append(" value=");
            text.Append(Value.ToString("0.000", CultureInfo.InvariantCulture));
            text.Append(" flag=");
            text.Append(Flag ? "1" : "0");
            text.Append(" text=");
            text.Append(Text == null ? "-" : Text);
            text.Append(" detail=");
            text.Append(Detail == null ? "-" : Detail);
            return text.ToString();
        }
    }

    /// <summary>Host-owned outbound event buffer, drained by the Unity/network layer each frame.</summary>
    public sealed class GameEventQueue
    {
        private readonly Queue<GameEvent> items = new Queue<GameEvent>();

        public int Count
        {
            get { return items.Count; }
        }

        public void Enqueue(GameEvent item)
        {
            items.Enqueue(item);
        }

        public GameEvent Peek()
        {
            return items.Peek();
        }

        public GameEvent Dequeue()
        {
            return items.Dequeue();
        }

        public void Clear()
        {
            items.Clear();
        }

        /// <summary>Remove and return everything currently queued, oldest first.</summary>
        public GameEvent[] Drain()
        {
            GameEvent[] all = items.ToArray();
            items.Clear();
            return all;
        }
    }
}
