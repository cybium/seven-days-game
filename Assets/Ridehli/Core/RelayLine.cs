using System;
using System.Collections.Generic;

namespace Ridehli.Core
{
    public enum BroadcastMode
    {
        /// <summary>
        /// Heard only by a listener in the relay's own room: RelaySoft (0.5) equals one wall's
        /// attenuation, so the level arriving next door is exactly zero and is not heard.
        /// </summary>
        Soft,
        /// <summary>
        /// Reaches the relay's room and its immediate neighbours: RelayLoud (0.95) leaves 0.45
        /// after one wall and nothing after two.
        /// </summary>
        Loud
    }

    /// <summary>What a broadcast attempt produced. Rejected attempts carry a default sound.</summary>
    public struct BroadcastResult
    {
        public readonly bool Accepted;
        public readonly SoundEvent Sound;
        public readonly string ClueHinglish;
        public readonly string ClueEnglish;

        public BroadcastResult(bool accepted, SoundEvent sound, string clueHinglish, string clueEnglish)
        {
            Accepted = accepted;
            Sound = sound;
            ClueHinglish = clueHinglish;
            ClueEnglish = clueEnglish;
        }

        public bool CarriesClue
        {
            get { return ClueHinglish != null; }
        }
    }

    /// <summary>
    /// The Dead Line. Dead survivors knock on three fixed relays: the kitchen cooker, the
    /// Bedroom 1 ceiling fan and the hallway inverter. The team shares one cooldown, the first
    /// accepted broadcast of a night carries that night's true clue, and every broadcast is a
    /// noise the entity can hear. Control passes between the dead after each broadcast and
    /// auto-passes when nobody acts for five seconds.
    /// </summary>
    public sealed class RelayLine
    {
        public const float CooldownSeconds = 15f;
        public const float InactivitySeconds = 5f;

        private readonly int[] relayZones;
        private readonly string[] relayNames;
        private readonly List<int> deadPlayers = new List<int>();

        private int night;
        private float cooldownLeft;
        private float inactivityLeft;
        private int activeIndex;
        private bool clueUsed;
        private string clueHinglish;
        private string clueEnglish;

        public RelayLine(int[] relayZones, string[] relayNames)
        {
            if (relayZones == null || relayZones.Length == 0)
                throw new ArgumentException("At least one relay is required.", "relayZones");
            if (relayNames == null || relayNames.Length != relayZones.Length)
                throw new ArgumentException("Every relay needs a name.", "relayNames");
            this.relayZones = (int[])relayZones.Clone();
            this.relayNames = (string[])relayNames.Clone();
        }

        public int RelayCount
        {
            get { return relayZones.Length; }
        }

        /// <summary>Seconds left on the shared cooldown.</summary>
        public float CooldownLeft
        {
            get { return cooldownLeft; }
        }

        public bool CooldownReady
        {
            get { return cooldownLeft <= 0f; }
        }

        /// <summary>Seconds before control passes on to the next dead survivor.</summary>
        public float InactivityLeft
        {
            get { return inactivityLeft; }
        }

        public int DeadCount
        {
            get { return deadPlayers.Count; }
        }

        /// <summary>Id of the dead survivor holding the line, or -1 when nobody is dead.</summary>
        public int ActiveDeadPlayer
        {
            get { return deadPlayers.Count == 0 ? -1 : deadPlayers[activeIndex]; }
        }

        public bool ClueUsed
        {
            get { return clueUsed; }
        }

        public int GetRelayZone(int index)
        {
            if (index < 0 || index >= relayZones.Length)
                throw new ArgumentOutOfRangeException("index");
            return relayZones[index];
        }

        public string GetRelayName(int index)
        {
            if (index < 0 || index >= relayNames.Length)
                throw new ArgumentOutOfRangeException("index");
            return relayNames[index];
        }

        /// <summary>Start a night: clear the cooldown, arm the clue once, hand control to the first dead.</summary>
        public void BeginNight(int nightNumber, IList<int> deadPlayerIds, Paheli riddle)
        {
            night = nightNumber;
            cooldownLeft = 0f;
            clueUsed = false;
            clueHinglish = riddle == null ? null : riddle.DeadShortcutHinglish;
            clueEnglish = riddle == null ? null : riddle.DeadShortcutEnglish;
            SetDead(deadPlayerIds);
        }

        /// <summary>Refresh the dead roster; used when a survivor dies mid-night.</summary>
        public void SetDead(IList<int> deadPlayerIds)
        {
            deadPlayers.Clear();
            if (deadPlayerIds != null)
            {
                for (int i = 0; i < deadPlayerIds.Count; ++i)
                {
                    if (!deadPlayers.Contains(deadPlayerIds[i]))
                        deadPlayers.Add(deadPlayerIds[i]);
                }
            }
            if (activeIndex >= deadPlayers.Count)
                activeIndex = 0;
            inactivityLeft = deadPlayers.Count == 0 ? 0f : InactivitySeconds;
        }

        /// <summary>Cooldown and the five-second inactivity pass. Call every host tick.</summary>
        public void Tick(float dt)
        {
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
                return;

            if (cooldownLeft > 0f)
            {
                cooldownLeft -= dt;
                if (cooldownLeft < 0f)
                    cooldownLeft = 0f;
            }
            if (deadPlayers.Count == 0)
            {
                inactivityLeft = 0f;
                return;
            }

            inactivityLeft -= dt;
            if (inactivityLeft <= 0f)
                PassControl();
        }

        /// <summary>
        /// Attempt a broadcast. The caller must already have checked that the survivor is dead and
        /// that broadcasts are allowed in the current phase. On success the caller must feed
        /// <see cref="BroadcastResult.Sound"/> to the entity and caption the clue to the living.
        /// </summary>
        public BroadcastResult TryBroadcast(int deadPlayerId, int relayIndex, BroadcastMode mode)
        {
            if (relayIndex < 0 || relayIndex >= relayZones.Length)
                return Rejected();
            if (deadPlayers.Count == 0 || !deadPlayers.Contains(deadPlayerId))
                return Rejected();
            if (deadPlayers[activeIndex] != deadPlayerId)
                return Rejected();
            if (!CooldownReady)
                return Rejected();

            float loudness = mode == BroadcastMode.Loud ? SoundLevels.RelayLoud : SoundLevels.RelaySoft;
            SoundEvent sound = new SoundEvent(relayZones[relayIndex], 0f, 0f, loudness, "relay:" + relayIndex);

            cooldownLeft = CooldownSeconds;
            string hinglish = null;
            string english = null;
            if (!clueUsed && clueHinglish != null)
            {
                clueUsed = true;
                hinglish = clueHinglish;
                english = clueEnglish;
            }
            PassControl();
            return new BroadcastResult(true, sound, hinglish, english);
        }

        private void PassControl()
        {
            if (deadPlayers.Count == 0)
            {
                activeIndex = 0;
                inactivityLeft = 0f;
                return;
            }
            activeIndex = (activeIndex + 1) % deadPlayers.Count;
            inactivityLeft = InactivitySeconds;
        }

        private static BroadcastResult Rejected()
        {
            return new BroadcastResult(false, new SoundEvent(0, 0f, 0f, 0f, null), null, null);
        }
    }
}
