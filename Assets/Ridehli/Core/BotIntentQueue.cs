using System.Collections.Generic;

namespace Ridehli.Core
{
    /// <summary>
    /// Host-owned outbound bot intents, drained by the Unity layer each frame exactly like
    /// <see cref="GameEventQueue"/>. Nothing in the core consumes them; they are instructions.
    /// </summary>
    public sealed class BotIntentQueue
    {
        private readonly Queue<BotIntent> items = new Queue<BotIntent>();

        public int Count
        {
            get { return items.Count; }
        }

        public void Enqueue(BotIntent intent)
        {
            items.Enqueue(intent);
        }

        public BotIntent Dequeue()
        {
            return items.Dequeue();
        }

        public void Clear()
        {
            items.Clear();
        }

        /// <summary>Remove and return everything queued, oldest first.</summary>
        public BotIntent[] Drain()
        {
            BotIntent[] all = items.ToArray();
            items.Clear();
            return all;
        }
    }
}
