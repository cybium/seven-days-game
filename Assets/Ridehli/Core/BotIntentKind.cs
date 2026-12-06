namespace Ridehli.Core
{
    /// <summary>What a bot decided to do this tick. Unity executes it; the core never moves anybody.</summary>
    public enum BotIntentKind
    {
        /// <summary>Nothing to do; stay where you are.</summary>
        None,

        /// <summary>Walk to a room (waypoint navigation is Unity's job).</summary>
        MoveToZone,

        /// <summary>Walk to a point inside a room, used to stand still and search.</summary>
        MoveToPoint,

        /// <summary>Enter a hiding spot in the current room.</summary>
        Hide,

        /// <summary>Leave the hiding spot and carry on.</summary>
        Unhide,

        /// <summary>Run back to the safe room.</summary>
        ReturnToSafeRoom,

        /// <summary>Stick with a named living teammate.</summary>
        FollowSurvivor,

        /// <summary>A dead survivor's relay knock.</summary>
        BroadcastRelay
    }
}
