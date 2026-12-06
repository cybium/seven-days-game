using UnityEngine;

namespace Ridehli
{
    /// <summary>Ceiling fan; the living room one is battery-backed and keeps running in a cut.</summary>
    public sealed class FanSpun : MonoBehaviour
    {
        public Transform blades;
        public AudioSource hum;
        public float degreesPerSecond = 210f;
        public bool batteryBacked;

        float speed;
        float angle;
        float humLevel;
        bool powered = true;

        void Awake()
        {
            if (blades == null) blades = transform;
            speed = degreesPerSecond;
            humLevel = hum != null ? hum.volume : 0f;
        }

        public void SetPowered(bool value)
        {
            if (powered && !value && hum != null && hum.isPlaying)
                RiAudio.PlayAt(RiAudio.FanSpinDown, transform.position + Vector3.down * 0.35f, 0.5f, 9f);
            powered = value;
        }

        void Update()
        {
            float target = powered ? degreesPerSecond : 0f;
            float rate = degreesPerSecond / 3f;
            speed = Mathf.MoveTowards(speed, target, rate * Time.deltaTime);
            angle = Mathf.Repeat(angle + speed * Time.deltaTime, 360f);
            if (blades != null) blades.localRotation = Quaternion.Euler(0f, angle, 0f);

            if (hum != null)
            {
                float wanted = powered ? 1f : 0f;
                humLevel = Mathf.MoveTowards(humLevel, wanted, Time.deltaTime * (powered ? 2f : 0.9f));
                hum.volume = Mathf.Lerp(0f, humVolume, humLevel);
                if (!powered && humLevel <= 0.001f && hum.isPlaying) hum.Stop();
                if (powered && !hum.isPlaying && hum.clip != null) hum.Play();
            }
        }

        float humVolume = 0.3f;

        /// <summary>Volume used when the fan is at full speed (builder sets this per room).</summary>
        public void SetHumVolume(float volume)
        {
            humVolume = Mathf.Clamp01(volume);
            if (hum != null) hum.volume = humVolume;
        }
    }
}
