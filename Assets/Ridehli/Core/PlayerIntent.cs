namespace Ridehli.Core
{
    /// <summary>
    /// One frame of a person's input, expressed as intent instead of direct world mutation.
    /// The owner gathers it; the host authority consumes it. Movement is in the owner's local
    /// axes (x = strafe right, y = forward) so a client and the host agree on "forward" without
    /// shipping a yaw, and the interact target is a stable string id rather than a scene pointer,
    /// which is what makes the same struct safe to send over Netcode for Game Objects later.
    /// </summary>
    public struct PlayerIntent
    {
        public static readonly PlayerIntent None = new PlayerIntent();

        /// <summary>Strafe axis, -1..1, in the owner's local frame.</summary>
        public float MoveX;

        /// <summary>Forward axis, -1..1, in the owner's local frame.</summary>
        public float MoveY;

        /// <summary>Desired sneak state (a state, not an edge, so a dropped packet cannot lock it).</summary>
        public bool SneakOn;

        /// <summary>Desired torch state.</summary>
        public bool TorchOn;

        /// <summary>Pressed this frame; the host executes it once and clears it.</summary>
        public bool Interact;

        /// <summary>Stable id of the interactable in front of the owner ("computer", "door:0:1", ...).</summary>
        public string TargetId;

        public PlayerIntent(float moveX, float moveY, bool sneakOn, bool torchOn, bool interact, string targetId)
        {
            MoveX = moveX;
            MoveY = moveY;
            SneakOn = sneakOn;
            TorchOn = torchOn;
            Interact = interact;
            TargetId = targetId;
        }

        public override string ToString()
        {
            return "intent move=" + MoveX.ToString("0.00") + "," + MoveY.ToString("0.00") +
                   " sneak=" + SneakOn + " torch=" + TorchOn +
                   " interact=" + (Interact ? (TargetId ?? "?") : "-");
        }
    }
}
