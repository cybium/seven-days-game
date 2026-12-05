using System.Collections;
using UnityEngine;

namespace SevenDays
{
    public sealed class OfflineHouse : MonoBehaviour
    {
        [SerializeField] float exploreSeconds = 60, huntSeconds = 120, returnSeconds = 30;
        static readonly Vector3 Spawn = new Vector3(0,0,-2.5f), Terminal = new Vector3(0,0,.85f);
        static readonly Vector3[] Hides = { new Vector3(-3.8f,0,8.9f), new Vector3(3.75f,0,8.9f), new Vector3(-3.8f,0,3.6f) };
        static readonly Vector3[] Loot = { new Vector3(2.8f,.25f,6.3f), new Vector3(-2.6f,.25f,7.5f), new Vector3(2.9f,.25f,3.7f) };
        static readonly string[] Answers = { "tawa", "tava", "griddle", "a tawa", "tawa pan", "तवा" };
        static readonly Color SafeTint = new Color(1,.90f,.78f), NightTint = new Color(.69f,.78f,1);
        OfflineSessionRules run;
        OfflinePhase lastPhase;
        CharacterController human, friend, ghost;
        Camera eyes;
        GameObject gate, friendBody, ghostBody, torchDrop;
        Transform televisionClue;
        Renderer friendRenderer;
        TouchScreenKeyboard keyboard;
        float yaw, pitch, noise, panic, hiddenNoise, companionNoise, hudUntil, entityClock, nextInspect;
        bool terminalOpen, torch, strongTorch, carrying, smoke, answerFocused, entityTargeted;
        int hidden = -1, inspections;
        readonly bool[] inspected = new bool[3];
        string entry = "", hud = "";
        Vector3 entityLastSound, companionGoal;

        void Awake()
        {
            run = new OfflineSessionRules(exploreSeconds,huntSeconds,returnSeconds);
            BuildHouse();
            ResetHouse();
            Hint("Find the computer beside the TV.");
            Debug.Log("[SEVEN DAYS] Offline session started without a lobby or NetworkManager.");
        }

