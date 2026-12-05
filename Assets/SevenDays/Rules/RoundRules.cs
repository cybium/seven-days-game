using System;
using System.Text;

namespace SevenDays
{
    /// <summary>Deterministic game rules, independent of Unity and networking.</summary>
    public static class RoundRules
    {
        /// <summary>Match explicit variants, ignoring case and differences in whitespace.</summary>
        public static bool Accepts(string submitted, string[] variants)
        {
            string answer = CollapseWhitespace(submitted);
            if (answer.Length == 0 || variants == null)
                return false;

            foreach (string variant in variants)
            {
                if (string.Equals(answer, CollapseWhitespace(variant), StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static string CollapseWhitespace(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            var result = new StringBuilder(text.Length);
            bool pendingSpace = false;
            foreach (char c in text)
            {
                if (char.IsWhiteSpace(c))
                {
                    pendingSpace = result.Length > 0;
                }
                else
                {
                    if (pendingSpace)
                        result.Append(' ');
                    result.Append(c);
                    pendingSpace = false;
                }
            }

            return result.ToString();
        }

        /// <summary>
        /// Each spot has weight 1 plus the sum of its living occupants' nonnegative noise.
        /// Include only living players; use -1 for a player outside a hiding place.
        /// Invalid place IDs contribute no noise. Return -1 when there are no places.
        /// The host provides the roll; clients must not independently roll.
        /// </summary>
        public static int ChooseHidingPlace(int[] livingLocations, int[] livingNoise, int locationCount, int roll)
        {
            if (locationCount <= 0)
                return -1;
            if (livingLocations == null)
                throw new ArgumentNullException("livingLocations");
            if (livingNoise == null)
                throw new ArgumentNullException("livingNoise");
            if (livingLocations.Length != livingNoise.Length)
                throw new ArgumentException("Location and noise arrays must describe the same players.");

            var weights = new long[locationCount];
            long total = locationCount;
            for (int i = 0; i < locationCount; ++i)
                weights[i] = 1;

            for (int i = 0; i < livingLocations.Length; ++i)
            {
                int place = livingLocations[i];
                int noise = livingNoise[i];
                if (place >= 0 && place < locationCount && noise > 0)
                {
                    weights[place] += noise;
                    total += noise;
                }
            }

            long ticket = roll % total;
            if (ticket < 0)
                ticket += total;
            for (int place = 0; place < locationCount; ++place)
            {
                if (ticket < weights[place])
                    return place;
                ticket -= weights[place];
            }

            throw new InvalidOperationException("Hiding place weights did not contain the ticket.");
        }
    }
}
