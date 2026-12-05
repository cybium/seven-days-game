using System;

namespace Ridehli.Core
{
    /// <summary>One of the four answers, in the player's two languages.</summary>
    public struct PaheliOption
    {
        public readonly string Hinglish;
        public readonly string English;

        public PaheliOption(string hinglish, string english)
        {
            if (string.IsNullOrEmpty(hinglish) || string.IsNullOrEmpty(english))
                throw new ArgumentException("Every option needs both languages.");
            Hinglish = hinglish;
            English = english;
        }

        public override string ToString()
        {
            return Hinglish + " / " + English;
        }
    }
}
