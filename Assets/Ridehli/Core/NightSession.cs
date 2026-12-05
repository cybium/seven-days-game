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
        private readonly SeededRandom random;
        private readonly EntityBrain entity;
        private readonly NightDirector director;
        private readonly RelayLine relays;
        private readonly RunProgress run;
        private readonly int spawnZone;

        private MoveTarget entityTarget;
        private Paheli riddle;
        private int resolvedNight;
        private int lastHeardZone;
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
            random = new SeededRandom(seed);
            entity = new EntityBrain(flat, random, events);
            director = new NightDirector(events);
            relays = new RelayLine(RelayZonesOf(flat), RelayNames());
            run = new RunProgress();
            lastHeardZone = -1;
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
            return director.BringEvidence();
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
