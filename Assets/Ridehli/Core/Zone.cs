using System;

namespace Ridehli.Core
{
    /// <summary>
    /// One room of the flat. The mask level is the threshold a sound must beat to be
    /// heard by a listener standing in this room: a ceiling fan (default fan mask) hides
    /// quiet footsteps, a water pump (default pump mask) hides even a walk.
    /// </summary>
    public sealed class Zone
    {
        public const float DefaultFanMask = 0.3f;
        public const float DefaultPumpMask = 0.6f;

        public Zone(int id, string name, bool isSafeRoom)
        {
            if (name == null)
                throw new ArgumentNullException("name");
            if (name.Length == 0)
                throw new ArgumentException("Zone name must not be empty.", "name");
            Id = id;
            Name = name;
            IsSafeRoom = isSafeRoom;
        }

        public int Id { get; private set; }
        public string Name { get; private set; }
        public bool IsSafeRoom { get; private set; }

        /// <summary>Masking threshold in the same 0..1 loudness scale as hearable sounds.</summary>
        public float MaskLevel { get; private set; }

        /// <summary>Set the runtime masking level (fan on, pump on, silence). Clamped to [0, 1].</summary>
        public void SetMask(float level)
        {
            if (float.IsNaN(level) || float.IsInfinity(level))
                throw new ArgumentOutOfRangeException("level", "Mask must be finite.");
            if (level < 0f)
                level = 0f;
            if (level > 1f)
                level = 1f;
            MaskLevel = level;
        }
    }
}
