using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;
using Ridehli.Core;

namespace Ridehli
{
    /// <summary>
    /// All uGUI for the first-night milestone: menu, phase/timer bar, prompts, touch stick,
    /// action buttons (sized from Screen.dpi, at least 9 mm), the CRT/paheli card, the four-option
    /// answer sheet, hidden overlay, heartbeat vignette, caught and end screens.
    /// Hinglish is the primary language; English sits beneath it in smaller type (or above when
    /// the player switches primary language).
    /// </summary>
    public sealed class RiHud : MonoBehaviour
    {
        public RiGame game;
        public bool EnglishPrimary { get; private set; }

        Canvas canvas;
        RectTransform canvasRect;
        float buttonSize = 160f;

        GameObject menuPanel, gamePanel, answerPanel, crtPanel, caughtPanel, endPanel;
        Text phaseLabel, timerLabel, promptLabel, carriedLabel, subtitleLabel, toastLabel;
        Text answerTitle, answerRecall, endTitle, endDetail;
        readonly List<Text> answerTexts = new List<Text>(4);
        readonly List<Button> answerButtons = new List<Button>(4);
        Text crtTitle, crtBody, crtHint;
        Text tipText, tipButtonLabel;
        GameObject tipPanel;
        int tipIndex;
        bool tipsPending;
        Image heartbeat, hiddenFrame, torchImage, sneakImage, interactImage;
        Text torchLabel, sneakLabel, interactLabel;
        RectTransform stickRoot, stickKnob;
        float toastUntil;
        bool torchShown;

        static Sprite circleSprite;
        static Sprite vignetteSprite;
        static Font font;
        float referenceScale = 1f;

        // ---------------------------------------------------------------- construction

        public void Build(RiGame host)
        {
            game = host;
            var canvasGo = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2340f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(transform, false);
            }

            font = LoadFont();
            circleSprite = MakeCircleSprite(128, false);
            vignetteSprite = MakeCircleSprite(256, true);
            referenceScale = ComputeReferenceScale();

            float dpi = Screen.dpi > 1f ? Screen.dpi : 320f;
            float nineMm = 0.354f * dpi;
            buttonSize = Mathf.Max(150f, nineMm / Mathf.Max(0.1f, referenceScale));

            canvasRect = canvasGo.GetComponent<RectTransform>();

            BuildGame();
            BuildMenu();
            BuildAnswer();
            BuildCrt();
            BuildTips();
            BuildFound();
            BuildCaught();
            BuildEnd();
            ShowMenu();
        }

        static float ComputeReferenceScale()
        {
            float lw = Mathf.Log(Mathf.Max(1, Screen.width) / 2340f, 2f);
            float lh = Mathf.Log(Mathf.Max(1, Screen.height) / 1080f, 2f);
            return Mathf.Pow(2f, Mathf.Lerp(lw, lh, 0.5f));
        }

        void BuildGame()
        {
            gamePanel = Panel("Game", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, Color.clear);

            // Temperatures: phase + timer at the top centre (below the cutout).
            phaseLabel = AddText(gamePanel.transform, "Phase", TextAnchor.MiddleCenter, new Vector2(0.5f, 1f),
                new Vector2(0f, -78f), new Vector2(1400f, 60f), 40, new Color(0.95f, 0.77f, 0.42f));
            timerLabel = AddText(gamePanel.transform, "Timer", TextAnchor.MiddleCenter, new Vector2(0.5f, 1f),
                new Vector2(0f, -132f), new Vector2(900f, 44f), 32, new Color(0.85f, 0.85f, 0.82f, 0.9f));

            carriedLabel = AddText(gamePanel.transform, "Carried", TextAnchor.MiddleLeft, new Vector2(0f, 1f),
                new Vector2(60f, -190f), new Vector2(900f, 50f), 30, new Color(0.95f, 0.85f, 0.55f));
            // Tapping the chip re-opens the found-evidence card.
            AddButton(gamePanel.transform, "CarriedTap", TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(450f, -190f),
                new Vector2(880f, 56f), new Color(0.35f, 0.3f, 0.18f, 0.03f), "", 1, () => ShowFoundLast(), out _);

            promptLabel = AddText(gamePanel.transform, "Prompt", TextAnchor.MiddleCenter, new Vector2(0.5f, 0f),
                new Vector2(-180f, 250f), new Vector2(1300f, 64f), 42, new Color(0.98f, 0.94f, 0.85f));

            subtitleLabel = AddText(gamePanel.transform, "Subtitle", TextAnchor.LowerCenter, new Vector2(0.5f, 0f),
                new Vector2(-120f, 120f), new Vector2(1800f, 150f), 32, new Color(0.92f, 0.9f, 0.85f));

            toastLabel = AddText(gamePanel.transform, "Toast", TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f),
                new Vector2(0f, 190f), new Vector2(1600f, 140f), 36, new Color(1f, 0.85f, 0.55f));
            toastLabel.text = "";

