using System;

namespace Ridehli.Core
{
    /// <summary>
    /// The living bot's brain: a stateless policy that reads only a <see cref="LivingBotView"/> and
    /// answers one <see cref="BotIntent"/>. It has no reference to the session, the riddle or the
    /// evidence item's room, so it cannot give away the answer; it explores the rooms the team has
    /// not searched yet, and it only reacts to cues it actually heard through <see cref="Hearing"/>.
    /// </summary>
    public sealed class LivingBotPolicy
    {
        /// <summary>How long a heard cue keeps the bot moving quietly.</summary>
        public const float HeardMemorySeconds = 6f;

        /// <summary>How fresh a nearby cue must be before the bot gives up its search and hides.</summary>
        public const float HideWindowSeconds = 5f;

        /// <summary>Same room or one wall counts as "right here".</summary>
        public const float DangerousAttenuation = Flat.EdgeAttenuation + 0.05f;

        /// <summary>A cue this close (two walls) is worth walking quietly for.</summary>
        public const float WorryingAttenuation = 2f * Flat.EdgeAttenuation + 0.05f;

        /// <summary>With this little of the power cut left the team regroups in the safe room.</summary>
        public const float RegroupSecondsLeft = 25f;

        public BotIntent Tick(LivingBotView view, float dt)
        {
            if (view.Floor == null)
                throw new ArgumentException("The bot view must carry the floor plan.", "view");

            int zone = view.Zone;
            if (zone < 0)
                return BotIntent.None;

            int safe = view.SafeRoomZone;
            BotMoveMode mode = Sneaking(view) ? BotMoveMode.Sneak : BotMoveMode.Walk;

            // Briefing: the lights are on. Sit in the safe room and listen to the paheli.
            if (view.Phase == NightPhase.Briefing)
            {
                if (safe >= 0 && zone != safe)
                    return BotIntent.ReturnToSafeRoom(view.SurvivorId, safe, BotMoveMode.Walk);
                return BotIntent.None;
            }

            // The penalty hunt makes the safe room another room: get under cover and stay there.
            if (view.Phase == NightPhase.PenaltyHunt)
                return SeekCover(view, BotMoveMode.Sneak);

            bool carrying = view.EvidenceCarrierId == view.SurvivorId;

            // The team already has the item: run it home, or regroup with whoever is carrying it.
            // Only a cue in this very room overrules that.
            if (view.EvidenceFound)
            {
                if (view.HeardZone == zone && view.HeardSecondsAgo <= HideWindowSeconds)
                    return SeekCover(view, BotMoveMode.Sneak);
                if (safe >= 0 && zone != safe)
                    return BotIntent.ReturnToSafeRoom(
                        view.SurvivorId, safe, carrying ? BotMoveMode.Walk : mode);
                return BotIntent.None;
            }

            // A cue in this room or one wall away: hide here, or sneak to the nearest cover.
            if (EntityClose(view, zone))
                return SeekCover(view, BotMoveMode.Sneak);

            // The cue has passed and we are still in a spot: get out and help search.
            if (view.Hidden)
                return BotIntent.Unhide(view.SurvivorId, zone);

            // The night is nearly over: regroup so the answer can be given together.
            if (safe >= 0 && zone != safe && view.TimeLeft > 0f && view.TimeLeft < RegroupSecondsLeft)
                return BotIntent.ReturnToSafeRoom(view.SurvivorId, safe, mode);

            int target = ChooseSearchZone(view);
            if (target < 0)
                return Fallback(view, mode);

            // Standing in the target room is the search: hold position while the dwell timer runs.
            if (target == zone)
                return BotIntent.MoveToPoint(view.SurvivorId, zone, view.X, view.Z, mode);
            return BotIntent.MoveToZone(view.SurvivorId, target, mode);
        }

