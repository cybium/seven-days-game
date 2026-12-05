using System;

namespace Ridehli.Core
{
    public enum RunOutcome
    {
        InProgress,
        Won,
        Lost
    }

    /// <summary>
    /// The three-night run: answers, misses, the speed the misses buy the entity, and the win test.
    /// A run is won with at least two correct answers and at least one survivor left after night three.
    /// </summary>
    public sealed class RunProgress
    {
        public const int Nights = 3;
        public const int RequiredCorrect = 2;
        public const float MissSpeedStep = 0.1f;
        public const float MaxMissSpeedBonus = 0.2f;

        public RunProgress()
        {
            Night = 1;
        }

        /// <summary>1-based night currently being played; stays at 3 once the run is decided.</summary>
        public int Night { get; private set; }

        public int CorrectAnswers { get; private set; }
        public int Misses { get; private set; }
        public RunOutcome Outcome { get; private set; }

        public bool IsOver
        {
            get { return Outcome != RunOutcome.InProgress; }
        }

        /// <summary>Entity base-speed multiplier: +10% per miss, capped at +20%.</summary>
        public float SpeedMultiplier
        {
            get { return 1f + Math.Min(MaxMissSpeedBonus, MissSpeedStep * Misses); }
        }

        /// <summary>Record the night's answer. Call once per night, after the night has ended.</summary>
        public void RecordAnswer(bool correct)
        {
            if (correct)
                ++CorrectAnswers;
            else
                ++Misses;
        }

        /// <summary>
        /// File the finished night. Advances to the next night, or decides the run on night three.
        /// </summary>
        public void CompleteNight(int aliveSurvivors)
        {
            if (IsOver)
                return;
            if (Night >= Nights)
            {
                Outcome = CorrectAnswers >= RequiredCorrect && aliveSurvivors >= 1 ? RunOutcome.Won : RunOutcome.Lost;
                return;
            }
            ++Night;
        }

        /// <summary>Every survivor is dead: the run is lost immediately, whatever the score.</summary>
        public void AllSurvivorsCaught()
        {
            if (!IsOver)
                Outcome = RunOutcome.Lost;
        }
    }
}
