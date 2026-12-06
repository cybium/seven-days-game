using System;
using System.Collections.Generic;

namespace Ridehli.Core
{
    /// <summary>
    /// Host-authoritative simulation of the whole night loop: the flat, the survivors, the entity,
    /// the three-night run and the Dead Line. It is pure C#, seeded and frame-rate independent, so
    /// a Netcode for Game Objects host can own the only instance and replicate its GameEvents.
    ///
    /// Unity conventions: it reports survivor and entity positions in, and reads back
    /// <see cref="EntityTarget"/> and the event queue out. The core never reads a clock.
    /// </summary>
    public sealed class NightSession
    {
        private readonly List<Survivor> survivors = new List<Survivor>();
        private readonly GameEventQueue events = new GameEventQueue();
        private readonly BotIntentQueue botIntents = new BotIntentQueue();
        private readonly SeatTable seats = new SeatTable();
        private readonly EvidenceState evidence = new EvidenceState();
        private readonly SearchLog search = new SearchLog();
        private readonly Dictionary<int, LivingBotPolicy> livingPolicies = new Dictionary<int, LivingBotPolicy>();
        private readonly Dictionary<int, DeadBotPolicy> deadPolicies = new Dictionary<int, DeadBotPolicy>();
        private readonly SeededRandom random;
        private readonly EntityBrain entity;
        private readonly NightDirector director;
        private readonly RelayLine relays;
        private readonly RunProgress run;
        private readonly int spawnZone;
        private readonly int seed;

        private MoveTarget entityTarget;
        private Paheli riddle;
        private int resolvedNight;
        private int lastHeardZone;
        private SoundEvent lastSound;
        private bool hasLastSound;
        private float sinceHeard;
        private bool started;

        public NightSession(Flat flat, int seed)
            : this(flat, seed, ResolveSpawn(flat))
        {
        }

        public NightSession(Flat flat, int seed, int entitySpawnZone)
        {
            if (flat == null)
                throw new ArgumentNullException("flat");
            flat.GetZone(entitySpawnZone);

            Flat = flat;
            spawnZone = entitySpawnZone;
            this.seed = seed;
            random = new SeededRandom(seed);
            entity = new EntityBrain(flat, random, events);
            director = new NightDirector(events);
            relays = new RelayLine(RelayZonesOf(flat), RelayNames());
            run = new RunProgress();
            lastHeardZone = -1;
            sinceHeard = float.MaxValue;
        }

        public Flat Flat { get; private set; }

        public GameEventQueue Events
        {
            get { return events; }
        }

        public EntityBrain Entity
        {
            get { return entity; }
        }

        public NightDirector Director
        {
            get { return director; }
        }

        public RelayLine Relays
        {
            get { return relays; }
        }

        public RunProgress Run
        {
            get { return run; }
        }

        /// <summary>Who occupies each chair: a person or a bot. Survivors are bound to seats for the run.</summary>
        public SeatTable Seats
        {
            get { return seats; }
        }

        /// <summary>The night's evidence item as the host knows it. Never hand this to a bot.</summary>
        public EvidenceState Evidence
        {
            get { return evidence; }
        }

        /// <summary>The team's shared search memory: swept rooms and per-survivor dwell.</summary>
        public SearchLog Search
        {
            get { return search; }
        }

        /// <summary>Bot decisions for Unity to execute; drained by the presentation layer.</summary>
        public BotIntentQueue BotIntents
        {
            get { return botIntents; }
        }

        /// <summary>The night's paheli, or null before the run starts.</summary>
        public Paheli Riddle
        {
            get { return riddle; }
        }

        /// <summary>Where the entity body should walk next; Unity moves it, not the core.</summary>
        public MoveTarget EntityTarget
        {
            get { return entityTarget; }
        }

        /// <summary>Entity base-speed multiplier for this night; pass it to the Unity motor.</summary>
        public float SpeedMultiplier
        {
            get { return run.SpeedMultiplier; }
        }