        GameObject Block(string name, Vector3 at, Vector3 size, Color color, bool solid = true)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name = name; o.transform.SetParent(transform); o.transform.position = at; o.transform.localScale = size;
            GreyboxPalette.Apply(o.GetComponent<MeshRenderer>(),color);
            if (!solid) o.GetComponent<BoxCollider>().enabled = false;
            return o;
        }
        void Wall(string name,float x,float z,float sx,float sz) =>
            Block(name,new Vector3(x,1.45f,z),new Vector3(sx,2.9f,sz),new Color(.73f,.60f,.43f));
        CharacterController Person(string name, Vector3 at)
        {
            var o = new GameObject(name);
            o.transform.SetParent(transform);
            o.transform.position=at;
            var c=o.AddComponent<CharacterController>();
            c.height=1.65f; c.center=new Vector3(0,.85f,0); c.radius=.29f; c.minMoveDistance=0; c.stepOffset=.14f;
            return c;
        }
        void BuildHouse()
        {
            Block("Cement and ochre tile floor",new Vector3(0,-.12f,3),new Vector3(10,.24f,14),new Color(.49f,.30f,.21f));
            Block("Ceiling",new Vector3(0,3,3),new Vector3(10,.15f,14),new Color(.65f,.58f,.47f));
            Wall("West exterior", -5,3,.20f,14); Wall("East exterior",5,3,.20f,14);
            Wall("Front exterior",0,-4,10,.20f); Wall("Rear exterior",0,10,10,.20f);
            Wall("Safe room divider left",-3.05f,2,3.90f,.20f);
            Wall("Safe room divider right",3.05f,2,3.90f,.20f);
            gate=Block("Interior door",new Vector3(0,1.27f,2),new Vector3(2.20f,2.54f,.21f),new Color(.26f,.12f,.065f));
            Block("Locked main entrance",new Vector3(3.2f,1.18f,-3.82f),new Vector3(1.25f,2.36f,.16f),new Color(.30f,.16f,.075f));
            Wall("Rear room divider",0,7.55f,.20f,4.9f);
            Wall("Rear wall left",-4.3f,5.1f,1.4f,.20f); Wall("Rear wall center",0,5.1f,2.3f,.20f); Wall("Rear wall right",4.3f,5.1f,1.4f,.20f);
            Block("Teak sofa seat",new Vector3(-3.15f,.39f,-1.60f),new Vector3(2.4f,.78f,1.10f),new Color(.54f,.21f,.13f));
            Block("Sofa back",new Vector3(-3.15f,.83f,-1.14f),new Vector3(2.4f,.80f,.22f),new Color(.45f,.13f,.08f));
            Block("Cushion",new Vector3(-3.85f,.92f,-1.63f),new Vector3(.47f,.28f,.52f),new Color(.70f,.40f,.08f),false);
            Block("Woven floor dhurrie",new Vector3(0,.014f,-1.38f),new Vector3(3.1f,.025f,1.5f),new Color(.63f,.29f,.11f),false);
            for(int i=-3;i<=3;i++) Block("Dhurrie stripe",new Vector3(i*.42f,.031f,-1.38f),new Vector3(.10f,.012f,1.44f),new Color(.25f,.50f,.49f),false);
            Block("Teak computer desk",new Vector3(-.67f,.44f,1.39f),new Vector3(1.75f,.88f,.71f),new Color(.38f,.21f,.10f));
            Block("Old beige computer",new Vector3(-.58f,1.02f,1.40f),new Vector3(.73f,.36f,.42f),new Color(.70f,.69f,.58f),false);
            Block("Terminal green CRT",new Vector3(-.58f,1.04f,1.17f),new Vector3(.54f,.23f,.025f),new Color(.05f,.42f,.23f),false);
            Block("Television cabinet",new Vector3(2.88f,.40f,1.28f),new Vector3(2.0f,.80f,.62f),new Color(.35f,.16f,.11f));
            Block("TV case",new Vector3(2.88f,1.31f,1.46f),new Vector3(1.59f,.94f,.55f),new Color(.12f,.095f,.08f),false);
            Block("TV glass",new Vector3(2.88f,1.31f,1.158f),new Vector3(1.37f,.73f,.04f),new Color(.17f,.29f,.31f),false);
            var clue=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            clue.name="TV visual: roti on a tawa"; clue.transform.SetParent(transform);
            clue.transform.position=new Vector3(2.88f,1.34f,1.12f); clue.transform.localScale=new Vector3(.43f,.023f,.43f);
            clue.GetComponent<Collider>().enabled=false;
            GreyboxPalette.Apply(clue.GetComponent<MeshRenderer>(),new Color(.93f,.70f,.31f)); televisionClue=clue.transform;
            Block("Spice shelf",new Vector3(4.4f,.75f,7.12f),new Vector3(.71f,1.5f,1.29f),new Color(.55f,.33f,.18f));
            Block("Steel dabba",new Vector3(4.29f,1.61f,7.1f),new Vector3(.26f,.22f,.28f),new Color(.65f,.73f,.75f),false);
            Block("Wardrobe",new Vector3(-4.29f,1.08f,8.92f),new Vector3(.69f,2.16f,1.48f),new Color(.26f,.18f,.10f));
            Block("Curtain",new Vector3(4.32f,1.13f,8.9f),new Vector3(.20f,2.26f,1.6f),new Color(.26f,.40f,.37f));
            Block("Hall trunk",new Vector3(-4.47f,.50f,3.66f),new Vector3(.63f,1.0f,1.35f),new Color(.20f,.29f,.35f));
            foreach(var h in Hides) Block("Hiding place mark",h+Vector3.up*.018f,new Vector3(.49f,.025f,.63f),new Color(.24f,.53f,.38f),false);
            torchDrop=Block("Stronger torch",Loot[0],new Vector3(.16f,.15f,.39f),new Color(.92f,.65f,.16f),false);
            human=Person("Player",Spawn);
            var eye=new GameObject("First-person camera");
            eye.transform.SetParent(human.transform,false); eye.transform.localPosition=Vector3.up*1.58f;
            eye.tag="MainCamera"; eyes=eye.AddComponent<Camera>(); eyes.nearClipPlane=.055f; eyes.farClipPlane=32;
            eyes.backgroundColor=new Color(.023f,.020f,.023f); eyes.clearFlags=CameraClearFlags.SolidColor; eye.AddComponent<AudioListener>();
            friend=Person("Companion Mira",new Vector3(-1.3f,0,-.2f));
            friendBody=Block("Mira",friend.transform.position+Vector3.up*.80f,new Vector3(.52f,1.56f,.50f),new Color(.17f,.56f,.55f),false);
            friendRenderer=friendBody.GetComponent<MeshRenderer>();
            ghost=Person("Supernatural entity",new Vector3(2.8f,0,8.2f));
            ghostBody=Block("Shadow form",ghost.transform.position+Vector3.up*.95f,new Vector3(.67f,1.85f,.60f),new Color(.30f,.16f,.21f),false);
        }