            // Action buttons down the right edge, comfortably inside the 9 mm minimum.
            interactImage = AddButton(gamePanel.transform, "Interact", TextAnchor.MiddleCenter, new Vector2(1f, 0f),
                new Vector2(-buttonSize * 0.62f - 26f, buttonSize * 0.62f + 40f), new Vector2(buttonSize * 1.25f, buttonSize * 1.25f),
                new Color(0.92f, 0.72f, 0.34f, 0.96f), "USE", 30, () => game.InteractPressed(), out interactLabel);

            torchImage = AddButton(gamePanel.transform, "Torch", TextAnchor.MiddleCenter, new Vector2(1f, 0f),
                new Vector2(-buttonSize * 0.55f - 26f, buttonSize * 1.95f + 40f), new Vector2(buttonSize, buttonSize),
                new Color(0.16f, 0.17f, 0.18f, 0.88f), "TORCH", 26, () => game.TorchPressed(), out torchLabel);

            sneakImage = AddButton(gamePanel.transform, "Sneak", TextAnchor.MiddleCenter, new Vector2(1f, 0f),
                new Vector2(-buttonSize * 0.55f - 26f, buttonSize * 3.0f + 40f), new Vector2(buttonSize, buttonSize),
                new Color(0.16f, 0.17f, 0.18f, 0.88f), "SNEAK", 26, () => game.SneakPressed(), out sneakLabel);

            // Thumb stick
            var stick = new GameObject("Stick", typeof(RectTransform), typeof(Image));
            stick.transform.SetParent(gamePanel.transform, false);
            stickRoot = stick.GetComponent<RectTransform>();
            stickRoot.anchorMin = new Vector2(0.5f, 0.5f);
            stickRoot.anchorMax = new Vector2(0.5f, 0.5f);
            stickRoot.sizeDelta = new Vector2(320f, 320f);
            var stickImage = stick.GetComponent<Image>();
            stickImage.sprite = circleSprite;
            stickImage.color = new Color(0.8f, 0.82f, 0.8f, 0.14f);
            stickImage.raycastTarget = false;

            var knob = new GameObject("Knob", typeof(RectTransform), typeof(Image));
            knob.transform.SetParent(stickRoot, false);
            stickKnob = knob.GetComponent<RectTransform>();
            stickKnob.sizeDelta = new Vector2(140f, 140f);
            var knobImage = knob.GetComponent<Image>();
            knobImage.sprite = circleSprite;
            knobImage.color = new Color(0.9f, 0.92f, 0.95f, 0.3f);
            knobImage.raycastTarget = false;
            stickRoot.gameObject.SetActive(false);

