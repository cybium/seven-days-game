using System;
using System.Globalization;

namespace Ridehli.Core
{
    /// <summary>
    /// Something that made a noise: which zone, where in that zone, how loud relative to
    /// <see cref="SoundLevels"/>, and who or what made it (survivor id, relay id, prop id).
    /// </summary>
    public struct SoundEvent
    {
        public readonly int Zone;
        public readonly float X;
        public readonly float Z;
        public readonly float Loudness;
        public readonly string SourceId;

        public SoundEvent(int zone, float x, float z, float loudness, string sourceId)
        {
            if (float.IsNaN(loudness) || float.IsInfinity(loudness) || loudness < 0f || loudness > 1f)
                throw new ArgumentOutOfRangeException("loudness", "Loudness must be finite and within 0..1.");
            Zone = zone;
            X = x;
            Z = z;
            Loudness = loudness;
            SourceId = sourceId;
        }

        public override string ToString()
        {
            return string.Concat(
                "sound zone=", Zone.ToString(CultureInfo.InvariantCulture),
                " at=", X.ToString("0.00", CultureInfo.InvariantCulture), ",", Z.ToString("0.00", CultureInfo.InvariantCulture),
                " loud=", Loudness.ToString("0.00", CultureInfo.InvariantCulture),
                " src=", SourceId);
        }
    }
}
