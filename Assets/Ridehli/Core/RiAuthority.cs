using System;

namespace Ridehli.Core
{
    /// <summary>
    /// The host/solo driver for one run. It owns the only <see cref="NightSession"/>, steps it at a
    /// fixed 20 Hz regardless of frame rate, consumes the people's <see cref="PlayerIntent"/>s,
    /// executes every bot decision through <see cref="IAuthorityHost"/>, reports bodies back into
    /// the core and performs the catch pass. It is pure C#, so the same driver can run on a host
    /// with positions arriving from clients, and it can be tested without Unity.
    ///
    /// The presentation layer (HUD, audio, cameras) never ticks the core: it reads the session and
    /// drains its events. That split is what lets Netcode own this object on the host only.
    /// </summary>
    public sealed class RiAuthority
    {
        /// <summary>Fixed simulation step: 20 Hz, matching the planned host input rate.</summary>
        public const float StepSeconds = 0.05f;

        /// <summary>A stall (loading, debugger, editor pause) must not fast-forward the night.</summary>
        public const float MaxFrameSeconds = 0.25f;

        private readonly IAuthorityHost host;
        private PlayerIntent intent;
        private float accumulator;
        private bool started;

        public RiAuthority(Flat flat, int seed, int entitySpawnZone, IAuthorityHost host)
        {
            if (host == null)
                throw new ArgumentNullException("host");
            this.host = host;
            intent = PlayerIntent.None;
            PlayerSurvivorId = -1;
            Session = new NightSession(flat, seed, entitySpawnZone);
        }

        public NightSession Session { get; private set; }

        /// <summary>The human seat this driver accepts intents from; -1 until seated.</summary>
        public int PlayerSurvivorId { get; private set; }

        /// <summary>Fixed steps simulated so far. Diagnostics and tests only.</summary>
        public int Steps { get; private set; }

        /// <summary>Seconds carried into the next frame; never more than one step after a tick.</summary>
        public float Accumulator
        {
            get { return accumulator; }
        }

        /// <summary>Bot decisions executed so far. Diagnostics only.</summary>
        public int BotIntentsExecuted { get; private set; }

        /// <summary>Evidence items a bot carried home this run. Diagnostics and the smoke test.</summary>
        public int BotDeliveries { get; private set; }

        /// <summary>The latest submitted intent, for diagnostics. Never mutated by the host.</summary>
        public PlayerIntent LatestIntent
        {
            get { return intent; }
        }

        /// <summary>Register a seat before the run starts. Returns the survivor id.</summary>
        public int AddSurvivor(string name, bool bot)
        {
            int id = Session.AddSurvivor(name);
            if (bot)
                Session.Seats.SetController(id, SeatController.Bot);
            return id;
        }

        /// <summary>Bind the human seat whose intents this authority accepts.</summary>
        public void SetPlayer(int survivorId)
        {
            if (Session.GetSurvivor(survivorId) == null)
                throw new ArgumentException("No such survivor: " + survivorId, "survivorId");
            PlayerSurvivorId = survivorId;
        }

        public void StartRun()
        {
            Session.StartRun();
            started = true;
        }

        /// <summary>Submit the owner's latest intent. Cheap: it is copied, never executed inline.</summary>
        public void Submit(PlayerIntent submitted)
        {
            intent = submitted;
        }

        /// <summary>
        /// Advance the host. A frame contributes whole fixed steps only; the remainder waits for
        /// the next frame, so the night runs at the same speed on a 30 fps phone and a 60 fps PC.
        /// </summary>
        public void Tick(float frameDt)
        {
            if (!started || frameDt <= 0f || float.IsNaN(frameDt) || float.IsInfinity(frameDt))
                return;
            accumulator += frameDt > MaxFrameSeconds ? MaxFrameSeconds : frameDt;

            int guard = 0;
            while (accumulator >= StepSeconds && guard++ < 32)
            {
                accumulator -= StepSeconds;
                Step();
            }
        }

        /// <summary>
        /// A dead person's relay knock from the Dead Line console. Routed through the authority so
        /// the host stays the only thing that mutates the session, exactly like a living intent.
        /// </summary>
        public bool BroadcastAsDead(int relayIndex, bool loud)
        {
            if (!started || PlayerSurvivorId < 0)
                return false;
            Survivor player = Session.GetSurvivor(PlayerSurvivorId);
            if (player == null || player.Alive)
                return false;
            return Session.Broadcast(PlayerSurvivorId, relayIndex,
                loud ? BroadcastMode.Loud : BroadcastMode.Soft);
        }

        /// <summary>
        /// Host places tonight's evidence. Only the authority may do this; bots are never told the
        /// room, they only learn the item was there once a search finishes in it.
        /// </summary>
        public void SetEvidenceZone(int zone)
        {
            Session.SetEvidenceZone(zone);
        }

        /// <summary>The night's answer, from the CRT (or from the dead console when the human is dead).</summary>
        public bool Answer(int optionIndex)
        {
            return started && Session.SubmitAnswer(optionIndex);
        }

        private void Step()
        {
            // 1. Consume the person's intent: movement is applied here, once per fixed step, so the
            //    host owns the body. Sneak and torch are idempotent states; interact is an edge.
            if (PlayerSurvivorId >= 0)
                host.ApplyPlayerIntent(PlayerSurvivorId, intent, StepSeconds);
            intent.Interact = false;
            intent.TargetId = null;

            // 2. Report every body the host controls, then let the core decide.
            host.ReportPlayer(PlayerSurvivorId);
            host.ReportBots();
            Session.Tick(StepSeconds);
            Session.TickBots(StepSeconds);

            // 3. Execute the bots' decisions. The core already applied relay knocks; the host only
            //    presents them.
            BotIntent[] decisions = Session.BotIntents.Drain();
            for (int i = 0; i < decisions.Length; i++)
            {
                host.ExecuteBotIntent(decisions[i]);
                ++BotIntentsExecuted;
            }

            // 4. A bot carrying the item into the safe room delivers it, opening the answer window
            //    for whoever is left: the living, or the dead at the console.
            DeliverCarriedEvidence();
            ++Steps;

            // 5. Catch pass: the host owns every body, so the host resolves every catch.
            TryCatchEveryone();
        }

        private void DeliverCarriedEvidence()
        {
            int carrier = Session.Evidence.CarrierId;
            if (carrier < 0)
                return;
            // People deliver at the CRT themselves; only a bot seat is driven home by the host.
            Seat seat = Session.Seats.Find(carrier);
            if (seat == null || !seat.IsBot)
                return;
            Survivor survivor = Session.GetSurvivor(carrier);
            if (survivor == null || !survivor.Alive)
                return;
            int safe = Session.Flat.SafeRoomZone;
            if (safe < 0 || survivor.Zone != safe)
                return;
            if (Session.DeliverEvidence(carrier))
                ++BotDeliveries;
        }

        private void TryCatchEveryone()
        {
            Survivor[] survivors = Session.Survivors;
            for (int i = 0; i < survivors.Length; i++)
            {
                Survivor survivor = survivors[i];
                if (!survivor.Alive)
                    continue;
                float distance = host.DistanceTo(survivor.Id);
                if (distance < 0f)
                    continue;
                Session.TryCatch(survivor.Id, distance);
            }
        }
    }
}