        static float Distance(Vector3 a,Vector3 b) { a.y=b.y=0; return Vector3.Distance(a,b); }
        bool InSafe(Vector3 pos) => pos.z<1.55f;
        void Place(CharacterController c,Vector3 p) { c.enabled=false; c.transform.position=p; c.enabled=true; }
        void ResetHouse()
        {
            gate.SetActive(true); ghost.gameObject.SetActive(false); ghostBody.SetActive(false); torchDrop.SetActive(false);
            carrying=false; strongTorch=false; hidden=-1; terminalOpen=false;
            friend.gameObject.SetActive(!run.CompanionLost); friendBody.SetActive(!run.CompanionLost);
            if(friend.gameObject.activeSelf) Place(friend,new Vector3(-1.3f,0,-.2f));
        }
        void Hint(string s) { hud=s; hudUntil=Time.unscaledTime+7; }
        void Update()
        {
            if (keyboard != null) {entry=keyboard.text; if(!keyboard.active) keyboard=null;}
            float dt=Time.deltaTime;
            run.Tick(dt);
            if(run.Phase!=lastPhase){Enter(run.Phase); lastPhase=run.Phase;}
            if(!terminalOpen && !smoke) ReadMovement(dt);
            if(!smoke) { MoveCompanion(dt); if(run.Phase==OfflinePhase.Hunt) MoveEntity(dt); }
            if(carrying) Place(friend,human.transform.position - human.transform.forward*.58f);
            if(friend.gameObject.activeSelf) {
                friendBody.transform.position=friend.transform.position+Vector3.up*(run.CompanionDown?.24f:.8f);
                friendBody.transform.localScale=run.CompanionDown?new Vector3(.52f,.32f,1.26f):new Vector3(.52f,1.56f,.50f);
                GreyboxPalette.Recolor(friendRenderer,run.CompanionDown?new Color(.50f,.17f,.08f):new Color(.17f,.56f,.55f));
            }
            if(ghost.gameObject.activeSelf) ghostBody.transform.position=ghost.transform.position+Vector3.up*.95f;
            bool safe=run.Phase==OfflinePhase.SafeRoom || run.Phase==OfflinePhase.Broadcast;
            float ambient=safe?.91f:run.Phase==OfflinePhase.Return?(.25f+.32f*Mathf.PingPong(Time.time*2.5f,1f)):.16f;
            if(InSafe(human.transform.position) && !safe) ambient=Mathf.Max(.36f,ambient);
            GreyboxPalette.Lighting(ambient,safe?SafeTint:NightTint,eyes,torch?(strongTorch?1.65f:1.02f):0);
            televisionClue.localRotation=Quaternion.Euler(63+Mathf.Sin(Time.time*1.9f)*20f,0,0);
        }
        void Enter(OfflinePhase phase)
        {
            switch(phase){
                case OfflinePhase.Broadcast: terminalOpen=false; Hint("The television crackles. Watch the screen."); break;
                case OfflinePhase.Explore:
                    gate.SetActive(false); Physics.SyncTransforms();
                    torchDrop.transform.position=Loot[Random.Range(0,Loot.Length)]; torchDrop.SetActive(true);
                    companionGoal=Hides[Random.Range(0,Hides.Length)]; inspections=0; nextInspect=0; entityClock=0; entityTargeted=false;
                    System.Array.Clear(inspected,0,inspected.Length); Hint("Blackout. Interior doors unlocked. Explore and hide."); break;
                case OfflinePhase.Hunt:
                    ghost.gameObject.SetActive(true); ghostBody.SetActive(true); Place(ghost,new Vector3(2.8f,0,8.2f));
                    entityLastSound=new Vector3(2.7f,0,4f); Hint("Something is moving. Walk slowly or hold still."); break;
                case OfflinePhase.Return:
                    ghostBody.SetActive(false); ghost.gameObject.SetActive(false); hidden=-1;
                    Hint("Lights flicker. Get back to the living room. Bring Mira if she is down."); break;
                case OfflinePhase.SafeRoom:
                    bool lost=run.CompanionLost;
                    Place(human,Spawn); ResetHouse();
                    Hint(lost?"Mira was left behind. Restart the session to try again.":"Safe room restored. The computer is ready."); break;
            }
        }
        void ReadMovement(float dt)
        {
            float forward=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            float side=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            if(Input.GetMouseButton(1)){yaw+=Input.GetAxisRaw("Mouse X")*3; pitch-=Input.GetAxisRaw("Mouse Y")*3;}
            for(int i=0;i<Input.touchCount;i++){
                var t=Input.GetTouch(i);
                if(t.position.y>Screen.height*.51f || t.phase==TouchPhase.Ended || t.phase==TouchPhase.Canceled)continue;
                if(t.position.x<Screen.width*.50f){
                    side=Mathf.Clamp((t.position.x/Screen.width-.24f)*6,-1,1);
                    forward=Mathf.Clamp((t.position.y/Screen.height-.23f)*7,-1,1);
                }else{yaw+=t.deltaPosition.x*.18f; pitch-=t.deltaPosition.y*.18f;}
            }
            pitch=Mathf.Clamp(pitch,-72,72); human.transform.rotation=Quaternion.Euler(0,yaw,0);
            eyes.transform.localRotation=Quaternion.Euler(pitch,0,0);
            bool sprint=Input.GetKey(KeyCode.LeftShift);
            if(hidden>=0){noise=0; return;}
            var delta=human.transform.TransformDirection(Vector3.ClampMagnitude(new Vector3(side,0,forward),1));
            float speed=(sprint?3.45f:2.20f)*(carrying?.54f:1);
            var before=human.transform.position; human.Move((delta*speed+Vector3.down*.4f)*dt);
            noise=Distance(before,human.transform.position)>.01f ? (sprint?2.1f:.78f):0;
        }
        Vector3 ViaHall(Vector3 from,Vector3 to)
        {
            if(from.z<1.75f && to.z>2.05f && Mathf.Abs(from.x)>.65f) return new Vector3(0,0,1.62f);
            if(from.z>2.25f && to.z<1.8f && Mathf.Abs(from.x)>.65f) return new Vector3(0,0,2.45f);
            if(from.z>5.32f && (to.z<5.1f || from.x*to.x<0)) return new Vector3(from.x<0?-2.5f:2.5f,0,4.7f);
            if(from.z<4.94f && to.z>5.25f && Mathf.Abs(from.x-(to.x<0?-2.5f:2.5f))>.72f) return new Vector3(to.x<0?-2.5f:2.5f,0,4.65f);
            if(from.z>4.94f && from.z<5.32f && to.z>5.3f) return new Vector3(to.x<0?-2.5f:2.5f,0,5.66f);
            return to;
        }
        void Walk(CharacterController who,Vector3 dest,float speed,float dt)
        {
            var delta=ViaHall(who.transform.position,dest)-who.transform.position; delta.y=0;
            who.Move(Vector3.ClampMagnitude(delta,speed*dt)+Vector3.down*.38f*dt);
        }
        void MoveCompanion(float dt)
        {
            companionNoise=0;
            if(!friend.gameObject.activeSelf || run.CompanionDown) return;
            if(run.Phase!=OfflinePhase.Explore && run.Phase!=OfflinePhase.Hunt && run.Phase!=OfflinePhase.Return)return;
            var goal=run.Phase==OfflinePhase.Return?new Vector3(.2f,0,.4f):companionGoal;
            if(Distance(goal,friend.transform.position)>.25f){Walk(friend,goal,1.05f,dt);companionNoise=1.1f;}
        }
        void MoveEntity(float dt)
        {
            entityClock+=dt;
            var p=human.transform.position; var g=ghost.transform.position; var f=friend.transform.position;
            if(Distance(p,g)<1.8f && !InSafe(p))panic=Mathf.Min(6,panic+dt); else panic=Mathf.Max(0,panic-dt*2);
            hiddenNoise=panic>2.8f?.7f:0;
            float playerSignal=InSafe(p)?0:(noise+hiddenNoise)/(1+Distance(p,g));
            float friendSignal=friend.gameObject.activeSelf && !run.CompanionDown && !InSafe(f)?companionNoise/(1+Distance(f,g)):0;
            if(playerSignal>.13f || friendSignal>.13f){
                entityLastSound=playerSignal>=friendSignal?p:f; entityTargeted=true;
            }else if(Distance(g,entityLastSound)<.5f){
                entityLastSound=Hides[Mathf.FloorToInt(entityClock/3)%Hides.Length]; entityTargeted=false;
            }
            if(entityLastSound.z<2.55f)entityLastSound.z=2.7f;
            Walk(ghost,entityLastSound,.80f,dt);
            if(entityClock>=nextInspect && inspections<3){
                for(int i=0;i<Hides.Length;i++) if(!inspected[i] && Distance(g,Hides[i])<.67f) {
                    inspected[i]=true; inspections++; nextInspect=entityClock+3.2f; Hint("It searches a hiding place ("+inspections+"/3).");
                    if(hidden==i){hidden=-1; panic=4; Place(human,new Vector3(0,0,.4f)); Hint("Found! You stumble back into the safe room.");}
                    break;
                }
            }
            if(friend.gameObject.activeSelf && !InSafe(f) && Distance(g,f)<.89f && run.IncapacitateCompanion()){
                Hint("Mira is down. Distract the entity, carry her back, then revive her.");
            }
            if(hidden<0 && !InSafe(p) && entityTargeted && Distance(g,p)<.71f){
                Place(human,new Vector3(0,0,.4f)); Hint("You were caught in the open and driven back to the safe room.");
            }
        }
        int NearHide(){for(int i=0;i<Hides.Length;i++)if(Distance(human.transform.position,Hides[i])<.96f)return i;return -1;}
        void Submit(string value)
        {
            if(string.IsNullOrWhiteSpace(value))return;
            bool correct=run.SubmitAtTerminal(value,Answers);terminalOpen=false;entry="";answerFocused=false;
            if(correct)Hint("Correct: tawa. Day "+run.Day+". Try a wrong answer to exercise the blackout.");
        }
        void Interact()
        {
            var p=human.transform.position;
            if(run.Phase==OfflinePhase.SafeRoom && Distance(p,Terminal)<1.55f){terminalOpen=true;entry="";return;}
            if(carrying && InSafe(p) && run.RescueCompanion()){carrying=false; Hint("Mira revived in the safe room.");return;}
            if(!carrying && run.CompanionDown && Distance(p,friend.transform.position)<1.3f){carrying=true;hidden=-1;Hint("Carry Mira to the living room.");return;}
            if(torchDrop.activeSelf && Distance(p,torchDrop.transform.position)<1.05f){torchDrop.SetActive(false);strongTorch=true;torch=true;Hint("Stronger torch collected.");return;}
            if(hidden>=0){hidden=-1;return;}
            int h=NearHide();
            if(!carrying && h>=0 && (run.Phase==OfflinePhase.Explore || run.Phase==OfflinePhase.Hunt)){hidden=h;Place(human,Hides[h]);}
        }
        void OnGUI()
        {
            float scale=Mathf.Clamp(Screen.height/450f,.77f,2.1f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            GUILayout.BeginArea(new Rect(10,10,Mathf.Min(435,w-20),255),GUI.skin.box);
            GUILayout.Label("Offline  |  Day "+run.Day+"  |  "+run.Phase+(run.TimeLeft>0?"  "+Mathf.CeilToInt(run.TimeLeft)+"s":""));
            if(Time.unscaledTime<hudUntil)GUILayout.Label(hud);
            if(hidden>=0)GUILayout.Label("Hidden. Hold still and listen.");
            if(terminalOpen){
                GUILayout.Label("A roti puffs on me over the flame. I am flat and made of iron. What am I?");
                if(Application.isMobilePlatform && TouchScreenKeyboard.isSupported){
                    if(GUILayout.Button(string.IsNullOrEmpty(entry)?"Type your answer":entry) && keyboard==null)keyboard=TouchScreenKeyboard.Open(entry,TouchScreenKeyboardType.Default,false,false,false,false,"Answer",48);
                }else{
                    GUI.SetNextControlName("OfflineAnswer"); entry=GUILayout.TextField(entry,48);
                    if(Event.current.type==EventType.KeyDown && Event.current.keyCode==KeyCode.Return && GUI.GetNameOfFocusedControl()=="OfflineAnswer")Submit(entry);
                }
                if(GUILayout.Button("Submit answer",GUILayout.Height(30)))Submit(entry);
                if(GUILayout.Button("Step away")){terminalOpen=false;entry="";}
            }else{
                var pos=human.transform.position;
                string action=run.Phase==OfflinePhase.SafeRoom && Distance(pos,Terminal)<1.55f?"Use computer":
                    carrying && InSafe(pos)?"Revive Mira":!carrying && run.CompanionDown && Distance(pos,friend.transform.position)<1.3f?"Pick up Mira":
                    torchDrop.activeSelf && Distance(pos,torchDrop.transform.position)<1.05f?"Collect torch":hidden>=0?"Leave hiding place":
                    !carrying && NearHide()>=0 && (run.Phase==OfflinePhase.Explore || run.Phase==OfflinePhase.Hunt)?"Hide":null;
                if(action!=null && GUILayout.Button(action,GUILayout.Height(31)))Interact();
                if(GUILayout.Button(torch?"Torch: on":"Torch: off",GUILayout.Height(29)))torch=!torch;
            }
            GUILayout.EndArea();
            if(Application.isMobilePlatform){GUI.Box(new Rect(15,h-92,110,66),"Move");GUI.Label(new Rect(w-95,h-68,90,30),"Drag to look");}
            else GUI.Label(new Rect(12,h-34,400,30),"WASD move  |  Right mouse drag to look  |  Shift sprint");
        }

        public void BeginSmoke(){smoke=true;StartCoroutine(Smoke());}
        IEnumerator Smoke()
        {
            yield return null;
            bool pass = true;
            var mat = friendRenderer.sharedMaterial;
            pass &= Check(mat != null && mat.shader != null && mat.shader.name == "SevenDays/Greybox" && mat.shader.isSupported,"explicit supported shader");
            pass &= Check(FindFirstObjectByType<Unity.Netcode.NetworkManager>()==null,"offline does not start networking");
            Physics.SyncTransforms(); Place(human,new Vector3(-3.1f,0,-3.1f)); human.Move(new Vector3(0,0,2));
            pass &= Check(human.transform.position.z<-2.25f,"sofa blocks CharacterController");
            Place(human,Spawn); human.Move(new Vector3(0,0,6));
            pass &= Check(human.transform.position.z<1.85f,"locked interior door blocks player");
            run=new OfflineSessionRules(.7f,1.1f,.7f); Submit("tawa");
            pass &= Check(run.Day==2,"terminal accepts local riddle variant");
            Submit("coal");
            pass &= Check(run.Phase==OfflinePhase.Broadcast,"wrong answer starts broadcast");
            yield return new WaitUntil(()=>run.Phase==OfflinePhase.Explore);
            yield return null;
            pass &= Check(!gate.activeSelf && torchDrop.activeSelf,"blackout unlocks interior and places torch");
            Place(human,Spawn); human.Move(new Vector3(0,0,6));
            pass &= Check(human.transform.position.z>2.25f,"unlocked door permits movement");
            Place(human,torchDrop.transform.position); Interact();
            pass &= Check(strongTorch && torch && !torchDrop.activeSelf,"world torch pickup works");
            Place(human,Hides[0]); Interact();
            pass &= Check(hidden==0,"world hiding interaction works");
            yield return new WaitUntil(()=>run.Phase==OfflinePhase.Hunt);
            yield return null;
            pass &= Check(ghostBody.activeSelf,"hunt spawns visible entity");
            Place(friend,new Vector3(2.7f,0,8.15f)); companionNoise=1.6f; MoveEntity(.02f);
            pass &= Check(run.CompanionDown && entityTargeted,"AI hears and incapacitates nearby noisy companion");
            Place(human,friend.transform.position+Vector3.right*.4f); Interact();
            pass &= Check(carrying,"human picks up incapacitated companion");
            yield return new WaitUntil(()=>run.Phase==OfflinePhase.Return);
            yield return null;
            Place(human,Spawn); Interact();
            pass &= Check(run.CompanionRevived && !run.CompanionDown,"safe-room revive clears incapacitation");
            yield return new WaitUntil(()=>run.Phase==OfflinePhase.SafeRoom);
            yield return null;
            pass &= Check(gate.activeSelf && !strongTorch && !ghostBody.activeSelf && !torchDrop.activeSelf,"safe-room reset relocks and clears temporary items");
            Debug.Log(pass?"[SD-SMOKE] OFFLINE PASS":"[SD-SMOKE] OFFLINE FAIL");
            Application.Quit(pass?0:1);
        }
        bool Check(bool condition,string label){Debug.Log("[SD-SMOKE] "+(condition?"PASS ":"FAIL ")+label); return condition;}
    }
}
