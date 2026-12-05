using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SevenDays
{
    /// <summary>
    /// Always-on phone diagnostics: records the first few runtime errors (with a short stack),
    /// the device profile and an average frame rate into
    /// Application.persistentDataPath/ridehli-diagnostics.log, and draws a red banner only
    /// after an error so a player can photograph it. Must never throw and must stay cheap.
    /// </summary>
    public sealed class DiagnosticsOverlay : MonoBehaviour
    {
        const int MaxErrors = 5;
        const int StackLines = 3;
        const string FileName = "ridehli-diagnostics.log";

        static DiagnosticsOverlay instance;
        static GUIStyle bannerStyle;

        readonly object gate = new object();
        readonly List<string> errors = new List<string>(MaxErrors);
        readonly List<string> pending = new List<string>(MaxErrors);
        volatile bool hasError;
        volatile int errorCount;
        bool subscribed;
        string path;

        int frames;
        int totalFrames;
        float clock;
        float fps;
        float totalSeconds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (instance != null) return;
            try
            {
                var go = new GameObject("RIDEHLI diagnostics");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<DiagnosticsOverlay>();
            }
            catch (Exception) { /* diagnostics must never block startup */ }
        }

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(this); return; }
            instance = this;
            try { path = System.IO.Path.Combine(Application.persistentDataPath, FileName); }
            catch (Exception) { path = null; }
        }

        void OnEnable()
        {
            try { Application.logMessageReceivedThreaded += OnLog; subscribed = true; }
            catch (Exception) { subscribed = false; }
        }

        void OnDisable()
        {
            if (!subscribed) return;
            try { Application.logMessageReceivedThreaded -= OnLog; } catch (Exception) { }
            subscribed = false;
        }

        void Start()
        {
            Append(SessionHeader());
        }

        void Update()
        {
            try
            {
                float dt = Time.unscaledDeltaTime;
                frames++;
                totalFrames++;
                clock += dt;
                totalSeconds += dt;
                if (clock >= .5f)
                {
                    fps = frames / clock;
                    frames = 0;
                    clock = 0f;
                }
                if (hasError) FlushPending();
            }
            catch (Exception) { }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Append(FrameSummary("paused"));
        }

        void OnApplicationQuit()
        {
            Append(FrameSummary("quit"));
        }

        // Runs on whichever thread logged; only touches strings and a lock.
        void OnLog(string condition, string stackTrace, LogType type)
        {
            try
            {
                if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
                lock (gate)
                {
                    if (errorCount >= MaxErrors) return;
                    errorCount++;
                    string entry = FormatEntry(condition, stackTrace, type);
                    errors.Add(entry);
                    pending.Add(entry);
                }
                hasError = true;
                FlushPending();
            }
            catch (Exception) { }
        }

        static string FormatEntry(string condition, string stackTrace, LogType type)
        {
            var sb = new StringBuilder();
            sb.Append('[').Append(type.ToString().ToUpperInvariant()).Append("] ")
              .Append((condition ?? "").Trim()).Append('\n');
            if (!string.IsNullOrEmpty(stackTrace))
            {
                string[] lines = stackTrace.Replace("\r", "").Split('\n');
                int taken = 0;
                for (int i = 0; i < lines.Length && taken < StackLines; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0) continue;
                    sb.Append("    ").Append(line).Append('\n');
                    taken++;
                }
            }
            return sb.ToString();
        }

        void Append(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            lock (gate) { pending.Add(text); }
            FlushPending();
        }

        void FlushPending()
        {
            if (string.IsNullOrEmpty(path)) return;
            string text;
            lock (gate)
            {
                if (pending.Count == 0) return;
                var sb = new StringBuilder();
                for (int i = 0; i < pending.Count; i++) sb.Append(pending[i]);
                pending.Clear();
                text = sb.ToString();
            }
            try { System.IO.File.AppendAllText(path, text); }
            catch (Exception) { }
        }

        string SessionHeader()
        {
            var sb = new StringBuilder();
            sb.Append("==== RIDEHLI diagnostics ====\n");
            sb.Append("utc: ").Append(DateTime.UtcNow.ToString("o")).Append('\n');
            sb.Append("build: ").Append(Application.version).Append(' ')
              .Append(Application.isEditor ? "editor" : "player").Append(' ')
              .Append(Application.unityVersion).Append('\n');
            sb.Append("device: ").Append(Safe(SystemInfo.deviceModel))
              .Append(" / ").Append(Safe(SystemInfo.operatingSystem)).Append('\n');
            sb.Append("gpu: ").Append(Safe(SystemInfo.graphicsDeviceName))
              .Append(" / ").Append(Safe(SystemInfo.graphicsDeviceType.ToString())).Append('\n');
            sb.Append("screen: ").Append(Screen.width).Append('x').Append(Screen.height).Append('\n');
            sb.Append("memory: ").Append(SystemInfo.systemMemorySize).Append(" MB\n");
            sb.Append("path: ").Append(path ?? "unavailable").Append('\n');
            return sb.ToString();
        }

        string FrameSummary(string reason)
        {
            var sb = new StringBuilder();
            sb.Append("[SESSION ").Append(reason).Append("] fps recent ")
              .Append(fps.ToString("0.0")).Append(", average ");
            sb.Append(totalSeconds > 0f ? (totalFrames / totalSeconds).ToString("0.0") : "0.0");
            sb.Append(", errors ").Append(errorCount).Append('\n');
            return sb.ToString();
        }

        static string Safe(string value) => string.IsNullOrEmpty(value) ? "unknown" : value;

        void OnGUI()
        {
            if (!hasError) return;
            try
            {
                if (Event.current == null || Event.current.type != EventType.Repaint) return;
                float scale = Mathf.Clamp(Screen.height / 720f, .8f, 2.5f);
                float height = 74f * scale;
                var area = new Rect(0f, Screen.height - height, Screen.width, height);
                int depth = GUI.depth;
                Color oldColor = GUI.color;
                GUI.depth = -100;
                GUI.color = new Color(.62f, .06f, .05f, .94f);
                GUI.DrawTexture(area, Texture2D.whiteTexture);
                GUI.color = oldColor;
                if (bannerStyle == null)
                {
                    bannerStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, alignment = TextAnchor.UpperLeft };
                }
                bannerStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(11f * scale));
                bannerStyle.normal.textColor = Color.white;
                string first = FirstLine();
                string text = "RIDEHLI ERROR #" + errorCount + " — screenshot this\n" + first;
                GUI.Label(new Rect(8f * scale, 6f * scale, area.width - 16f * scale, height - 12f * scale), text, bannerStyle);
                GUI.depth = depth;
            }
            catch (Exception) { }
        }

        string FirstLine()
        {
            lock (gate)
            {
                if (errors.Count == 0) return "unknown";
                string entry = errors[0].Replace("\r", "").Replace("\n", " ");
                return entry.Length <= 220 ? entry : entry.Substring(0, 220) + "…";
            }
        }
    }
}
