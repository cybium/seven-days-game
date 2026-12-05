namespace Ridehli.Core
{
    /// <summary>One night: briefing, exploration, the answer, and the consequence.</summary>
    public enum NightPhase
    {
        /// <summary>Riddle shown, lights on, the entity sleeps. Living room is safe.</summary>
        Briefing,
        /// <summary>Power is cut; survivors explore and hunt for the evidence item. Living room stays safe.</summary>
        PowerCut,
        /// <summary>The evidence reached the computer; the group has one answer window.</summary>
        Answering,
        /// <summary>Correct answer. Short hold before the night is filed away.</summary>
        NightCleared,
        /// <summary>Wrong or missing answer: a short warning, then the living room is no longer safe.</summary>
        PenaltyHunt,
        /// <summary>Terminal until the host starts the next night.</summary>
        NightEnded
    }
}
