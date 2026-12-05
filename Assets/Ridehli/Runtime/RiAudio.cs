using System;
using UnityEngine;

namespace Ridehli
{
    /// <summary>
    /// Procedurally generated placeholder audio (no third-party samples): footsteps, entity steps,
    /// cooker whistle, inverter beep, door creak, catch sting, heartbeat and a breathing loop.
    /// Generated audio is deterministic and licence-free; replace with recorded assets later.
    /// </summary>
    public static class RiAudio
    {
        public static AudioClip Footstep;
        public static AudioClip EntityStep;
        public static AudioClip Whistle;
        public static AudioClip Beep;
        public static AudioClip Door;
        public static AudioClip Sting;
        public static AudioClip Heartbeat;
        public static AudioClip Breath;
        public static AudioClip Hum;

        static bool ready;
        static readonly System.Random noise = new System.Random(7);

        public static void Init()
        {
            if (ready) return;
            ready = true;
            float lastNoise = 0f;

            Footstep = Make("ri_footstep", 0.18f, t =>
            {
                float n = (float)(noise.NextDouble() * 2.0 - 1.0);
                lastNoise = lastNoise * 0.55f + n * 0.45f;
                float env = Mathf.Exp(-t * 26f);
                float thump = Mathf.Sin(2f * Mathf.PI * 78f * t) * Mathf.Exp(-t * 30f);
                return (lastNoise * 0.5f + thump * 0.6f) * env;
            });

            EntityStep = Make("ri_entity_step", 0.4f, t =>
            {
                float n = (float)(noise.NextDouble() * 2.0 - 1.0);
                lastNoise = lastNoise * 0.7f + n * 0.3f;
                float thump = Mathf.Sin(2f * Mathf.PI * 46f * t) * Mathf.Exp(-t * 11f);
                return (thump * 0.9f + lastNoise * 0.25f) * Mathf.Exp(-t * 6f);
            });

            Whistle = Make("ri_cooker", 1.6f, t =>
            {
                float vib = Mathf.Sin(2f * Mathf.PI * 5.5f * t) * 22f;
                float f = 2280f + vib;
                float env = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((1.6f - t) / 0.5f);
                return (Mathf.Sin(2f * Mathf.PI * f * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.1f) * env;
            });

            Beep = Make("ri_beep", 0.16f, t =>
            {
                float square = Mathf.Sin(2f * Mathf.PI * 1046f * t) > 0f ? 0.5f : -0.5f;
                return square * Mathf.Clamp01((0.16f - t) / 0.03f);
            });

            Door = Make("ri_door", 0.7f, t =>
            {
                float f = 120f - 55f * Mathf.Clamp01(t / 0.7f);
                float saw = Mathf.Repeat(t * f, 1f) * 2f - 1f;
                float n = (float)(noise.NextDouble() * 2.0 - 1.0);
                return (saw * 0.25f + n * 0.12f) * Mathf.Exp(-t * 3.2f) * Mathf.Clamp01(t / 0.05f);
            });

            Sting = Make("ri_sting", 1.4f, t =>
            {
                float f = 720f * Mathf.Exp(-t * 2.2f) + 70f;
                float tone = Mathf.Sin(2f * Mathf.PI * f * t);
                float n = (float)(noise.NextDouble() * 2.0 - 1.0) * 0.35f;
                return (tone * 0.5f + n) * Mathf.Exp(-t * 2.1f);
            });

            Heartbeat = Make("ri_heart", 0.9f, t =>
            {
                float a = Mathf.Sin(2f * Mathf.PI * 54f * t) * Mathf.Exp(-t * 16f);
                float b = t > 0.24f ? Mathf.Sin(2f * Mathf.PI * 48f * (t - 0.24f)) * Mathf.Exp(-(t - 0.24f) * 15f) * 0.75f : 0f;
                return (a + b) * 0.8f;
            });

            Breath = MakeLoop("ri_breath", 5f, t =>
            {
                float n = (float)(noise.NextDouble() * 2.0 - 1.0);
                lastNoise = lastNoise * 0.92f + n * 0.08f;
                float cycle = Mathf.Sin(2f * Mathf.PI * t / 5f);
                float env = Mathf.Clamp01(cycle * 0.5f + 0.55f);
                return lastNoise * env * 1.6f;
            });

            Hum = MakeLoop("ri_hum", 2f, t =>
            {
                return (Mathf.Sin(2f * Mathf.PI * 100f * t) * 0.16f + Mathf.Sin(2f * Mathf.PI * 200f * t) * 0.05f);
            });
        }

        static AudioClip Make(string name, float seconds, Func<float, float> sample)
        {
            const int rate = 22050;
            int count = Mathf.Max(16, Mathf.CeilToInt(seconds * rate));
            var data = new float[count];
            for (int i = 0; i < count; i++) data[i] = Mathf.Clamp(sample(i / (float)rate), -1f, 1f);
            var clip = AudioClip.Create(name, count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip MakeLoop(string name, float seconds, Func<float, float> sample)
        {
            var clip = Make(name, seconds, sample);
            return clip;
        }

        public static AudioSource Source(GameObject host, AudioClip clip, bool loop, float volume, float maxDistance, bool spatial)
        {
            Init();
            var source = host.GetComponent<AudioSource>();
            if (source == null) source = host.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.volume = volume;
            source.playOnAwake = false;
            source.spatialBlend = spatial ? 1f : 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1.2f;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0f;
            return source;
        }

        public static void PlayAt(AudioClip clip, Vector3 position, float volume, float maxDistance)
        {
            var go = new GameObject("ri_one_shot");
            go.transform.position = position;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = volume;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1.2f;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0f;
            source.Play();
            UnityEngine.Object.Destroy(go, clip != null ? clip.length + 0.2f : 1f);
        }
    }
}
