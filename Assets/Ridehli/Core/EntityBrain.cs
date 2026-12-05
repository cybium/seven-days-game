using System;

namespace Ridehli.Core
{
    /// <summary>
    /// The blind host. It only ever knows loudness, not sight: it keeps one memory of the best
    /// sound it has heard, decays that memory, walks to it, searches the room's hiding spots,
    /// and runs when the sound was loud enough. It may not enter the safe room while it is safe.
    /// Movement is Unity's job; <see cref="Tick"/> only says where it wants to go.
    /// </summary>
    public sealed class EntityBrain
    {
        public const float DefaultCatchRadius = 1.2f;
        public const float ConfidenceDecayPerSecond = 0.12f;
        public const float ChaseLoudness = 0.7f;
        public const float FreshSoundBonus = 0.05f;
        public const float ArriveRadius = 0.6f;
        public const float ChaseSeconds = 8f;
        public const float SpotSeconds = 1.5f;
        public const float WanderPauseSeconds = 2.5f;

        private readonly Flat flat;
        private readonly SeededRandom random;
        private readonly GameEventQueue events;

        private int night;
        private int zone;
        private float x;
        private float z;
        private MoveTarget target;
        private MoveTarget wanderTarget;
        private string chaseSourceId;
        private float chaseLeft;
        private float spotTimer;
        private int spotsLeft;
        private int hideInspections;
        private int maxHideInspections;
        private float wanderPause;
        private float confidence;
        private int lastHeardZone;

        public EntityBrain(Flat flat, SeededRandom random, GameEventQueue events)
        {
            if (flat == null)
                throw new ArgumentNullException("flat");
            if (random == null)
                throw new ArgumentNullException("random");
            if (events == null)
                throw new ArgumentNullException("events");
            this.flat = flat;
            this.random = random;
            this.events = events;
            zone = -1;
            lastHeardZone = -1;
            maxHideInspections = 6;
            CatchRadius = DefaultCatchRadius;
        }

        public EntityState State { get; private set; }

        /// <summary>Zone the entity body is currently in, set by Unity through <see cref="Place"/>.</summary>
        public int Zone
        {
            get { return zone; }
        }

        public float X
        {
            get { return x; }
        }

        public float Z
        {
            get { return z; }
        }

        /// <summary>Last target handed out by <see cref="Tick"/>.</summary>
        public MoveTarget Target
        {
            get { return target; }
        }

        /// <summary>Zone of the most recent sound it actually heard, regardless of whether it may go there.</summary>
        public int LastHeardZone
        {
            get { return lastHeardZone; }
        }

        /// <summary>Strength of the current lead; decays every tick.</summary>
        public float Confidence
        {
            get { return confidence; }
        }

        public string ChaseSourceId
        {
            get { return chaseSourceId; }
        }

        public int HideInspections
        {
            get { return hideInspections; }
        }

        public int MaxHideInspectionsPerNight
        {
            get { return maxHideInspections; }
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException("value", "Inspection budget must be nonnegative.");
                maxHideInspections = value;
            }
        }

        public float CatchRadius { get; set; }

        /// <summary>Host toggle: true only during a penalty hunt, when the safe room stops being safe.</summary>
        public bool CanEnterSafeRoom { get; set; }

        /// <summary>Unity reports the authoritative body position every frame.</summary>
        public void Place(int zoneId, float posX, float posZ)
        {
            flat.GetZone(zoneId);
            zone = zoneId;
            x = posX;
            z = posZ;
        }

        /// <summary>Hard reset for a new night: back in the given room, dormant, memory empty.</summary>
        public void ResetForNight(int nightNumber, int zoneId, float posX, float posZ)
        {
            flat.GetZone(zoneId);
            night = nightNumber;
            zone = zoneId;
            x = posX;
            z = posZ;
            confidence = 0f;
            chaseSourceId = null;
            chaseLeft = 0f;
            hideInspections = 0;
            spotsLeft = 0;
            spotTimer = 0f;
            wanderPause = 0f;
            target = MoveTarget.None;
            wanderTarget = MoveTarget.None;
            lastHeardZone = -1;
            CanEnterSafeRoom = false;
            State = EntityState.Dormant;
        }

        /// <summary>Lights out: the entity starts roaming if it was dormant.</summary>
        public void Wake()
        {
            if (State != EntityState.Dormant)
                return;
            wanderPause = 0f;
            wanderTarget = MoveTarget.None;
            SetState(EntityState.Wander);
        }

        /// <summary>Lights on: forget the lead and go dormant.</summary>
        public void Sleep()
        {
            if (State == EntityState.Dormant)
                return;
            confidence = 0f;
            chaseSourceId = null;
            chaseLeft = 0f;
            target = MoveTarget.None;
            wanderTarget = MoveTarget.None;
            wanderPause = 0f;
            SetState(EntityState.Dormant);
        }

