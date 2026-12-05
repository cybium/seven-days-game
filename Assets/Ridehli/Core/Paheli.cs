using System;

namespace Ridehli.Core
{
    /// <summary>
    /// One night's paheli. The evidence item found in the flat names the answer; the dead's
    /// first broadcast may hand the living a shortcut they would otherwise have to work out.
    /// All content here is data, so riddles can later arrive from the network or a database.
    /// </summary>
    public sealed class Paheli
    {
        public const int OptionCount = 4;

        public Paheli(
            int id,
            string textHinglish,
            string textEnglish,
            PaheliOption[] options,
            int correctIndex,
            string evidenceItemId,
            string evidenceHintHinglish,
            string evidenceHintEnglish,
            string deadShortcutHinglish,
            string deadShortcutEnglish,
            int plausibleWrongIndex)
        {
            if (string.IsNullOrEmpty(textHinglish) || string.IsNullOrEmpty(textEnglish))
                throw new ArgumentException("A paheli needs both languages.");
            if (options == null || options.Length != OptionCount)
                throw new ArgumentException("A paheli needs exactly four options.", "options");
            if (correctIndex < 0 || correctIndex >= OptionCount)
                throw new ArgumentOutOfRangeException("correctIndex");
            if (plausibleWrongIndex < 0 || plausibleWrongIndex >= OptionCount)
                throw new ArgumentOutOfRangeException("plausibleWrongIndex");
            if (plausibleWrongIndex == correctIndex)
                throw new ArgumentException("The plausible wrong answer must differ from the correct one.");
            if (string.IsNullOrEmpty(evidenceItemId))
                throw new ArgumentException("A paheli needs the evidence item it depends on.");

            Id = id;
            TextHinglish = textHinglish;
            TextEnglish = textEnglish;
            Options = options;
            CorrectIndex = correctIndex;
            EvidenceItemId = evidenceItemId;
            EvidenceHintHinglish = evidenceHintHinglish;
            EvidenceHintEnglish = evidenceHintEnglish;
            DeadShortcutHinglish = deadShortcutHinglish;
            DeadShortcutEnglish = deadShortcutEnglish;
            PlausibleWrongIndex = plausibleWrongIndex;
        }

        public int Id { get; private set; }
        public string TextHinglish { get; private set; }
        public string TextEnglish { get; private set; }
        public PaheliOption[] Options { get; private set; }
        public int CorrectIndex { get; private set; }
        public string EvidenceItemId { get; private set; }
        public string EvidenceHintHinglish { get; private set; }
        public string EvidenceHintEnglish { get; private set; }
        public string DeadShortcutHinglish { get; private set; }
        public string DeadShortcutEnglish { get; private set; }
        public int PlausibleWrongIndex { get; private set; }

        public bool IsCorrect(int optionIndex)
        {
            return optionIndex == CorrectIndex;
        }
    }
}
