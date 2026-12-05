using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace SevenDays
{
    public sealed class RoomSlice : MonoBehaviour
    {
        const string MoveMsg = "sd.move", ActMsg = "sd.act", ViewMsg = "sd.view";
        const ushort Port = 7777;
        const int EscapeDay = 2;
        enum Phase { Lobby, Broadcast, Riddle, Warning, Hunt, End }
        enum Role { Living, Ghost, Escaped }
        enum ActionId : byte { Start, Answer, Hide, Knock, Escape, Reset }
        sealed class Player
        {
            public Vector3 Position;
            public float Yaw, LastMove = -1, LastKnock = -5;
            public int Day, Hide = -1, Noise;
            public Role Role;
            public bool Submitted, Correct;
        }
        sealed class Riddle
        {
            public readonly string Question, Clue;
            public readonly string[] Answers;
            public Riddle(string question, string clue, params string[] answers)
            { Question = question; Clue = clue; Answers = answers; }
        }
        static readonly Riddle[] Riddles = {
            new Riddle("I hold a face but take no portrait. In this room I show you the friend who stands behind you. What am I?", "The TV shows a dusty glass frame. A figure crosses behind the viewer, but never enters the shot.", "mirror", "a mirror"),
            new Riddle("I have a mouth beside the door. I swallow letters and say nothing. What am I?", "The TV shows the door. An envelope is pushed through its brass slit, then flies back out.", "mail slot", "mail-slot", "mailslot", "letterbox"),
            new Riddle("I eat the thread at my center. Each meal makes me shorter and pushes back the dark. What am I?", "The TV shows a white cylinder shrinking on a saucer. Its shadow gets longer.", "candle", "a candle")
        };
        static readonly Vector3 Terminal = new Vector3(-3.4f, 0, 2.8f), Exit = new Vector3(0, 0, -3.3f);
        static readonly Vector3[] Hiding = { new Vector3(-3.4f, 0, -2.8f), new Vector3(3.4f, 0, -2.8f), new Vector3(3.4f, 0, 2.8f) };
        static readonly string[] Spots = { "wardrobe", "curtain", "couch alcove" };
        readonly Dictionary<ulong, Player> players = new Dictionary<ulong, Player>();
        readonly Dictionary<ulong, GameObject> avatars = new Dictionary<ulong, GameObject>();
        readonly HashSet<ulong> present = new HashSet<ulong>();
        readonly System.Random random = new System.Random();
        NetworkManager net;
        UnityTransport transport;
        Camera eyes;
        Light lamp;
        Renderer tv;
        Transform tvSilhouette;
        AudioSource sound;
        AudioClip knockClip;
        TouchScreenKeyboard mobileKeyboard;
        Phase phase, viewPhase;
        Role viewRole;
        int round, eventId, seenEvent, viewDay, viewCount, viewHide = -1;
        float until, viewLeft, nextTick, yaw, pitch, nextKnockNotice;
        bool registered, viewSubmitted, answerFocused;
        Vector3 local;
        string address = "", answer = "", viewText = "", eventText = "", status = "";

        void Awake()
        {
            Application.targetFrameRate = 30;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.LandscapeLeft;
            sound = gameObject.AddComponent<AudioSource>();
            knockClip = AudioClip.Create("Original procedural knock", 3600, 1, 24000, false);
            var samples = new float[3600];
            for (int i = 0; i < samples.Length; i++) {
                float t = i / 24000f;
                samples[i] = (Mathf.Sin(2*Mathf.PI*104*t) + .45f*Mathf.Sin(2*Mathf.PI*313*t)) * .46f * Mathf.Exp(-45*t) * Mathf.Min(1,t*500);
            }
            knockClip.SetData(samples,0);
            var n = new GameObject("Network");
            n.SetActive(false);
            transport = n.AddComponent<UnityTransport>();
            net = n.AddComponent<NetworkManager>();
            net.NetworkConfig = new NetworkConfig {
                NetworkTransport = transport, EnableSceneManagement = false,
                ConnectionApproval = true, TickRate = 20
            };
            net.ConnectionApprovalCallback = (request, response) => {
                response.Approved = players.Count < 4 && (phase == Phase.Lobby || request.ClientNetworkId == 0);
                response.CreatePlayerObject = false;
                response.Pending = false;
                if (!response.Approved) response.Reason = "Room full or already underway.";
            };
            net.OnClientConnectedCallback += Connected;
            net.OnClientDisconnectCallback += Disconnected;
            n.SetActive(true);
            MakeRoom();
        }

        void MakeRoom()
        {
            var c = new GameObject("First-person camera");
            c.transform.SetParent(transform);
            eyes = c.AddComponent<Camera>();
            c.AddComponent<AudioListener>();
            eyes.clearFlags = CameraClearFlags.SolidColor;
            eyes.backgroundColor = Color.black;
            eyes.nearClipPlane = 0.05f;
            c.tag = "MainCamera";
            var l = new GameObject("Room lighting");
            l.transform.SetParent(transform);
            l.transform.position = new Vector3(0, 2.8f, 0);
            lamp = l.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 13;
            lamp.shadows = LightShadows.None;
            RenderSettings.ambientLight = new Color(.26f,.26f,.29f);
            Box("Floor", new Vector3(0,-.12f,0), new Vector3(9,.2f,8), new Color(.29f,.21f,.16f));
            Box("Ceiling", new Vector3(0,3.2f,0), new Vector3(9,.2f,8), Color.gray);
            for (int i = -1; i <= 1; i += 2) {
                Box("Wall", new Vector3(i*4.5f,1.6f,0), new Vector3(.16f,3.2f,8), new Color(.34f,.36f,.30f));
                Box("Wall", new Vector3(0,1.6f,i*4), new Vector3(9,3.2f,.16f), new Color(.34f,.36f,.30f));
            }
            Box("Door", Exit + new Vector3(0,1.15f,-.53f), new Vector3(1.25f,2.3f,.22f), new Color(.25f,.13f,.1f));
            Box("Terminal", Terminal + new Vector3(0,1.02f,.55f), new Vector3(1.2f,1.1f,.6f), new Color(.25f,.48f,.29f));
            Box("Couch", new Vector3(3.65f,.53f,1.05f), new Vector3(1.25f,1.02f,2.3f), new Color(.41f,.16f,.18f));
            Box("TV set", new Vector3(.1f,1.2f,3.54f), new Vector3(1.7f,1,.55f), Color.black);
            tv = Box("TV screen", new Vector3(.1f,1.2f,3.25f), new Vector3(1.48f,.76f,.05f), Color.gray).GetComponent<Renderer>();
            tvSilhouette = Box("Broadcast silhouette", new Vector3(.1f,1.2f,3.2f), new Vector3(.10f,.58f,.03f), Color.black).transform;
            Box("Mirror", new Vector3(-.95f,1.55f,3.81f), new Vector3(.55f,.78f,.08f), new Color(.62f,.69f,.74f));
            Box("Mail slot", new Vector3(0,.97f,-3.70f), new Vector3(.40f,.06f,.10f), new Color(.81f,.59f,.27f));
            Box("Candle", new Vector3(3.6f,1.35f,2.22f), new Vector3(.09f,.23f,.09f), new Color(.94f,.88f,.57f));
            for (int i = 0; i < Hiding.Length; i++)
                Box(Spots[i], Hiding[i] + new Vector3(i == 0 ? -.53f : .53f, .95f, 0), new Vector3(.45f,1.9f,.83f), new Color(.25f,.22f,.22f));
        }

        GameObject Box(string label, Vector3 position, Vector3 size, Color color)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name = label;
            o.transform.SetParent(transform);
            o.transform.position = position;
            o.transform.localScale = size;
            GreyboxPalette.Apply(o.GetComponent<Renderer>(),color);
            return o;
        }

        void StartNet(bool host, bool fromGui = true)
        {
            if (!host && (!System.Net.IPAddress.TryParse(address.Trim(), out var ip) || ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)) { status = "Enter the host's LAN IPv4 address."; return; }
            transport.SetConnectionData(host ? "127.0.0.1" : address.Trim(), Port, "0.0.0.0");
            local = Vector3.zero;
            yaw = pitch = 0;
            phase = viewPhase = Phase.Lobby;
            status = host ? "Hosting LAN on UDP 7777." : "Connecting...";
            if (fromGui) { GUI.FocusControl(null); GUIUtility.keyboardControl = 0; }
            viewDay = viewCount = seenEvent = 0;
            viewHide = -1;
            viewRole = Role.Living;
            viewText = answer = "";
            bool ok = host ? net.StartHost() : net.StartClient();
            if (!ok) { status = "Could not start the network."; return; }
            net.CustomMessagingManager.RegisterNamedMessageHandler(MoveMsg, ReceiveMove);
            net.CustomMessagingManager.RegisterNamedMessageHandler(ActMsg, ReceiveAction);
            net.CustomMessagingManager.RegisterNamedMessageHandler(ViewMsg, ReceiveView);
            registered = true;
            if (host) {
                Connected(NetworkManager.ServerClientId);
                viewCount = players.Count;
                Debug.Log("[SEVEN DAYS] LAN host local lobby registered: " + viewCount);
            }
        }

        public void BeginHostSmoke() { StartCoroutine(HostSmoke()); }
        IEnumerator HostSmoke()
        {
            yield return null;
            StartNet(true,false);
            yield return new WaitForSecondsRealtime(2);
            bool pass = net.IsServer && net.IsListening && viewCount == 1 && players.ContainsKey(NetworkManager.ServerClientId);
            Debug.Log(pass ? "[SD-SMOKE] HOST PASS one locally registered host" : "[SD-SMOKE] HOST FAIL lobby lacks local host");
            if (net.IsListening) net.Shutdown();
            yield return null;
            Application.Quit(pass ? 0 : 1);
        }
        void OnDestroy()
        {
            if(net == null) return;
            if(net.IsListening) net.Shutdown();
            Destroy(net.gameObject);
        }

        void Connected(ulong id)
        {
            if (net.IsServer && !players.ContainsKey(id)) players.Add(id,new Player());
        }

        void Disconnected(ulong id)
        {
            if (net.IsServer) players.Remove(id);
            if (id == net.LocalClientId || !net.IsConnectedClient && !net.IsServer)
                status = string.IsNullOrEmpty(net.DisconnectReason) ? "Disconnected." : net.DisconnectReason;
        }

        void Update()
        {
            if (!net.IsListening) {
                if (registered) {
                    registered = false;
                    players.Clear();
                    foreach(var pair in avatars) Destroy(pair.Value);
                    avatars.Clear();
                }
                eyes.transform.SetPositionAndRotation(new Vector3(0,1.65f,-1.4f), Quaternion.identity);
                GreyboxPalette.Lighting(.88f,Color.white,eyes,0);
                return;
            }
            if (!registered) return;
            if (mobileKeyboard != null) {
                answer = mobileKeyboard.text;
                if (!mobileKeyboard.active) mobileKeyboard = null;
            }
            float now = Time.unscaledTime;
            if (net.IsConnectedClient && viewRole != Role.Escaped) ReadInput();
            eyes.transform.SetPositionAndRotation(local + Vector3.up * 1.65f, Quaternion.Euler(pitch,yaw,0));
            lamp.color = viewPhase == Phase.Hunt || viewPhase == Phase.Warning ? new Color(1,.24f,.12f)
                : viewRole == Role.Ghost ? new Color(.27f,.61f,1) : viewDay > 0 ? new Color(.58f,.72f,1) : new Color(1,.85f,.65f);
            lamp.intensity = viewPhase == Phase.Hunt ? .65f : 2.1f;
            GreyboxPalette.Lighting(viewPhase == Phase.Hunt ? .21f : .86f,lamp.color,eyes,0);
            GreyboxPalette.Recolor(tv,viewPhase == Phase.Broadcast ? Color.Lerp(Color.blue, Color.white, Mathf.PingPong(now * .5f, .7f)) : Color.black);

            tvSilhouette.gameObject.SetActive(viewPhase == Phase.Broadcast);
            if (viewPhase == Phase.Broadcast) {
                var pos = tvSilhouette.position;
                pos.x = .10f + .62f * Mathf.Sin(viewLeft * .72f);
                tvSilhouette.position = pos;
            }
            if (net.IsServer) Advance(now);
            if (now < nextTick || (!net.IsServer && !net.IsConnectedClient)) return;
            nextTick = now + .1f;
            if (net.IsServer) {
                SetMove(net.LocalClientId,local,yaw);
                foreach (ulong id in players.Keys) Publish(id,now);
            } else {
                using(var writer = new FastBufferWriter(32, Allocator.Temp)) {
                    writer.WriteValueSafe(local);
                    writer.WriteValueSafe(yaw);
                    net.CustomMessagingManager.SendNamedMessage(MoveMsg, NetworkManager.ServerClientId, writer, NetworkDelivery.UnreliableSequenced);
                }
            }
        }

        void ReadInput()
        {
            var forward = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            var side = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            if (Input.GetMouseButton(1)) {
                yaw += Input.GetAxisRaw("Mouse X") * 3f;
                pitch -= Input.GetAxisRaw("Mouse Y") * 3f;
            }
            for (int i = 0; i < Input.touchCount; i++) {
                var t = Input.GetTouch(i);
                if (t.position.y > Screen.height * .52f) continue;
                if (t.position.x < Screen.width * .5f) {
                    side = Mathf.Clamp((t.position.x / Screen.width - .25f) * 6f,-1,1);
                    forward = Mathf.Clamp((t.position.y / Screen.height - .24f) * 7f,-1,1);
                } else {
                    yaw += t.deltaPosition.x * .17f;
                    pitch -= t.deltaPosition.y * .17f;
                }
            }
            pitch = Mathf.Clamp(pitch,-75,75);
            if (mobileKeyboard != null || answerFocused) return;
            if (viewHide >= 0) return;
            float speed = Input.GetKey(KeyCode.LeftShift) ? 3.3f : 2.1f;
            local = Bound(local + Quaternion.Euler(0,yaw,0) * Vector3.ClampMagnitude(new Vector3(side,0,forward),1) * (speed * Time.deltaTime));
        }

        static Vector3 Bound(Vector3 p) => new Vector3(Mathf.Clamp(p.x,-4,4),0,Mathf.Clamp(p.z,-3.5f,3.5f));

        void ReceiveMove(ulong sender, FastBufferReader reader)
        {
            if (!net.IsServer || !reader.TryBeginRead(16)) return;
            reader.ReadValueSafe(out Vector3 p);
            reader.ReadValueSafe(out float y);
            SetMove(sender,p,y);
        }

        void SetMove(ulong id, Vector3 p, float y)
        {
            if (!players.TryGetValue(id,out var person) || person.Role == Role.Escaped || person.Hide >= 0) return;
            if (float.IsNaN(p.x) || float.IsNaN(p.z) || float.IsNaN(y) || float.IsInfinity(y)) return;
            float now = Time.unscaledTime;
            float elapsed = person.LastMove < 0 ? .15f : now - person.LastMove;
            if (elapsed < .045f) return;
            person.LastMove = now;
            var d = Bound(p)-person.Position;
            if (phase == Phase.Warning && person.Role == Role.Living && d.magnitude > .22f)
                person.Noise = Mathf.Min(12,person.Noise+1);
            person.Position = Bound(person.Position + Vector3.ClampMagnitude(d,3.8f * Mathf.Clamp(elapsed,.05f,.4f)));
            person.Yaw = y % 360;
        }

        void Do(ActionId action, string value = "")
        {
            if (net.IsServer) Handle(net.LocalClientId,action,value);
            else if (net.IsConnectedClient) {
                using(var w = new FastBufferWriter(256, Allocator.Temp)) {
                    w.WriteValueSafe((byte)action);
                    w.WriteValueSafe(value);
                    net.CustomMessagingManager.SendNamedMessage(ActMsg,NetworkManager.ServerClientId,w);
                }
            }
        }

        void ReceiveAction(ulong sender, FastBufferReader r)
        {
            if (!net.IsServer || r.Length < 5 || r.Length > 256) return;
            try { r.ReadValueSafe(out byte a); r.ReadValueSafe(out string s); Handle(sender,(ActionId)a,s); }
            catch (OverflowException) { }
        }

        void Handle(ulong id, ActionId action, string value)
        {
            if (!players.TryGetValue(id,out var p)) return;
            float now = Time.unscaledTime;
            switch(action) {
                case ActionId.Start when id == 0 && phase == Phase.Lobby && players.Count >= 2:
                    round = 0; PhaseAt(Phase.Broadcast,7); break;
                case ActionId.Reset when id == 0 && phase == Phase.End:
                    foreach (var person in players.Values) {
                        person.Day = person.Noise = 0; person.Role = Role.Living;
                        person.Hide = -1; person.Submitted = person.Correct = false;
                    }
                    eventText = ""; PhaseAt(Phase.Lobby,0); break;
                case ActionId.Answer when phase == Phase.Riddle && p.Role == Role.Living && !p.Submitted
                    && Vector3.Distance(p.Position,Terminal) < 2f && value.Length <= 64 && !string.IsNullOrWhiteSpace(value):
                    p.Submitted = true;
                    p.Correct = RoundRules.Accepts(value,Riddles[round].Answers); break;
                case ActionId.Hide when phase == Phase.Warning && p.Role == Role.Living && p.Hide < 0:
                    for (int i=0;i<Hiding.Length;i++) if (Vector3.Distance(p.Position,Hiding[i]) < 1.8f) { p.Hide=i; break; } break;
                case ActionId.Knock when phase == Phase.Riddle && p.Role == Role.Ghost && now - p.LastKnock > 2.5f:
                    string prop = Vector3.Distance(p.Position,Terminal) < 2f ? "computer" :
                        (Vector3.Distance(p.Position,Exit) < 2f ? "door" :
                        (p.Position.z > 2f && Mathf.Abs(p.Position.x) < 1.6f ? "television glass" :
                        (p.Position.x > 2f && p.Position.z > 0f ? "couch" : "wall")));
                    p.LastKnock = now; Notice("Three knocks at the " + prop + "."); break;
                case ActionId.Escape when p.Role == Role.Living && p.Day >= EscapeDay
                    && (phase == Phase.Broadcast || phase == Phase.Riddle || phase == Phase.End) && Vector3.Distance(p.Position,Exit) < 1.7f:
                    p.Role = Role.Escaped; Notice("Someone chose the door."); break;
            }
        }

        void PhaseAt(Phase p, float seconds) { phase = p; until = Time.unscaledTime + seconds; }
        void Notice(string text) { eventText = text; eventId++; }
        void Advance(float now)
        {
            var living = players.Values.Where(p=>p.Role==Role.Living).ToArray();
            if(phase != Phase.Lobby && phase != Phase.End && (living.Length == 0 || players.Count < 2)) {
                Notice("The room falls silent."); PhaseAt(Phase.End,0); return;
            }
            switch(phase) {
                case Phase.Broadcast when now >= until:
                    foreach(var p in living) { p.Submitted=p.Correct=false; p.Hide=-1; p.Noise=0; }
                    PhaseAt(Phase.Riddle,42); break;
                case Phase.Riddle when now >= until || living.All(p=>p.Submitted):
                    int passed = 0;
                    foreach(var p in living) if (p.Correct) { p.Day++; passed++; }
                    if(passed == 0) { Notice("The doorknob turns. Hide. Moving quickly makes noise."); PhaseAt(Phase.Warning,11); }
                    else { Notice(passed + " answer(s) moved a day forward."); NextRound(); }
                    break;
                case Phase.Warning when now >= until:
                    bool anyExposed = living.Any(p=>p.Hide<0);
                    int slot = RoundRules.ChooseHidingPlace(living.Select(p=>p.Hide<0?Hiding.Length:p.Hide).ToArray(),living.Select(p=>p.Noise).ToArray(),Hiding.Length+(anyExposed?1:0),random.Next());
                    var victim = living.Where(p=>(p.Hide<0?Hiding.Length:p.Hide)==slot).OrderByDescending(p=>p.Noise).FirstOrDefault();
                    if(victim != null) { victim.Role=Role.Ghost; victim.Hide=-1; }
                    Notice("It searches the " + (slot == Hiding.Length ? "open floor" : Spots[slot]) + (victim == null ? ". Nobody is caught." : ". Someone is gone."));
                    PhaseAt(Phase.Hunt,5); break;
                case Phase.Hunt when now >= until:
                    foreach(var p in players.Values) p.Hide=-1;
                    NextRound(); break;
            }
        }
        void NextRound() { if (++round >= Riddles.Length) PhaseAt(Phase.End,0); else PhaseAt(Phase.Broadcast,7); }

        string Prompt(Player p)
        {
            if (phase == Phase.Broadcast) return Riddles[round].Clue;
            if (phase == Phase.Riddle && p.Role == Role.Living)
                return Riddles[round].Question + " (" + Riddles[round].Answers[0].Count(char.IsLetter) + " letters)";
            if (phase == Phase.Riddle && p.Role == Role.Ghost) return "Only you see the answer: " + Riddles[round].Answers[0];
            return "";
        }

        void Publish(ulong id, float now)
        {
            var p = players[id];
            using(var w = new FastBufferWriter(1100,Allocator.Temp)) {
                w.WriteValueSafe((int)phase); w.WriteValueSafe((int)p.Role); w.WriteValueSafe(p.Day);
                w.WriteValueSafe(p.Hide); w.WriteValueSafe(p.Submitted);
                w.WriteValueSafe(Mathf.Max(0,until-now)); w.WriteValueSafe(Prompt(p));
                w.WriteValueSafe(eventId); w.WriteValueSafe(eventText);
                w.WriteValueSafe(players.Count);
                foreach(var pair in players) {
                    w.WriteValueSafe(pair.Key); w.WriteValueSafe(pair.Value.Position); w.WriteValueSafe(pair.Value.Yaw);
                    w.WriteValueSafe((int)pair.Value.Role);
                }
                if (id == net.LocalClientId) {
                    using(var r = new FastBufferReader(w, Allocator.Temp)) ReceiveView(0,r);
                } else net.CustomMessagingManager.SendNamedMessage(ViewMsg,id,w);
            }
        }

        void ReceiveView(ulong sender, FastBufferReader r)
        {
            if(sender != NetworkManager.ServerClientId) return;
            r.ReadValueSafe(out int ps); viewPhase=(Phase)ps;
            r.ReadValueSafe(out int role); viewRole=(Role)role;
            r.ReadValueSafe(out viewDay); r.ReadValueSafe(out viewHide);
            r.ReadValueSafe(out viewSubmitted); r.ReadValueSafe(out viewLeft);
            r.ReadValueSafe(out viewText); r.ReadValueSafe(out int e); r.ReadValueSafe(out string note);
            if(e!=seenEvent) {
                seenEvent=e; status=note; nextKnockNotice=Time.unscaledTime+6;
                if(note.StartsWith("Three knocks", StringComparison.Ordinal) || note.StartsWith("The doorknob", StringComparison.Ordinal)) {
                    sound.PlayOneShot(knockClip,.7f);
                    Invoke(nameof(RepeatKnock),.18f);
                    Invoke(nameof(RepeatKnock),.37f);
                }
            }
            r.ReadValueSafe(out viewCount);
            present.Clear();
            for(int i=0;i<viewCount;i++) {
                r.ReadValueSafe(out ulong id); r.ReadValueSafe(out Vector3 p);
                r.ReadValueSafe(out float y); r.ReadValueSafe(out int rr);
                if(id==net.LocalClientId) {
                    if(Vector3.Distance(local,p)>.8f) local=p;
                    continue;
                }
                present.Add(id);
                if(!avatars.TryGetValue(id,out var o))
                    avatars[id]=o=Box("Remote player",p,new Vector3(.55f,1.6f,.55f),new Color(.8f,.64f,.45f));
                o.SetActive(rr==(int)Role.Living || (rr==(int)Role.Ghost && viewRole==Role.Ghost));
                o.transform.SetPositionAndRotation(p+Vector3.up*.8f,Quaternion.Euler(0,y,0));
            }
            foreach(var id in avatars.Keys.Where(id=>!present.Contains(id)).ToArray()) { Destroy(avatars[id]); avatars.Remove(id); }
        }

        void RepeatKnock() { if (net.IsListening) sound.PlayOneShot(knockClip,.55f); }

        void OnGUI()
        {
            float scale=Mathf.Max(.5f,Mathf.Min(Screen.width/800f, Screen.height/420f));
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            GUILayout.BeginArea(new Rect(12,12,Mathf.Min(535,Screen.width/scale-24),320),GUI.skin.box);
            if(!net.IsListening) {
                GUILayout.Label("SEVEN DAYS  |  LAN greybox");
                if(GUILayout.Button("Host room")) StartNet(true);
                address=GUILayout.TextField(address,45);
                if(GUILayout.Button("Join host by LAN IP")) StartNet(false);
                GUILayout.Label(status);
            } else {
                GUILayout.Label(viewPhase+"  ·  "+viewRole+"  ·  Day "+viewDay+"  ·  Players "+viewCount+"  ·  "+Mathf.CeilToInt(viewLeft)+"s");
                if(!string.IsNullOrEmpty(viewText)) GUILayout.Label(viewText);
                if(Time.unscaledTime<nextKnockNotice || !net.IsConnectedClient) GUILayout.Label(status);
                if(net.IsServer && viewPhase==Phase.Lobby && viewCount>=2 && GUILayout.Button("Start session")) Do(ActionId.Start);
                if(viewPhase==Phase.Riddle && viewRole==Role.Living && !viewSubmitted) {
                    if(Vector3.Distance(local,Terminal)<2f) {
                        if (Application.isMobilePlatform && TouchScreenKeyboard.isSupported) {
                            if (GUILayout.Button(string.IsNullOrEmpty(answer) ? "Type an answer" : answer) && mobileKeyboard == null)
                                mobileKeyboard = TouchScreenKeyboard.Open(answer,TouchScreenKeyboardType.Default,false,false,false,false,"Answer",64);
                        } else {
                            GUI.SetNextControlName("Riddle answer");
                            answer=GUILayout.TextField(answer,64);
                        }
                        if(GUILayout.Button("Lock answer")) { Do(ActionId.Answer,answer); GUI.FocusControl(null); GUIUtility.keyboardControl=0; }
                    } else GUILayout.Label("Walk to the green computer to answer.");
                }
                if(viewPhase==Phase.Warning && viewRole==Role.Living) {
                    if(viewHide>=0) GUILayout.Label("Stay quiet in the "+Spots[viewHide]+".");
                    else if(GUILayout.Button("Hide at nearest marked spot")) Do(ActionId.Hide);
                }
                if(viewPhase==Phase.Riddle && viewRole==Role.Ghost && GUILayout.Button("Knock on nearest prop")) Do(ActionId.Knock);
                if(viewRole==Role.Living && viewDay>=EscapeDay && Vector3.Distance(local,Exit)<1.7f && GUILayout.Button("Leave the room")) Do(ActionId.Escape);
                if(net.IsServer && viewPhase==Phase.End && GUILayout.Button("Reset session")) { Do(ActionId.Reset); answer=""; }
                if(GUILayout.Button("Disconnect")) net.Shutdown();
            }
            answerFocused = viewPhase == Phase.Riddle && !viewSubmitted && GUI.GetNameOfFocusedControl() == "Riddle answer";
            GUILayout.EndArea();
        }
    }
}
