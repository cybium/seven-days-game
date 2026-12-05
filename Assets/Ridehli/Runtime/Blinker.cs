using UnityEngine;

namespace Ridehli
{
    /// <summary>Small indicator light: inverter LED / standby lights that stay lit in a cut.</summary>
    public sealed class Blinker : MonoBehaviour
    {
        public float period = 2.2f;
        public float duty = 0.18f;
        Light target;
        Renderer glow;

        void Awake()
        {
            target = GetComponent<Light>();
            glow = GetComponent<Renderer>();
        }

        void Update()
        {
            float phase = Mathf.Repeat(Time.time, period) / period;
            bool on = phase < duty;
            if (target != null) target.enabled = on;
            if (glow != null)
            {
                var material = glow.material;
                material.color = on ? new Color(0.3f, 1f, 0.5f, 1f) : new Color(0.12f, 0.32f, 0.18f, 1f);
            }
        }
    }
}
