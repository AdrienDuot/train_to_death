using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Tactical
{
    public partial class Defense
    {
        readonly List<Hex> creatureCells = new List<Hex>();
        readonly bool[] integratedCar = new bool[Battle.MaxWagons+1];
        readonly Quaternion[] gunOffset = new Quaternion[Battle.MaxWagons+1];
        bool presentingShot;

        static string ModelName(EnemyKind kind) => kind==EnemyKind.Coureur ? "Traqueur" :
            kind==EnemyKind.Cracheur ? "Cracheur" : kind==EnemyKind.Explosif ? "Cuirasse" : "Rampant";

        string PaintFor(string name)
        {
            string n=(name ?? "").ToLowerInvariant();
            if (n.Contains("acide") || n.Contains("corolle") || n.Contains("lamelle")) return "Acid";
            if (n.Contains("ivoire") || n.Contains("corne") || n.Contains("os") || n.Contains("crête")) return "Bone";
            if (n.Contains("ambra") || n.Contains("ambre") || n.Contains("braise") || n.Contains("incandescence") || n.Contains("lymphe")) return "Orange";
            if (n.Contains("bronze") || n.Contains("chapeau")) return "Bronze";
            if (n.Contains("fer")) return "Dark";
            if (n.Contains("bordeaux") || n.Contains("cuir") || n.Contains("chitine") || n.Contains("prune") || n.Contains("membrane")) return "Flesh";
            if (n.Contains("gencive") || n.Contains("gorge") || n.Contains("vésicule") || n.Contains("tendon")) return "DeepFlesh";
            return "Flesh";
        }

        // Imported assets are normalized to the board without altering their source meshes.
        Transform ImportedModel(string name, float size, bool alignLongAxis)
        {
            var prefab=Resources.Load<GameObject>("Art/Models/"+name);
            if (!prefab) { Debug.LogWarning("Modèle de combat introuvable : "+name); return null; }
            var root=new GameObject(name+" visuel").transform;
            root.SetParent(board,false);
            var instance=Instantiate(prefab,root,false).transform;
            var renderers=instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length==0) { Destroy(root.gameObject); return null; }
            foreach (var renderer in renderers)
            {
                var source=renderer.sharedMaterials;
                for (int i=0;i<source.Length;i++) source[i]=paints[PaintFor(source[i] ? source[i].name : "")];
                renderer.sharedMaterials=source;
            }
            Bounds BoundsOf()
            {
                var bounds=renderers[0].bounds;
                foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
                return bounds;
            }
            var bounds0=BoundsOf();
            if (alignLongAxis && bounds0.size.x>bounds0.size.z)
                instance.localRotation=Quaternion.Euler(0,90,0)*instance.localRotation;
            bounds0=BoundsOf();
            float extent=Mathf.Max(bounds0.size.x,bounds0.size.z);
            if (extent>0.001f) instance.localScale*=size/extent;
            var bounds=BoundsOf();
            var center=root.InverseTransformPoint(bounds.center);
            var bottom=root.InverseTransformPoint(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z));
            instance.localPosition-=new Vector3(center.x,bottom.y,center.z);
            return root;
        }

        Transform CreateCreature(Hex cell)
        {
            var kind=game.KindAt(cell);
            var root=ImportedModel(ModelName(kind),1.35f,false);
            if (!root) return Model(monster,board);
            root.gameObject.AddComponent<CreatureMotion>();
            return root;
        }

        static Transform FindPart(Transform root, string name)
        {
            return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.IndexOf(name,StringComparison.OrdinalIgnoreCase)>=0);
        }

        void SyncCreatures()
        {
            var old=new Dictionary<Hex,Transform>();
            for (int i=0;i<creatures.Count;i++) if (creatures[i]) old[creatureCells[i]]=creatures[i];
            var next=new List<Transform>();
            foreach (var cell in game.Enemies)
            {
                if (!old.TryGetValue(cell,out var visual)) visual=CreateCreature(cell);
                else old.Remove(cell);
                visual.position=World(cell);
                visual.gameObject.SetActive(game.Visible(cell));
                next.Add(visual);
            }
            foreach (var visual in old.Values) if (visual) Destroy(visual.gameObject);
            creatures.Clear(); creatures.AddRange(next);
            creatureCells.Clear(); creatureCells.AddRange(game.Enemies);
        }

        Transform Projectile(Vector3 start, bool acid)
        {
            var root=new GameObject(acid ? "Projectile acide" : "Carreau osseux").transform;
            root.SetParent(board,false); root.position=start;
            if (acid)
            {
                var drop=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(drop.GetComponent<Collider>());
                drop.transform.SetParent(root,false); drop.transform.localScale=Vector3.one*.32f;
                drop.GetComponent<Renderer>().sharedMaterial=paints["Acid"];
            }
            else
            {
                var shaft=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(shaft.GetComponent<Collider>());
                shaft.transform.SetParent(root,false); shaft.transform.localScale=new Vector3(.08f,.08f,.75f);
                shaft.GetComponent<Renderer>().sharedMaterial=paints["Bone"];
                var tip=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(tip.GetComponent<Collider>());
                tip.transform.SetParent(root,false); tip.transform.localPosition=Vector3.forward*.42f;
                tip.transform.localRotation=Quaternion.Euler(0,0,45); tip.transform.localScale=new Vector3(.18f,.18f,.22f);
                tip.GetComponent<Renderer>().sharedMaterial=paints["Bone"];
            }
            return root;
        }

        IEnumerator PlayShot(int car, Hex[] targets, BallistaSkill shotSkill)
        {
            presentingShot=true;
            if (hudRoot!=null) hudRoot.SetEnabled(false);
            bool acid=shotSkill==BallistaSkill.Crachat || shotSkill==BallistaSkill.Flaque;
            Vector3 start=Centre(car)+Vector3.up*1.3f;
            var projectiles=targets.Select(h=>Projectile(start,acid)).ToArray();
            float maxDistance=targets.Max(h=>Vector3.Distance(start,World(h)));
            Quaternion aim=guns[car] ? guns[car].rotation : Quaternion.identity;
            float duration=Mathf.Clamp(maxDistance*.055f,.24f,.85f);
            for (float elapsed=0;elapsed<duration;elapsed+=Time.deltaTime)
            {
                float t=elapsed/duration;
                if (guns[car]) guns[car].rotation=aim*Quaternion.Euler(-6f*Mathf.Sin(Mathf.PI*t),0,0);
                for (int i=0;i<projectiles.Length;i++)
                {
                    Vector3 end=World(targets[i])+Vector3.up*.6f;
                    Vector3 direction=end-start;
                    projectiles[i].position=Vector3.Lerp(start,end,t)+Vector3.up*(acid ? 1.4f*4*t*(1-t) : 0);
                    if (direction.sqrMagnitude>.001f) projectiles[i].rotation=Quaternion.LookRotation(direction);
                }
                yield return null;
            }
            foreach (var projectile in projectiles) if (projectile) Destroy(projectile.gameObject);
            if (guns[car]) guns[car].rotation=aim;
            if (acid || shotSkill==BallistaSkill.Explosif)
            {
                var impact=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(impact.GetComponent<Collider>()); impact.transform.SetParent(board,false);
                impact.transform.position=World(targets[0])+Vector3.up*.12f;
                impact.transform.localScale=new Vector3(.8f,.15f,.8f);
                impact.GetComponent<Renderer>().sharedMaterial=paints[acid ? "Acid" : "Orange"];
                Destroy(impact,.35f);
            }
            Sync(); Highlight();
            presentingShot=false;
            if (hudRoot!=null) hudRoot.SetEnabled(true);
            if (!game.CanAct) EndTurn();
        }

        IEnumerator AnimateEnemies()
        {
            var old=new Dictionary<Hex,Transform>();
            for (int i=0;i<creatures.Count;i++) if (creatures[i]) old[creatureCells[i]]=creatures[i];
            var actors=new List<(EnemyAction action,Transform visual)>();
            foreach (var action in game.LastEnemyActions)
                if (old.TryGetValue(action.Path[0],out var visual)) actors.Add((action,visual));
            var spit=new List<(Transform projectile,Vector3 start,Vector3 end)>();
            foreach (var actor in actors)
            {
                var motion=actor.visual.GetComponent<CreatureMotion>();
                if (motion) motion.moving=actor.action.Path.Length>1;
                if (actor.action.Attacked && actor.action.Kind==EnemyKind.Cracheur && actor.action.Target<cars.Length && cars[actor.action.Target])
                {
                    var start=actor.visual.position+Vector3.up*.7f;
                    var end=cars[actor.action.Target].position+Vector3.up*.7f;
                    spit.Add((Projectile(start,true),start,end));
                }
            }
            const float duration=.65f;
            for (float elapsed=0;elapsed<duration;elapsed+=Time.deltaTime)
            {
                float t=Mathf.Clamp01(elapsed/duration);
                foreach (var actor in actors)
                {
                    var path=actor.action.Path;
                    if (path.Length<2)
                    {
                        if (actor.action.Attacked && actor.action.Kind!=EnemyKind.Cracheur &&
                            actor.action.Target<cars.Length && cars[actor.action.Target])
                        {
                            Vector3 start=World(path[0]);
                            Vector3 direction=cars[actor.action.Target].position-start;
                            direction.y=0;
                            if (direction.sqrMagnitude>.001f)
                            {
                                actor.visual.rotation=Quaternion.LookRotation(direction);
                                actor.visual.position=start+direction.normalized*(.32f*Mathf.Sin(Mathf.PI*t));
                            }
                        }
                        continue;
                    }
                    float progress=t*(path.Length-1);
                    int index=Mathf.Min((int)progress,path.Length-2);
                    Vector3 from=World(path[index]), to=World(path[index+1]);
                    actor.visual.position=Vector3.Lerp(from,to,progress-index);
                    if ((to-from).sqrMagnitude>.001f) actor.visual.rotation=Quaternion.LookRotation(to-from);
                }
                foreach (var drop in spit)
                    drop.projectile.position=Vector3.Lerp(drop.start,drop.end,t)+Vector3.up*(1.2f*4*t*(1-t));
                yield return null;
            }
            foreach (var drop in spit) if (drop.projectile) Destroy(drop.projectile.gameObject);
            var moved=new Dictionary<Hex,Transform>(old);
            foreach (var actor in actors) moved.Remove(actor.action.Path[0]);
            foreach (var actor in actors)
            {
                var motion=actor.visual.GetComponent<CreatureMotion>(); if (motion) motion.moving=false;
                if (!actor.action.Removed) moved[actor.action.Path[actor.action.Path.Length-1]]=actor.visual;
                else Destroy(actor.visual.gameObject);
            }
            // Preserve identity across movement; SyncCreatures will remove acid casualties and add reinforcements.
            creatures.Clear(); creatureCells.Clear();
            foreach (var pair in moved) { creatureCells.Add(pair.Key); creatures.Add(pair.Value); }
        }
    }
}