        /// <summary>True when a nearby cue was heard recently enough to walk quietly.</summary>
        public static bool Sneaking(LivingBotView view)
        {
            if (view.HeardZone < 0 || view.HeardSecondsAgo > HeardMemorySeconds)
                return false;
            if (view.HeardZone == view.Zone)
                return true;
            return view.Floor.PathAttenuation(view.HeardZone, view.Zone) <= WorryingAttenuation;
        }

        /// <summary>True when a fresh cue came from this room or one wall away.</summary>
        public static bool EntityClose(LivingBotView view, int zone)
        {
            if (view.HeardZone < 0 || view.HeardSecondsAgo > HideWindowSeconds)
                return false;
            if (view.HeardZone == zone)
                return true;
            float path = view.Floor.PathAttenuation(view.HeardZone, zone);
            return path <= DangerousAttenuation;
        }

        private static BotIntent SeekCover(LivingBotView view, BotMoveMode mode)
        {
            int zone = view.Zone;
            if (view.Hidden)
                return BotIntent.None;

            int spots = view.Floor.HideSpotCount(zone);
            if (spots > 0)
                return BotIntent.Hide(view.SurvivorId, zone, view.SurvivorId % spots, mode);

            int cover = NearestCoverZone(view);
            if (cover >= 0)
                return BotIntent.MoveToZone(view.SurvivorId, cover, mode);

            // Nowhere to hide: at least stop moving and stay quiet.
            return BotIntent.MoveToPoint(view.SurvivorId, zone, view.X, view.Z, BotMoveMode.Sneak);
        }

        /// <summary>
        /// Nearest unsearched room, preferring rooms no teammate is standing in, so two bots split
        /// up instead of walking in lockstep. The sweep starts at the survivor's own id, which keeps
        /// the choice deterministic without telling the bot anything about the evidence.
        /// </summary>
        private static int ChooseSearchZone(LivingBotView view)
        {
            int count = view.Floor.ZoneCount;
            int best = -1;
            int bestScore = int.MaxValue;
            for (int step = 0; step < count; ++step)
            {
                int zone = (step + view.SurvivorId) % count;
                if (zone == view.SafeRoomZone || view.IsSearched(zone))
                    continue;

                float path = view.Floor.PathAttenuation(view.Zone, zone);
                if (float.IsInfinity(path))
                    continue;

                int score = view.TeammatesIn(zone) * 100 + (int)Math.Round(path * 10f);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = zone;
                }
            }
            return best;
        }

        private static int NearestCoverZone(LivingBotView view)
        {
            int best = -1;
            float bestPath = float.PositiveInfinity;
            for (int zone = 0; zone < view.Floor.ZoneCount; ++zone)
            {
                if (view.Floor.HideSpotCount(zone) < 1)
                    continue;
                float path = view.Floor.PathAttenuation(view.Zone, zone);
                if (float.IsInfinity(path))
                    continue;
                if (path < bestPath)
                {
                    bestPath = path;
                    best = zone;
                }
            }
            return best;
        }

        private static BotIntent Fallback(LivingBotView view, BotMoveMode mode)
        {
            int teammate = NearestTeammate(view);
            if (teammate >= 0)
            {
                return BotIntent.FollowSurvivor(
                    view.SurvivorId, view.TeammateIds[teammate], view.TeammateZones[teammate], mode);
            }

            int safe = view.SafeRoomZone;
            if (safe >= 0 && view.Zone != safe)
                return BotIntent.ReturnToSafeRoom(view.SurvivorId, safe, mode);
            return BotIntent.None;
        }

        private static int NearestTeammate(LivingBotView view)
        {
            int best = -1;
            float bestPath = float.PositiveInfinity;
            for (int i = 0; i < view.TeammateZones.Length; ++i)
            {
                int zone = view.TeammateZones[i];
                if (zone < 0)
                    continue;
                float path = view.Floor.PathAttenuation(view.Zone, zone);
                if (float.IsInfinity(path))
                    continue;
                if (path < bestPath)
                {
                    bestPath = path;
                    best = i;
                }
            }
            return best;
        }
    }
}
