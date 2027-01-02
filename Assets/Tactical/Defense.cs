using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Tactical
{
    public class Defense : MonoBehaviour
    {
        public Rules settings = new Rules();
        public GameObject engine, wagon, ballista, monster;
        Battle game;
        Camera cam;
        Transform board;
        readonly Transform[] cars = new Transform[Battle.MaxWagons+1], guns = new Transform[Battle.MaxWagons+1];
        readonly Dictionary<Hex,Renderer> tiles = new Dictionary<Hex,Renderer>();
        readonly Dictionary<string,Material> paints = new Dictionary<string,Material>();
        Renderer leverRenderer;
        readonly List<Transform> creatures = new List<Transform>();
        readonly Dictionary<Hex,GameObject> nestModels = new Dictionary<Hex,GameObject>();
        readonly Dictionary<Hex,GameObject> obstacleModels = new Dictionary<Hex,GameObject>();
        readonly Dictionary<Hex,GameObject> corpseModels = new Dictionary<Hex,GameObject>();
        Mesh prism;
        Vector3 pan;
        Hex? hover;
        int selected;
        bool locomotiveSelected;
        BallistaSkill skill;
        bool showDanger;
        bool showMap;
        bool managedRun;
        bool saveFailed;
        const float Root3 = 1.7320508f;
        static Vector3 World(Hex h) => new Vector3(1.5f*h.Q,0,Root3*(h.R+.5f*h.Q));
        static Quaternion Face(Vector3 delta) => Quaternion.LookRotation(delta,Vector3.up);

        void OnValidate()
        {
            settings.width = Mathf.Max(9,settings.width);
            settings.startingWagons = Mathf.Clamp(settings.startingWagons,0,Battle.MaxWagons);
            settings.height = Mathf.Max(2+Mathf.Max(19,2*settings.startingWagons+11),settings.height);
            settings.engine = Mathf.Max(1,settings.engine);
            settings.wagon = Mathf.Max(1,settings.wagon);
            settings.range = Mathf.Max(1,settings.range);
            settings.attack = Mathf.Max(0,settings.attack);
            settings.collision = Mathf.Max(0,settings.collision);
        }

        void Start()
        {
            if (!GetComponent<OptionsMenu>()) gameObject.AddComponent<OptionsMenu>();
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.035f,.055f,.08f);
            transform.rotation = Quaternion.Euler(61,0,0);
            void Paint(string id, string rgb)
            {
                ColorUtility.TryParseHtmlString("#"+rgb,out var color);
                paints[id] = new Material(Shader.Find("Universal Render Pipeline/Lit")) {color=color};
                paints[id].SetFloat("_Smoothness",.15f);
            }
            Paint("Fog","1B242E"); Paint("Red","F03226"); Paint("Dark","303B49"); Paint("Steel","CCD6DD");
            Paint("Gold","FFDC40"); Paint("Orange","FF9228"); Paint("Purple","A442EF");
            Paint("Runner","FFBF40"); Paint("Spitter","39D6D1"); Paint("Bomber","F14D49"); Paint("Acid","36D92A"); Paint("Pink","FFB6F2"); Paint("Ground","687480"); Paint("Goal","42E583");
            Paint("Path","475562"); Paint("Axis","93BCC7"); Paint("Focus","20E8FF");
            prism = MakePrism();
            managedRun=RunStore.Load() && RunStore.Data.run!=null;
            if (!RunStore.Load()) { saveFailed=true; return; }
            Restart();
        }

        void OnDestroy()
        {
            foreach (var m in paints.Values) Destroy(m);
            if (prism) Destroy(prism);
            if (board) Destroy(board.gameObject);
        }

        static Mesh MakePrism()
        {
            var points = new List<Vector3>();
            var indices = new List<int>();
            void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                for (int j=0; j<3; j++) indices.Add(points.Count+j);
                points.Add(a); points.Add(b); points.Add(c);
            }
            Vector3 Corner(int i) => Quaternion.Euler(0,60*i,0)*Vector3.right*.97f;
            var down = Vector3.down*.24f;
            for (int i=0; i<6; i++)
            {
                var a = Corner(i);
                var b = Corner(i+1);
                Triangle(Vector3.zero,a,b);
                Triangle(down,b+down,a+down);
                Triangle(a,a+down,b);
                Triangle(b,a+down,b+down);
            }
            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            return mesh;
        }

        Transform Model(GameObject prefab, Transform parent)
        {
            var obj = Instantiate(prefab,parent,false);
            foreach (var part in obj.GetComponentsInChildren<MeshRenderer>())
                part.sharedMaterial = paints[part.name];
            return obj.transform;
        }

        Transform Block(Vector3 pos, Quaternion rot, Vector3 size, string color)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(obj.GetComponent<Collider>());
            obj.transform.SetParent(board);
            obj.transform.SetPositionAndRotation(pos,rot);
            obj.transform.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = paints[color];
            return obj.transform;
        }

        void Restart()
        {
            StopAllCoroutines();
            if (board) Destroy(board.gameObject);
            board = new GameObject("Plateau").transform;
            if (managedRun)
            {
                try
                {
                    settings=RunStore.Data.run.rules;
                    game=RunStore.Replay(RunStore.Data.run);
                    if (game.State==Phase.Victoire || game.State==Phase.Défaite)
                    {
                        if (RunStore.Finish(game)) SceneManager.LoadScene("Bootstrap");
                        else saveFailed=true;
                        return;
                    }
                }
                catch (System.Exception ex) { Debug.LogError(ex); saveFailed=true; return; }
            }
            else game = new Battle(settings);
            selected = 0;
            locomotiveSelected = false;
            skill = BallistaSkill.Trait;
            showDanger = false;
            showMap = false;
            hover = null;
            pan = Vector3.zero;
            cam.orthographicSize = 13;
            tiles.Clear();
            creatures.Clear();
            nestModels.Clear();
            corpseModels.Clear();
            obstacleModels.Clear();
            for (int x=0; x<settings.width; x++)
            for (int y=0; y<settings.height; y++)
            {
                Hex h = Hex.Cell(x,y);
                var tile = new GameObject("Hex",typeof(MeshFilter),typeof(MeshRenderer));
                tile.transform.SetParent(board);
                tile.transform.position = World(h);
                tile.GetComponent<MeshFilter>().sharedMesh = prism;
                tiles[h] = tile.GetComponent<Renderer>();
            }
            void DrawRail(Hex from, Hex to)
            {
                var a=World(from);
                var b=World(to);
                var rot=Face(b-a);
                var mid=(a+b)/2;
                Block(mid+Vector3.up*.03f,rot,new Vector3(1,.06f,.22f),"Dark");
                foreach (int side in new[]{-1,1})
                    Block(mid+rot*new Vector3(side*.32f,.08f,0),rot,new Vector3(.10f,.1f,2.12f),"Steel");
            }
            for (int i=1; i<game.Track.Count; i++) DrawRail(game.Track[i-1],game.Track[i]);
            if (game.HasSwitch)
            {
                var other=game.AlternateSelected ? game.DefaultBranch : game.AlternateBranch;
                DrawRail(game.BranchStart,other);
                DrawRail(other,game.BranchEnd);
                var lever=Block(World(game.Lever)+Vector3.up*.5f,Quaternion.identity,
                    new Vector3(.3f,1f,.3f),"Orange");
                leverRenderer=lever.GetComponent<Renderer>();
            }
            for (int i=0; i<game.CarCount; i++)
            {
                cars[i] = Model(i==0 ? engine : wagon,board);
                cars[i].localScale = new Vector3(1.32f,1.35f,2.05f);
                cars[i].SetPositionAndRotation(Centre(i),Heading(i));
                decks[i] = new GameObject("Plateforme").transform;
                decks[i].SetParent(board);
                for (int d=0; d<2; d++)
                {
                    var pad = new GameObject("Plaque",typeof(MeshFilter),typeof(MeshRenderer));
                    pad.transform.SetParent(decks[i],false);
                    pad.transform.localPosition = Vector3.up*.23f + Vector3.forward*((.5f-d)*Root3);
                    pad.GetComponent<MeshFilter>().sharedMesh = prism;
                    plates[i,d] = pad.GetComponent<Renderer>();
                }
                if (i>0)
                {
                    guns[i] = Model(ballista,board);
                    guns[i].localScale = Vector3.one*1.4f;
                    if (game.IsGastric(i))
                        foreach (var part in guns[i].GetComponentsInChildren<MeshRenderer>())
                            part.sharedMaterial=paints["Acid"];
                }
            }
            Sync();
            Highlight();
            Follow();
        }

        Vector3 Centre(int i,int offset=0)
        {
            int n=game.Index(i)+offset;
            return (World(game.Track[n])+World(game.Track[n-1]))*.5f;
        }

        Quaternion Heading(int i) => Face(World(game.Car(i))-World(game.Rear(i)));

        void Sync()
        {
            foreach (var cell in obstacleModels.Keys.Where(h=>!game.Obstacles.ContainsKey(h)).ToArray())
            {
                Destroy(obstacleModels[cell]);
                obstacleModels.Remove(cell);
            }
            foreach (var cell in game.Obstacles.Keys)
            {
                if (!obstacleModels.TryGetValue(cell,out var obstacle))
                {
                    obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    obstacle.name="Os fissuré";
                    Destroy(obstacle.GetComponent<Collider>());
                    obstacle.transform.SetParent(board,false);
                    obstacle.transform.position=World(cell)+Vector3.up*.55f;
                    obstacle.transform.localScale=new Vector3(.8f,1.1f,.45f);
                    obstacle.GetComponent<Renderer>().sharedMaterial=paints["Steel"];
                    obstacleModels[cell]=obstacle;
                }
                obstacle.SetActive(game.Visible(cell));
            }
            foreach (var cell in corpseModels.Keys.Where(h=>!game.Corpses.ContainsKey(h)).ToArray())
            {
                Destroy(corpseModels[cell]);
                corpseModels.Remove(cell);
            }
            foreach (var cell in game.Corpses.Keys)
            {
                if (!corpseModels.TryGetValue(cell,out var remains))
                {
                    remains=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    remains.name="Dépouille";
                    Destroy(remains.GetComponent<Collider>());
                    remains.transform.SetParent(board,false);
                    remains.transform.position=World(cell)+Vector3.up*.08f;
                    remains.transform.localScale=new Vector3(.65f,.14f,.42f);
                    remains.GetComponent<Renderer>().sharedMaterial=paints["Dark"];
                    corpseModels[cell]=remains;
                }
                remains.SetActive(game.Visible(cell));
            }
            foreach (var cell in nestModels.Keys.Where(h=>!game.Nests.ContainsKey(h)).ToArray())
            {
                Destroy(nestModels[cell]);
                nestModels.Remove(cell);
            }
            foreach (var cell in game.Nests.Keys)
            {
                if (nestModels.ContainsKey(cell)) continue;
                var root=new GameObject("Nid");
                root.transform.SetParent(board);
                root.transform.position=World(cell);
                var shell=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(shell.GetComponent<Collider>());
                shell.transform.SetParent(root.transform,false);
                shell.transform.localPosition=Vector3.up*.35f;
                shell.transform.localScale=new Vector3(1.2f,.7f,1.2f);
                shell.GetComponent<Renderer>().sharedMaterial=paints["Purple"];
                nestModels[cell]=root;
                root.SetActive(game.Visible(cell));
            }
            foreach (var item in nestModels) item.Value.SetActive(game.Visible(item.Key));
            while (creatures.Count>game.Enemies.Count)
            {
                Destroy(creatures.Last().gameObject);
                creatures.RemoveAt(creatures.Count-1);
            }
            while (creatures.Count<game.Enemies.Count) creatures.Add(Model(monster,board));
            for (int i=0; i<creatures.Count; i++)
            {
                creatures[i].position = World(game.Enemies[i]);
                creatures[i].gameObject.SetActive(game.Visible(game.Enemies[i]));
                var kind=game.KindAt(game.Enemies[i]);
                string color=kind==EnemyKind.Coureur ? "Runner" : kind==EnemyKind.Cracheur ? "Spitter" :
                    kind==EnemyKind.Explosif ? "Bomber" : "Purple";
                foreach (var part in creatures[i].GetComponentsInChildren<MeshRenderer>())
                    if (part.name=="Purple") part.sharedMaterial=paints[color];
            }
            if (selected>=game.CarCount) selected=0;
            for (int i=game.CarCount; i<cars.Length; i++)
            {
                if (cars[i]) cars[i].gameObject.SetActive(false);
                if (decks[i]) decks[i].gameObject.SetActive(false);
                if (guns[i]) guns[i].gameObject.SetActive(false);
            }
        }

        bool CanAim => game.PendingRewards==0 && selected!=0 && hover.HasValue && game.CanTarget(selected,hover.Value,skill);

        void Highlight()
        {
            var danger = showDanger ? new HashSet<Hex>(game.Danger(true)) : new HashSet<Hex>();
            foreach (var pair in tiles)
            {
                var h = pair.Key;
                string color = game.IsRail(h) ? "Path" : "Ground";
                if (game.HasSwitch && h.Equals(game.Track[game.SwitchIndex+1])) color="Focus";
                if (game.Track.Last().Distance(h)==0) color="Goal";
                if (game.Nests.ContainsKey(h) && game.Visible(h)) color="Purple";
                if (game.Obstacles.ContainsKey(h) && game.Visible(h)) color="Steel";

                if (danger.Contains(h)) color="Red";
                if (selected!=0 && game.CanTarget(selected,h,skill)) color="Axis";
                if (game.Acid.ContainsKey(h) && game.Visible(h)) color="Acid";
                if (!game.Visible(h) && !game.IsRail(h)) color="Fog";
                pair.Value.sharedMaterial = paints[color];
            }
            if (game.HasSwitch && leverRenderer)
                leverRenderer.sharedMaterial=paints[game.SwitchLocked ? "Dark" : game.AlternateSelected ? "Focus" : "Orange"];
            var lit = new HashSet<Hex>();
            void Mark(int i,Hex target,string color)
            {
                foreach (var h in game.Affected(i,target,skill))
                {
                    tiles[h].sharedMaterial = paints[color];
                    lit.Add(h);
                }
            }
            for (int i=1;i<game.CarCount;i++)
            {
                Hex? target = i==selected && CanAim ? hover : null;
                guns[i].rotation = target.HasValue ? Face(World(target.Value)-Centre(i)) : cars[i].rotation;
            }
            if (CanAim) Mark(selected,hover.Value,"Gold");
            if (hover.HasValue && !CanAim && !game.Acid.ContainsKey(hover.Value)) tiles[hover.Value].sharedMaterial = paints["Steel"];
            for (int i=0;i<creatures.Count;i++)
                creatures[i].localScale = Vector3.one*(lit.Contains(game.Enemies[i]) ? 1.35f : 1f);
        }

        readonly Transform[] decks = new Transform[Battle.MaxWagons+1];
        readonly Renderer[,] plates = new Renderer[Battle.MaxWagons+1,2];

        void LateUpdate()
        {
            if (saveFailed || game==null) return;
            for (int i=0; i<game.CarCount; i++)
            {
                decks[i].SetPositionAndRotation(cars[i].position,cars[i].rotation);
                if (i>0)
                {
                    guns[i].position=cars[i].position;
                    if (game.State==Phase.Convoi) guns[i].rotation=cars[i].rotation;
                }
                var paint = paints[i==0 ? "Red" : selected==i ? "Focus" : "Dark"];
                for (int d=0; d<2; d++) plates[i,d].sharedMaterial = paint;
            }
        }

        void Recenter()
        {
            pan=Vector3.zero;
            transform.rotation=Quaternion.Euler(61,0,0);
            Follow();
        }

        void ToggleMap()
        {
            if (game.State!=Phase.Planification) return;
            showMap=!showMap;
            hover=null;
            Highlight();
        }

        void Follow()
        {
            Vector3 center=(cars[0].position+cars[game.CarCount-1].position)*.5f;
            transform.position=center+pan-transform.forward*45;
        }
        float Scale => Mathf.Min(1,Screen.height/740f,Screen.width/600f);
        void Update()
        {
            if (saveFailed || game==null) return;
            var k = Keyboard.current;
            var mouse = Mouse.current;
            if (OptionsMenu.IsOpen || OptionsMenu.BlockedFrame==Time.frameCount) return;
            // Apply confirmed rewards before the next IMGUI layout pass.
            if (queuedReward>=0)
            {
                int choice=queuedReward;
                int car=queuedRewardCar;
                queuedReward=-1;
                if (game.ChooseUpgrade(choice,car))
                {
                    Record("reward",car,value:choice);
                    rewardChoice=-1;
                    rewardCar=0;
                    Sync(); Highlight();
                    if (game.PendingRewards==0 && !game.CanAct && game.CarCount>1) EndTurn();
                }
                return;
            }
            // A reward must be resolved before the camera or tactical shortcuts can act.
            if (game.PendingRewards>0 && game.State==Phase.Planification) return;
            bool dangerNow=OptionsMenu.Held(k,5) ||
                (PlayerPrefs.GetString("ttd.key.5","") == "" && k!=null && k.rightShiftKey.isPressed);
            if (dangerNow!=showDanger) { showDanger=dangerNow; Highlight(); }
            if (k!=null)
            {
                if (OptionsMenu.Pressed(k,0) && game.State==Phase.Planification) ToggleMap();
                if (OptionsMenu.Pressed(k,1)) Recenter();
                float rotation=OptionsMenu.Value(k,3)-OptionsMenu.Value(k,2);
                if (rotation!=0) transform.rotation=Quaternion.Euler(61,transform.eulerAngles.y+rotation*90*Time.deltaTime,0);
                pan += new Vector3(OptionsMenu.Value(k,9)-OptionsMenu.Value(k,8),0,
                    OptionsMenu.Value(k,6)-OptionsMenu.Value(k,7))*Time.deltaTime*12;
            }
            if (mouse!=null && mouse.scroll.y.ReadValue()!=0)
            {
                Vector2 pointer=mouse.position.ReadValue();
                bool overHud=!showMap && pointer.x<=240*Scale && Screen.height-pointer.y<=715*Scale;
                if (!overHud)
                    cam.orthographicSize = Mathf.Clamp(cam.orthographicSize-Mathf.Sign(mouse.scroll.y.ReadValue()),4,26);
            }
            Follow();
            if (showMap || game.State!=Phase.Planification || game.PendingRewards>0) return;
            if (OptionsMenu.Pressed(k,4)) { EndTurn(); return; }
            if (mouse==null) return;
            Vector2 cursor = mouse.position.ReadValue();
            Hex? next = null;
            if (cursor.x>240*Scale || Screen.height-cursor.y>715*Scale)
            {
                var ray = cam.ScreenPointToRay(cursor);
                if (new Plane(Vector3.up,0).Raycast(ray,out float t))
                {
                    var hit = ray.GetPoint(t);
                    float best = 1.01f;
                    foreach (var h in tiles.Keys)
                    {
                        float dist = (World(h)-hit).sqrMagnitude;
                        if (dist<best) { best=dist; next=h; }
                    }
                }
            }
            bool changed = !next.Equals(hover);
            hover = next;
            if (mouse.rightButton.wasPressedThisFrame) { Pass(); return; }
            if (hover.HasValue && mouse.leftButton.wasPressedThisFrame)
            {
                int i = game.At(hover.Value);
                if (CanAim && game.Fire(selected,hover.Value,skill))
                {
                    Record("fire",selected,hover.Value.Q,hover.Value.R,(int)skill);
                    Sync();
                    if (!game.CanAct) { EndTurn(); return; }
                }
                else if (i>0 && game.Hp[i]>0)
                { selected = i; locomotiveSelected=false; skill=game.IsGastric(i) ? BallistaSkill.Crachat : BallistaSkill.Trait; }
                else if (i==0) { selected=0; locomotiveSelected=true; }
                changed = true;
            }
            if (changed) Highlight();
        }

        void Pass()
        {
            selected = 0;
            locomotiveSelected=false;
            Highlight();
        }

        void Record(string action,int car=0,int q=0,int r=0,int value=0)
        {
            if (managedRun && !RunStore.Record(new RunCommand {action=action,car=car,q=q,r=r,value=value}))
                saveFailed=true;
        }

        void EndTurn()
        {
            if (saveFailed || game.State!=Phase.Planification || game.PendingRewards>0) return;
            selected = 0;
            hover = null;
            Highlight();
            StartCoroutine(Play());
        }

        IEnumerator Play()
        {
            foreach (var phase in game.Resolve())
            {
                Sync();
                if (phase==Phase.Tir)
                {
                    var path = game.Shot;
                    var start = Centre(game.Shooter)+Vector3.up*1.18f;
                    var end = World(path.Last())+Vector3.up*.83f;
                    if (path.Length<2) continue;
                    var bolt = Block(start,Face(end-start),new Vector3(.16f,.16f,.53f),"Gold");
                    for (float t=0; t<1; t+=Time.deltaTime/(.11f*Vector3.Distance(start,end)/Root3))
                    {
                        bolt.position = Vector3.Lerp(start,end,t) + Vector3.up*(6*t*(1-t));
                        yield return null;
                    }
                    Destroy(bolt.gameObject);
                }
                else if (phase==Phase.Convoi)
                {
                    Highlight();
                    var old = cars.Take(game.CarCount).Select(c=>c.rotation).ToArray();
                    for (float t=0; t<1; t+=Time.deltaTime/.46f)
                    {
                        for (int i=0; i<game.CarCount; i++)
                        {
                            cars[i].position = Vector3.Lerp(Centre(i,-1),Centre(i),t);
                            cars[i].rotation = Quaternion.Slerp(old[i],Heading(i),t);
                        }
                        yield return null;
                    }
                    for (int i=0; i<game.CarCount; i++) cars[i].SetPositionAndRotation(Centre(i),Heading(i));
                }
                else yield return new WaitForSeconds(.16f);
            }
            Record("turn");
            if (managedRun && !saveFailed && (game.State==Phase.Victoire || game.State==Phase.Défaite))
                if (!RunStore.Finish(game)) saveFailed=true;
            Sync();
            Highlight();
        }

        void DrawMap()
        {
            GUI.matrix=Matrix4x4.identity;
            GUI.color=new Color(.03f,.05f,.08f,.97f);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Label(new Rect(20,15,500,30),"CARTE FERROVIAIRE     ·     M pour fermer");
            if (GUI.Button(new Rect(Screen.width-145,12,125,32),"Fermer")) ToggleMap();
            float cell=Mathf.Min((Screen.width-80f)/settings.width,(Screen.height-90f)/settings.height);
            float left=(Screen.width-settings.width*cell)/2;
            float top=(Screen.height-settings.height*cell)/2;
            void Mark(Hex h, Color color, float inset)
            {
                GUI.color=color;
                GUI.DrawTexture(new Rect(left+h.Q*cell+inset,top+(settings.height-1-h.Row)*cell+inset,
                    cell-2*inset,cell-2*inset),Texture2D.whiteTexture);
            }
            foreach (Hex h in tiles.Keys)
            {
                if (game.Explored(h)) Mark(h,new Color(.18f,.22f,.25f),cell*.12f);
                if (game.IsRail(h)) Mark(h,new Color(.65f,.69f,.71f),cell*.28f);
                if (game.Nests.ContainsKey(h) && game.Explored(h)) Mark(h,new Color(.7f,.25f,.85f),cell*.23f);
            }
            if (game.HasSwitch)
            {
                Mark(game.AlternateBranch,game.RouteObjectiveComplete ? Color.green : new Color(1f,.65f,.1f),cell*.16f);
                if (!game.SwitchLocked) Mark(game.BranchStart,Color.yellow,cell*.18f);
            }
            for (int i=0;i<game.CarCount;i++)
            {
                Mark(game.Car(i),i==0 ? Color.red : Color.cyan,cell*.1f);
                Mark(game.Rear(i),i==0 ? Color.red : Color.cyan,cell*.1f);
            }
            GUI.color=Color.white;
            GUI.Label(new Rect(20,Screen.height-35,Screen.width-40,25),
                "Rouge : locomotive   ·   Cyan : wagons   ·   Violet : nid   ·   Jaune : aiguillage   ·   Orange : objectif");
        }

        Vector2 hudScroll;
        int rewardChoice = -1;
        int rewardCar;
        int queuedReward = -1;
        int queuedRewardCar;

        static bool RewardNeedsWagon(Upgrade offer) => offer==Upgrade.Triple || offer==Upgrade.Explosif ||
            offer==Upgrade.Flaque || offer==Upgrade.WagonActions || offer==Upgrade.WagonHealth || offer==Upgrade.WagonRepair;

        bool CanApplyReward(Upgrade offer, int car)
        {
            if (!RewardNeedsWagon(offer)) return true;
            if (car<1 || car>=game.CarCount) return false;
            if ((offer==Upgrade.Triple || offer==Upgrade.Explosif || offer==Upgrade.Flaque) && !game.CanReceive(car,offer)) return false;
            return offer!=Upgrade.WagonRepair || game.Hp[car]<game.MaximumHealth[car];
        }

        static string RewardTitle(Upgrade offer)
        {
            switch (offer)
            {
                case Upgrade.Hull: return "COQUE RENFORCÉE";
                case Upgrade.Repair: return "RÉPARATION";
                case Upgrade.Vitality: return "CŒUR VIVANT";
                case Upgrade.WagonActions: return "TENDONS VIFS";
                case Upgrade.WagonHealth: return "BLINDAGE OSSEUX";
                case Upgrade.WagonRepair: return "RÉPARER LE WAGON";
                case Upgrade.Triple: return "TRIPLE TIR";
                case Upgrade.Explosif: return "TRAIT EXPLOSIF";
                default: return "FLAQUE CORROSIVE";
            }
        }

        static string RewardDetail(Upgrade offer)
        {
            switch (offer)
            {
                case Upgrade.Hull: return "Locomotive : +3 PV max";
                case Upgrade.Repair: return "Locomotive : +5 PV";
                case Upgrade.Vitality: return "Locomotive : +1 PV max";
                case Upgrade.WagonActions: return "Wagon : +1 PA";
                case Upgrade.WagonHealth: return "Wagon : +3 PV max";
                case Upgrade.WagonRepair: return "Wagon : +5 PV";
                default: return "Débloque une compétence";
            }
        }

        void DrawRewards()
        {
            float width=Mathf.Min(800,Screen.width/Scale-30);
            float height=590;
            float x=(Screen.width/Scale-width)/2;
            float y=(Screen.height/Scale-height)/2;
            Color previousColor=GUI.color;
            GUI.color=new Color(0,0,0,.70f);
            GUI.DrawTexture(new Rect(0,0,Screen.width/Scale,Screen.height/Scale),Texture2D.whiteTexture);
            GUI.color=previousColor;
            GUI.Box(new Rect(x,y,width,height),"MUTATION DISPONIBLE");
            GUI.Label(new Rect(x+30,y+45,width-60,25),"Choisis une amélioration, puis confirme ton choix.");
            float gap=12;
            float cardWidth=(width-60-2*gap)/3;
            for (int i=0; i<game.Offers.Count; i++)
            {
                var offer=game.Offers[i];
                var rect=new Rect(x+30+i*(cardWidth+gap),y+78,cardWidth,260);
                if (TacticalUI.RewardCard(rect,offer,RewardTitle(offer),RewardDetail(offer),rewardChoice==i))
                {
                    rewardChoice=i;
                    rewardCar=selected>0 && selected<game.CarCount ? selected : 0;
                }
            }
            bool chosen=rewardChoice>=0 && rewardChoice<game.Offers.Count;
            if (chosen && RewardNeedsWagon(game.Offers[rewardChoice]))
            {
                GUI.Label(new Rect(x+30,y+355,width-60,24),"Choisis le wagon à améliorer :");
                float wagonWidth=(width-60-Mathf.Max(0,game.CarCount-2)*6)/Mathf.Max(1,game.CarCount-1);
                for (int car=1; car<game.CarCount; car++)
                {
                    bool compatible=CanApplyReward(game.Offers[rewardChoice],car);
                    GUI.enabled=compatible;
                    GUI.backgroundColor=rewardCar==car ? TacticalUI.Selected : Color.white;
                    string name=game.IsGastric(car) ? $"Gastrique {car}" : $"Baliste {car}";
                    if (GUI.Button(new Rect(x+30+(car-1)*(wagonWidth+6),y+385,wagonWidth,42),name)) rewardCar=car;
                }
                GUI.enabled=true;
                GUI.backgroundColor=Color.white;
                if (!CanApplyReward(game.Offers[rewardChoice],rewardCar))
                    GUI.Label(new Rect(x+30,y+435,width-60,38),"Sélectionne un wagon compatible et pouvant recevoir cette amélioration.");
            }
            else if (chosen)
                GUI.Label(new Rect(x+30,y+370,width-60,40),"Cette amélioration s'applique à la locomotive.");
            GUI.enabled=chosen && CanApplyReward(game.Offers[rewardChoice],rewardCar);
            if (GUI.Button(new Rect(x+width/2-150,y+520,300,46),"CONFIRMER L'AMÉLIORATION"))
            {
                queuedReward=rewardChoice;
                queuedRewardCar=RewardNeedsWagon(game.Offers[rewardChoice]) ? rewardCar : 0;
            }
            GUI.enabled=true;
        }

        void OnGUI()
        {
            if (OptionsMenu.IsOpen) return;
            TacticalUI.Apply();
            if (saveFailed)
            {
                GUI.Box(new Rect(20,20,Screen.width-40,100),"Erreur de sauvegarde ou de reprise. Retourne au menu et conserve le fichier local.\n"+RunStore.Error);
                if (GUI.Button(new Rect(30,130,180,35),"Retour au menu")) SceneManager.LoadScene("Bootstrap");
                return;
            }
            if (game==null) return;
            if (showMap)
            {
                DrawMap();
                return;
            }
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale,Scale,1));
            if (game.PendingRewards>0 && game.State==Phase.Planification)
            {
                DrawRewards();
                return;
            }
            rewardChoice=-1;
            GUI.Box(new Rect(10,10,224,700), GUIContent.none);
            GUI.backgroundColor = Color.white;
            GUILayout.BeginArea(new Rect(23,20,198,684));
            hudScroll = GUILayout.BeginScrollView(hudScroll);
            GUILayout.Label("<b>TRAIN TO DEATH</b>");
            GUILayout.Label($"Tour {game.Turn}    /    {game.State}");
            GUILayout.Label($"Parcours   {game.Head-game.DepartureIndex} / {game.Track.Count-1-game.DepartureIndex}     •     {game.Enemies.Count} monstres");
            GUILayout.Space(6);
            if (TacticalUI.UnitRow("LOCOMOTIVE", game.Hp[0], game.MaximumHealth[0], 0, 0, locomotiveSelected, true, false))
            { selected=0; locomotiveSelected=true; Highlight(); }
            GUI.backgroundColor=Color.white;
            if (game.InitialNests>0)
                GUILayout.Label($"Objectif nids : {game.DestroyedNests}/{game.InitialNests} " +
                    (game.NestObjectiveComplete ? "✓" : $"+{settings.objectiveReward} biomasse"));
            if (game.HasSwitch)
                GUILayout.Label(game.RouteObjectiveComplete ? "Voie alternative : objectif atteint" :
                    $"Voie alternative : +{settings.objectiveReward} biomasse");
            if (game.HasSwitch)
                GUILayout.Label(game.SwitchLocked ? "Aiguillage verrouillé" :
                    game.AlternateSelected ? "Aiguillage : voie alternative" : "Aiguillage : voie initiale");
            if (hover.HasValue && game.Visible(hover.Value) && game.Nests.TryGetValue(hover.Value,out int nestHealth))
                GUILayout.Label($"Nid survolé : {nestHealth} PV");
            if (hover.HasValue && game.Visible(hover.Value) && game.Obstacles.TryGetValue(hover.Value,out int obstacleHealth))
                GUILayout.Label($"Os fissuré : {obstacleHealth} PV");
            if (hover.HasValue && game.Visible(hover.Value) && game.Corpses.TryGetValue(hover.Value,out var remains))
                GUILayout.Label($"Dépouilles : {remains.Count}");
            GUILayout.Label($"Niveau {game.Level}   XP {game.Experience}/{game.Level*5}");
            GUILayout.Label($"Biomasse {game.Biomass}");
            if (locomotiveSelected)
            {
                GUI.enabled = game.State==Phase.Planification && game.UltimateCharge>=5 && !game.UltimateUsed;
                if (GUILayout.Button($"Onde de choc · {game.UltimateCharge}/5"))
                {
                    if (game.UseUltimate()) Record("ultimate");
                    Sync(); Highlight();
                    if (!game.CanAct) EndTurn();
                }
            }
            GUI.enabled = game.State==Phase.Planification;
            for (int i=1; i<game.CarCount; i++)
            {
                bool gastric = game.IsGastric(i);
                string title = gastric ? $"GASTRIQUE {i}" : $"BALISTE {i}";
                if (TacticalUI.UnitRow(title, game.Hp[i], game.MaximumHealth[i], game.ActionPoints[i],
                    game.MaximumActions[i], selected==i, false, gastric) && game.Hp[i]>0)
                { selected=i; locomotiveSelected=false; skill=game.IsGastric(i) ? BallistaSkill.Crachat : BallistaSkill.Trait; Highlight(); }
            }
            GUI.backgroundColor = Color.white;
            GUI.enabled = selected!=0 && game.State==Phase.Planification;
            if (selected!=0)
            {
                GUI.enabled=game.PendingRewards==0 && game.Biomass>=game.WagonLevelCost(selected);
                if (GUILayout.Button($"Niveau wagon {game.WagonLevels[selected]} · {game.WagonLevelCost(selected)} biomasse"))
                    if (game.UpgradeWagon(selected)) Record("wagon",selected);
                GUI.enabled=game.State==Phase.Planification && game.PendingRewards==0;
                foreach (BallistaSkill option in System.Enum.GetValues(typeof(BallistaSkill)))
                {
                    if (!game.Supports(selected,option)) continue;
                    GUI.backgroundColor = skill==option ? TacticalUI.Selected : Color.white;
                    if (TacticalUI.SkillButton(option,game.Cost(option))) { skill=option; Highlight(); }
                }
                GUI.backgroundColor = Color.white;
            }
            if (GUILayout.Button("Désélectionner · clic droit")) Pass();
            GUI.enabled = game.State==Phase.Planification && game.PendingRewards==0;
            GUI.backgroundColor = new Color(1,.67f,.21f);
            if (GUILayout.Button("Terminer le tour  ·  Espace",GUILayout.Height(32))) EndTurn();
            GUI.enabled = true;
            GUI.backgroundColor = Color.white;
            if (GUILayout.Button("Carte · M")) ToggleMap();
            if (GUILayout.Button("Recentrer · C")) Recenter();
            if (managedRun)
            {
                GUI.enabled=game.State==Phase.Planification && !saveFailed;
                if (GUILayout.Button("Sauver et quitter")) SceneManager.LoadScene("Bootstrap");
                GUI.enabled=true;
            }
            else if (GUILayout.Button("Recommencer")) Restart();
            GUILayout.Label("Flèches · Q/E · Molette · C · M carte");
            GUILayout.Label(selected==0 ? "Sélectionne une baliste" : "Vise dans le disque bleu");
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            if (game.State==Phase.Victoire || game.State==Phase.Défaite)
                GUI.Box(new Rect(Screen.width/Scale/2-90,40,180,56),$"<size=26>{game.State}</size>");
        }
    }
}
