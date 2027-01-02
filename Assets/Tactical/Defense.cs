using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Tactical
{
    public partial class Defense : MonoBehaviour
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
            InitializeHud();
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
            Paint("Bone","E4BA96"); Paint("Bronze","A76A45"); Paint("Flesh","692A3B"); Paint("DeepFlesh","401C2A");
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
            creatureCells.Clear();
            presentingShot=false;
            if (hudRoot!=null) hudRoot.SetEnabled(true);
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
                integratedCar[i]=false;
                if (i>0)
                {
                    cars[i]=ImportedModel(game.IsGastric(i) ? "Gastrique" : "Baliste",2.9f,true);
                    integratedCar[i]=cars[i]!=null;
                }
                if (!integratedCar[i])
                {
                    cars[i] = Model(i==0 ? engine : wagon,board);
                    cars[i].localScale = new Vector3(1.32f,1.35f,2.05f);
                }
                else cars[i].gameObject.AddComponent<WagonMotion>();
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
                    if (integratedCar[i])
                    {
                        guns[i]=FindPart(cars[i],game.IsGastric(i) ? "Fleur" : "Tourelle");
                        if (!guns[i])
                        {
                            guns[i]=new GameObject("Pivot d'arme").transform;
                            guns[i].SetParent(cars[i],false);
                        }
                        gunOffset[i]=Quaternion.Inverse(cars[i].rotation)*guns[i].rotation;
                    }
                    else
                    {
                        guns[i] = Model(ballista,board);
                        guns[i].localScale = Vector3.one*1.4f;
                        if (game.IsGastric(i))
                            foreach (var part in guns[i].GetComponentsInChildren<MeshRenderer>())
                                part.sharedMaterial=paints["Acid"];
                    }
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
            SyncCreatures();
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
                var facing=target.HasValue ? Face(World(target.Value)-Centre(i)) : cars[i].rotation;
                guns[i].rotation = integratedCar[i] ? facing*gunOffset[i] : facing;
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
            RefreshHud();
            if (saveFailed || game==null) return;
            for (int i=0; i<game.CarCount; i++)
            {
                decks[i].SetPositionAndRotation(cars[i].position,cars[i].rotation);
                if (i>0)
                {
                    if (!integratedCar[i])
                    {
                        guns[i].position=cars[i].position;
                        if (game.State==Phase.Convoi) guns[i].rotation=cars[i].rotation;
                    }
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
            if (OptionsMenu.IsOpen || OptionsMenu.BlockedFrame==Time.frameCount || presentingShot) return;
            // Apply a confirmed reward before processing the next action.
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
                bool overHud=UiRuntime.PointerOverUI(hudRoot,pointer);
                if (!overHud)
                    cam.orthographicSize = Mathf.Clamp(cam.orthographicSize-Mathf.Sign(mouse.scroll.y.ReadValue()),4,26);
            }
            Follow();
            if (showMap || game.State!=Phase.Planification || game.PendingRewards>0) return;
            if (OptionsMenu.Pressed(k,4)) { EndTurn(); return; }
            if (mouse==null) return;
            Vector2 cursor = mouse.position.ReadValue();
            Hex? next = null;
            if (!UiRuntime.PointerOverUI(hudRoot,cursor))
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
                if (CanAim)
                {
                    var targets=game.ProjectileTargets(selected,hover.Value,skill);
                    if (targets.Length>0 && game.Fire(selected,hover.Value,skill))
                    {
                        Record("fire",selected,hover.Value.Q,hover.Value.R,(int)skill);
                        StartCoroutine(PlayShot(selected,targets,skill));
                        return;
                    }
                }
                if (i>0 && game.Hp[i]>0)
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
            if (saveFailed || presentingShot || game.State!=Phase.Planification || game.PendingRewards>0) return;
            selected = 0;
            hover = null;
            Highlight();
            StartCoroutine(Play());
        }

        IEnumerator Play()
        {
            foreach (var phase in game.Resolve())
            {
                if (phase==Phase.Monstres)
                {
                    yield return AnimateEnemies();
                    Sync(); Highlight();
                }
                else
                {
                    Sync();
                }
                if (phase==Phase.Convoi)
                {
                    Highlight();
                    var old = cars.Take(game.CarCount).Select(c=>c.rotation).ToArray();
                    for (int i=1;i<game.CarCount;i++) { var motion=cars[i].GetComponent<WagonMotion>(); if (motion) motion.moving=true; }
                    for (float t=0; t<1; t+=Time.deltaTime/.46f)
                    {
                        for (int i=0; i<game.CarCount; i++)
                        {
                            cars[i].position = Vector3.Lerp(Centre(i,-1),Centre(i),t);
                            cars[i].rotation = Quaternion.Slerp(old[i],Heading(i),t);
                        }
                        yield return null;
                    }
                    for (int i=0; i<game.CarCount; i++)
                    {
                        cars[i].SetPositionAndRotation(Centre(i),Heading(i));
                        var motion=cars[i].GetComponent<WagonMotion>(); if (motion) motion.moving=false;
                    }
                }
                else if (phase!=Phase.Monstres) yield return new WaitForSeconds(.16f);
            }
            Record("turn");
            if (managedRun && !saveFailed && (game.State==Phase.Victoire || game.State==Phase.Défaite))
                if (!RunStore.Finish(game)) saveFailed=true;
            Sync();
            Highlight();
        }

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

    }
}
