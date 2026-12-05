using Ridehli.Core;
using UnityEngine;

namespace Ridehli
{
    /// <summary>
    /// The neighbourhood seen through the windows. When the power cut starts the lit windows of the
    /// neighbouring blocks stutter out over half a second; two keep burning on inverter power.
    /// No lights are involved: the window panes are unlit quads, so this costs nothing per frame.
    /// </summary>
    public sealed class RiBackdrop : MonoBehaviour
    {
        public RiGame game;
        public Renderer[] neighbourWindows;
        public float flickerSeconds = 0.55f;

        bool done;
        float flickerEnd;

        void Update()
        {
            if (game == null || game.Session == null) return;
            NightPhase phase = game.Session.Director.Phase;

            if (phase == NightPhase.Briefing || phase == NightPhase.NightCleared)
            {
                // Power is back for the block: the windows light up again and the next cut flickers.
                done = false;
                flickerEnd = 0f;
                SetAll(true);
                return;
            }
            if (done || phase != NightPhase.PowerCut) return;

            if (flickerEnd <= 0f) flickerEnd = Time.time + flickerSeconds;
            bool settling = Time.time < flickerEnd;
            for (int i = 0; i < neighbourWindows.Length; i++)
            {
                Renderer window = neighbourWindows[i];
                if (window == null) continue;
                bool on = settling && ((Time.frameCount / 2 + i * 5) % 7) < 4;
                if (window.enabled != on) window.enabled = on;
            }
            if (!settling) done = true;
        }

        void SetAll(bool on)
        {
            for (int i = 0; i < neighbourWindows.Length; i++)
            {
                Renderer window = neighbourWindows[i];
                if (window != null && window.enabled != on) window.enabled = on;
            }
        }
    }
}
