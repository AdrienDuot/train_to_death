using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Tactical
{
    public class Bootstrap : MonoBehaviour
    {
        bool confirmNew;
        VisualElement root;
        void Awake()
        {
            if (!GetComponent<OptionsMenu>()) gameObject.AddComponent<OptionsMenu>();
            root=UiRuntime.Create(transform,"Main");
            if (root==null) return;
            root.Q<Button>("options").clicked+=()=>GetComponent<OptionsMenu>().Toggle();
            root.Q<Button>("continue").clicked+=()=>SceneManager.LoadScene("Prototype_01");
            root.Q<Button>("new").clicked+=()=>{ confirmNew=true; Refresh(); };
            root.Q<Button>("cancel").clicked+=()=>{ confirmNew=false; Refresh(); };
            root.Q<Button>("confirm").clicked+=()=>
            {
                var rules=new Rules {enableSwitch=true,enableFog=true,visionRange=6,
                    variedEnemies=true,variableEnemyHealth=true,nestCount=2,obstacleCount=8};
                if (RunStore.Start(rules)) SceneManager.LoadScene("Prototype_01");
                else Refresh();
            };
            root.Q<Button>("hull").clicked+=()=>{ RunStore.Unlock(true); Refresh(); };
            root.Q<Button>("gastric").clicked+=()=>{ RunStore.Unlock(false); Refresh(); };
            Refresh();
        }
        void Refresh()
        {
            if (root==null) return;
            bool loaded=RunStore.Load();
            root.Q<Label>("error").text=loaded ? RunStore.Error : "Impossible de lire la sauvegarde : "+RunStore.Error;
            if (!loaded)
            {
                foreach (string id in new[]{"continue","new","confirm","cancel","hull","gastric"}) root.Q<Button>(id).SetEnabled(false);
                return;
            }
            root.Q<Label>("dna").text=$"ADN permanent : {RunStore.Data.dna}";
            UiRuntime.Show(root.Q<Button>("continue"),RunStore.Data.run!=null);
            UiRuntime.Show(root.Q<Button>("new"),!confirmNew);
            UiRuntime.Show(root.Q("confirm-area"),confirmNew);
            root.Q<Label>("confirm-label").text=RunStore.Data.run!=null ? "La partie en cours sera remplacée." : "Commencer une nouvelle partie ?";
            var hull=root.Q<Button>("hull");
            hull.text=RunStore.Data.hullUnlocked ? "Coque renforcée acquise" : "Coque renforcée : 5 ADN";
            hull.SetEnabled(!RunStore.Data.hullUnlocked && RunStore.Data.dna>=5);
            var gastric=root.Q<Button>("gastric");
            gastric.text=RunStore.Data.gastricUnlocked ? "Chambre gastrique acquise" : "Chambre gastrique : 8 ADN";
            gastric.SetEnabled(!RunStore.Data.gastricUnlocked && RunStore.Data.dna>=8);
        }
    }
}
