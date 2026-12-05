using System;

namespace Ridehli.Core
{
    /// <summary>
    /// Turns a sound into what a listener standing somewhere actually receives.
    /// Walls and closed doors subtract a fixed amount; distance subtracts only in the same room.
    /// Everything stays on the 0..1 loudness scale, so "dB-like" attenuation is just subtraction.
    /// </summary>
    public static class Hearing
    {
        public const float DistanceFalloffPerMeter = 0.1f;

        public static float Distance(float ax, float az, float bx, float bz)
        {
            float dx = ax - bx;
            float dz = az - bz;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Level arriving at the listener. Negative when the sound cannot travel that far.</summary>
        public static float PerceivedLevel(Flat flat, SoundEvent sound, int listenerZone, float listenerX, float listenerZ)
        {
            if (flat == null)
                throw new ArgumentNullException("flat");
            float level = sound.Loudness - flat.PathAttenuation(sound.Zone, listenerZone);
            if (sound.Zone == listenerZone)
                level -= DistanceFalloffPerMeter * Distance(sound.X, sound.Z, listenerX, listenerZ);
            return level;
        }

        /// <summary>A sound is heard only when it is strictly louder than the room's mask level.</summary>
        public static bool IsAudible(Flat flat, SoundEvent sound, int listenerZone, float listenerX, float listenerZ)
        {
            float level = PerceivedLevel(flat, sound, listenerZone, listenerX, listenerZ);
            return level > flat.GetZone(listenerZone).MaskLevel;
        }
    }
}
