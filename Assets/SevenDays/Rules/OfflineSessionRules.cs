using System;

namespace SevenDays
{
    public enum OfflinePhase { SafeRoom, Broadcast, Explore, Hunt, Return }

    /// <summary>Authoritative phase and companion state; independent of presentation and transport.</summary>
    public sealed class OfflineSessionRules
    {
        private const float BroadcastSeconds = 4f;
        private readonly float exploreSeconds;
        private readonly float huntSeconds;
        private readonly float returnSeconds;

        public OfflinePhase Phase { get; private set; }
        public float TimeLeft { get; private set; }
        public int Day { get; private set; }
        public bool CompanionDown { get; private set; }
        public bool CompanionRevived { get; private set; }
        public bool CompanionLost { get; private set; }

        public OfflineSessionRules(float exploreSeconds, float huntSeconds, float returnSeconds)
        {
            this.exploreSeconds = PositiveDuration(exploreSeconds, "exploreSeconds");
            this.huntSeconds = PositiveDuration(huntSeconds, "huntSeconds");
            this.returnSeconds = PositiveDuration(returnSeconds, "returnSeconds");
            Phase = OfflinePhase.SafeRoom;
            Day = 1;
        }

        /// <summary>True for a correct answer; wrong valid answers start a hunt sequence.</summary>
        public bool SubmitAtTerminal(string answer, string[] accepted)
        {
            if (Phase != OfflinePhase.SafeRoom || string.IsNullOrWhiteSpace(answer) ||
                accepted == null || accepted.Length == 0)
                return false;

            if (RoundRules.Accepts(answer, accepted))
            {
                if (Day < int.MaxValue)
                    ++Day;
                return true;
            }

            CompanionRevived = false;
            SetPhase(OfflinePhase.Broadcast, BroadcastSeconds);
            return false;
        }

        /// <summary>Advance from a finite positive elapsed time, preserving overshoot between phases.</summary>
        public void Tick(float dt)
        {
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
                return;

            while (Phase != OfflinePhase.SafeRoom && dt >= TimeLeft)
            {
                dt -= TimeLeft;
                switch (Phase)
                {
                    case OfflinePhase.Broadcast:
                        SetPhase(OfflinePhase.Explore, exploreSeconds);
                        break;
                    case OfflinePhase.Explore:
                        SetPhase(OfflinePhase.Hunt, huntSeconds);
                        break;
                    case OfflinePhase.Hunt:
                        SetPhase(OfflinePhase.Return, returnSeconds);
                        break;
                    case OfflinePhase.Return:
                        if (CompanionDown)
                        {
                            CompanionDown = false;
                            CompanionLost = true;
                            CompanionRevived = false;
                        }
                        SetPhase(OfflinePhase.SafeRoom, 0f);
                        break;
                }
            }

            if (Phase != OfflinePhase.SafeRoom)
                TimeLeft -= dt;
        }

        public bool IncapacitateCompanion()
        {
            if (Phase != OfflinePhase.Hunt || CompanionDown || CompanionLost)
                return false;
            CompanionDown = true;
            CompanionRevived = false;
            return true;
        }

        public bool RescueCompanion()
        {
            if ((Phase != OfflinePhase.Hunt && Phase != OfflinePhase.Return) ||
                !CompanionDown || CompanionLost)
                return false;
            CompanionDown = false;
            CompanionRevived = true;
            return true;
        }

        private void SetPhase(OfflinePhase phase, float seconds)
        {
            Phase = phase;
            TimeLeft = seconds;
        }

        private static float PositiveDuration(float seconds, string argument)
        {
            if (seconds <= 0f || float.IsNaN(seconds) || float.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(argument, "Duration must be finite and positive.");
            return seconds;
        }
    }
}