            // Heartbeat vignette + hidden frame
            heartbeat = AddFullScreenImage("Heartbeat", gamePanel.transform, vignetteSprite, new Color(0.6f, 0.02f, 0.02f, 0f));
            hiddenFrame = AddFullScreenImage("HiddenFrame", gamePanel.transform, vignetteSprite, new Color(0f, 0f, 0f, 0f));
        }

        void BuildMenu()
        {
            menuPanel = Panel("Menu", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, new Color(0.02f, 0.025f, 0.03f, 0.86f));
            AddText(menuPanel.transform, "Title", TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -250f),
                new Vector2(1500f, 140f), 96, new Color(0.95f, 0.72f, 0.34f), "RIDEHLI");
            AddText(menuPanel.transform, "Sub", TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -360f),
                new Vector2(1600f, 90f), 34, new Color(0.85f, 0.85f, 0.82f), "Pehli Raat / First Night");

            AddButton(menuPanel.transform, "Play", TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f),
                new Vector2(640f, 140f), new Color(0.9f, 0.68f, 0.3f, 0.95f), "<size=44>Khelo</size>\n<size=28>Play</size>", 30,
                () => game.PlayPressed(), out _);
            AddButton(menuPanel.transform, "Lang", TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -200f),
                new Vector2(640f, 120f), new Color(0.18f, 0.2f, 0.22f, 0.95f), "<size=34>Bhasha</size>\n<size=24>Language</size>", 26,
                () => ToggleLanguage(), out _);

            // Brightness lives in PlayerPrefs and only moves post exposure, so it cannot break the
            // baked look: 0 is the authored darkness, 1 is a lifted phone-screen pass.
            AddText(menuPanel.transform, "BrightnessLabel", TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -272f),
                new Vector2(900f, 56f), 30, new Color(0.86f, 0.86f, 0.82f), "Chamak / Brightness");
            AddSlider(menuPanel.transform, "Brightness", new Vector2(0.5f, 0.5f), new Vector2(0f, -340f), new Vector2(680f, 84f),
                game != null ? game.Brightness : 0.45f, value => { if (game != null) game.SetBrightness(value); });

            AddButton(menuPanel.transform, "Quit", TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -452f),
                new Vector2(640f, 120f), new Color(0.16f, 0.17f, 0.18f, 0.95f), "<size=32>Band karo</size>\n<size=22>Quit</size>", 24,
                () => game.QuitPressed(), out _);
        }

        void BuildAnswer()
        {
            answerPanel = Panel("Answer", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, new Color(0.01f, 0.015f, 0.02f, 0.88f));
            answerTitle = AddText(answerPanel.transform, "AnswerTitle", TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -150f),
                new Vector2(1800f, 260f), 32, new Color(0.9f, 0.88f, 0.82f));
            answerRecall = AddText(answerPanel.transform, "AnswerRecall", TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f),
                new Vector2(0f, 120f), new Vector2(1800f, 90f), 26, new Color(0.82f, 0.8f, 0.72f));

            Vector2 buttonSize2 = new Vector2(900f, 150f);
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                float x = (i % 2 == 0) ? -470f : 470f;
                float y = (i < 2) ? -40f : -210f;
                AddButton(answerPanel.transform, "Option" + i, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f),
                    new Vector2(x, y), buttonSize2, new Color(0.13f, 0.15f, 0.16f, 0.96f), "", 26,
                    () => game.AnswerPressed(index), out Text label);
                answerTexts.Add(label);
                answerButtons.Add(label.GetComponentInParent<Button>());
            }
        }

        void BuildCrt()
        {
            crtPanel = Panel("Crt", canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(2000f, 700f), new Color(0.012f, 0.035f, 0.026f, 0.95f));
            var border = crtPanel.AddComponent<Outline>();
            border.effectColor = new Color(0.35f, 0.9f, 0.45f, 0.35f);
            border.effectDistance = new Vector2(3f, 3f);
            var crtRect = crtPanel.GetComponent<RectTransform>();
            crtTitle = AddText(crtPanel.transform, "CrtTitle", TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -30f),
                new Vector2(1860f, 64f), 36, new Color(0.55f, 0.98f, 0.66f));
            // Full-width, left-aligned body with margins: Hinglish first, English beneath it.
            crtBody = AddText(crtPanel.transform, "CrtBody", TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(58f, -112f),
                new Vector2(1880f, 380f), 38, new Color(0.72f, 0.96f, 0.78f));
            crtBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            crtBody.verticalOverflow = VerticalWrapMode.Overflow;
            crtBody.lineSpacing = 1.05f;

            var hintGo = Panel("CrtHint", crtRect, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Color(0.035f, 0.10f, 0.07f, 0.95f));
            var hintRect = hintGo.GetComponent<RectTransform>();
            hintRect.offsetMin = new Vector2(48f, 30f);
            hintRect.offsetMax = new Vector2(-48f, 186f);
            crtHint = AddText(hintGo.transform, "CrtHintText", TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(28f, -18f),
                new Vector2(1800f, 130f), 30, new Color(0.62f, 0.88f, 0.7f));
            crtHint.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        /// <summary>CRT body: Hinglish at full size, English dimmer and smaller beneath.</summary>
        public string CrtBodyText(Paheli riddle)
        {
            string hi = riddle.TextHinglish ?? "";
            string en = riddle.TextEnglish ?? "";
            string first = EnglishPrimary ? en : hi;
            string second = EnglishPrimary ? hi : en;
            string result = "<size=44><color=#e8f2dd>" + first + "</color></size>";
            if (!string.IsNullOrEmpty(second))
                result += "\n\n<size=32><color=#9db8a6>" + second + "</color></size>";
            return result;
        }

        /// <summary>Evidence hint box under the riddle.</summary>
        public string CrtHintText(Paheli riddle)
        {
            // Deliberately neutral: the briefing must not spoil the location or the answer.
            return "<size=34><color=#d6e7c9>Saboot ghar mein kahin hai. Andhere mein dhoondo.</color></size>\n" +
                   "<size=26><color=#8fa897>The evidence is somewhere in the flat. Find it in the dark.</color></size>";
        }

        // ---------------------------------------------------------------- found-evidence card

        GameObject foundPanel;
        Text foundText;
        string lastFoundHi, lastFoundEn;
        float foundUntil;

        void BuildFound()
        {
            foundPanel = Panel("Found", canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1300f, 320f),
                new Color(0.05f, 0.07f, 0.06f, 0.95f));
            var foundRect = foundPanel.GetComponent<RectTransform>();
            foundRect.anchoredPosition = new Vector2(0f, 190f);
            var foundImage = foundPanel.GetComponent<Image>();
            if (foundImage != null) foundImage.raycastTarget = false;
            var outline = foundPanel.AddComponent<Outline>();
            outline.effectColor = new Color(0.85f, 0.7f, 0.32f, 0.6f);
            outline.effectDistance = new Vector2(3f, 3f);
            AddText(foundPanel.transform, "FoundTitle", TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -28f),
                new Vector2(1200f, 60f), 34, new Color(0.98f, 0.82f, 0.45f), "MILA / YOU FOUND");
            foundText = AddText(foundPanel.transform, "FoundBody", TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(50f, -100f),
                new Vector2(1200f, 190f), 34, new Color(0.95f, 0.92f, 0.82f));
            foundText.horizontalOverflow = HorizontalWrapMode.Wrap;
            foundText.verticalOverflow = VerticalWrapMode.Overflow;
            foundPanel.SetActive(false);
        }

        public void ShowFound(string hi, string en)
        {
            if (foundPanel == null) return;
            if (!string.IsNullOrEmpty(hi)) lastFoundHi = hi;
            if (!string.IsNullOrEmpty(en)) lastFoundEn = en;
            RefreshFound();
            foundPanel.SetActive(true);
            foundUntil = Time.unscaledTime + 5f;
        }

        void ShowFoundLast()
        {
            if (foundPanel == null || string.IsNullOrEmpty(lastFoundHi) && string.IsNullOrEmpty(lastFoundEn)) return;
            RefreshFound();
            foundPanel.SetActive(true);
            foundUntil = Time.unscaledTime + 5f;
        }

        void RefreshFound()
        {
            if (foundText == null) return;
            string first = EnglishPrimary ? lastFoundEn : lastFoundHi;
            string second = EnglishPrimary ? lastFoundHi : lastFoundEn;
            foundText.text = "<size=34><color=#f6efdc>" + (first ?? "") + "</color></size>" +
                             (string.IsNullOrEmpty(second) ? "" : "\n<size=26><color=#bcb8a6>" + second + "</color></size>");
        }

        void BuildCaught()
        {
            caughtPanel = Panel("Caught", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, new Color(0.06f, 0f, 0f, 0.9f));
            AddText(caughtPanel.transform, "Caught", TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f),
                new Vector2(1800f, 220f), 92, new Color(0.85f, 0.1f, 0.08f), "<size=96>PAKDA GAYA</size>\n<size=44>CAUGHT</size>");
        }

        void BuildEnd()
        {
            endPanel = Panel("End", canvasRect, Vector2.zero, Vector2.one, Vector2.zero, new Color(0.01f, 0.015f, 0.02f, 0.92f));
            endTitle = AddText(endPanel.transform, "EndTitle", TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 240f),
                new Vector2(1800f, 200f), 64, new Color(0.95f, 0.72f, 0.34f));
            endDetail = AddText(endPanel.transform, "EndDetail", TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f),
                new Vector2(1600f, 200f), 34, new Color(0.85f, 0.86f, 0.82f));
            AddButton(endPanel.transform, "Restart", TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -200f),
                new Vector2(680f, 140f), new Color(0.9f, 0.68f, 0.3f, 0.95f), "<size=42>Phir se</size>\n<size=26>Restart</size>", 26,
                () => game.RestartPressed(), out _);
            AddButton(endPanel.transform, "QuitEnd", TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -370f),
                new Vector2(680f, 120f), new Color(0.16f, 0.17f, 0.18f, 0.95f), "<size=30>Band karo</size>\n<size=22>Quit</size>", 22,
                () => game.QuitPressed(), out _);
        }

        // ---------------------------------------------------------------- panels

        public void ShowMenu()
        {
            HideTips();
            menuPanel.SetActive(true);
            gamePanel.SetActive(false);
            answerPanel.SetActive(false);
            crtPanel.SetActive(false);
            caughtPanel.SetActive(false);
            endPanel.SetActive(false);
        }

        public void ShowGame()
        {
            menuPanel.SetActive(false);
            gamePanel.SetActive(true);
            answerPanel.SetActive(false);
            caughtPanel.SetActive(false);
            endPanel.SetActive(false);
        }

        public void ShowCrt(bool visible, string title, string body, string hint = "")
        {
            if (crtPanel == null) return;
            crtPanel.SetActive(visible);
            if (visible)
            {
                crtTitle.text = title;
                crtBody.text = body;
                if (crtHint != null) crtHint.text = hint ?? "";
                if (tipPanel != null && tipPanel.activeSelf) tipPanel.SetActive(false);
            }
            else if (tipsPending && tipPanel != null && gamePanel != null && gamePanel.activeSelf)
            {
                tipPanel.SetActive(true);
            }
        }

        // ---------------------------------------------------------------- first-night tips

        static readonly string[][] Tips =
        {
            new[] { "Woh dekh nahi sakta. Woh sunta hai.", "It cannot see. It hears." },
            new[] { "Dheere chalo, bhaago mat. Daudne ki awaaz use bulati hai.", "Sneak to stay quiet; running is loud." },
            new[] { "Chalne wala pankha awaaz dabata hai. Cooker ki seeti use rasoi tak kheenchti hai.",
                    "A running fan hides your steps; the cooker whistle draws it to the kitchen." },
            new[] { "Almari, palang ke neeche ya parde ke peeche chhupo. Woh har jagah nahi dekhta.",
                    "Hide in the almirah, under a bed or behind a curtain; it checks only a few spots." }
        };

        void BuildTips()
        {
            tipPanel = Panel("Tips", canvasRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(1500f, 250f),
                new Color(0.045f, 0.075f, 0.065f, 0.95f));
            var rect = tipPanel.GetComponent<RectTransform>();
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -210f);
            var outline = tipPanel.AddComponent<Outline>();
            outline.effectColor = new Color(0.8f, 0.68f, 0.35f, 0.5f);
            outline.effectDistance = new Vector2(2f, 2f);
            tipText = AddText(tipPanel.transform, "TipText", TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(40f, -28f),
                new Vector2(1420f, 160f), 32, new Color(0.95f, 0.92f, 0.84f));
            tipText.horizontalOverflow = HorizontalWrapMode.Wrap;
            tipText.verticalOverflow = VerticalWrapMode.Overflow;
            AddButton(tipPanel.transform, "TipNext", TextAnchor.MiddleCenter, new Vector2(1f, 0f), new Vector2(-190f, 52f),
                new Vector2(320f, 76f), new Color(0.9f, 0.68f, 0.3f, 0.95f), "Aage / Next", 26,
                () => NextTip(), out tipButtonLabel);
            tipPanel.SetActive(false);
        }

        public void ShowTips()
        {
            if (tipPanel == null) return;
            tipIndex = 0;
            tipsPending = true;
            RefreshTip();
            tipPanel.SetActive(true);
        }

        public void HideTips()
        {
            tipsPending = false;
            if (tipPanel != null) tipPanel.SetActive(false);
        }

        public bool TipsVisible { get { return tipPanel != null && tipPanel.activeSelf; } }
        bool TipVisible { get { return tipPanel != null && tipPanel.activeSelf; } }

        public void NextTip()
        {
            tipIndex++;
            if (tipIndex >= Tips.Length) { HideTips(); return; }
            RefreshTip();
        }

        void RefreshTip()
        {
            if (tipPanel == null || tipText == null) return;
            string[] tip = Tips[Mathf.Clamp(tipIndex, 0, Tips.Length - 1)];
            tipText.text = "<size=36><color=#f2e6c6>" + (EnglishPrimary ? tip[1] : tip[0]) + "</color></size>\n" +
                           "<size=28><color=#b9c6b4>" + (EnglishPrimary ? tip[0] : tip[1]) + "</color></size>";
            tipButtonLabel.text = tipIndex >= Tips.Length - 1 ? "Samajh gaya / Got it" : "Aage / Next";
        }

        public void ShowAnswer(Paheli riddle, bool englishPrimary, string foundHi = null, string foundEn = null)
        {
            EnglishPrimary = englishPrimary;
            answerPanel.SetActive(true);
            crtPanel.SetActive(false);
            if (!string.IsNullOrEmpty(foundHi)) lastFoundHi = foundHi;
            if (!string.IsNullOrEmpty(foundEn)) lastFoundEn = foundEn;
            answerTitle.text = Pair(riddle.TextHinglish, riddle.TextEnglish, 32, 28);
            if (answerRecall != null)
            {
                string found = EnglishPrimary ? lastFoundEn : lastFoundHi;
                answerRecall.text = string.IsNullOrEmpty(found)
                    ? ""
                    : "<size=24><color=#d9c07a>Mila / Found: </color><color=#c9c4b2>" + found + "</color></size>";
            }
            for (int i = 0; i < 4; i++)
            {
                answerTexts[i].text = Pair(riddle.Options[i].Hinglish, riddle.Options[i].English, 36, 26);
            }
        }

        public void HideAnswer()
        {
            answerPanel.SetActive(false);
        }

        public void ShowCaught()
        {
            caughtPanel.SetActive(true);
        }

        public void ShowEnd(bool won, string detail)
        {
            HideTips();
            endPanel.SetActive(true);
            gamePanel.SetActive(false);
            caughtPanel.SetActive(false);
            answerPanel.SetActive(false);
            crtPanel.SetActive(false);
            endTitle.text = won
                ? "<size=72>RAAT NIKAL GAYI</size>\n<size=36>You survived three nights</size>"
                : "<size=72>HAAR</size>\n<size=36>Run lost</size>";
            endDetail.text = detail;
        }

        public void ToggleLanguage()
        {
            EnglishPrimary = !EnglishPrimary;
            if (game != null) game.LanguageChanged();
            if (toastLabel != null) toastLabel.text = "";
            if (TipVisible) RefreshTip();
        }

        // ---------------------------------------------------------------- live labels

        public void SetPhase(string text, float seconds)
        {
            if (phaseLabel == null) return;
            phaseLabel.text = text;
            timerLabel.text = seconds > 0.5f ? FormatTime(seconds) : "";
        }

        public void SetPrompt(string text)
        {
            if (promptLabel != null) promptLabel.text = text != null ? Pair(text, null, 42, 26) : "";
        }

        public void SetCarried(string text)
        {
            if (carriedLabel != null) carriedLabel.text = string.IsNullOrEmpty(text) ? "" : "Saaman / Carrying: " + text;
        }

        public void SetSubtitle(string hinglish, string english)
        {
            if (subtitleLabel != null) subtitleLabel.text = Pair(hinglish, english, 34, 26);
        }

        public void SetHeartbeat(float intensity)
        {
            if (heartbeat == null) return;
            float beat = Mathf.Abs(Mathf.Sin(Time.time * 1.9f));
            var color = heartbeat.color;
            color.a = Mathf.Clamp01(intensity) * (0.05f + 0.05f * beat);
            heartbeat.color = color;
        }

        public void SetHidden(bool hidden)
        {
            if (hiddenFrame == null) return;
            var color = hiddenFrame.color;
            color.a = hidden ? 1f : 0f;
            hiddenFrame.color = color;
        }

        public void RefreshTorch(bool on)
        {
            if (torchShown == on && torchLabel != null && torchImage != null) return;
            torchShown = on;
            if (torchImage != null) torchImage.color = on ? new Color(0.85f, 0.62f, 0.24f, 0.95f) : new Color(0.16f, 0.17f, 0.18f, 0.88f);
            if (torchLabel != null) torchLabel.text = on ? "TORCH ON" : "TORCH";
        }

        public void RefreshSneak(bool on)
        {
            if (sneakImage != null) sneakImage.color = on ? new Color(0.3f, 0.55f, 0.42f, 0.95f) : new Color(0.16f, 0.17f, 0.18f, 0.88f);
            if (sneakLabel != null) sneakLabel.text = on ? "SNEAK ON" : "SNEAK";
        }

        public void SetInteract(string label)
        {
            if (interactLabel != null) interactLabel.text = string.IsNullOrEmpty(label) ? "USE" : "USE";
            interactImage.color = string.IsNullOrEmpty(label)
                ? new Color(0.35f, 0.33f, 0.3f, 0.7f)
                : new Color(0.92f, 0.72f, 0.34f, 0.96f);
        }

        public void Flash(string hinglish, string english)
        {
            if (toastLabel == null) return;
            toastLabel.text = Pair(hinglish, english, 36, 26);
            toastUntil = Time.unscaledTime + 3f;
        }

        public void ShowStick(Vector2 screenPosition)
        {
            if (stickRoot == null) return;
            if (!stickRoot.gameObject.activeSelf) stickRoot.gameObject.SetActive(true);
            stickRoot.anchoredPosition = new Vector2(screenPosition.x - Screen.width * 0.5f, screenPosition.y - Screen.height * 0.5f);
        }

        public void UpdateStick(Vector2 normalized)
        {
            if (stickKnob != null) stickKnob.anchoredPosition = Vector2.ClampMagnitude(normalized, 1f) * 72f;
        }

        public void HideStick()
        {
            if (stickRoot == null) return;
            stickRoot.gameObject.SetActive(false);
            if (stickKnob != null) stickKnob.anchoredPosition = Vector2.zero;
        }

        void Update()
        {
            if (toastUntil > 0f && Time.unscaledTime > toastUntil && toastLabel != null)
            {
                toastLabel.text = "";
                toastUntil = 0f;
            }
            if (foundPanel != null && foundPanel.activeSelf && Time.unscaledTime > foundUntil)
            {
                foundPanel.SetActive(false);
            }
        }

        // ---------------------------------------------------------------- helpers

        public string Pair(string hinglish, string english, int big, int small)
        {
            if (string.IsNullOrEmpty(english)) return "<size=" + big + ">" + (hinglish ?? "") + "</size>";
            if (string.IsNullOrEmpty(hinglish)) return "<size=" + big + ">" + english + "</size>";
            if (EnglishPrimary)
                return "<size=" + big + ">" + english + "</size>\n<size=" + small + ">" + hinglish + "</size>";
            return "<size=" + big + ">" + hinglish + "</size>\n<size=" + small + ">" + english + "</size>";
        }

        static string FormatTime(float seconds)
        {
            int total = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            return (total / 60) + ":" + (total % 60).ToString("00");
        }

        GameObject Panel(string name, RectTransform parent, Vector2 min, Vector2 max, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            if (size != Vector2.zero) rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = color.a > 0.5f;
            return go;
        }

        Text AddText(Transform parent, string name, TextAnchor alignment, Vector2 anchor, Vector2 position, Vector2 size,
            int fontSize, Color color, string content = "")
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            if (alignment == TextAnchor.MiddleLeft) rect.pivot = new Vector2(0f, 0.5f);
            if (alignment == TextAnchor.UpperCenter) rect.pivot = new Vector2(0.5f, 1f);
            if (alignment == TextAnchor.UpperLeft) rect.pivot = new Vector2(0f, 1f);
            if (alignment == TextAnchor.LowerCenter) rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.supportRichText = true;
            text.text = content;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        Image AddButton(Transform parent, string name, TextAnchor alignment, Vector2 anchor, Vector2 position, Vector2 size,
            Color color, string label, int fontSize, UnityAction onClick, out Text textLabel)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var image = go.GetComponent<Image>();
            image.sprite = circleSprite;
            image.color = color;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            button.onClick.AddListener(onClick);
            textLabel = AddText(go.transform, name + "Label", TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(size.x * 0.94f, size.y * 0.94f), fontSize, Color.white, label);
            return image;
        }

        Slider AddSlider(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            float value, UnityAction<float> onChanged)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(go.transform, false);
            var backgroundRect = background.GetComponent<RectTransform>();
            backgroundRect.anchorMin = new Vector2(0f, 0.3f);
            backgroundRect.anchorMax = new Vector2(1f, 0.7f);
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;
            var backgroundImage = background.GetComponent<Image>();
            backgroundImage.color = new Color(0.09f, 0.10f, 0.11f, 0.96f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            var fillAreaRect = fillArea.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.offsetMin = new Vector2(14f, 18f);
            fillAreaRect.offsetMax = new Vector2(-14f, -18f);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            var fillRect = fill.GetComponent<RectTransform>();
            fillRect.sizeDelta = Vector2.zero;
            var fillImage = fill.GetComponent<Image>();
            fillImage.color = new Color(0.92f, 0.72f, 0.34f, 0.95f);
            fillImage.raycastTarget = false;

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            var handleAreaRect = handleArea.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(14f, 0f);
            handleAreaRect.offsetMax = new Vector2(-14f, 0f);
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            var handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(46f, -20f);
            var handleImage = handle.GetComponent<Image>();
            handleImage.sprite = circleSprite;
            handleImage.color = new Color(0.94f, 0.90f, 0.80f, 1f);

            var slider = go.GetComponent<Slider>();
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = Mathf.Clamp01(value);
            slider.transition = Selectable.Transition.None;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onChanged != null) slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        static Image AddFullScreenImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Font LoadFont()
        {
            try
            {
                var builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (builtin != null) return builtin;
            }
            catch (System.Exception) { }
            try { return Font.CreateDynamicFontFromOSFont(new[] { "Roboto", "sans-serif" }, 36); }
            catch (System.Exception) { return null; }
        }

        static Sprite MakeCircleSprite(int size, bool hollow)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = hollow ? "RiVignette" : "RiCircle"
            };
            Color[] pixels = new Color[size * size];
            float radius = size * 0.5f - 1f;
            Vector2 centre = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), centre) / radius;
                    float alpha = hollow ? Mathf.Clamp01((d - 0.55f) / 0.45f) : Mathf.Clamp01(radius - d * radius);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, hollow ? alpha : Mathf.Clamp01((radius - Vector2.Distance(new Vector2(x, y), centre))));
                }
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }
}
