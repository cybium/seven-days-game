using System.Collections;
using UnityEngine;

namespace Ridehli
{
    /// <summary>
    /// Two-state flat power: lights-on (realtime unshadowed point lights, option b of the spike)
    /// and the baked power cut. Switching flickers a few times, then settles; the fan spins down
    /// over a few seconds.
    /// </summary>
    public sealed class FlatSpikePower : MonoBehaviour
    {
        public GameObject lightsOn;
        public Light[] lightsOnLights;
        public Renderer tubeDim;
        public Renderer tubeOn;
        public FlatSpikeFan fan;
        public FlatSpikeTouchUI ui;

        public bool PowerOn { get; private set; } = true;

        Coroutine transition;

        void Start()
        {
            ApplyImmediate(PowerOn);
        }

        public void Toggle()
        {
            if (transition != null) return;
            transition = StartCoroutine(Switch(!PowerOn));
        }

        /// <summary>Test/preview helper: switch without the flicker coroutine.</summary>
        public void SetInstant(bool on)
        {
            if (transition != null)
            {
                StopCoroutine(transition);
                transition = null;
            }
            ApplyImmediate(on);
        }

        IEnumerator Switch(bool on)
        {
            int blinks = Random.Range(2, 4);
            for (int i = 0; i < blinks; i++)
            {
                ApplyLights(!on);
                yield return new WaitForSeconds(Random.Range(0.05f, 0.13f));
                ApplyLights(on);
                yield return new WaitForSeconds(Random.Range(0.09f, 0.24f));
            }
            ApplyImmediate(on);
            transition = null;
        }

        void ApplyLights(bool on)
        {
            if (lightsOn != null) lightsOn.SetActive(on);
            if (tubeOn != null) tubeOn.enabled = on;
            if (tubeDim != null) tubeDim.enabled = !on;
        }

        void ApplyImmediate(bool on)
        {
            PowerOn = on;
            ApplyLights(on);
            if (fan != null) fan.SetPower(on);
            if (ui != null) ui.RefreshPower(on);
        }
    }
}
