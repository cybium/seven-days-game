using System;

namespace Ridehli.Core
{
    /// <summary>
    /// Host-authoritative clock and phase rules for a single night. It owns no presentation,
    /// no transport and no player state beyond the answer outcome.
    /// </summary>
    public sealed class NightDirector
    {
        public const float DefaultBriefingSeconds = 20f;
        public const float DefaultPowerCutSeconds = 150f;
        public const float DefaultAnswerSeconds = 25f;
        public const float DefaultWarningSeconds = 3f;
        public const float DefaultPenaltySeconds = 25f;
        public const float DefaultClearedSeconds = 4f;

        private readonly GameEventQueue events;
        private readonly float briefingSeconds;
        private readonly float powerCutSeconds;
        private readonly float answerSeconds;
        private readonly float warningSeconds;
        private readonly float penaltySeconds;
        private readonly float clearedSeconds;

        public NightDirector(GameEventQueue events)
            : this(events, DefaultBriefingSeconds, DefaultPowerCutSeconds, DefaultAnswerSeconds,
                   DefaultWarningSeconds, DefaultPenaltySeconds, DefaultClearedSeconds)
        {
        }

        public NightDirector(
            GameEventQueue events, float briefingSeconds, float powerCutSeconds, float answerSeconds,
            float warningSeconds, float penaltySeconds, float clearedSeconds)
        {
            if (events == null)
                throw new ArgumentNullException("events");
            this.events = events;
            this.briefingSeconds = Positive(briefingSeconds, "briefingSeconds");
            this.powerCutSeconds = Positive(powerCutSeconds, "powerCutSeconds");
            this.answerSeconds = Positive(answerSeconds, "answerSeconds");
            this.warningSeconds = Positive(warningSeconds, "warningSeconds");
            this.penaltySeconds = Positive(penaltySeconds, "penaltySeconds");
            this.clearedSeconds = Positive(clearedSeconds, "clearedSeconds");
            TimeLeft = 0f;
        }

        public NightPhase Phase { get; private set; }

        /// <summary>1-based night number currently being played.</summary>
        public int Night { get; private set; }

        public float TimeLeft { get; private set; }

        /// <summary>True when the current night's answer was correct.</summary>
        public bool Cleared { get; private set; }

        /// <summary>True when the night was cut short (all survivors caught) rather than answered.</summary>
        public bool Aborted { get; private set; }

        /// <summary>Seconds left in the penalty warning; zero outside the warning window.</summary>
        public float WarningLeft
        {
            get
            {
                if (Phase != NightPhase.PenaltyHunt)
                    return 0f;
                float warning = TimeLeft - penaltySeconds;
                return warning > 0f ? warning : 0f;
            }
        }

        /// <summary>The living room only stops being safe once the penalty warning has run out.</summary>
        public bool SafeRoomSafe
        {
            get { return Phase != NightPhase.PenaltyHunt || WarningLeft > 0f; }
        }

        public void Begin(int night)
        {
            if (night < 1)
                throw new ArgumentOutOfRangeException("night", "Night numbers are 1-based.");
            Night = night;
            Cleared = false;
            Aborted = false;
            SetPhase(NightPhase.Briefing, briefingSeconds);
        }

        /// <summary>Advance the clock. Overshoot is carried into the next phase, as in the offline rules.</summary>
        public void Tick(float dt)
        {
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
                return;

            while (dt > 0f)
            {
                if (Phase == NightPhase.NightEnded)
                    return;

                if (TimeLeft > dt)
                {
                    TimeLeft -= dt;
                    return;
                }

                dt -= TimeLeft;
                switch (Phase)
                {
                    case NightPhase.Briefing:
                        SetPhase(NightPhase.PowerCut, powerCutSeconds);
                        break;
                    case NightPhase.PowerCut:
                        // The night ran out without evidence reaching the computer: that is a miss.
                        EnterPenalty();
                        break;
                    case NightPhase.Answering:
                        // The answer window closed: timeout counts as a miss.
                        EnterPenalty();
                        break;
                    case NightPhase.NightCleared:
                        EnterNightEnded();
                        break;
                    case NightPhase.PenaltyHunt:
                        EnterNightEnded();
                        break;
                    default:
                        return;
                }
            }
        }

        /// <summary>Evidence reached the computer in the safe room. Only valid during the power cut.</summary>
        public bool BringEvidence()
        {
            if (Phase != NightPhase.PowerCut)
                return false;
            SetPhase(NightPhase.Answering, answerSeconds);
            return true;
        }

        /// <summary>Submit the group's option. Wrong answers start the penalty hunt immediately.</summary>
        public bool Answer(bool correct)
        {
            if (Phase != NightPhase.Answering)
                return false;
            if (correct)
            {
                Cleared = true;
                SetPhase(NightPhase.NightCleared, clearedSeconds);
            }
            else
            {
                EnterPenalty();
            }
            return true;
        }

        /// <summary>Every survivor is caught: end the night without counting an answer.</summary>
        public bool Abort()
        {
            if (Phase == NightPhase.NightEnded)
                return false;
            Aborted = true;
            EnterNightEnded();
            return true;
        }

        private void EnterPenalty()
        {
            SetPhase(NightPhase.PenaltyHunt, warningSeconds + penaltySeconds);
        }

        private void EnterNightEnded()
        {
            SetPhase(NightPhase.NightEnded, 0f);
            events.Enqueue(GameEvent.NightResult(Night, Cleared && !Aborted));
        }

        private void SetPhase(NightPhase phase, float seconds)
        {
            Phase = phase;
            TimeLeft = seconds;
            events.Enqueue(GameEvent.PhaseChanged(Night, phase));
        }

        private static float Positive(float seconds, string argument)
        {
            if (seconds <= 0f || float.IsNaN(seconds) || float.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(argument, "Duration must be finite and positive.");
            return seconds;
        }
    }
}
