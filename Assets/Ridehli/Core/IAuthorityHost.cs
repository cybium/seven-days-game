namespace Ridehli.Core
{
    /// <summary>
    /// What the host authority needs from the machine it runs on. In solo this is the Unity
    /// adapter (<c>RiGame</c>); in a networked game the same calls are made by the host with a
    /// position snapshot from the owning client instead of a local transform. Keeping the
    /// authority behind this interface is the seam Netcode for Game Objects will plug into.
    /// </summary>
    public interface IAuthorityHost
    {
        /// <summary>Apply the owner's latest intent: move the body, set sneak/torch, run the interact.</summary>
        void ApplyPlayerIntent(int survivorId, PlayerIntent intent, float stepSeconds);

        /// <summary>The owner's body position is authoritative for itself; report it into the core.</summary>
        void ReportPlayer(int survivorId);

        /// <summary>Report every bot body's room, position and hidden state into the core.</summary>
        void ReportBots();

        /// <summary>Distance from this survivor's body to the entity, or a negative number when unknown.</summary>
        float DistanceTo(int survivorId);

        /// <summary>Execute one bot decision (navigation, hiding, relay presentation).</summary>
        void ExecuteBotIntent(BotIntent intent);
    }
}
