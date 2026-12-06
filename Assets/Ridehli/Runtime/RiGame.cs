using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
    public sealed class RiGame : MonoBehaviour, IAuthorityHost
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
        public RiBots bots;
        public RiGhostCamera ghostCamera;
        public Camera viewCamera;
        public Volume profileVolume;
        public GameObject lightsOnGroup;
        public GameObject livingWarmGroup;
        public Transform computer;
        public Transform cooker;
        public Transform livingSpawn;
        public float livingSpawnYaw = 180f;

        public RiHud Hud { get { return hud; } }

        public NightSession Session { get { return authority != null ? authority.Session : null; } }
        public RiAuthority Authority { get { return authority; } }
        public RiEntity Entity { get { return entity; } }
        public Flat Flat { get; private set; }
        public int SurvivorId { get; private set; } = -1;
        public bool IsHiding { get; private set; }
        public float PlayerDistance { get; private set; } = 99f;
        public bool SmokeMode { get; private set; }
        public int ActiveEvidenceZone { get; private set; } = -1;
        public string ActiveEvidenceId { get; private set; }
        public bool LastWhistleHeard { get; private set; }
        public int LastWhistleZone { get; private set; } = -1;

        /// <summary>True once the human is caught and the Dead Line console has taken over.</summary>
        public bool InDeadLine { get { return inDeadLine; } }

        /// <summary>Menu choice: 0-3 bot companions. Default 2.</summary>
        public int CompanionCount
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt("ridehli_companions", 2), 0, 3); }
        }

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

        RiAuthority authority;
        bool inDeadLine;
        bool deadAnswerOpen;
        bool pendingInteract;
        string shotFolder;
        int forcedCompanions = -1;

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

            // The flat scene is binary and baked, so the M2a cast is created at runtime: one
            // object that builds/executes the bots, one that drifts the dead player's camera.
            if (bots == null) bots = FindAnyObjectByType<RiBots>();
            if (bots == null)
            {
                var botsGo = new GameObject("Companions");
                botsGo.transform.SetParent(transform, false);
                bots = botsGo.AddComponent<RiBots>();
            }
            bots.game = this;
            if (ghostCamera == null) ghostCamera = FindAnyObjectByType<RiGhostCamera>();
            if (ghostCamera == null)
            {
                var ghostGo = new GameObject("GhostView");
                ghostGo.transform.SetParent(transform, false);
                ghostCamera = ghostGo.AddComponent<RiGhostCamera>();
            }
            if (viewCamera != null && !ghostCamera.Active) ghostCamera.Init(viewCamera);
        }

        void Start()
        {
            foreach (string arg in Environment.GetCommandLineArgs())
            {
                if (arg == "-ridehliNightSmoke") SmokeMode = true;
                else if (arg != null && arg.StartsWith("-ridehliShot:")) shotName = arg.Substring("-ridehliShot:".Length);
                else if (arg != null && arg.StartsWith("-ridehliShotDir:")) shotFolder = arg.Substring("-ridehliShotDir:".Length).Trim('"');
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
            ReportPlayer(SurvivorId);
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
            if (ghostCamera != null) ghostCamera.Deactivate();
            if (bots != null) bots.Despawn();
            inDeadLine = false;
            deadAnswerOpen = false;
            pendingInteract = false;
            if (hud != null) hud.HideDeadLine();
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

        public void TorchPressed() { if (player != null && !inDeadLine) player.ToggleTorch(); }

        public void SneakPressed() { if (player != null && !inDeadLine) player.ToggleSneak(); }

        /// <summary>Menu control: cycle 0-3 companions, remembered between launches.</summary>
        public void CycleCompanions()
        {
            int next = (CompanionCount + 1) % 4;
            PlayerPrefs.SetInt("ridehli_companions", next);
            PlayerPrefs.Save();
            if (hud != null) hud.RefreshCompanions(next);
        }

        /// <summary>A bot moved a stride: the same core noise path a person's footsteps take.</summary>
        public void BotStepped(int survivorId, float loudness, Vector3 position)
        {
            if (Session == null) return;
            Session.MakeNoise(survivorId, loudness);
        }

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

            // The authority owns the only session. Solo and host run the same driver; only the
            // transport in front of it will differ once Netcode arrives.
            int spawnZone = Flat.FindZone("Bathroom") != null ? Flat.FindZone("Bathroom").Id : 0;
            authority = new RiAuthority(Flat, seed, spawnZone, this);
            SurvivorId = authority.AddSurvivor("You", false);
            authority.SetPlayer(SurvivorId);
            int companions = forcedCompanions >= 0 ? forcedCompanions : CompanionCount;
            int[] botIds = new int[companions];
            for (int i = 0; i < companions; i++)
                botIds[i] = authority.AddSurvivor("Saathi " + (i + 1), true);
            authority.StartRun();

            started = true;
            runEnded = false;
            carriedZone = -1;
            carriedId = null;
            foundHi = null;
            foundEn = null;
            penaltyWarned = -1f;
            IsHiding = false;
            activeHide = null;
            inDeadLine = false;
            deadAnswerOpen = false;
            pendingInteract = false;
            cookerTimer = UnityEngine.Random.Range(40f, 60f);

            if (player != null)
            {
                player.SetFrozen(false);
                if (livingSpawn != null) player.Teleport(livingSpawn.position, livingSpawnYaw);
                player.ForceTorchOff();
            }
            if (bots != null) bots.Spawn(botIds);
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
            Log("[RIDEHLI] run start seed=" + seed + " companions=" + companions + " paheli=" +
                string.Join(",", Array.ConvertAll(chosen, p => p.EvidenceItemId)));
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
            if (!started || authority == null) return;

            // One place steps the core: RiAuthority, at a fixed 20 Hz. Everything below only
            // presents what the session already decided.
            authority.Tick(Time.deltaTime);
            DrainEvents();

            NightPhase phase = Session.Director.Phase;
            if (phase == NightPhase.NightEnded && runEnded) return;

            if (inDeadLine) UpdateDeadLine();
            else UpdateInteract();
            UpdatePresentation(Time.deltaTime);
            if (hud != null && player != null) hud.RefreshTorch(player.TorchOn);
            UpdateAudio(Time.deltaTime);
            UpdateShake(Time.deltaTime);
        }

        // ---------------------------------------------------------------- authority host

        /// <summary>RiPlayer hands its frame of input here; the authority consumes it on its next step.</summary>
        public void SubmitPlayerIntent(PlayerIntent intent)
        {
            if (authority == null) return;
            if (pendingInteract)
            {
                intent.Interact = true;
                intent.TargetId = FocusedTargetId;
                pendingInteract = false;
            }
            authority.Submit(intent);
        }

        public string FocusedTargetId
        {
            get { return RiInteractables.IdOf(focused); }
        }

        public void ApplyPlayerIntent(int survivorId, PlayerIntent intent, float stepSeconds)
        {
            if (player == null || survivorId != SurvivorId || inDeadLine) return;
            if (intent.TorchOn != player.TorchOn) player.SetTorch(intent.TorchOn);
            if (intent.SneakOn != player.SneakOn) player.SetSneak(intent.SneakOn);
            player.ApplyMove(new Vector2(intent.MoveX, intent.MoveY), stepSeconds);
            if (intent.Interact) ActivateTarget(intent.TargetId);
        }

        public void ActivateTarget(string targetId)
        {
            if (inDeadLine) return;
            IInteractable target = RiInteractables.Find(targetId) ?? focused;
            if (target == null) return;
            target.Activate(this);
        }

        public void ReportBots()
        {
            if (bots != null) bots.ReportPositions(Session);
        }

        public float DistanceTo(int survivorId)
        {
            if (entity == null) return -1f;
            if (survivorId == SurvivorId)
                return player != null ? Vector3.Distance(entity.transform.position, player.transform.position) : -1f;
            return bots != null ? bots.DistanceTo(survivorId) : -1f;
        }

        public void ExecuteBotIntent(BotIntent intent)
        {
            if (bots != null) bots.Execute(intent);
        }

        public void ReportPlayer(int survivorId)
        {
            if (player == null || Session == null) return;
            Vector3 p = player.transform.position;
            int zone = ZoneVolume.IdAt(p);
            if (zone < 0) zone = PlayerZoneFallback(p);
            Session.MoveSurvivor(survivorId, zone, p.x, p.z, IsHiding);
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

        /// <summary>
        /// The human is caught but a companion is still alive: the run is not lost, it changes
        /// game. Freeze the body, let the ghost camera go and hand the screen to the Dead Line.
        /// </summary>
        void EnterDeadLine()
        {
            if (inDeadLine) return;
            inDeadLine = true;
            deadAnswerOpen = false;
            pendingInteract = false;
            if (player != null)
            {
                if (IsHiding) LeaveHide();
                player.ForceTorchOff();
                player.SetFrozen(true);
            }
            if (hud != null)
            {
                int[] relayZones = new int[Session.Relays.RelayCount];
                string[] relayNames = new string[Session.Relays.RelayCount];
                for (int i = 0; i < relayZones.Length; i++)
                {
                    relayZones[i] = Session.Relays.GetRelayZone(i);
                    relayNames[i] = Session.Relays.GetRelayName(i);
                }
                hud.ShowDeadLine(zones.ToArray(), relayZones, relayNames);
                hud.SetHeartbeat(0f);
                hud.Flash("Aap pakde gaye. Aap ab Dead Line par ho.", "You were caught. You are on the Dead Line.");
            }
            if (ghostCamera != null) ghostCamera.Activate(new Vector3(0f, 0.2f, -2.2f));
            RiAudio.PlayAt(RiAudio.Sting, player != null ? player.transform.position : transform.position, 0.8f, 26f);
            Log("[RIDEHLI] dead line entered alive=" + Session.AliveCount + " moon=" + Session.Relays.ActiveDeadPlayer);
        }

        void UpdateDeadLine()
        {
            if (hud == null || Session == null) return;
            NightPhase phase = Session.Director.Phase;
            hud.RefreshDeadLine(Session.CreateDeadView(), RelayLine.CooldownSeconds, Session.Director.TimeLeft);

            // Evidence delivered by a surviving bot opens the same four-option answer sheet, at
            // the CRT: the dead know the answer sheet, never the correct option.
            if (phase == NightPhase.Answering && Session.Riddle != null)
            {
                if (!deadAnswerOpen)
                {
                    deadAnswerOpen = true;
                    hud.ShowAnswer(Session.Riddle, hud.EnglishPrimary, foundHi, foundEn);
                }
            }
            else if (deadAnswerOpen)
            {
                deadAnswerOpen = false;
                hud.HideAnswer();
            }
        }

        public void BroadcastPressed(int relayIndex, bool loud)
        {
            if (!inDeadLine || authority == null) return;
            bool accepted = authority.BroadcastAsDead(relayIndex, loud);
            if (hud == null) return;
            if (accepted)
                hud.DeadLineFlash("Relay chala.", "Relay rung.");
            else
                hud.DeadLineFlash("Abhi nahi. Cooldown ya baari nahi.", "Not yet: cooldown or not your turn.");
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
                        if (e.PlayerId == SurvivorId)
                        {
                            if (Session.AliveCount > 0) EnterDeadLine();
                            else BeginCaught();
                        }
                        else
                        {
                            if (bots != null) bots.OnBotDead(e.PlayerId);
                            if (hud != null)
                            {
                                if (inDeadLine) hud.DeadLineFlash("Ek saathi pakda gaya.", "A companion was caught.");
                                else hud.Flash("Ek saathi pakda gaya.", "A companion was caught.");
                            }
                        }
                        break;
                    case GameEventKind.BroadcastAccepted:
                        PlayRelaySound(e.Value, e.Zone, e.Flag);
                        if (hud != null)
                        {
                            string text = RelayDisplayName((int)e.Value) + " — " + (e.Flag ? "LOUD" : "soft");
                            if (inDeadLine) hud.DeadLineFlash("Relay: " + text, "Relay: " + text);
                        }
                        break;
                    case GameEventKind.ClueCaption:
                        if (hud != null)
                        {
                            if (inDeadLine) hud.ShowDeadClue(e.Text, e.Detail);
                            else hud.Flash(e.Text, e.Detail);
                        }
                        break;
                    case GameEventKind.RunResult:
                        runEnded = true;
                        finalWon = e.Flag;
                        if (hud != null && !caughtShown) hud.ShowEnd(finalWon, SummaryText());
                        break;
                    case GameEventKind.NightResult:
                        if (e.Flag && hud != null && !inDeadLine) hud.Flash("Sahi! Raat clear.", "Night cleared.");
                        else if (e.Flag && hud != null) hud.DeadLineFlash("Sahi! Raat clear.", "Night cleared.");
                        break;
                }
            }
        }

        string RelayDisplayName(int relayIndex)
        {
            if (Session == null || relayIndex < 0 || relayIndex >= Session.Relays.RelayCount) return "relay";
            string name = Session.Relays.GetRelayName(relayIndex);
            int zone = Session.Relays.GetRelayZone(relayIndex);
            string room = null;
            for (int i = 0; i < zones.Count; i++)
            {
                if (zones[i].zoneId == zone)
                {
                    room = string.IsNullOrEmpty(zones[i].zoneName) ? "Zone " + zone : zones[i].zoneName;
                    break;
                }
            }
            return string.IsNullOrEmpty(room) ? name : name + " (" + room + ")";
        }

        /// <summary>The relay is a real appliance: the knock is heard in the world, not in the UI.</summary>
        void PlayRelaySound(float relayIndex, int zone, bool loud)
        {
            int index = (int)relayIndex;
            Vector3 at = ZoneVolume.Centre(zone, transform.position);
            AudioClip clip = RiAudio.RelayClick;
            float volume = loud ? 0.9f : 0.5f;
            float pitch = 1f;
            switch (index)
            {
                case 0:
                    at = cooker != null ? cooker.position : at;
                    clip = RiAudio.CookerVent;
                    if (worldAudio != null) worldAudio.SteamAt(at);
                    break;
                case 1:
                    clip = RiAudio.FanSpinDown;
                    pitch = loud ? 0.9f : 1.05f;
                    break;
                default:
                    clip = RiAudio.InverterBeep;
                    pitch = loud ? 0.85f : 1f;
                    break;
            }
            RiAudio.PlayAt(clip, at, volume, loud ? 30f : 14f, pitch);
            RiAudio.PlayAt(RiAudio.RelayClick, at, loud ? 0.7f : 0.4f, 12f);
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
                    if (!inDeadLine && IsHiding) LeaveHide();
                    if (!inDeadLine) IsHiding = false;
                    if (player != null && !inDeadLine)
                    {
                        player.SetFrozen(false);
                        if (livingSpawn != null) player.Teleport(livingSpawn.position, livingSpawnYaw);
                    }
                    if (bots != null) bots.WarpAllToSafeRoom();
                    if (entity != null)
                    {
                        Zone bathZone = Session.Flat.FindZone("Bathroom");
                        if (bathZone != null) entity.TeleportTo(ZoneVolume.Centre(bathZone.Id, new Vector3(-1.6f, 0f, 3.4f)));
                    }
                    if (hud != null && !inDeadLine)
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
                    else if (hud != null)
                    {
                        hud.ShowDeadLine(zones.ToArray(), RelayZones(), RelayNames());
                        hud.DeadLineFlash("Nayi raat. Saathi zinda hain.", "A new night. Your companions are still alive.");
                    }
                    break;
                case NightPhase.PowerCut:
                    if (hud != null && !inDeadLine) hud.HideTips();
                    SetLightsOn(false);
                    SetLivingWarm(true);
                    SpawnEvidence();
                    if (hud != null && !inDeadLine)
                    {
                        hud.HideAnswer();
                        hud.ShowCrt(false, "", "");
                        hud.Flash("Bijli gayi!", "Power cut!");
                        hud.SetSubtitle("Andhera. Saaman dhoondo aur computer tak lao.", "Darkness. Find the evidence and bring it to the computer.");
                    }
                    else if (hud != null)
                    {
                        hud.DeadLineFlash("Bijli gayi. Ab tum bina jism ke ho.", "The power is out. You are a voice now.");
                    }
                    break;
                case NightPhase.Answering:
                    if (!inDeadLine && hud != null && Session.Riddle != null)
                    {
                        hud.HideAnswer();
                        hud.ShowAnswer(Session.Riddle, hud.EnglishPrimary, foundHi, foundEn);
                        hud.SetSubtitle("Jawab do.", "Answer now.");
                    }
                    // The dead path opens the same sheet from UpdateDeadLine, at the CRT.
                    break;
                case NightPhase.PenaltyHunt:
                    penaltyWarned = 0f;
                    if (hud != null)
                    {
                        hud.HideAnswer();
                        if (inDeadLine) hud.DeadLineFlash("Inverter mar raha hai!", "The inverter is dying!");
                        else
                        {
                            hud.Flash("Inverter mar raha hai!", "The inverter is dying!");
                            hud.SetSubtitle("Galat jawab. Ab bhaago.", "Wrong answer. Run.");
                        }
                    }
                    break;
                case NightPhase.NightCleared:
                    SetLightsOn(true);
                    SetLivingWarm(false);
                    if (hud != null)
                    {
                        hud.HideAnswer();
                        if (!inDeadLine)
                        {
                            hud.SetSubtitle("Sahi jawab. Bijli wapas.", "Correct. The lights return.");
                            hud.Flash("Sahi jawab!", "Correct!");
                        }
                    }
                    break;
                case NightPhase.NightEnded:
                    if (hud != null) hud.HideAnswer();
                    break;
            }
            ApplyMasks(phase);
            ApplyFans(phase);
        }

        int[] RelayZones()
        {
            int count = Session != null ? Session.Relays.RelayCount : 0;
            int[] relayZones = new int[count];
            for (int i = 0; i < count; i++) relayZones[i] = Session.Relays.GetRelayZone(i);
            return relayZones;
        }

        string[] RelayNames()
        {
            int count = Session != null ? Session.Relays.RelayCount : 0;
            string[] relayNames = new string[count];
            for (int i = 0; i < count; i++) relayNames[i] = Session.Relays.GetRelayName(i);
            return relayNames;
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
                    // Tell the host where it is: the core's search dwell is how a bot finds it.
                    if (Authority != null) Authority.SetEvidenceZone(zone.Id);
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
            // The interact can fire in the same frame as a teleport, so refresh the room first.
            ReportPlayer(SurvivorId);
            // The host records the find so bots learn the team has it (and stop searching it).
            if (Session != null) Session.TryPickUpEvidence(SurvivorId);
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
            if (phase == NightPhase.PowerCut && carriedId != null && !inDeadLine)
            {
                // The interact key/button can fire in the same frame as a teleport (hide spot,
                // smoke script), so refresh the survivor's zone before the safe-room check.
                ReportPlayer(SurvivorId);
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
            if (inDeadLine || player == null) return;
            // The button/key does not touch the world: it becomes an intent the authority runs.
            pendingInteract = true;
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

            if (player != null && Session.Entity != null && !inDeadLine)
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
            if (inDeadLine)
            {
                hud.SetHeartbeat(0f);
                return;
            }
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
            if (viewCamera == null || inDeadLine) return;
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
            // Run one keeps the original single-survivor script so the M1 checks stay exact.
            forcedCompanions = 0;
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
            yield return new WaitForSeconds(3.6f);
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

            // ------------------------------------------------------------ M2a: bots and the Dead Line
            // A fresh run with two companions. The human dies first so the console path is the
            // one under test; the bots then carry the night.
            ResetRunForSmoke(2);
            yield return new WaitForSeconds(0.3f);
            Check("two companions spawned in the flat",
                bots != null && bots.Count == 2 && bots.AliveCount == 2 &&
                Session.Seats.BotCount == 2 && Session.Survivors.Length == 3,
                "bodies=" + (bots != null ? bots.Count : 0) + " bots=" + Session.Seats.BotCount);
            if (entity != null) entity.SetMotorEnabled(false);

            yield return WaitNightPhase(1, NightPhase.PowerCut, 12f);
            Check("companion run reached the power cut", Session.Director.Phase == NightPhase.PowerCut);

            int[] companionIds = bots.BotIds;
            int doomedBot = companionIds[0];
            int courierBot = companionIds[1];

            // Photograph the cast while the torch is on: one companion in the hallway, seen from
            // the player's eye, then the dark console once the human is dead.
            // Photograph the cast while the torch is on: two companions standing in the living room,
            // seen from the same eye position the earlier "living" staging shot used.
            int hallway = ZoneVolume.IdAt(new Vector3(0.05f, 0.05f, 3.9f));
            if (hallway < 0) hallway = Flat.FindZone("Hallway").Id;
            Vector3 hallwayCentre = ZoneVolume.Centre(hallway, new Vector3(0f, 0f, 2.5f));
            float slowScale = Time.timeScale;
            Time.timeScale = 1f;
            bots.Frozen = true;
            bots.TeleportTo(doomedBot, new Vector3(0.10f, 0f, -3.00f));
            bots.TeleportTo(courierBot, new Vector3(0.55f, 0f, -2.35f));
            if (player != null)
            {
                player.Teleport(new Vector3(0.35f, 0.05f, -4.6f), 6f);
                player.SetTorch(true);
            }
            yield return new WaitForSecondsRealtime(0.3f);
            yield return CaptureShot("bots-flat.bmp");
            bots.Frozen = false;
            Time.timeScale = slowScale;

            // The human is taken away from the inverter-lit safe room: the entity may not enter
            // the living room during a power cut, so the catch happens in the hallway.
            int deathZone = hallway;
            Vector3 deathSpot = ZoneVolume.Centre(deathZone, hallwayCentre);
            bots.TeleportTo(courierBot, ZoneVolume.Centre(Flat.FindZone("Bathroom").Id, hallwayCentre));
            if (player != null) player.ForceTorchOff();
            if (entity != null)
            {
                entity.TeleportTo(deathSpot);
                Session.MoveEntity(deathZone, deathSpot.x, deathSpot.z);
            }
            if (player != null) player.Teleport(deathSpot, 180f);
            yield return null;
            bool deathNoise = Session.MakeNoise(SurvivorId, 1f);
            Log("[RIDEHLI-SMOKE] death attempt noise=" + deathNoise +
                " playerZone=" + Session.GetSurvivor(SurvivorId).Zone +
                " entityZone=" + Session.Entity.Zone + " state=" + Session.Entity.State +
                " dist=" + DistanceTo(SurvivorId).ToString("0.00") +
                " entityPos=" + (entity != null ? entity.transform.position.ToString() : "-"));
            yield return new WaitForSeconds(0.4f);
            Log("[RIDEHLI-SMOKE] after death wait state=" + Session.Entity.State + " alive=" + Session.GetSurvivor(SurvivorId).Alive);
            Check("human death switches to the dead console",
                InDeadLine && hud != null && hud.DeadLineVisible &&
                !Session.GetSurvivor(SurvivorId).Alive && Session.AliveCount == 2,
                "deadline=" + InDeadLine + " hud=" + (hud != null && hud.DeadLineVisible) + " alive=" + Session.AliveCount);
            Check("ghost camera drifts over the flat", ghostCamera != null && ghostCamera.Active);
            yield return CaptureShot("dead-console.bmp");

            // A relay knock must reach the entity in the relay's own room, and the shared cooldown
            // must reject the very next knock.
            int relayZone = Session.Relays.GetRelayZone(0);
            Vector3 relayCentre = ZoneVolume.Centre(relayZone, hallwayCentre);
            if (entity != null)
            {
                entity.TeleportTo(relayCentre);
                Session.MoveEntity(relayZone, relayCentre.x, relayCentre.z);
            }
            yield return null;
            int beforeHeard = Session.Entity.LastHeardZone;
            BroadcastPressed(0, true);
            yield return null;
            bool heardRelay = Session.Entity.LastHeardZone == relayZone;
            Check("relay broadcast heard by the entity", heardRelay,
                "relayZone=" + relayZone + " lastHeard=" + Session.Entity.LastHeardZone + " before=" + beforeHeard);
            Check("first broadcast carries the clue to the dead screen",
                Session.Relays.ClueUsed && hud != null && hud.DeadClueVisible);
            bool secondAccepted = Authority != null && Authority.BroadcastAsDead(1, true);
            Check("relay cooldown enforced", !secondAccepted && Session.Relays.CooldownLeft > 10f,
                "cooldown=" + Session.Relays.CooldownLeft.ToString("0.0"));

            // A living bot finds the evidence through the ordinary search dwell and carries it home.
            if (!Session.Evidence.Found)
            {
                int courier = Session.GetSurvivor(courierBot).Alive ? courierBot : doomedBot;
                Vector3 evidenceCentre = ZoneVolume.Centre(Session.Evidence.Zone, hallwayCentre);
                bots.TeleportTo(courier, evidenceCentre);
                yield return new WaitForSeconds(4.0f);
            }
            Check("a companion found the evidence", Session.Evidence.Found && Session.Evidence.CarrierId >= 0,
                "found=" + Session.Evidence.Found + " carrier=" + Session.Evidence.CarrierId);
            int carrier = Session.Evidence.CarrierId;
            if (carrier >= 0 && carrier != SurvivorId)
            {
                bots.TeleportTo(carrier, ZoneVolume.Centre(Flat.SafeRoomZone, deathSpot));
                yield return new WaitForSeconds(2.0f);
            }
            Check("a companion delivered the evidence", Session.Director.Phase == NightPhase.Answering,
                "phase=" + Session.Director.Phase + " deliveries=" + Authority.BotDeliveries);
            Check("dead player gets the same four options", hud != null && hud.AnswerVisible);
            AnswerPressed(Session.Riddle.CorrectIndex);
            yield return new WaitForSeconds(0.2f);
            Check("dead human answers from the console", Session.Director.Cleared || Session.Director.Phase == NightPhase.NightCleared ||
                Session.Director.Night == 2, "phase=" + Session.Director.Phase + " deliveries=" + Authority.BotDeliveries);

            yield return WaitNightPhase(2, NightPhase.PowerCut, 14f);
            Check("companions carry the run into night 2", Session.Director.Night == 2 && Session.Director.Phase == NightPhase.PowerCut);

            // Permanent bot death, through the authority's own catch pass: make it the entity's
            // chase source, then put its body on top of the entity for one fixed step.
            Vector3 catchSpot = ZoneVolume.Centre(Flat.FindZone("Kitchen").Id, hallwayCentre);
            bots.TeleportTo(doomedBot, catchSpot);
            if (entity != null)
            {
                entity.TeleportTo(catchSpot);
                Session.MoveEntity(Flat.FindZone("Kitchen").Id, catchSpot.x, catchSpot.z);
            }
            yield return null;
            Session.MakeNoise(doomedBot, 1f);
            yield return null;
            bots.TeleportTo(doomedBot, entity != null ? entity.transform.position : catchSpot);
            yield return null;
            yield return null;
            Check("a companion can be caught permanently", !Session.GetSurvivor(doomedBot).Alive,
                "alive=" + Session.GetSurvivor(doomedBot).Alive);

            bots.TeleportTo(courierBot, catchSpot);
            if (entity != null)
            {
                entity.TeleportTo(catchSpot);
                Session.MoveEntity(Flat.FindZone("Kitchen").Id, catchSpot.x, catchSpot.z);
            }
            yield return null;
            Session.MakeNoise(courierBot, 1f);
            yield return null;
            bots.TeleportTo(courierBot, entity != null ? entity.transform.position : catchSpot);
            yield return null;
            yield return null;
            Check("all living caught ends the run lost",
                Session.AliveCount == 0 && Session.Run.Outcome == RunOutcome.Lost && runEnded,
                "alive=" + Session.AliveCount + " outcome=" + Session.Run.Outcome);

            Time.timeScale = 1f;
            Log("[RIDEHLI-SMOKE] SUMMARY pass=" + smokePass + " fail=" + smokeFail);
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        // ---------------------------------------------------------------- smoke helpers

        string ShotPath(string name)
        {
            string folder = shotFolder;
            if (string.IsNullOrEmpty(folder))
                folder = Path.Combine(Application.dataPath, "../Logs/m2a");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, name);
        }

        IEnumerator CaptureShot(string name)
        {
            string path = ShotPath(name);
            // ScreenCapture/ImageConversion are not in this editor's module set, so read the
            // finished backbuffer (which includes the uGUI console) and write a 24-bit BMP.
            yield return new WaitForEndOfFrame();
            int width = Mathf.Max(1, Screen.width);
            int height = Mathf.Max(1, Screen.height);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            texture.Apply();
            try
            {
                WriteBmp(path, texture);
            }
            catch (Exception failure)
            {
                Debug.LogWarning("[RIDEHLI-SHOT] failed: " + failure.Message);
            }
            Destroy(texture);
            Check("screenshot " + name, File.Exists(path) && new FileInfo(path).Length > 0, path);
            Log("[RIDEHLI-SHOT] " + path);
        }

        /// <summary>Minimal 24-bit bottom-up BMP; no image modules required.</summary>
        static void WriteBmp(string path, Texture2D texture)
        {
            int width = texture.width;
            int height = texture.height;
            Color32[] pixels = texture.GetPixels32();
            int rowSize = (width * 3 + 3) & ~3;
            int dataSize = rowSize * height;
            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(new[] { (byte)'B', (byte)'M' });
                writer.Write(54 + dataSize);
                writer.Write(0);
                writer.Write(54);
                writer.Write(40);
                writer.Write(width);
                writer.Write(height);
                writer.Write((short)1);
                writer.Write((short)24);
                writer.Write(0);
                writer.Write(dataSize);
                writer.Write(2835);
                writer.Write(2835);
                writer.Write(0);
                writer.Write(0);
                byte[] row = new byte[rowSize];
                for (int y = 0; y < height; y++)
                {
                    Array.Clear(row, 0, rowSize);
                    int offset = y * width;
                    for (int x = 0; x < width; x++)
                    {
                        Color32 colour = pixels[offset + x];
                        row[x * 3] = colour.b;
                        row[x * 3 + 1] = colour.g;
                        row[x * 3 + 2] = colour.r;
                    }
                    writer.Write(row);
                }
            }
        }

        /// <summary>Fresh run without StopAllCoroutines, so the smoke script can keep going.</summary>
        void ResetRunForSmoke(int companions)
        {
            if (entity != null) entity.SetMotorEnabled(true);
            if (ghostCamera != null) ghostCamera.Deactivate();
            if (bots != null) bots.Despawn();
            inDeadLine = false;
            deadAnswerOpen = false;
            pendingInteract = false;
            if (hud != null)
            {
                hud.HideDeadLine();
                hud.HideAnswer();
            }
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
            forcedCompanions = companions;
            StartRun(20260117);
        }
    }
}
