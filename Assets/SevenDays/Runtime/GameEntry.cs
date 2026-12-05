using System;
using UnityEngine;
namespace SevenDays
{
    public sealed class GameEntry : MonoBehaviour
    {
        bool started;
        void Awake()
        {
            Application.targetFrameRate = 30;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.LandscapeLeft;
        }
        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args,"-sevenDaysOfflineSmoke") >= 0) Open(false,true);
            else if (Array.IndexOf(args,"-sevenDaysHostSmoke") >= 0) Open(true,true);
        }
        void Open(bool lan, bool smoke)
        {
            if (started) return;
            started = true;
            var mode = new GameObject(lan ? "LAN prototype" : "Offline session");
            mode.transform.SetParent(transform);
            if (lan) {
                var room = mode.AddComponent<RoomSlice>();
                if (smoke) room.BeginHostSmoke();
            } else {
                var room = mode.AddComponent<OfflineHouse>();
                if (smoke) room.BeginSmoke();
            }
        }
        void OnGUI()
        {
            if (started) return;
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.blackTexture);
            float s = Mathf.Clamp(Screen.height / 440f,.8f,2.2f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s,s,1));
            float width = Mathf.Min(360,Screen.width/s-32);
            GUILayout.BeginArea(new Rect((Screen.width/s-width)*.5f,Screen.height/s*.18f,width,270), GUI.skin.box);
            GUILayout.Label("SEVEN DAYS");
            GUILayout.Label("The living know the questions. The dead know the answers.");
            if (GUILayout.Button("Play offline", GUILayout.Height(52))) Open(false,false);
            GUILayout.Label("No internet, account or session needed.");
            if (GUILayout.Button("LAN prototype (experimental)", GUILayout.Height(42))) Open(true,false);
            GUILayout.EndArea();
        }
    }
}
