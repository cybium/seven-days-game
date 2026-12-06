using Ridehli.Core;
using UnityEngine;

namespace Ridehli
{
    /// <summary>
    /// Night soundscape for the flat: distant traffic, crickets and dogs outside the windows, the
    /// neighbour's TV through the living wall, the inverter humming on battery, the tube buzz, and
    /// the one-shots that mark the power cut and the lights coming back (relay thunk, starter ping,
    /// tube flicker, light switch).
    /// </summary>
    public sealed class RiWorldAudio : MonoBehaviour
    {
        public RiGame game;
        public Vector3 livingTube = new Vector3(-0.4f, 2.4f, -3.0f);
        public Vector3 livingSwitch = new Vector3(1.2f, 1.35f, -1.0f);
        public Vector3 inverter = new Vector3(0.62f, 1.5f, -1.1f);

        AudioSource traffic, crickets, dogs, tv, inverterHum, tubeBuzz;
        NightPhase lastPhase = NightPhase.Briefing;
        bool started;

        void Start()
        {
            // Session is created when the player presses Play, so the beds start in Update.
        }

        void EnsureStarted()
        {
            if (started || game == null || game.Session == null) return;
            RiAudio.Init();
            traffic = Loop("AmbTraffic", RiAudio.Traffic, 0.20f, 34f, new Vector3(0f, 2.2f, -7.4f));
            crickets = Loop("AmbCrickets", RiAudio.Crickets, 0.15f, 22f, new Vector3(-3.4f, 2.2f, -5.2f));
            dogs = Loop("AmbDogs", RiAudio.Dogs, 0.13f, 30f, new Vector3(3.6f, 2.2f, 3.6f));
            tv = Loop("NeighbourTv", RiAudio.TvThroughWall, 0.30f, 11f, new Vector3(1.7f, 1.35f, -2.0f));
            inverterHum = Loop("InverterHum", RiAudio.InverterHum, 0.0f, 5.5f, inverter);
            tubeBuzz = Loop("TubeBuzz", RiAudio.TubeBuzz, 0.0f, 4.5f, livingTube);
            started = true;
            lastPhase = game.Session.Director.Phase;
        }

        AudioSource Loop(string name, AudioClip clip, float volume, float maxDistance, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            var source = go.AddComponent<AudioSource>();
            RiAudio.LoopOn(source, clip, volume, maxDistance, true);
            return source;
        }

        void Update()
        {
            EnsureStarted();
            if (!started || game == null || game.Session == null) return;
            NightPhase phase = game.Session.Director.Phase;
            bool powerCut = phase == NightPhase.PowerCut || phase == NightPhase.Answering || phase == NightPhase.PenaltyHunt;

            // One-shots on the transitions only.
            if (phase != lastPhase)
            {
                if (phase == NightPhase.PowerCut) PowerCut();
                else if (phase == NightPhase.NightCleared || phase == NightPhase.Briefing) LightsBack();
                lastPhase = phase;
            }

            // The inverter idles on battery in a cut; the tube buzz rides under it in the living room.
            Fade(inverterHum, powerCut ? 0.30f : 0.05f);
            Fade(tubeBuzz, powerCut ? 0.10f : 0.0f);
            // The neighbour keeps watching through the cut; his TV gets clearer when ours dies.
            Fade(tv, powerCut ? 0.34f : 0.22f);
        }

        void PowerCut()
        {
            RiAudio.PlayAt(RiAudio.RelayClick, inverter, 0.9f, 16f);
            RiAudio.PlayAt(RiAudio.InverterBeep, inverter, 0.55f, 12f);
            RiAudio.PlayAt(RiAudio.StarterPing, livingTube, 0.6f, 12f, 0.95f);
            RiAudio.PlayAt(RiAudio.TubeFlicker, livingTube, 0.35f, 9f);
        }

        void LightsBack()
        {
            RiAudio.PlayAt(RiAudio.LightSwitch, livingSwitch, 0.5f, 10f);
            RiAudio.PlayAt(RiAudio.StarterPing, livingTube, 0.35f, 10f, 1.1f);
        }

        static void Fade(AudioSource source, float target)
        {
            if (source == null) return;
            float wanted = Mathf.MoveTowards(source.volume, target, Time.deltaTime * 0.6f);
            source.volume = wanted;
            bool audible = wanted > 0.002f;
            if (audible && !source.isPlaying && source.clip != null) source.Play();
            if (!audible && source.isPlaying) source.Pause();
        }

        /// <summary>Short gag for hiding in the almirah: the old steel doors complain.</summary>
        public void AlmirahOpened(Vector3 position)
        {
            RiAudio.PlayAt(RiAudio.AlmirahCreak, position, 0.55f, 12f, Random.Range(0.95f, 1.08f));
        }

        /// <summary>Cooker steam hiss that follows the whistle.</summary>
        public void SteamAt(Vector3 position)
        {
            RiAudio.PlayAt(RiAudio.SteamHiss, position, 0.28f, 10f);
            RiAudio.PlayAt(RiAudio.CookerVent, position, 0.22f, 12f);
        }
    }
}
