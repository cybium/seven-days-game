namespace Ridehli.Core
{
    /// <summary>What the blind entity is doing right now.</summary>
    public enum EntityState
    {
        /// <summary>Asleep while the lights are on.</summary>
        Dormant,
        /// <summary>Drifting between rooms on its own.</summary>
        Wander,
        /// <summary>Walking to the last sound it believed.</summary>
        Investigate,
        /// <summary>Fumbling through hiding spots where the sound came from.</summary>
        SearchHide,
        /// <summary>Running at a loud source.</summary>
        Chase
    }
}
