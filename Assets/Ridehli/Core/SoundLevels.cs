namespace Ridehli.Core
{
    /// <summary>
    /// Default loudness values on a shared 0..1 scale. Distance and walls subtract from these.
    /// Tune here; nothing else in the core hard-codes a volume.
    /// </summary>
    public static class SoundLevels
    {
        public const float Sneak = 0.2f;
        public const float Walk = 0.5f;
        public const float Sprint = 0.9f;
        public const float ObjectDrop = 0.8f;
        public const float CookerWhistle = 1f;
        public const float InverterBeep = 0.6f;
        public const float RelaySoft = 0.5f;
        public const float RelayLoud = 0.95f;
    }
}
