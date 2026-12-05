using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Ridehli
{
    /// <summary>
    /// Minimal uGUI HUD for the FlatSpike phone test. Buttons are sized from Screen.dpi so they
    /// stay at least 9 mm across; the stick is drawn at the left thumb's touch point.
    /// </summary>
    public sealed class FlatSpikeTouchUI : MonoBehaviour
    {
        public FlatSpikePlayer player;
        public FlatSpikePower power;

        Canvas canvas;
        RectTransform stickRoot;
        RectTransform stickKnob;
        Image torchImage;
        Image powerImage;
        Text torchLabel;
        Text powerLabel;
        Text statusLabel;

        static Sprite circleSprite;
        static Font font;
        float referenceScale = 1f;

        public void Bind(FlatSpikePlayer targetPlayer, FlatSpikePower targetPower)
        {
            player = targetPlayer;
            power = targetPower;
        }

        void Awake()
        {
            Build();
        }

        void Start()
        {
            RefreshPower(power == null || power.PowerOn);
            RefreshTorch(player != null && player.TorchOn);
        }

        // ------------------------------------------------------------ construction

        void Build()
        {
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
                var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                eventSystemGo.transform.SetParent(transform, false);
            }

            font = LoadFont();
            circleSprite = MakeCircleSprite(128);
            referenceScale = ComputeReferenceScale();

            float dpi = Screen.dpi > 1f ? Screen.dpi : 320f;
            float nineMmPixels = 0.354f * dpi;
            float buttonSize = Mathf.Max(150f, nineMmPixels / Mathf.Max(0.1f, referenceScale));

            var canvasRect = canvasGo.GetComponent<RectTransform>();

            // Power-cut status, top centre
            statusLabel = MakeText(canvasRect, "Power State", "POWER ON", 40, TextAnchor.MiddleCenter,
                new Color(0.92f, 0.93f, 0.9f, 0.9f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(900f, 64f));

            // Torch button (top right, lower of the pair)
            torchImage = MakeButton(canvasRect, "TorchButton", "TORCH", new Vector2(1f, 1f),
                new Vector2(-buttonSize * 0.5f - 34f, -buttonSize * 0.5f - 34f), buttonSize,
                new Color(0.16f, 0.17f, 0.18f, 0.85f), new Color(0.9f, 0.7f, 0.35f, 0.92f), ToggleTorch, out torchLabel);

            // Power button (top right, above the torch button)
            powerImage = MakeButton(canvasRect, "PowerButton", "CUT POWER", new Vector2(1f, 1f),
                new Vector2(-buttonSize * 1.5f - 54f, -buttonSize * 0.5f - 34f), buttonSize,
                new Color(0.16f, 0.17f, 0.18f, 0.85f), new Color(0.42f, 0.55f, 0.62f, 0.92f), TogglePower, out powerLabel);
            powerLabel.fontSize = 30;

            // Left thumb stick (hidden until the first touch)
            var stickGo = new GameObject("Stick", typeof(RectTransform), typeof(Image));
            stickGo.transform.SetParent(canvasRect, false);
            stickRoot = stickGo.GetComponent<RectTransform>();
            stickRoot.anchorMin = new Vector2(0.5f, 0.5f);
            stickRoot.anchorMax = new Vector2(0.5f, 0.5f);
            stickRoot.pivot = new Vector2(0.5f, 0.5f);
            stickRoot.sizeDelta = new Vector2(300f, 300f);
            var stickImage = stickGo.GetComponent<Image>();
            stickImage.sprite = circleSprite;
            stickImage.color = new Color(0.75f, 0.78f, 0.8f, 0.16f);
            stickImage.raycastTarget = false;

            var knobGo = new GameObject("Knob", typeof(RectTransform), typeof(Image));
            knobGo.transform.SetParent(stickRoot, false);
            stickKnob = knobGo.GetComponent<RectTransform>();
            stickKnob.anchorMin = new Vector2(0.5f, 0.5f);
            stickKnob.anchorMax = new Vector2(0.5f, 0.5f);
            stickKnob.pivot = new Vector2(0.5f, 0.5f);
            stickKnob.sizeDelta = new Vector2(132f, 132f);
            var knobImage = knobGo.GetComponent<Image>();
            knobImage.sprite = circleSprite;
            knobImage.color = new Color(0.9f, 0.92f, 0.95f, 0.32f);
            knobImage.raycastTarget = false;
            stickRoot.gameObject.SetActive(false);

            // Hint
            MakeText(canvasRect, "Hint", "left drag: walk    right drag: look    torch + power buttons", 26, TextAnchor.MiddleCenter,
                new Color(0.85f, 0.87f, 0.9f, 0.42f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(1500f, 46f));
        }

        static float ComputeReferenceScale()
        {
            float lw = Mathf.Log(Mathf.Max(1, Screen.width) / 2340f, 2f);
            float lh = Mathf.Log(Mathf.Max(1, Screen.height) / 1080f, 2f);
            return Mathf.Pow(2f, Mathf.Lerp(lw, lh, 0.5f));
        }

        Image MakeButton(RectTransform parent, string name, string caption, Vector2 anchor, Vector2 position,
            float size, Color background, Color pressedColor, UnityAction action, out Text label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = position;

            var image = go.GetComponent<Image>();
            image.sprite = circleSprite;
            image.color = background;
            image.raycastTarget = true;

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = pressedColor;
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            button.onClick.AddListener(action);

            label = MakeText(rect, name + "Label", caption, 34, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.9f, size * 0.9f));
            return image;
        }

        Text MakeText(RectTransform parent, string name, string content, int fontSize, TextAnchor alignment,
            Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.text = content;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        static Font LoadFont()
        {
            try
            {
                var builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (builtin != null) return builtin;
            }
            catch (System.Exception) { }
            try { return Font.CreateDynamicFontFromOSFont(new[] { "Roboto", "sans-serif", "Droid Sans" }, 36); }
            catch (System.Exception) { return null; }
        }

        static Sprite MakeCircleSprite(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "RidehliCircle"
            };
            Color[] pixels = new Color[size * size];
            float radius = size * 0.5f - 1f;
            Vector2 centre = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), centre);
                    float alpha = Mathf.Clamp01(radius - distance);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        // ------------------------------------------------------------ stick

        public void ShowStick(Vector2 screenPosition)
        {
            if (stickRoot == null) return;
            if (!stickRoot.gameObject.activeSelf) stickRoot.gameObject.SetActive(true);
            Vector2 local = new Vector2(screenPosition.x - Screen.width * 0.5f, screenPosition.y - Screen.height * 0.5f);
            stickRoot.anchoredPosition = local;
        }

        public void UpdateStick(Vector2 normalized)
        {
            if (stickKnob == null) return;
            stickKnob.anchoredPosition = Vector2.ClampMagnitude(normalized, 1f) * 62f;
        }

        public void HideStick()
        {
            if (stickRoot == null) return;
            stickRoot.gameObject.SetActive(false);
            if (stickKnob != null) stickKnob.anchoredPosition = Vector2.zero;
        }

        // ------------------------------------------------------------ labels

        public void RefreshTorch(bool on)
        {
            if (torchImage == null) return;
            torchImage.color = on ? new Color(0.85f, 0.62f, 0.24f, 0.95f) : new Color(0.16f, 0.17f, 0.18f, 0.85f);
            if (torchLabel != null) torchLabel.text = on ? "TORCH ON" : "TORCH";
        }

        public void RefreshPower(bool on)
        {
            if (powerImage == null) return;
            powerImage.color = new Color(0.16f, 0.17f, 0.18f, 0.85f);
            if (powerLabel != null) powerLabel.text = on ? "CUT POWER" : "RESTORE";
            if (statusLabel != null)
            {
                statusLabel.text = on ? "POWER ON" : "POWER CUT";
                statusLabel.color = on ? new Color(0.92f, 0.93f, 0.9f, 0.9f) : new Color(0.95f, 0.7f, 0.42f, 0.9f);
            }
        }

        void ToggleTorch()
        {
            if (player != null) player.ToggleTorch();
        }

        void TogglePower()
        {
            if (power != null) power.Toggle();
        }
    }
}