        /// <summary>
        /// Feed one sound to the entity. Returns true when it was audible. A sound louder than the
        /// current lead replaces it; an equally loud but fresh sound also wins, because fresher
        /// information beats stale information of the same strength.
        /// </summary>
        public bool Hear(SoundEvent sound)
        {
            if (State == EntityState.Dormant || zone < 0)
                return false;
            if (!Hearing.IsAudible(flat, sound, zone, x, z))
                return false;

            float perceived = Hearing.PerceivedLevel(flat, sound, zone, x, z);
            lastHeardZone = sound.Zone;
            if (!MayPursue(sound.Zone))
                return true;

            bool sameChaseSource = State == EntityState.Chase && chaseSourceId != null &&
                                   string.Equals(chaseSourceId, sound.SourceId, StringComparison.Ordinal);
            if (!sameChaseSource && perceived + FreshSoundBonus < confidence)
                return true;

            confidence = perceived > 1f ? 1f : (perceived < 0f ? 0f : perceived);
            target = new MoveTarget(sound.Zone, sound.X, sound.Z);
            if (perceived >= ChaseLoudness || sameChaseSource)
            {
                chaseSourceId = sound.SourceId;
                chaseLeft = ChaseSeconds;
                SetState(EntityState.Chase);
            }
            else
            {
                chaseSourceId = null;
                chaseLeft = 0f;
                SetState(EntityState.Investigate);
            }
            return true;
        }

        /// <summary>
        /// Unity reports how close a survivor is and whether they are hiding; the core decides.
        /// A catch is only possible while investigating, searching or chasing that same source.
        /// </summary>
        public bool TryCatch(string sourceId, float distance, bool hidden)
        {
            if (hidden)
                return false;
            if (distance < 0f || distance > CatchRadius)
                return false;

            switch (State)
            {
                case EntityState.Chase:
                    return chaseSourceId == null || string.Equals(chaseSourceId, sourceId, StringComparison.Ordinal);
                case EntityState.Investigate:
                case EntityState.SearchHide:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Advance timers and return the room/point the body should move toward.</summary>
        public MoveTarget Tick(float dt)
        {
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
                return target;

            confidence = Math.Max(0f, confidence - ConfidenceDecayPerSecond * dt);
            if (State == EntityState.Dormant || zone < 0)
                return MoveTarget.None;

            switch (State)
            {
                case EntityState.Wander:
                    return TickWander(dt);
                case EntityState.Investigate:
                    return TickInvestigate();
                case EntityState.SearchHide:
                    return TickSearchHide(dt);
                case EntityState.Chase:
                    return TickChase(dt);
                default:
                    return MoveTarget.None;
            }
        }

        private bool MayPursue(int zoneId)
        {
            if (CanEnterSafeRoom)
                return true;
            return !flat.GetZone(zoneId).IsSafeRoom;
        }

        private void SetState(EntityState next)
        {
            if (State == next)
                return;
            State = next;
            events.Enqueue(GameEvent.EntityStateChanged(night, zone, next));
        }

        private MoveTarget TickWander(float dt)
        {
            if (wanderPause > 0f)
            {
                wanderPause -= dt;
                if (wanderPause > 0f)
                {
                    target = MoveTarget.None;
                    return target;
                }
                wanderPause = 0f;
            }

            if (!wanderTarget.HasTarget)
                ChooseWanderTarget();

            if (wanderTarget.HasTarget && zone == wanderTarget.Zone)
            {
                wanderPause = WanderPauseSeconds;
                wanderTarget = MoveTarget.None;
                target = MoveTarget.None;
                return target;
            }

            target = wanderTarget;
            return target;
        }

        private void ChooseWanderTarget()
        {
            int[] neighbours = flat.NeighboursOf(zone);
            int[] allowed = new int[neighbours.Length];
            int count = 0;
            for (int i = 0; i < neighbours.Length; ++i)
            {
                if (MayPursue(neighbours[i]))
                    allowed[count++] = neighbours[i];
            }
            if (count == 0)
                return;
            wanderTarget = new MoveTarget(allowed[random.NextInt(count)], 0f, 0f);
        }

        private MoveTarget TickInvestigate()
        {
            if (!target.HasTarget || confidence <= 0f || !MayPursue(target.Zone))
                return GiveUp();

            bool arrived = zone == target.Zone &&
                           Hearing.Distance(x, z, target.X, target.Z) <= ArriveRadius;
            if (!arrived)
                return target;

            // Nothing to search, or the night's inspection budget is spent: give up on this lead.
            if (hideInspections < maxHideInspections && flat.HideSpotCount(target.Zone) > 0)
            {
                spotsLeft = flat.HideSpotCount(target.Zone);
                spotTimer = 0f;
                SetState(EntityState.SearchHide);
                target = MoveTarget.None;
                return target;
            }
            return GiveUp();
        }

        private MoveTarget TickSearchHide(float dt)
        {
            if (!MayPursue(zone))
                return GiveUp();

            spotTimer += dt;
            while (State == EntityState.SearchHide && spotTimer >= SpotSeconds)
            {
                spotTimer -= SpotSeconds;
                ++hideInspections;
                --spotsLeft;
                if (spotsLeft <= 0 || hideInspections >= maxHideInspections)
                    return GiveUp();
            }

            target = MoveTarget.None;
            return target;
        }

        private MoveTarget TickChase(float dt)
        {
            chaseLeft -= dt;
            if (chaseLeft <= 0f || confidence <= 0f || !MayPursue(target.Zone))
            {
                chaseSourceId = null;
                return GiveUp();
            }
            return target;
        }

        private MoveTarget GiveUp()
        {
            confidence = 0f;
            wanderPause = 0f;
            wanderTarget = MoveTarget.None;
            target = MoveTarget.None;
            SetState(EntityState.Wander);
            return target;
        }
    }
}
