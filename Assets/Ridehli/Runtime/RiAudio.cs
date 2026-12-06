using UnityEngine;

namespace Ridehli
{
    /// <summary>
    /// The real sound set: CC0 recordings and project-generated beds staged under
    /// Resources/Audio (see ASSET_LICENSES.md). Everything is mono; short one-shots are
    /// compressed in memory, the long ambience beds stream. PlayAt keeps world sounds 3D with a
    /// linear rolloff so the player can locate the entity by ear.
    /// </summary>
    public static class RiAudio
    {
        // Footsteps on tile: sneak (barefoot), walk (chappal), run (shoes).
        public static AudioClip[] SneakSteps;
        public static AudioClip[] WalkSteps;
        public static AudioClip[] RunSteps;

        // Household machines.
        public static AudioClip FanHum;
        public static AudioClip FanSpinDown;
        public static AudioClip InverterBeep;
        public static AudioClip InverterHum;
        public static AudioClip SteamHiss;
        public static AudioClip CookerVent;
        public static AudioClip WaterPump;
        public static AudioClip[] Whistles;

        // Power cut.
        public static AudioClip RelayClick;
        public static AudioClip StarterPing;
        public static AudioClip TubeBuzz;
        public static AudioClip TubeFlicker;

        // The entity.
        public static AudioClip Breath;
        public static AudioClip Drone;
        public static AudioClip Creak;
        public static AudioClip Sting;
        public static AudioClip Heartbeat;

        // Props.
        public static AudioClip DoorCreak;
        public static AudioClip AlmirahCreak;
        public static AudioClip LightSwitch;
        public static AudioClip TorchClick;
        public static AudioClip PotClang;
        public static AudioClip UtensilRattle;
        public static AudioClip TumblerDrop;

        // Windows and the neighbour.
        public static AudioClip Crickets;
        public static AudioClip Dogs;
        public static AudioClip Traffic;
        public static AudioClip TvThroughWall;

        // Legacy aliases kept so every call site has one obvious clip.
        public static AudioClip Footstep;
        public static AudioClip EntityStep;
        public static AudioClip Whistle;
        public static AudioClip Beep;
        public static AudioClip Door;
        public static AudioClip Hum;

        static bool ready;

        public static void Init()
        {
            if (ready) return;
            ready = true;

            SneakSteps = LoadSet("Footsteps", "footstep_sneak_", 5);
            WalkSteps = LoadSet("Footsteps", "footstep_walk_", 5);
            RunSteps = LoadSet("Footsteps", "footstep_run_", 6);

            FanHum = Load("Appliances/fan_hum_loop");
            FanSpinDown = Load("Appliances/fan_spin_down");
            InverterBeep = Load("Appliances/inverter_beep_on_battery");
            InverterHum = Load("Appliances/inverter_hum_loop");
            SteamHiss = Load("Appliances/steam_hiss");
            CookerVent = Load("Appliances/cooker_venting");
            WaterPump = Load("Appliances/water_pump_loop");
            Whistles = new[] { Load("Appliances/cooker_whistle_1"), Load("Appliances/cooker_whistle_2"), Load("Appliances/cooker_whistle_3") };

            RelayClick = Load("Power/powercut_relay_click");
            StarterPing = Load("Power/powercut_starter_ping");
            TubeBuzz = Load("Power/powercut_tube_buzz_loop");
            TubeFlicker = Load("Power/powercut_tube_flicker");

            Breath = Load("Entity/entity_breath");
            Drone = Load("Entity/entity_drone_loop");
            Creak = Load("Entity/entity_wet_creak");
            Sting = Load("Entity/entity_sting");
            Heartbeat = Load("Entity/heartbeat_loop");

            DoorCreak = Load("Props/prop_door_creak");
            AlmirahCreak = Load("Props/prop_almirah_door");
            LightSwitch = Load("Props/prop_light_switch");
            TorchClick = Load("Props/prop_torch_click");
            PotClang = Load("Props/prop_pot_clang");
            UtensilRattle = Load("Props/prop_utensil_rattle");
            TumblerDrop = Load("Props/prop_tumbler_drop");

            Crickets = Load("Ambience/amb_crickets_loop");
            Dogs = Load("Ambience/amb_dogs_distant_loop");
            Traffic = Load("Ambience/amb_traffic_night_loop");
            TvThroughWall = Load("Ambience/neighbour_tv_through_wall_loop");

            Footstep = WalkSteps.Length > 0 ? WalkSteps[0] : null;
            EntityStep = Creak;
            Whistle = Whistles.Length > 1 ? Whistles[1] : null;
            Beep = StarterPing;
            Door = DoorCreak;
            Hum = InverterHum;
        }

        static AudioClip Load(string relative)
        {
            var clip = Resources.Load<AudioClip>("Audio/" + relative);
            if (clip == null) Debug.LogWarning("[RIDEHLI] audio clip missing: Resources/Audio/" + relative);
            return clip;
        }

        static AudioClip[] LoadSet(string folder, string prefix, int count)
        {
            var clips = new AudioClip[count];
            for (int i = 0; i < count; i++) clips[i] = Load(folder + "/" + prefix + (i + 1));
            return clips;
        }

        public static bool Ready { get { return ready; } }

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
            source.priority = 128;
            return source;
        }

        public static AudioSource LoopOn(AudioSource source, AudioClip clip, float volume, float maxDistance, bool spatial)
        {
            Init();
            if (source == null) return null;
            source.clip = clip;
            source.loop = true;
            source.volume = volume;
            source.spatialBlend = spatial ? 1f : 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1.2f;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0f;
            source.playOnAwake = false;
            if (clip != null) source.Play();
            return source;
        }

        public static void PlayAt(AudioClip clip, Vector3 position, float volume, float maxDistance, float pitch = 1f)
        {
            Init();
            if (clip == null) return;
            var go = new GameObject("ri_one_shot");
            go.transform.position = position;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1.2f;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0f;
            source.playOnAwake = false;
            source.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.2f, Mathf.Abs(pitch)) + 0.2f);
        }

        /// <summary>Random variant from a footstep set with slight pitch spread.</summary>
        public static void PlayOne(AudioClip[] set, Vector3 position, float volume, float maxDistance, float pitchSpread = 0.08f)
        {
            Init();
            if (set == null || set.Length == 0) return;
            AudioClip clip = set[Random.Range(0, set.Length)];
            PlayAt(clip, position, volume, maxDistance, Random.Range(1f - pitchSpread, 1f + pitchSpread));
        }

        public static void PlayRandom(AudioClip[] set, Vector3 position, float volume, float maxDistance, float pitchSpread = 0.06f)
        {
            PlayOne(set, position, volume, maxDistance, pitchSpread);
        }
    }
}
