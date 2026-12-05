using System;

namespace Ridehli.Core
{
    /// <summary>
    /// Deterministic pseudo-random source. The host owns the only instance; clients never roll.
    /// Same seed and same call order always produce the same values.
    /// </summary>
    public sealed class SeededRandom
    {
        private const ulong Multiplier = 2685821657736338717UL;
        private const ulong NeverZero = 0x2545F4914F6CDD1DUL;
        private ulong state;

        public SeededRandom(int seed)
        {
            state = ((ulong)(uint)seed * 0x9E3779B97F4A7C15UL) ^ NeverZero;
            if (state == 0UL)
                state = NeverZero;
        }

        /// <summary>Uniform value in [0, 1).</summary>
        public float NextUnit()
        {
            state ^= state >> 12;
            state ^= state << 25;
            state ^= state >> 27;
            if (state == 0UL)
                state = NeverZero;
            ulong value = state * Multiplier;
            return (float)(value >> 40) * (1f / 16777216f);
        }

        /// <summary>Uniform integer in [0, exclusiveMax).</summary>
        public int NextInt(int exclusiveMax)
        {
            if (exclusiveMax <= 1)
                return 0;
            int value = (int)(NextUnit() * exclusiveMax);
            return value >= exclusiveMax ? exclusiveMax - 1 : value;
        }
    }
}
