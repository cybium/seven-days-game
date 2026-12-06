using Ridehli.Core;

namespace Ridehli.Core.Tests
{
    /// <summary>
    /// A headless stand-in for RiGame: it records what the authority asked it to do and answers
    /// the queries with values the test controls. Proves the driver works with no Unity present.
    /// </summary>
    public sealed class FakeAuthorityHost : IAuthorityHost
    {
        public int ApplyCount;
        public int ReportPlayerCount;
        public int ReportBotsCount;
        public int BotIntentCount;
        public PlayerIntent LastIntent;
        public float Distance = -1f;

        public void ApplyPlayerIntent(int survivorId, PlayerIntent intent, float stepSeconds)
        {
            ++ApplyCount;
            LastIntent = intent;
        }

        public void ReportPlayer(int survivorId)
        {
            ++ReportPlayerCount;
        }

        public void ReportBots()
        {
            ++ReportBotsCount;
        }

        public float DistanceTo(int survivorId)
        {
            return Distance;
        }

        public void ExecuteBotIntent(BotIntent intent)
        {
            ++BotIntentCount;
        }
    }
}
