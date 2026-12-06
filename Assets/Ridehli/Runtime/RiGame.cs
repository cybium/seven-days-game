using System;
using System.Collections;
using System.Collections.Generic;
using Ridehli.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ridehli
{
    /// <summary>
    /// The single Unity adapter for Milestone 1: owns one NightSession, feeds it the player's room,
    /// position, hidden state and noises, moves the presentation to match its phases, and runs the
    /// scripted device smoke test. All game rules live in Ridehli.Core.
    /// </summary>
    public sealed class RiGame : MonoBehaviour
    {
        [Serializable] public sealed class OptionEntry { public string hi; public string en; }
        [Serializable] public sealed class PaheliEntry
        {
            public string id;
            public int difficulty;
            public string hi;
            public string en;
            public OptionEntry[] options;
            public int correct;
            public int plausibleWrong;
            public string evidenceId;
            public string evidenceZone;
            public string evidenceHi;
            public string evidenceEn;
            public string deadHi;
            public string deadEn;
            public string wrongHi;
            public string wrongEn;
        }
        [Serializable] public sealed class PaheliFile
        {
            public int version;
            public PaheliEntry[] paheli;
        }

        public TextAsset paheliJson;
        public RiPlayer player;
        public RiHud hud;
        public RiEntity entity;
        public RiWorldAudio worldAudio;
        public Camera viewCamera;
        public Volume profileVolume;
        public GameObject lightsOnGroup;
        public GameObject livingWarmGroup;
        public Transform computer;
        public Transform cooker;
        public Transform livingSpawn;
        public float livingSpawnYaw = 180f;

        public RiHud Hud { get { return hud; } }

        public NightSession Session { get; private set; }
        public Flat Flat { get; private set; }
        public int SurvivorId { get; private set; } = -1;
        public bool IsHiding { get; private set; }
        public float PlayerDistance { get; private set; } = 99f;
        public bool SmokeMode { get; private set; }
        public int ActiveEvidenceZone { get; private set; } = -1;
        public string ActiveEvidenceId { get; private set; }
        public bool LastWhistleHeard { get; private set; }
        public int LastWhistleZone { get; private set; } = -1;

        readonly List<ZoneVolume> zones = new List<ZoneVolume>();
        readonly List<DoorInteract> doors = new List<DoorInteract>();
        readonly List<HideSpot> hideSpots = new List<HideSpot>();
        readonly List<EvidenceSpot> evidenceSpots = new List<EvidenceSpot>();
        readonly List<FanSpun> fans = new List<FanSpun>();
        ComputerInteract computerInteract;
        readonly System.Collections.Generic.Dictionary<string, string> zoneByItem = new System.Collections.Generic.Dictionary<string, string>();
        HideSpot activeHide;
        IInteractable focused;
        Paheli[] runPaheli;

        bool started;
        bool runEnded;
        bool finalWon;
        int carriedZone = -1;
        string carriedId;
        float cookerTimer = 45f;
        float heartbeatTimer;
        float shakeLeft;
        float penaltyWarned = -1f;
        bool caughtShown;

        void Awake()
        {
            // Deliberate battery/thermal choice: a locked 30 fps is the phone's display rate and
            // stays cool on the Infinix.  Unity defaults to 30 on Android, but state it so a
            // platform default change cannot silently uncap it.
            Application.targetFrameRate = 30;
            QualitySettings.vSyncCount = 0;
            RiAudio.Init();
            BuildBrightnessVolume();
            zones.AddRange(FindObjectsByType<ZoneVolume>(FindObjectsSortMode.None));
            doors.AddRange(FindObjectsByType<DoorInteract>(FindObjectsSortMode.None));
            hideSpots.AddRange(FindObjectsByType<HideSpot>(FindObjectsSortMode.None));
            evidenceSpots.AddRange(FindObjectsByType<EvidenceSpot>(FindObjectsSortMode.None));
            fans.AddRange(FindObjectsByType<FanSpun>(FindObjectsSortMode.None));
            computerInteract = FindAnyObjectByType<ComputerInteract>();
            if (player != null) player.game = this;
            if (hud == null) hud = FindAnyObjectByType<RiHud>();
            if (hud != null) hud.Build(this);
            // Fallback so a scene saved before this field was wired still gets a live entity.
            if (entity == null) entity = FindFirstObjectByType<RiEntity>();
            if (worldAudio == null) worldAudio = FindFirstObjectByType<RiWorldAudio>();
            if (entity != null) entity.game = this;
            if (livingSpawn == null && player != null) livingSpawn = player.transform;
        }

        void Start()
        {
            foreach (string arg in Environment.GetCommandLineArgs())
            {
                if (arg == "-ridehliNightSmoke") SmokeMode = true;
                else if (arg != null && arg.StartsWith("-ridehliShot:")) shotName = arg.Substring("-ridehliShot:".Length);
            }

            if (hud != null) hud.ShowMenu();
            if (player != null) player.SetFrozen(true);
            if (SmokeMode)
            {
                StartCoroutine(SmokeRoutine());
            }
            else if (!string.IsNullOrEmpty(shotName))
            {
                StartCoroutine(ShotRoutine(shotName));
            }
        }

        // ---------------------------------------------------------------- device screenshots

        string shotName;

        /// <summary>
        /// Device-only staging for screenshots: -ridehliShot:hall|halloff|kitchen|entity|answer|
        /// cleared|end.  Fast-forwards the briefing, parks the camera and leaves it there so the
        /// shell can screencap the real frame.
        /// </summary>
        IEnumerator ShotRoutine(string shot)
        {
            yield return new WaitForSeconds(0.3f);
            PlayPressed();
            bool briefingShot = shot == "entitylit" || shot == "brief" || shot == "living";
            if (!briefingShot)
            {
                Time.timeScale = 8f;
                float limit = Time.realtimeSinceStartup + 8f;
                while (Time.realtimeSinceStartup < limit &&
                       (Session == null || Session.Director.Phase != NightPhase.PowerCut))
                    yield return null;
                Time.timeScale = 1f;
            }
            else
            {
                yield return new WaitForSeconds(0.4f);
            }
            if (entity != null) entity.SetMotorEnabled(false);
            if (entity != null && shot != "entity")
            {
                // Park the entity out of shot: the fast-forwarded power cut lets it hunt the player.
                Zone bath = Session.Flat.FindZone("Bathroom");
                Vector3 home = bath != null ? ZoneVolume.Centre(bath.Id, new Vector3(-1.6f, 0f, 3.4f)) : new Vector3(-1.6f, 0f, 3.4f);
                entity.TeleportTo(home);
            }

            switch (shot)
            {
                case "tips":
                    Place(new Vector3(0.4f, 0.05f, -2.4f), 200f);
                    break;
                case "brief":
                    Place(new Vector3(0.4f, 0.05f, -4.75f), 6f);
                    break;
                case "living":
                    Place(new Vector3(0.35f, 0.05f, -4.6f), 6f);
                    break;
                case "bedroom":
                    Place(new Vector3(-1.75f, 0.05f, -0.55f), 25f);
                    player.SetTorch(true);
                    break;
                case "halloff":
                    Place(new Vector3(0.05f, 0.05f, 3.9f), 180f);
                    break;
                case "hall":
                    Place(new Vector3(0.05f, 0.05f, 3.9f), 180f);
                    player.SetTorch(true);
                    break;
                case "entityfar":
                    Place(new Vector3(0.05f, 0.05f, -0.5f), 0f);
                    if (entity != null)
                    {
                        Vector3 far = player.transform.position + player.transform.forward * 5.4f;
                        entity.TeleportTo(far);
                        Session.MoveEntity(ZoneVolume.IdAt(far), far.x, far.z);
                    }
                    break;
                case "hallback":
                    Place(new Vector3(0f, 0.05f, 4.6f), 180f);
                    player.SetTorch(true);
                    break;
                case "kitchen":
                    Place(new Vector3(1.75f, 0.05f, 3.7f), 0f);
                    player.SetTorch(true);
                    break;
                case "entity":
                    Place(new Vector3(0.4f, 0.05f, -5.0f), 0f);
                    player.SetTorch(true);
                    if (entity != null)
                    {
                        Vector3 ahead = player.transform.position + player.transform.forward * 3.0f;
                        entity.transform.position = ahead;
                        Session.MoveEntity(ZoneVolume.IdAt(ahead), ahead.x, ahead.z);
                    }
                    break;
                case "answer":
                    Place(computer != null ? computer.position + new Vector3(0f, 0f, 1.0f) : Vector3.zero, 180f);
                    if (ActiveEvidenceZone >= 0)
                        for (int i = 0; i < evidenceSpots.Count; i++)
                            if (evidenceSpots[i].zoneId == ActiveEvidenceZone) { evidenceSpots[i].Activate(this); break; }
                    UseComputer();
                    break;
                case "cleared":
                    Place(computer != null ? computer.position + new Vector3(0f, 0f, 1.0f) : Vector3.zero, 180f);
                    if (ActiveEvidenceZone >= 0)
                        for (int i = 0; i < evidenceSpots.Count; i++)
                            if (evidenceSpots[i].zoneId == ActiveEvidenceZone) { evidenceSpots[i].Activate(this); break; }
                    UseComputer();
                    yield return null;
                    if (Session.Riddle != null) AnswerPressed(Session.Riddle.CorrectIndex);
                    break;
                case "end":
                    Place(computer != null ? computer.position + new Vector3(0f, 0f, 1.0f) : Vector3.zero, 180f);
                    yield return null;
                    BeginCaught();
                    yield return new WaitForSeconds(3f);
                    break;
            }
            Log("[RIDEHLI-SHOT] " + shot + " phase=" + Session.Director.Phase +
                " torch=" + (player != null && player.TorchOn) + " zone=" + ZoneVolume.IdAt(player.transform.position));
        }

        void Place(Vector3 position, float yaw)
        {
            if (player == null) return;
            player.Teleport(position, yaw);
            ReportPlayer();
        }

        // ---------------------------------------------------------------- run lifecycle

        public void PlayPressed()
        {
            if (started) return;
            StartRun(SmokeMode ? 20260117 : Environment.TickCount & 0x7fffffff);
        }

        public void RestartPressed()
        {
            StopAllCoroutines();
            if (entity != null) entity.SetMotorEnabled(true);
            if (player != null)
            {
                if (IsHiding) LeaveHide();
                player.SetFrozen(false);
            }
            started = false;
            runEnded = false;
            caughtShown = false;
            carriedId = null;
            ActiveEvidenceId = null;
            foreach (EvidenceSpot spot in evidenceSpots) spot.SetAvailable(false, null);
            StartRun(SmokeMode ? 20260117 : Environment.TickCount & 0x7fffffff);
        }

        public void TorchPressed() { if (player != null) player.ToggleTorch(); }

        public void SneakPressed() { if (player != null) player.ToggleSneak(); }

        public void QuitPressed()
        {
            Application.Quit();
        }

        public void LanguageChanged()
        {
            if (Session != null && Session.Riddle != null && hud != null)
                hud.ShowAnswer(Session.Riddle, hud.EnglishPrimary, foundHi, foundEn);
        }

        void StartRun(int seed)
        {
            Flat = Flat.CreateDefault();
            Paheli[] chosen = ChoosePaheli(seed);
            runPaheli = chosen;
            SamplePaheliSet.UseSet(chosen);
            Session = new NightSession(Flat, seed, Flat.FindZone("Bathroom") != null ? Flat.FindZone("Bathroom").Id : 0);
            SurvivorId = Session.AddSurvivor("You");
            Session.StartRun();
            started = true;
            runEnded = false;
            carriedZone = -1;
            carriedId = null;
            foundHi = null;
            foundEn = null;
            penaltyWarned = -1f;
            IsHiding = false;
            activeHide = null;
            cookerTimer = UnityEngine.Random.Range(40f, 60f);

            if (player != null)
            {
                player.SetFrozen(false);
                if (livingSpawn != null) player.Teleport(livingSpawn.position, livingSpawnYaw);
                player.ForceTorchOff();
            }
            if (hud != null)
            {
                hud.ShowGame();
                hud.SetCarried("");
                hud.SetHidden(false);
                hud.SetSubtitle("Bijli hai. Computer par jaakar aaj ki paheli padho.",
                    "The lights are on. Read tonight's paheli at the computer.");
                hud.Flash("Raat 1", "Night 1");
                hud.ShowTips();
            }
            if (entity != null) entity.SetMotorEnabled(true);
            Log("[RIDEHLI] run start seed=" + seed + " paheli=" + string.Join(",", Array.ConvertAll(chosen, p => p.EvidenceItemId)));
        }

        Paheli[] ChoosePaheli(int seed)
        {
            var file = JsonUtility.FromJson<PaheliFile>(paheliJson != null ? paheliJson.text : "");
            if (file == null || file.paheli == null || file.paheli.Length < 3)
            {
                Debug.LogError("[RIDEHLI] paheli json missing or short; falling back to samples.");
                return SamplePaheliSet.All;
            }
            var order = new List<int>();
            for (int i = 0; i < file.paheli.Length; i++) order.Add(i);
            var rng = new SeededRandom(seed);
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = rng.NextInt(i + 1);
                int tmp = order[i];
                order[i] = order[j];
                order[j] = tmp;
            }
            var picked = new List<Paheli>();
            for (int i = 0; i < 3; i++)
            {
                PaheliEntry e = file.paheli[order[i]];
                if (!string.IsNullOrEmpty(e.evidenceId) && !string.IsNullOrEmpty(e.evidenceZone))
                    zoneByItem[e.evidenceId] = e.evidenceZone;
                var options = new PaheliOption[4];
                for (int k = 0; k < 4; k++)
                    options[k] = new PaheliOption(e.options[k].hi, e.options[k].en);
                picked.Add(new Paheli(order[i] + 1, e.hi, e.en, options, e.correct, e.evidenceId,
                    e.evidenceHi, e.evidenceEn, e.deadHi, e.deadEn, e.plausibleWrong));
            }
            return picked.ToArray();
        }

        // ---------------------------------------------------------------- frame

        void Update()
        {
            if (!started || Session == null) return;

            float dt = Time.deltaTime;
            Session.Tick(dt);
            DrainEvents();

            NightPhase phase = Session.Director.Phase;
            if (phase == NightPhase.NightEnded && runEnded) return;

            ReportPlayer();
            UpdateCatchCheck();
            UpdatePresentation(dt);
            UpdateInteract();
            if (hud != null && player != null) hud.RefreshTorch(player.TorchOn);
            UpdateAudio(dt);
            UpdateShake(dt);
        }

        void ReportPlayer()
        {
            if (player == null) return;
            Vector3 p = player.transform.position;
            int zone = ZoneVolume.IdAt(p);
            if (zone < 0) zone = PlayerZoneFallback(p);
            Session.MoveSurvivor(SurvivorId, zone, p.x, p.z, IsHiding);
            if (entity != null) PlayerDistance = Vector3.Distance(entity.transform.position, p);
        }

        int PlayerZoneFallback(Vector3 p)
        {
            int best = 0;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < zones.Count; i++)
            {
                float d = Vector3.Distance(zones[i].transform.position, p);
                if (d < bestDistance) { bestDistance = d; best = zones[i].zoneId; }
            }
            return best;
        }

        void UpdateCatchCheck()
        {
            if (entity == null || player == null) return;
            float distance = Vector3.Distance(entity.transform.position, player.transform.position);
            if (distance > 3f) return;
            if (Session.TryCatch(SurvivorId, distance)) BeginCaught();
        }

        void BeginCaught()
        {
            if (caughtShown) return;
            caughtShown = true;
            if (player != null && entity != null)
                Log("[RIDEHLI] caught night=" + (Session != null ? Session.Director.Night : 0) +
                    " distance=" + Vector3.Distance(entity.transform.position, player.transform.position).ToString("0.00") +
                    " hidden=" + IsHiding);
            if (player != null) player.SetFrozen(true);
            if (hud != null)
            {
                hud.ShowCaught();
                hud.SetHeartbeat(1f);
            }
            RiAudio.PlayAt(RiAudio.Sting, player != null ? player.transform.position : transform.position, 1f, 30f);
            shakeLeft = 0.9f;
            StartCoroutine(CaughtThenEnd());
        }

        IEnumerator CaughtThenEnd()
        {
            yield return new WaitForSeconds(2.4f);
            if (hud != null && !runEnded) hud.ShowEnd(false, "Entity ne pakad liya.\nThe entity caught you.");
        }

        void DrainEvents()
        {
            GameEvent[] events = Session.Events.Drain();
            for (int i = 0; i < events.Length; i++)
            {
                GameEvent e = events[i];
                switch (e.Kind)
                {
                    case GameEventKind.PhaseChanged:
                        ApplyPhase(e.Phase);
                        break;
                    case GameEventKind.PlayerCaught:
                        BeginCaught();
                        break;
                    case GameEventKind.RunResult:
                        runEnded = true;
                        finalWon = e.Flag;
                        if (hud != null && !caughtShown) hud.ShowEnd(finalWon, SummaryText());
                        break;
                    case GameEventKind.NightResult:
                        if (e.Flag && hud != null) hud.Flash("Sahi! Raat clear.", "Night cleared.");
                        break;
                }
            }
        }

        string SummaryText()
        {
            if (Session == null) return "";
            return "Sahi jawab / correct: " + Session.Run.CorrectAnswers + " of " + Session.Run.Night +
                   "\nRaat / nights survived: " + Mathf.Min(Session.Run.Night, RunProgress.Nights);
        }

        void ApplyPhase(NightPhase phase)
        {
            switch (phase)
            {
                case NightPhase.Briefing:
                    if (entity != null) entity.SetMotorEnabled(true);
                    SetLightsOn(true);
                    SetLivingWarm(false);
                    ClearEvidence();
                    if (IsHiding) LeaveHide();
                    IsHiding = false;
                    if (player != null)
                    {
                        player.SetFrozen(false);
                        if (livingSpawn != null) player.Teleport(livingSpawn.position, livingSpawnYaw);
                    }
                    if (entity != null)
                    {
                        Zone bathZone = Session.Flat.FindZone("Bathroom");
                        if (bathZone != null) entity.TeleportTo(ZoneVolume.Centre(bathZone.Id, new Vector3(-1.6f, 0f, 3.4f)));
                    }
                    if (hud != null)
                    {
                        hud.ShowGame();
                        hud.SetHidden(false);
                        hud.HideAnswer();
                        hud.SetCarried("");
                        hud.Flash("Raat " + Session.Director.Night, "Night " + Session.Director.Night);
                        hud.SetSubtitle("Bijli hai. Computer par paheli padho.", "Lights are on. Read the paheli at the computer.");
                        if (Session.Director.Night == 1) hud.ShowTips();
                        else hud.HideTips();
                    }
                    break;
                case NightPhase.PowerCut:
                    if (hud != null) hud.HideTips();
                    SetLightsOn(false);
                    SetLivingWarm(true);
                    SpawnEvidence();
                    if (hud != null)
                    {
                        hud.HideAnswer();
                        hud.ShowCrt(false, "", "");
                        hud.Flash("Bijli gayi!", "Power cut!");
                        hud.SetSubtitle("Andhera. Saaman dhoondo aur computer tak lao.", "Darkness. Find the evidence and bring it to the computer.");
                    }
                    break;
                case NightPhase.Answering:
                    if (hud != null && Session.Riddle != null)
                    {
                        hud.HideAnswer();
                        hud.ShowAnswer(Session.Riddle, hud.EnglishPrimary, foundHi, foundEn);
                        hud.SetSubtitle("Jawab do.", "Answer now.");
                    }
                    break;
                case NightPhase.PenaltyHunt:
                    penaltyWarned = 0f;
                    if (hud != null)
                    {
                        hud.HideAnswer();
                        hud.Flash("Inverter mar raha hai!", "The inverter is dying!");
                        hud.SetSubtitle("Galat jawab. Ab bhaago.", "Wrong answer. Run.");
                    }
                    break;
                case NightPhase.NightCleared:
                    SetLightsOn(true);
                    SetLivingWarm(false);
                    if (hud != null)
                    {
                        hud.HideAnswer();
                        hud.SetSubtitle("Sahi jawab. Bijli wapas.", "Correct. The lights return.");
                        hud.Flash("Sahi jawab!", "Correct!");
                    }
                    break;
                case NightPhase.NightEnded:
                    if (hud != null) hud.HideAnswer();
                    break;
            }
            ApplyMasks(phase);
            ApplyFans(phase);
        }

        void ApplyMasks(NightPhase phase)
        {
            if (Flat == null) return;
            bool lightsOn = phase == NightPhase.Briefing || phase == NightPhase.NightCleared;
            int living = Flat.SafeRoomZone;
            for (int i = 0; i < Flat.ZoneCount; i++)
            {
                // A running fan in a room masks quiet sounds heard there. Battery fan only in the living room.
                bool fanRunning = lightsOn || i == living;
                Flat.GetZone(i).SetMask(fanRunning ? Zone.DefaultFanMask : 0f);
            }
        }

        void ApplyFans(NightPhase phase)
        {
            bool lightsOn = phase == NightPhase.Briefing || phase == NightPhase.NightCleared;
            for (int i = 0; i < fans.Count; i++)
                fans[i].SetPowered(lightsOn || fans[i].batteryBacked);
        }

        void SetLightsOn(bool on)
        {
            if (lightsOnGroup != null) lightsOnGroup.SetActive(on);
        }

        void SetLivingWarm(bool on)
        {
            if (livingWarmGroup != null) livingWarmGroup.SetActive(on);
        }

        // ---------------------------------------------------------------- brightness

        Volume brightnessVolume;
        ColorAdjustments brightnessAdjust;
        AudioSource heartbeatSource;

        public float Brightness { get { return PlayerPrefs.GetFloat("ridehli_brightness", 0.45f); } }

        /// <summary>
        /// A runtime-only exposure layer for the menu slider: the baked look stays untouched, the
        /// player can lift the blacks on a phone screen without washing out the living room.
        /// </summary>
        void BuildBrightnessVolume()
        {
            var go = new GameObject("Brightness Volume");
            go.transform.SetParent(transform, false);
            brightnessVolume = go.AddComponent<Volume>();
            brightnessVolume.isGlobal = true;
            brightnessVolume.priority = 100f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            brightnessVolume.sharedProfile = profile;
            brightnessAdjust = profile.Add<ColorAdjustments>(true);
            ApplyBrightness();
        }

        public void SetBrightness(float value)
        {
            PlayerPrefs.SetFloat("ridehli_brightness", Mathf.Clamp01(value));
            PlayerPrefs.Save();
            ApplyBrightness();
        }

        void ApplyBrightness()
        {
            if (brightnessAdjust == null) return;
            brightnessAdjust.postExposure.Override(Mathf.Lerp(-0.55f, 0.60f, Brightness));
        }

        AudioSource HeartbeatSource()
        {
            if (heartbeatSource == null)
            {
                heartbeatSource = RiAudio.Source(gameObject, RiAudio.Heartbeat, true, 0f, 5f, false);
                heartbeatSource.Play();
            }
            return heartbeatSource;
        }

        // ---------------------------------------------------------------- evidence

        void ClearEvidence()
        {
            ActiveEvidenceZone = -1;
            ActiveEvidenceId = null;
            for (int i = 0; i < evidenceSpots.Count; i++) evidenceSpots[i].SetAvailable(false, null);
        }

        void SpawnEvidence()
        {
            ClearEvidence();
            if (Session == null || Session.Riddle == null) return;
            string zoneName = EvidenceZoneName(Session.Riddle);
            Zone zone = zoneName != null ? Flat.FindZone(zoneName) : null;
            if (zone == null)
            {
                Debug.LogError("[RIDEHLI] evidence zone not found: " + zoneName);
                return;
            }
            for (int i = 0; i < evidenceSpots.Count; i++)
            {
                if (evidenceSpots[i].zoneId == zone.Id)
                {
                    evidenceSpots[i].SetAvailable(true, Session.Riddle.EvidenceItemId);
                    ActiveEvidenceZone = zone.Id;
                    ActiveEvidenceId = Session.Riddle.EvidenceItemId;
                    Log("[RIDEHLI] evidence spawned zone=" + zoneName + " item=" + Session.Riddle.EvidenceItemId);
                    return;
                }
            }
            Debug.LogError("[RIDEHLI] no evidence anchor for zone " + zoneName);
        }

        string EvidenceZoneName(Paheli riddle)
        {
            string mapped;
            if (riddle != null && zoneByItem.TryGetValue(riddle.EvidenceItemId, out mapped)) return mapped;
            if (riddle == null) return null;
            switch (riddle.EvidenceItemId)
            {
                case "whistle_weight": return "Kitchen";
                case "empty_refill": return "Bedroom2";
                case "raddi_bundle": return "Balcony";
                case "dead_aa_cells": return "Bedroom1";
                case "distilled_water": return "Hallway";
                case "wax_plate": return "Bathroom";
            }
            return null;
        }

        public void PickUpEvidence(EvidenceSpot spot)
        {
            if (!spot.available) return;
            carriedZone = spot.zoneId;
            carriedId = spot.itemId;
            spot.SetAvailable(false, spot.itemId);
            ActiveEvidenceZone = -1;
            if (hud != null)
            {
                hud.SetCarried(Pretty(carriedId));
                hud.Flash("Saaman mila: " + Pretty(carriedId), "Evidence: " + carriedId);
                foundHi = Session != null && Session.Riddle != null ? Session.Riddle.EvidenceHintHinglish : null;
                foundEn = Session != null && Session.Riddle != null ? Session.Riddle.EvidenceHintEnglish : null;
                hud.ShowFound(foundHi, foundEn);
            }
        }

        string foundHi, foundEn;

        static string Pretty(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            return id.Replace('_', ' ');
        }

        public bool HasEvidence
        {
            get { return carriedId != null; }
        }

        // ---------------------------------------------------------------- computer / answers

        public string ComputerPrompt()
        {
            if (Session == null) return null;
            NightPhase phase = Session.Director.Phase;
            if (phase == NightPhase.Briefing) return "Padho / Read paheli";
            if (phase == NightPhase.PowerCut && carriedId != null) return "Saaman do / Deliver evidence";
            return null;
        }

        public void UseComputer()
        {
            if (Session == null) return;
            NightPhase phase = Session.Director.Phase;
            if (phase == NightPhase.Briefing)
            {
                if (hud != null && Session.Riddle != null)
                {
                    hud.ShowCrt(true, "AAJ KI PAHELI / TONIGHT'S PAHELI",
                        hud.CrtBodyText(Session.Riddle), hud.CrtHintText(Session.Riddle));
                }
                return;
            }
            if (phase == NightPhase.PowerCut && carriedId != null)
            {
                // The interact key/button can fire in the same frame as a teleport (hide spot,
                // smoke script), so refresh the survivor's zone before the safe-room check.
                ReportPlayer();
                if (Session.DeliverEvidence(SurvivorId))
                {
                    carriedId = null;
                    if (hud != null) hud.SetCarried("");
                    RiAudio.PlayAt(RiAudio.Beep, computer != null ? computer.position : transform.position, 0.8f, 12f);
                }
                else if (hud != null)
                {
                    hud.Flash("Pehle saaman lao.", "Bring the evidence first.");
                }
            }
        }

        public void AnswerPressed(int index)
        {
            if (Session == null) return;
            if (Session.Director.Phase != NightPhase.Answering) return;
            Session.SubmitAnswer(index);
            if (hud != null) hud.HideAnswer();
        }

        // ---------------------------------------------------------------- interaction

        void UpdateInteract()
        {
            if (player == null || hud == null) return;
            if (IsHiding)
            {
                focused = activeHide;
                hud.SetPrompt(activeHide != null ? activeHide.Prompt(this) : "Come out / Bahar aao");
                hud.SetInteract("hide");
                return;
            }
            IInteractable next = RiInteractables.Nearest(player.Eye, player.Forward, 2.4f, 0.3f);
            focused = next;
            string prompt = next != null ? next.Prompt(this) : null;
            hud.SetPrompt(prompt);
            hud.SetInteract(prompt);
        }

        public void InteractPressed()
        {
            if (focused == null) return;
            focused.Activate(this);
        }

        public void OnDoorChanged(DoorInteract door)
        {
            if (Session == null) return;
            Session.Flat.SetDoor(door.zoneA, door.zoneB, door.Closed);
            RiAudio.PlayAt(RiAudio.DoorCreak, door.transform.position, 0.55f, 14f, UnityEngine.Random.Range(0.94f, 1.08f));
        }

        public void TryHide(HideSpot spot)
        {
            if (IsHiding || spot == null || player == null) return;
            activeHide = spot;
            IsHiding = true;
            Vector3 anchor = spot.Anchor;
            int zone = spot.zoneId;
            Vector3 forward = spot.transform.forward;
            player.EnterHide(anchor, Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg);
            Session.MoveSurvivor(SurvivorId, zone, anchor.x, anchor.z, true);
            if (worldAudio != null) worldAudio.AlmirahOpened(spot.transform.position);
            if (hud != null)
            {
                hud.SetHidden(true);
                hud.SetSubtitle("Chhupa hua. Saans rok ke rakho.", "Hidden. Hold still.");
            }
        }

        public void LeaveHide()
        {
            if (!IsHiding) return;
            IsHiding = false;
            HideSpot spot = activeHide;
            activeHide = null;
            if (player != null)
            {
                Vector3 back = spot != null ? spot.transform.position + spot.transform.forward * 0.9f : player.transform.position;
                player.ExitHide(back);
            }
            if (hud != null)
            {
                hud.SetHidden(false);
                hud.SetSubtitle("", "");
            }
        }

        // ---------------------------------------------------------------- sound / entity

        public void PlayerStepped(float loudness, bool sprinting)
        {
            if (Session == null || IsHiding) return;
            Session.MakeNoise(SurvivorId, loudness);
            if (player == null) return;
            float volume = sprinting ? 0.55f : (loudness < 0.3f ? 0.24f : 0.4f);
            AudioClip[] set = loudness < 0.3f ? RiAudio.SneakSteps : (sprinting ? RiAudio.RunSteps : RiAudio.WalkSteps);
            RiAudio.PlayOne(set, player.transform.position + Vector3.down * 0.1f, volume, 9f, 0.09f);
        }

        public void ForceWhistle()
        {
            Whistle();
        }

        void Whistle()
        {
            if (Session == null || Flat == null) return;
            Vector3 point = cooker != null ? cooker.position : Vector3.zero;
            int zone = cooker != null ? ZoneVolume.IdAt(point) : Flat.FindZone("Kitchen").Id;
            if (zone < 0) zone = Flat.FindZone("Kitchen").Id;
            var sound = new SoundEvent(zone, point.x, point.z, SoundLevels.CookerWhistle, "cooker");
            LastWhistleHeard = Session.HearSound(sound);
            LastWhistleZone = zone;
            RiAudio.PlayOne(RiAudio.Whistles, point, 0.85f, 34f, 0.05f);
            if (worldAudio != null) worldAudio.SteamAt(point);
            Log("[RIDEHLI] cooker whistle zone=" + zone + " heard=" + LastWhistleHeard +
                " target=" + (Session.EntityTarget.HasTarget ? Session.EntityTarget.Zone.ToString() : "none"));
        }

        void UpdateAudio(float dt)
        {
            NightPhase phase = Session.Director.Phase;
            bool hunting = phase == NightPhase.PowerCut || phase == NightPhase.Answering || phase == NightPhase.PenaltyHunt;
            if (hunting)
            {
                cookerTimer -= dt;
                if (cookerTimer <= 0f)
                {
                    cookerTimer = UnityEngine.Random.Range(40f, 60f);
                    Whistle();
                }
            }

            if (player != null && Session != null && Session.Entity != null)
            {
                // Heartbeat only when it is actually hunting and close; the safe room is muffled.
                NightPhase now = Session.Director.Phase;
                bool dangerous = now == NightPhase.PowerCut || now == NightPhase.Answering || now == NightPhase.PenaltyHunt;
                float close = Mathf.Clamp01(1f - (PlayerDistance - 1.2f) / 7f);
                float proximity = dangerous ? close * close : 0f;
                if (IsHiding) proximity *= 0.6f;
                Survivor me = Session.GetSurvivor(SurvivorId);
                bool sameRoom = me != null && Session.Entity.Zone == me.Zone;
                if (me != null && me.Zone == Flat.SafeRoomZone) proximity *= 0.25f;
                // Only a pulse when it is in your room or right on top of you: a wall is a wall.
                if (!sameRoom && PlayerDistance > 3f) proximity = 0f;
                if (hud != null) hud.SetHeartbeat(proximity);
                AudioSource heart = HeartbeatSource();
                heart.volume = Mathf.Lerp(0.06f, 0.5f, proximity);
                heart.pitch = Mathf.Lerp(0.94f, 1.12f, proximity);

                NightPhase current = Session.Director.Phase;
                if (current == NightPhase.PenaltyHunt && Session.Director.WarningLeft > 0f)
                {
                    if (penaltyWarned >= 0f)
                    {
                        penaltyWarned += dt;
                        if (penaltyWarned >= 0.6f)
                        {
                            penaltyWarned = 0f;
                            RiAudio.PlayAt(RiAudio.StarterPing, computer != null ? computer.position : transform.position, 0.55f, 16f, 1.05f);
                            if (hud != null) hud.Flash("Inverter beep...", "Inverter beeping...");
                        }
                    }
                }
                else if (current == NightPhase.PenaltyHunt && Session.Director.WarningLeft <= 0f && penaltyWarned >= 0f)
                {
                    penaltyWarned = -1f;
                    SetLivingWarm(false);
                    if (hud != null)
                    {
                        hud.Flash("Andhera. Bhaago!", "The flat is dark. Run!");
                        hud.SetSubtitle("Living room ab safe nahi hai.", "The living room is no longer safe.");
                    }
                }
            }
        }

        void UpdatePresentation(float dt)
        {
            if (hud == null || Session == null) return;
            NightPhase phase = Session.Director.Phase;
            string label;
            switch (phase)
            {
                case NightPhase.Briefing: label = "BRIEFING"; break;
                case NightPhase.PowerCut: label = "POWER CUT"; break;
                case NightPhase.Answering: label = "JAWAB / ANSWER"; break;
                case NightPhase.PenaltyHunt: label = "BHAAGO / RUN"; break;
                case NightPhase.NightCleared: label = "RAAT CLEAR"; break;
                default: label = ""; break;
            }
            hud.SetPhase(label, Session.Director.TimeLeft);

            // CRT card while standing at the computer during the briefing.
            if (phase == NightPhase.Briefing && computer != null && player != null && Session.Riddle != null)
            {
                float d = Vector3.Distance(player.transform.position, computer.position);
                if (d < 2.6f)
                {
                    hud.ShowCrt(true, "AAJ KI PAHELI / TONIGHT'S PAHELI",
                        hud.CrtBodyText(Session.Riddle), hud.CrtHintText(Session.Riddle));
                }
                else hud.ShowCrt(false, "", "");
            }
            else if (phase != NightPhase.Briefing) hud.ShowCrt(false, "", "");

            if (IsHiding && hud != null) hud.SetHeartbeat(0.6f);
        }

        void UpdateShake(float dt)
        {
            if (viewCamera == null) return;
            if (shakeLeft > 0f)
            {
                shakeLeft -= dt;
                float amount = Mathf.Clamp01(shakeLeft) * 0.035f;
                viewCamera.transform.localPosition = new Vector3(
                    UnityEngine.Random.Range(-amount, amount),
                    UnityEngine.Random.Range(-amount, amount),
                    viewCamera.transform.localPosition.z);
                viewCamera.transform.localRotation = Quaternion.Euler(
                    UnityEngine.Random.Range(-amount, amount) * 60f, UnityEngine.Random.Range(-amount, amount) * 60f, 0f);
            }
        }

        // ---------------------------------------------------------------- smoke test

        static void Log(string line)
        {
            Debug.Log(line);
            if (Application.isEditor) return;
        }

        int smokePass;
        int smokeFail;

        void Check(string name, bool ok, string detail = "")
        {
            if (ok) smokePass++; else smokeFail++;
            Log("[RIDEHLI-SMOKE] " + (ok ? "PASS " : "FAIL ") + name + (string.IsNullOrEmpty(detail) ? "" : " (" + detail + ")"));
        }

        IEnumerator WaitPhase(NightPhase phase, float timeout)
        {
            float limit = Time.realtimeSinceStartup + timeout;
            while (Time.realtimeSinceStartup < limit)
            {
                if (Session != null && Session.Director.Phase == phase) yield break;
                yield return null;
            }
        }

        IEnumerator WaitNightPhase(int night, NightPhase phase, float timeout)
        {
            float limit = Time.realtimeSinceStartup + timeout;
            while (Time.realtimeSinceStartup < limit)
            {
                if (Session != null && Session.Director.Night == night && Session.Director.Phase == phase) yield break;
                yield return null;
            }
        }

        IEnumerator SmokeRoutine()
        {
            yield return new WaitForSeconds(0.4f);
            Time.timeScale = 8f;
            Log("[RIDEHLI-SMOKE] begin");

            if (player != null) { player.SetFrozen(false); }
            PlayPressed();
            yield return new WaitForSeconds(0.2f);
            Check("run started, night 1", Session != null && Session.Director.Night == 1 && Session.Director.Phase == NightPhase.Briefing);

            // Entity is parked during the smoke; its placement is scripted so distances are exact.
            if (entity != null) entity.SetMotorEnabled(false);

            yield return WaitNightPhase(1, NightPhase.PowerCut, 12f);
            Check("power cut reached on night 1", Session.Director.Phase == NightPhase.PowerCut);

            string expectedZone = EvidenceZoneName(Session.Riddle);
            Zone expected = Flat.FindZone(expectedZone);
            Check("evidence spawned in riddle zone", ActiveEvidenceZone == (expected != null ? expected.Id : -1) && HasEvidence == false,
                "zone=" + expectedZone + " active=" + ActiveEvidenceZone);
            EvidenceSpot active = null;
            for (int i = 0; i < evidenceSpots.Count; i++)
                if (evidenceSpots[i].zoneId == ActiveEvidenceZone) active = evidenceSpots[i];
            Check("evidence prop enabled", active != null && active.available && active.prop != null && active.prop.activeSelf);

            // Pick up and deliver: the wrong answer path.
            if (active != null)
            {
                if (player != null) player.Teleport(active.transform.position + new Vector3(0.4f, 0f, 0f), 0f);
                active.Activate(this);
            }
            Check("evidence carried", HasEvidence);
            if (player != null && computer != null) player.Teleport(computer.position + new Vector3(0f, 0f, 1.0f), 180f);
            UseComputer();
            yield return new WaitForSeconds(0.15f);
            Check("answer sheet opened", Session.Director.Phase == NightPhase.Answering,
                "phase=" + Session.Director.Phase + " zone=" + Session.GetSurvivor(SurvivorId).Zone);

            int wrong = (Session.Riddle.CorrectIndex + 1) % 4;
            AnswerPressed(wrong);
            yield return new WaitForSeconds(0.1f);
            Check("wrong answer starts penalty hunt", Session.Director.Phase == NightPhase.PenaltyHunt);
            yield return new WaitForSeconds(3.2f);
            Check("safe room unsafe after warning", !Session.Director.SafeRoomSafe, "warningLeft=" + Session.Director.WarningLeft.ToString("0.00"));

            yield return WaitNightPhase(2, NightPhase.Briefing, 12f);
            Check("night 2 briefing reached", Session.Director.Night == 2 && Session.Director.Phase == NightPhase.Briefing);
            yield return WaitNightPhase(2, NightPhase.PowerCut, 12f);
            Check("night 2 power cut", Session.Director.Phase == NightPhase.PowerCut);

            // Whistle betrays the kitchen. The motor is parked for the whole smoke, so put the
            // listener in the hallway: bathroom-to-kitchen is fully attenuated by two doors.
            if (player != null) player.Teleport(new Vector3(1.1f, 0.05f, 4.4f), 180f); // kitchen, roughly
            if (entity != null) entity.TeleportTo(ZoneVolume.Centre(1, new Vector3(0f, 0f, 3.3f)));
            yield return new WaitForSeconds(0.2f);
            ForceWhistle();
            yield return new WaitForSeconds(0.2f);
            int kitchen = Flat.FindZone("Kitchen").Id;
            bool heard = Session.Entity.LastHeardZone == kitchen ||
                         (Session.EntityTarget.HasTarget && Session.EntityTarget.Zone == kitchen);
            Check("whistle pulls entity toward kitchen", heard,
                "lastHeard=" + Session.Entity.LastHeardZone + " target=" + (Session.EntityTarget.HasTarget ? Session.EntityTarget.Zone.ToString() : "none"));

            // Hiding the almirah: a chase at zero distance still cannot catch a hidden player.
            HideSpot almirah = null;
            for (int i = 0; i < hideSpots.Count; i++)
                if (hideSpots[i].kindHinglish == "Almirah") almirah = hideSpots[i];
            if (almirah != null && player != null)
            {
                player.Teleport(almirah.transform.position + almirah.transform.forward * 0.7f, 0f);
                TryHide(almirah);
                Session.HearSound(new SoundEvent(almirah.zoneId, almirah.transform.position.x, almirah.transform.position.z, 0.95f, "smoke-noise"));
                if (entity != null)
                    Session.MoveEntity(almirah.zoneId, almirah.transform.position.x, almirah.transform.position.z);
                yield return new WaitForSeconds(0.3f);
                bool caughtHidden = Session.TryCatch(SurvivorId, 0.1f);
                Check("hidden player cannot be caught at zero distance", !caughtHidden && Session.GetSurvivor(SurvivorId).Hidden);
                // Step out with the entity still parked on the cupboard would catch us on the next
                // frame (distance 0, not hidden); real players walk away first. Move it off first.
                Session.MoveEntity(Flat.FindZone("Kitchen").Id, 1.1f, 4.4f);
                if (entity != null) entity.transform.position = new Vector3(1.1f, 0f, 4.4f);
                LeaveHide();
                yield return new WaitForSeconds(0.2f);
                Check("still alive after leaving a covered hide spot", Session.GetSurvivor(SurvivorId).Alive);
            }
            else Check("almirah hide spot found", false);

            // Night 2: deliver and answer correctly.
            for (int i = 0; i < evidenceSpots.Count; i++)
                if (evidenceSpots[i].zoneId == ActiveEvidenceZone) { evidenceSpots[i].Activate(this); break; }
            if (player != null && computer != null) player.Teleport(computer.position + new Vector3(0f, 0f, 1.0f), 180f);
            UseComputer();
            yield return new WaitForSeconds(0.15f);
            AnswerPressed(Session.Riddle.CorrectIndex);
            yield return new WaitForSeconds(0.2f);
            Check("correct answer clears night 2", Session.Director.Cleared || Session.Director.Phase == NightPhase.NightCleared ||
                Session.Director.Phase == NightPhase.NightEnded || Session.Director.Night == 3,
                "phase=" + Session.Director.Phase + " correct=" + Session.Run.CorrectAnswers);

            yield return WaitNightPhase(3, NightPhase.PowerCut, 14f);
            Check("night 3 reached", Session.Director.Night == 3);
            for (int i = 0; i < evidenceSpots.Count; i++)
                if (evidenceSpots[i].zoneId == ActiveEvidenceZone) { evidenceSpots[i].Activate(this); break; }
            if (player != null && computer != null) player.Teleport(computer.position + new Vector3(0f, 0f, 1.0f), 180f);
            UseComputer();
            yield return new WaitForSeconds(0.15f);
            AnswerPressed(Session.Riddle.CorrectIndex);
            float resultLimit = Time.realtimeSinceStartup + 8f;
            while (!Session.Run.IsOver && Time.realtimeSinceStartup < resultLimit) yield return null;
            Check("run reached a result", Session.Run.IsOver, "outcome=" + Session.Run.Outcome + " correct=" + Session.Run.CorrectAnswers);

            Time.timeScale = 1f;
            Log("[RIDEHLI-SMOKE] SUMMARY pass=" + smokePass + " fail=" + smokeFail);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}
