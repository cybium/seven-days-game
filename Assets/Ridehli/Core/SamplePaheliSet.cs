using System;

namespace Ridehli.Core
{
    /// <summary>
    /// Three placeholder paheli so the night loop is playable in tests. These are not final
    /// writing: real riddles should arrive as data with the level, in all supported languages.
    /// </summary>
    public static class SamplePaheliSet
    {
        private static readonly Paheli[] riddles = Build();

        // Optional data-driven override installed by the presentation layer (paheli_m1.json).
        // Kept null by default so the pure tests and the sample night loop are unchanged.
        private static Paheli[] overrideSet;

        /// <summary>Install a run's curated paheli (normally 3 of 6 chosen with the run seed).</summary>
        public static void UseSet(Paheli[] set)
        {
            if (set == null || set.Length == 0)
                throw new ArgumentException("A paheli set needs at least one riddle.", "set");
            for (int i = 0; i < set.Length; ++i)
            {
                if (set[i] == null)
                    throw new ArgumentException("A paheli set cannot contain null entries.", "set");
            }
            overrideSet = set;
        }

        /// <summary>Drop any override and return to the built-in sample set.</summary>
        public static void ClearOverride()
        {
            overrideSet = null;
        }

        private static Paheli[] Current
        {
            get { return overrideSet ?? riddles; }
        }

        /// <summary>Read-only sample set, in night order.</summary>
        public static Paheli[] All
        {
            get { return Current; }
        }

        /// <summary>Deterministic riddle for a 1-based night; wraps after the set.</summary>
        public static Paheli ForNight(int night)
        {
            if (night < 1)
                throw new ArgumentOutOfRangeException("night", "Night numbers are 1-based.");
            Paheli[] set = Current;
            return set[(night - 1) % set.Length];
        }

        public static Paheli Get(int id)
        {
            for (int i = 0; i < riddles.Length; ++i)
            {
                if (riddles[i].Id == id)
                    return riddles[i];
            }
            throw new ArgumentOutOfRangeException("id", "No sample paheli with id " + id + ".");
        }

        private static Paheli[] Build()
        {
            Paheli[] set = new Paheli[3];

            set[0] = new Paheli(
                1,
                "Deewar par latki tasveer mein teen log hain, par ghar mein sirf do rehte hain. Tasveer kis cheez ki gawah hai?",
                "The framed photo on the wall shows three people, but only two live here. What does the photo witness?",
                new PaheliOption[]
                {
                    new PaheliOption("Purani shaadi", "An old wedding"),
                    new PaheliOption("Gayab hua rishtedar", "A relative who vanished"),
                    new PaheliOption("Naya ghar", "A new house"),
                    new PaheliOption("Chhutti ki yaad", "A holiday memory")
                },
                1,
                "wedding-photo",
                "Kaamre ki deewar par latki tasveer dekho.",
                "Look at the photo hanging on the bedroom wall.",
                "Sahi jawab: gayab hua rishtedar. Tasveer ka teesra chehra kaun hai?",
                "Correct: the relative who vanished. Who is the third face in the photo?",
                0);

            set[1] = new Paheli(
                2,
                "Rasoi band hai, gas off hai, phir bhi seeti bajti hai. Seeti kis cheez ki hai?",
                "The kitchen is shut and the gas is off, yet a whistle keeps blowing. What is whistling?",
                new PaheliOption[]
                {
                    new PaheliOption("Padosi ka cooker", "The neighbour's cooker"),
                    new PaheliOption("Hawa ka jhonka", "A draught"),
                    new PaheliOption("Chhupaya hua cooker", "A hidden cooker"),
                    new PaheliOption("Mandir ki ghanti", "A temple bell")
                },
                2,
                "cooker-weight",
                "Rasoi ke kone mein jo dikhta nahi, use tatolo.",
                "Feel around the corner of the kitchen you cannot see.",
                "Sahi jawab: chhupaya hua cooker. Seeti band karo, phir bhaago.",
                "Correct: a hidden cooker. Kill the whistle, then run.",
                0);

            set[2] = new Paheli(
                3,
                "Bijli gayi, pankha ruk gaya, par ek chhoti roshni har paanch minute par beep karti hai. Woh kya hai?",
                "The power is gone and the fan has stopped, but a small light beeps every five minutes. What is it?",
                new PaheliOption[]
                {
                    new PaheliOption("Inverter", "The inverter"),
                    new PaheliOption("Mobile ka alarm", "A phone alarm"),
                    new PaheliOption("Smoke detector", "A smoke detector"),
                    new PaheliOption("Ghadi", "A clock")
                },
                0,
                "inverter-led",
                "Safe room ke baahar, corridor mein green light dekho.",
                "Look for the green light in the corridor outside the safe room.",
                "Sahi jawab: inverter. Uska beep hi entity ko bulata hai.",
                "Correct: the inverter. Its beep is what calls the entity.",
                2);

            return set;
        }
    }
}
