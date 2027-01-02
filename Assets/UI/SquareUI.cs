using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactical.Square
{
    public partial class SquareDefense
    {
        VisualElement squareHud;
        string squareSignature;
        void InitializeSquareHud()
        {
            squareHud=UiRuntime.Create(transform,"Hud");
            if (squareHud==null) return;
            UiRuntime.IgnoreBackground(squareHud, squareHud.Q("hud-root"));
            squareHud.Q<Button>("end-turn").clicked+=EndTurn;
            squareHud.Q<Button>("recenter").clicked+=()=>pan=Vector3.zero;
            squareHud.Q<Button>("quit").clicked+=Restart;
            UiRuntime.Show(squareHud.Q<Button>("map"),false);
            UiRuntime.Show(squareHud.Q<Button>("level"),false);
            UiRuntime.Show(squareHud.Q("reward-overlay"),false);
            UiRuntime.Show(squareHud.Q("map-overlay"),false);
            UiRuntime.Show(squareHud.Q("error-overlay"),false);
        }
        void RefreshSquareHud()
        {
            if (squareHud==null || game==null) return;
            var sig=new StringBuilder().Append(game.Turn).Append('|').Append(game.State).Append('|').Append(game.Head).Append('|').Append(game.Enemies.Count).Append('|').Append(selected);
            for (int i=0;i<3;i++) sig.Append('|').Append(game.Hp[i]).Append('|').Append(game.Aim[i]);
            if (sig.ToString()==squareSignature) return;
            squareSignature=sig.ToString();
            squareHud.Q<Label>("status").text=$"Tour {game.Turn} · {game.State} | Parcours {game.Head-Battle.StartIndex}/{game.Track.Count-1-Battle.StartIndex} | {game.Enemies.Count} ennemis";
            var units=squareHud.Q<ScrollView>("units"); units.Clear();
            for (int i=0;i<3;i++)
            {
                int car=i; var item=UiRuntime.Template("UnitRow"); var button=item.Q<Button>("row");
                item.Q<Label>("title").text=car==0 ? "LOCOMOTIVE" : $"BALISTE {car}";
                item.Q<Label>("hp").text=$"PV {game.Hp[car]}";
                item.Q<Label>("pa").text=car==0 ? "" : game.Aim[car].HasValue ? "TIR" : "PASSE";
                item.Q("icon").style.backgroundImage=new StyleBackground(UiRuntime.Art(car==0 ? "ivory_icon_engine" : "ivory_icon_ballista"));
                int max=car==0 ? settings.engine : settings.wagon;
                item.Q("health-fill").style.width=Length.Percent(max>0 ? Mathf.Clamp01((float)game.Hp[car]/max)*100 : 0);
                button.EnableInClassList("selected",selected==car && car>0);
                button.SetEnabled(car>0 && game.State==Phase.Planification && game.Hp[car]>0);
                button.clicked+=()=>{ selected=car; Highlight(); };
                units.Add(item);
            }
            squareHud.Q<Label>("skill-heading").text=selected>0 ? "BALISTE — ACTIONS" : "SÉLECTIONNE UNE BALISTE";
            var skills=squareHud.Q("skills"); skills.Clear();
            var action=UiRuntime.Template("Action"); var pass=action.Q<Button>("button");
            pass.text="Passer le tir · clic droit"; pass.SetEnabled(selected>0 && game.State==Phase.Planification); pass.clicked+=Pass;
            skills.Add(action);
            squareHud.Q<Button>("end-turn").SetEnabled(game.State==Phase.Planification);
            squareHud.Q<Button>("quit").text="Recommencer";
            squareHud.Q<Label>("result").text=game.State==Phase.Victoire || game.State==Phase.Défaite ? game.State.ToString() : "";
        }
    }
}