        public int AliveCount
        {
            get
            {
                int alive = 0;
                for (int i = 0; i < survivors.Count; ++i)
                {
                    if (survivors[i].Alive)
                        ++alive;
                }
                return alive;
            }
        }

        public Survivor[] Survivors
        {
            get { return survivors.ToArray(); }
        }

        public Survivor GetSurvivor(int survivorId)
        {
            for (int i = 0; i < survivors.Count; ++i)
            {
                if (survivors[i].Id == survivorId)
                    return survivors[i];
            }
            return null;
        }

        /// <summary>Register a survivor before <see cref="StartRun"/>. Returns its id.</summary>
        public int AddSurvivor(string name)
        {
            if (started)
                throw new InvalidOperationException("Survivors must be added before the run starts.");
            Survivor survivor = new Survivor(survivors.Count, name);
            survivors.Add(survivor);
            seats.Add(survivor.Id);
            return survivor.Id;
        }

        /// <summary>Open night one. The host calls this once per run.</summary>
        public void StartRun()
        {
            if (started)
                throw new InvalidOperationException("The run has already started.");
            if (survivors.Count == 0)
                throw new InvalidOperationException("Add at least one survivor before starting.");
            started = true;
            StartNight(1);
        }

        public void Tick(float dt)
        {
            if (!started || dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
                return;

            if (sinceHeard < float.MaxValue)
                sinceHeard += dt;

            director.Tick(dt);

            bool hunting = HuntingActive();
            entity.CanEnterSafeRoom = !director.SafeRoomSafe;
            if (hunting)
                entity.Wake();
            else
                entity.Sleep();

            entityTarget = entity.Tick(dt);
            relays.Tick(dt);
            ResolveNightEnd();
        }

        /// <summary>Unity reports a survivor's room, position and hiding state.</summary>
        public bool MoveSurvivor(int survivorId, int zone, float x, float z, bool hidden)
        {
            Survivor survivor = GetSurvivor(survivorId);
            if (survivor == null || !survivor.Alive)
                return false;
            Flat.GetZone(zone);
            survivor.Place(zone, x, z);
            survivor.SetHidden(hidden);
            return true;
        }

        /// <summary>Unity reports the entity body's authoritative room and position.</summary>
        public void MoveEntity(int zone, float x, float z)
        {
            entity.Place(zone, x, z);
        }

        /// <summary>Convenience: a survivor's own footsteps or prop noise at their position.</summary>
        public bool MakeNoise(int survivorId, float loudness)
        {
            Survivor survivor = GetSurvivor(survivorId);
            if (survivor == null || !survivor.Alive || survivor.Zone < 0)
                return false;
            return HearSound(new SoundEvent(survivor.Zone, survivor.X, survivor.Z, loudness, survivor.SourceId));
        }

        /// <summary>Feed an arbitrary world sound to the entity; true when it was audible.</summary>
        public bool HearSound(SoundEvent sound)
        {
            if (!entity.Hear(sound))
                return false;
            lastHeardZone = sound.Zone;
            lastSound = sound;
            hasLastSound = true;
            sinceHeard = 0f;
            float level = Hearing.PerceivedLevel(Flat, sound, entity.Zone, entity.X, entity.Z);
            events.Enqueue(GameEvent.SoundHeard(director.Night, sound.Zone, level, sound.SourceId));
            return true;
        }

        /// <summary>
        /// Unity reports how far the entity is from this survivor. The core decides whether that is
        /// a catch, kills them permanently and ends the run if nobody is left.
        /// </summary>
        public bool TryCatch(int survivorId, float distance)
        {
            Survivor survivor = GetSurvivor(survivorId);
            if (survivor == null || !survivor.Alive)
                return false;
            if (survivor.Zone != entity.Zone)
                return false;
            if (!entity.TryCatch(survivor.SourceId, distance, survivor.Hidden))
                return false;

            survivor.Kill();
            events.Enqueue(GameEvent.PlayerCaught(director.Night, survivor.Id, survivor.Zone));
            relays.SetDead(DeadIds());

            if (AliveCount == 0)
            {
                run.AllSurvivorsCaught();
                director.Abort();
                events.Enqueue(GameEvent.RunResult(false));
            }
            return true;
        }

        /// <summary>Evidence reached the computer in the safe room; opens the answer window.</summary>
        public bool DeliverEvidence(int survivorId)
        {
            Survivor survivor = GetSurvivor(survivorId);
            if (survivor == null || !survivor.Alive)
                return false;
            int safe = Flat.SafeRoomZone;
            if (safe >= 0 && survivor.Zone != safe)
                return false;
            if (!director.BringEvidence())
                return false;
            evidence.MarkDelivered();
            return true;
        }

        /// <summary>The living group's single answer for the night.</summary>
        public bool SubmitAnswer(int optionIndex)
        {
            if (riddle == null || optionIndex < 0 || optionIndex >= riddle.Options.Length)
                return false;
            return director.Answer(riddle.IsCorrect(optionIndex));
        }

        /// <summary>
        /// A dead survivor's relay knock. The first accepted broadcast of the night also captions
        /// the clue to the living; every broadcast is a sound the entity can hear.
        /// </summary>
        public bool Broadcast(int deadPlayerId, int relayIndex, BroadcastMode mode)
        {
            Survivor survivor = GetSurvivor(deadPlayerId);
            if (survivor == null || survivor.Alive)
                return false;
            if (!HuntingActive())
                return false;

            BroadcastResult result = relays.TryBroadcast(deadPlayerId, relayIndex, mode);
            if (!result.Accepted)
                return false;

            events.Enqueue(GameEvent.BroadcastAccepted(
                director.Night, deadPlayerId, relayIndex, result.Sound.Zone, mode == BroadcastMode.Loud));
            if (result.CarriesClue)
                events.Enqueue(GameEvent.ClueCaption(director.Night, deadPlayerId, result.ClueHinglish, result.ClueEnglish));
            HearSound(result.Sound);
            return true;
        }

        /// <summary>What a dead survivor's screen may show this frame.</summary>
        public DeadView CreateDeadView()
        {
            int[] zoneCounts = new int[Flat.ZoneCount];
            for (int i = 0; i < survivors.Count; ++i)
            {
                Survivor survivor = survivors[i];
                if (survivor.Alive && survivor.Zone >= 0 && survivor.Zone < zoneCounts.Length)
                    ++zoneCounts[survivor.Zone];
            }

            int[] relayZones = new int[relays.RelayCount];
            for (int i = 0; i < relayZones.Length; ++i)
                relayZones[i] = relays.GetRelayZone(i);

            return new DeadView(
                director.Night,
                director.Phase,
                relays.CooldownLeft,
                relays.InactivityLeft,
                relays.ActiveDeadPlayer,
                relays.ClueUsed,
                lastHeardZone,
                relayZones,
                zoneCounts,
                DeadIds().ToArray());
        }

        /// <summary>
        /// Host places tonight's evidence in a room. Only the authority may call this; bots are
        /// never told the room, they only learn the item was there once a search finishes in it.
        /// </summary>
        public void SetEvidenceZone(int zone)
        {
            Flat.GetZone(zone);
            evidence.SetZone(zone);
        }

        /// <summary>Unity reports that a person finished searching a room by hand.</summary>
        public void MarkZoneSearched(int zone)
        {
            Flat.GetZone(zone);
            search.MarkSearched(zone);
        }

        /// <summary>
        /// A search finished in this survivor's room. True when it was the item's room and the
        /// survivor now carries the item; false for every other room, so this cannot leak the place.
        /// </summary>
        public bool TryPickUpEvidence(int survivorId)
        {
            Survivor survivor = GetSurvivor(survivorId);
            if (survivor == null || !survivor.Alive || survivor.Zone < 0)
                return false;
            if (!evidence.TryFind(survivorId, survivor.Zone))
                return false;
            search.MarkSearched(survivor.Zone);
            return true;
        }

        /// <summary>
        /// Let every bot seat decide once. Decisions land in <see cref="BotIntents"/> for Unity to
        /// execute; nothing here moves a survivor or a body. Call after <see cref="Tick"/> with the
        /// same dt, so the bots see the phase and clock the host just produced.
        /// </summary>
        public void TickBots(float dt)
        {
            if (!started || dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
                return;

            int safe = Flat.SafeRoomZone;
            Seat[] all = seats.All;
            for (int i = 0; i < all.Length; ++i)
            {
                Seat seat = all[i];
                if (!seat.IsBot)
                    continue;

                Survivor survivor = GetSurvivor(seat.SurvivorId);
                if (survivor == null)
                    continue;

                if (survivor.Alive)
                    TickLivingBot(survivor, safe, dt);
                else
                    TickDeadBot(seat.SurvivorId, dt);
            }
        }

        private void TickLivingBot(Survivor survivor, int safe, float dt)
        {
            LivingBotView view = BuildLivingView(survivor, safe);
            BotIntent intent = LivingPolicyFor(survivor.Id).Tick(view, dt);

            // Standing in the room you were told to search is the search: the dwell timer runs here,
            // and only a finished search may discover the item. Nothing peeks at the answer first.
            if (intent.Kind == BotIntentKind.MoveToZone || intent.Kind == BotIntentKind.MoveToPoint)
            {
                bool exploring = director.Phase == NightPhase.PowerCut && !evidence.Found &&
                                 survivor.Zone == intent.Zone && survivor.Zone != safe;
                if (exploring && search.Advance(survivor.Id, survivor.Zone, dt))
                    TryPickUpEvidence(survivor.Id);
            }

            if (intent.HasIntent)
                botIntents.Enqueue(intent);
        }

        private void TickDeadBot(int survivorId, float dt)
        {
            BotIntent intent = DeadPolicyFor(survivorId).Tick(CreateDeadView(), Flat, dt);
            if (intent.Kind != BotIntentKind.BroadcastRelay)
                return;

            // The session is still the authority: rotation, cooldown and phase are checked there.
            BroadcastMode mode = intent.Loud ? BroadcastMode.Loud : BroadcastMode.Soft;
            if (Broadcast(survivorId, intent.RelayIndex, mode))
                botIntents.Enqueue(intent);
        }

        private LivingBotView BuildLivingView(Survivor survivor, int safe)
        {
            int[] teammateZones = new int[survivors.Count];
            int[] teammateIds = new int[survivors.Count];
            int count = 0;
            for (int i = 0; i < survivors.Count; ++i)
            {
                Survivor other = survivors[i];
                if (other.Id == survivor.Id || !other.Alive)
                    continue;
                teammateIds[count] = other.Id;
                teammateZones[count] = other.Zone;
                ++count;
            }
            if (count != teammateIds.Length)
            {
                Array.Resize(ref teammateIds, count);
                Array.Resize(ref teammateZones, count);
            }

            // A bot only knows about a cue if its own ears would have picked it up from where it stands.
            int heardZone = -1;
            float heardAge = float.MaxValue;
            if (hasLastSound && sinceHeard < float.MaxValue &&
                Hearing.IsAudible(Flat, lastSound, survivor.Zone, survivor.X, survivor.Z))
            {
                heardZone = lastSound.Zone;
                heardAge = sinceHeard;
            }

            return new LivingBotView(
                survivor.Id, survivor.Zone, survivor.X, survivor.Z, survivor.Hidden,
                director.Phase, director.TimeLeft, safe,
                teammateIds, teammateZones, search.ToArray(),
                heardZone, heardAge, evidence.Found, evidence.CarrierId, Flat);
        }

        private LivingBotPolicy LivingPolicyFor(int survivorId)
        {
            LivingBotPolicy policy;
            if (!livingPolicies.TryGetValue(survivorId, out policy))
            {
                policy = new LivingBotPolicy();
                livingPolicies.Add(survivorId, policy);
            }
            return policy;
        }

        private DeadBotPolicy DeadPolicyFor(int survivorId)
        {
            DeadBotPolicy policy;
            if (!deadPolicies.TryGetValue(survivorId, out policy))
            {
                policy = new DeadBotPolicy(survivorId, BotSeed(survivorId));
                deadPolicies.Add(survivorId, policy);
            }
            return policy;
        }

        /// <summary>A seat's own stream, so two bots of the same run never share a coin flip.</summary>
        private int BotSeed(int survivorId)
        {
            unchecked
            {
                return seed * 31 + survivorId * 7919 + 17;
            }
        }

        private bool HuntingActive()
        {
            return director.Phase == NightPhase.PowerCut ||
                   director.Phase == NightPhase.Answering ||
                   director.Phase == NightPhase.PenaltyHunt;
        }

        private void ResolveNightEnd()
        {
            if (director.Phase != NightPhase.NightEnded || resolvedNight == director.Night)
                return;
            resolvedNight = director.Night;
            if (run.IsOver)
                return;

            if (!director.Aborted)
                run.RecordAnswer(director.Cleared);
            run.CompleteNight(AliveCount);

            if (run.IsOver)
            {
                events.Enqueue(GameEvent.RunResult(run.Outcome == RunOutcome.Won));
                return;
            }
            StartNight(run.Night);
        }

        private void StartNight(int night)
        {
            riddle = SamplePaheliSet.ForNight(night);
            director.Begin(night);
            entity.ResetForNight(night, spawnZone, 0f, 0f);
            entity.CanEnterSafeRoom = false;
            entityTarget = MoveTarget.None;
            lastHeardZone = -1;
            lastSound = new SoundEvent(0, 0f, 0f, 0f, null);
            hasLastSound = false;
            sinceHeard = float.MaxValue;
            evidence.ResetForNight();
            search.Reset(Flat.ZoneCount);
            botIntents.Clear();
            relays.BeginNight(night, DeadIds(), riddle);

            // The briefing happens in the safe room: every living survivor starts there.
            int safe = Flat.SafeRoomZone;
            if (safe < 0)
                safe = 0;
            for (int i = 0; i < survivors.Count; ++i)
            {
                if (survivors[i].Alive)
                {
                    survivors[i].Place(safe, 0f, 0f);
                    survivors[i].SetHidden(false);
                }
            }
        }

        private List<int> DeadIds()
        {
            List<int> ids = new List<int>();
            for (int i = 0; i < survivors.Count; ++i)
            {
                if (!survivors[i].Alive)
                    ids.Add(survivors[i].Id);
            }
            return ids;
        }

        private static int ResolveSpawn(Flat flat)
        {
            if (flat == null)
                throw new ArgumentNullException("flat");
            Zone bathroom = flat.FindZone("Bathroom");
            if (bathroom != null)
                return bathroom.Id;
            for (int i = 0; i < flat.ZoneCount; ++i)
            {
                if (!flat.GetZone(i).IsSafeRoom)
                    return i;
            }
            return 0;
        }

        private static int[] RelayZonesOf(Flat flat)
        {
            int[] zones = new int[3];
            zones[0] = ZoneIdOrFirst(flat, "Kitchen");
            zones[1] = ZoneIdOrFirst(flat, "Bedroom1");
            zones[2] = ZoneIdOrFirst(flat, "Hallway");
            return zones;
        }

        private static string[] RelayNames()
        {
            return new string[] { "Cooker", "Ceiling fan", "Inverter" };
        }

        private static int ZoneIdOrFirst(Flat flat, string name)
        {
            Zone zone = flat.FindZone(name);
            return zone != null ? zone.Id : 0;
        }
    }
}
