using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tactical
{
    public class Bootstrap : MonoBehaviour
    {
        bool confirmNew;
        void Awake() { if (!GetComponent<OptionsMenu>()) gameObject.AddComponent<OptionsMenu>(); }
        void OnGUI()
        {
            if (OptionsMenu.IsOpen) return;
            TacticalUI.Apply();
            float scale=Mathf.Min(Screen.width/800f,Screen.height/600f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            GUI.Box(new Rect(140,70,520,460),"TRAIN TO DEATH");
            GUILayout.BeginArea(new Rect(175,110,450,400));
            if (!RunStore.Load())
            {
                GUILayout.Label("Impossible de lire la sauvegarde : "+RunStore.Error);
                GUILayout.EndArea();
                return;
            }
            GUILayout.Label($"ADN permanent : {RunStore.Data.dna}");
            if (GUILayout.Button("Options · Échap")) GetComponent<OptionsMenu>().Toggle();
            if (RunStore.Data.run!=null && GUILayout.Button("Continuer la partie",GUILayout.Height(40)))
                SceneManager.LoadScene("Prototype_01");
            if (!confirmNew && GUILayout.Button("Nouvelle partie",GUILayout.Height(40)))
                confirmNew=true;
            if (confirmNew)
            {
                GUILayout.Label(RunStore.Data.run!=null ? "La partie en cours sera remplacée." : "Commencer une nouvelle partie ?");
                if (GUILayout.Button("Confirmer"))
                {
                    var rules=new Rules {enableSwitch=true,enableFog=true,visionRange=6,
                        variedEnemies=true,nestCount=2,obstacleCount=8};
                    if (RunStore.Start(rules)) SceneManager.LoadScene("Prototype_01");
                }
                if (GUILayout.Button("Annuler")) confirmNew=false;
            }
            GUILayout.Space(10);
            GUI.enabled=!RunStore.Data.hullUnlocked && RunStore.Data.dna>=5;
            if (GUILayout.Button(RunStore.Data.hullUnlocked ? "Coque renforcée acquise" : "Coque renforcée : 5 ADN"))
                RunStore.Unlock(true);
            GUI.enabled=!RunStore.Data.gastricUnlocked && RunStore.Data.dna>=8;
            if (GUILayout.Button(RunStore.Data.gastricUnlocked ? "Chambre gastrique acquise" : "Chambre gastrique : 8 ADN"))
                RunStore.Unlock(false);
            GUI.enabled=true;
            if (!string.IsNullOrEmpty(RunStore.Error)) GUILayout.Label("Sauvegarde : "+RunStore.Error);
            GUILayout.EndArea();
        }
    }
}
