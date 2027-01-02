using System;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Tactical
{
    public partial class Defense
    {
        VisualElement hudRoot;
        string uiSignature;

        void InitializeHud()
        {
            hudRoot=UiRuntime.Create(transform,"Hud");
            if (hudRoot==null) return;
            UiRuntime.IgnoreBackground(hudRoot, hudRoot.Q("hud-root"));
            hudRoot.Q<Button>("map").clicked+=ToggleMap;
            hudRoot.Q<Button>("map-close").clicked+=ToggleMap;
            hudRoot.Q<Button>("recenter").clicked+=Recenter;
            hudRoot.Q<Button>("quit").clicked+=()=> { if (managedRun) SceneManager.LoadScene("Bootstrap"); else Restart(); };
            hudRoot.Q<Button>("error-back").clicked+=()=>SceneManager.LoadScene("Bootstrap");
            hudRoot.Q<Button>("end-turn").clicked+=EndTurn;
            hudRoot.Q<Button>("level").clicked+=()=> {
                if (selected>0 && game.UpgradeWagon(selected)) Record("wagon",selected);
            };
            hudRoot.Q<Button>("reward-confirm").clicked+=()=> {
                if (rewardChoice<0 || rewardChoice>=game.Offers.Count || !CanApplyReward(game.Offers[rewardChoice],rewardCar)) return;
                queuedReward=rewardChoice;
                queuedRewardCar=RewardNeedsWagon(game.Offers[rewardChoice]) ? rewardCar : 0;
            };
        }

        void RefreshHud()
        {
            if (hudRoot==null || presentingShot) return;
            var enemyInfo=hudRoot.Q<Label>("enemy-info");
            if (game!=null)
            {
                string target=hover.HasValue && game.Visible(hover.Value) && game.Enemies.Contains(hover.Value)
                    ? $"{game.KindAt(hover.Value)} : {game.EnemyHealth(hover.Value)}/{game.EnemyMaxHealth(hover.Value)} PV" : "";
                string damage=game.LastShotDamage>0 ? $"Puissance du dernier tir : {game.LastShotDamage}" : "";
                enemyInfo.text=target.Length>0 && damage.Length>0 ? target+"  ·  "+damage : target+damage;
                UiRuntime.Show(enemyInfo,enemyInfo.text.Length>0);
            }
            else UiRuntime.Show(enemyInfo,false);
            var sig=new StringBuilder();
            sig.Append(saveFailed).Append('|').Append(showMap).Append('|').Append(selected).Append('|')
                .Append(locomotiveSelected).Append('|').Append(skill).Append('|').Append(rewardChoice).Append('|').Append(rewardCar);
            if (game!=null)
            {
                sig.Append('|').Append(game.Turn).Append('|').Append(game.State).Append('|').Append(game.Head)
                    .Append('|').Append(game.Enemies.Count).Append('|').Append(game.Level).Append('|').Append(game.Experience)
                    .Append('|').Append(game.Biomass).Append('|').Append(game.PendingRewards).Append('|').Append(game.DestroyedNests)
                    .Append('|').Append(game.AlternateSelected).Append('|').Append(game.SwitchLocked).Append('|').Append(game.UltimateCharge);
                for (int i=0;i<game.CarCount;i++) sig.Append('|').Append(game.Hp[i]).Append('/').Append(game.MaximumHealth[i])
                    .Append('/').Append(game.ActionPoints[i]).Append('/').Append(game.MaximumActions[i]).Append('/').Append(game.WagonLevels[i]);
                foreach (var offer in game.Offers) sig.Append('|').Append(offer);
            }
            string next=sig.ToString();
            if (next==uiSignature) return;
            uiSignature=next;
            DrawHud();
        }

        void DrawHud()
        {
            bool ready=game!=null && !saveFailed;
            bool rewards=ready && game.State==Phase.Planification && game.PendingRewards>0;
            UiRuntime.Show(hudRoot.Q("error-overlay"),saveFailed);
            if (saveFailed) hudRoot.Q<Label>("error-message").text="Erreur de sauvegarde ou de reprise : "+RunStore.Error;
            UiRuntime.Show(hudRoot.Q("top"),ready && !showMap && !rewards);
            UiRuntime.Show(hudRoot.Q(className:"tools"),ready && !showMap && !rewards);
            UiRuntime.Show(hudRoot.Q(className:"hud-bottom"),ready && !showMap && !rewards);
            UiRuntime.Show(hudRoot.Q("map-overlay"),ready && showMap && !rewards);
            UiRuntime.Show(hudRoot.Q("reward-overlay"),rewards);
            if (!ready) return;
            hudRoot.Q<Label>("result").text=game.State==Phase.Victoire || game.State==Phase.Défaite ? game.State.ToString() : "";
            hudRoot.Q<Label>("status").text=$"Tour {game.Turn} · {game.State}  |  Parcours {game.Head-game.DepartureIndex}/{game.Track.Count-1-game.DepartureIndex}  |  {game.Enemies.Count} ennemis\nNiveau {game.Level} · XP {game.Experience}/{game.Level*5} · Biomasse {game.Biomass}"+
                (game.InitialNests>0 ? $"  |  Nids {game.DestroyedNests}/{game.InitialNests}" : "")+
                (game.HasSwitch ? (game.SwitchLocked ? "  |  Aiguillage verrouillé" : game.AlternateSelected ? "  |  Voie alternative" : "  |  Voie initiale") : "");
            var units=hudRoot.Q<ScrollView>("units"); units.Clear();
            for (int i=0;i<game.CarCount;i++)
            {
                int car=i;
                var item=UiRuntime.Template("UnitRow");
                var button=item.Q<Button>("row");
                bool isEngine=car==0, gastric=!isEngine && game.IsGastric(car);
                button.EnableInClassList("selected",isEngine ? locomotiveSelected : selected==car);
                button.SetEnabled(isEngine || game.State==Phase.Planification && game.Hp[car]>0);
                button.clicked+=()=> {
                    selected=car; locomotiveSelected=car==0;
                    if (car>0) skill=game.IsGastric(car) ? BallistaSkill.Crachat : BallistaSkill.Trait;
                    Highlight();
                };
                UiRuntime.SetArt(item.Q<VisualElement>("icon"),isEngine ? "ivory_icon_engine" : gastric ? "ivory_icon_gastric" : "ivory_icon_ballista");
                item.Q<Label>("title").text=isEngine ? "LOCOMOTIVE" : gastric ? $"GASTRIQUE {car}" : $"BALISTE {car}";
                item.Q<Label>("hp").text=$"PV  {game.Hp[car]}/{game.MaximumHealth[car]}";
                item.Q("health-fill").style.width=Length.Percent(game.MaximumHealth[car]>0 ? Mathf.Clamp01((float)game.Hp[car]/game.MaximumHealth[car])*100 : 0);
                item.Q<Label>("pa").text=isEngine ? "" : $"PA {game.ActionPoints[car]}/{game.MaximumActions[car]}\n"+new string('◆',Mathf.Min(game.ActionPoints[car],5))+new string('◇',Mathf.Min(Mathf.Max(0,game.MaximumActions[car]-game.ActionPoints[car]),5));
                units.Add(item);
            }
            var skills=hudRoot.Q("skills"); skills.Clear();
            hudRoot.Q<Label>("skill-heading").text=locomotiveSelected ? "LOCOMOTIVE — COMPÉTENCES" : selected>0 ? $"WAGON {selected} — COMPÉTENCES (PA {game.ActionPoints[selected]})" : "SÉLECTIONNE UN WAGON";
            if (locomotiveSelected)
            {
                var item=UiRuntime.Template("Skill"); var button=item.Q<Button>("button");
                item.Q<Label>("title").text=$"ONDE DE CHOC {game.UltimateCharge}/5";
                UiRuntime.SetArt(item.Q("icon"),"ivory_reward_explosion");
                button.SetEnabled(game.State==Phase.Planification && game.UltimateCharge>=5 && !game.UltimateUsed);
                button.clicked+=()=> { if (game.UseUltimate()) Record("ultimate"); Sync(); Highlight(); if (!game.CanAct) EndTurn(); };
                skills.Add(item);
            }
            else if (selected>0)
            {
                foreach (BallistaSkill option in Enum.GetValues(typeof(BallistaSkill)))
                {
                    if (!game.Supports(selected,option)) continue;
                    var chosen=option; var item=UiRuntime.Template("Skill"); var button=item.Q<Button>("button");
                    string icon=option==BallistaSkill.Trait ? "arrow" : option==BallistaSkill.Triple ? "triple" : option==BallistaSkill.Explosif ? "explosion" : option==BallistaSkill.Crachat ? "acid" : "puddle";
                    UiRuntime.SetArt(item.Q("icon"),"ivory_reward_"+icon);
                    item.Q<Label>("title").text=$"{option} · {game.Cost(option)} PA";
                    button.EnableInClassList("selected",skill==option);
                    button.SetEnabled(game.State==Phase.Planification);
                    button.clicked+=()=> { skill=chosen; Highlight(); };
                    skills.Add(item);
                }
            }
            var level=hudRoot.Q<Button>("level");
            UiRuntime.Show(level,selected>0);
            if (selected>0) { level.text=$"Niveau {game.WagonLevels[selected]} · {game.WagonLevelCost(selected)} biomasse"; level.SetEnabled(game.State==Phase.Planification && game.Biomass>=game.WagonLevelCost(selected)); }
            hudRoot.Q<Button>("end-turn").SetEnabled(game.State==Phase.Planification && !rewards);
            hudRoot.Q<Button>("quit").text=managedRun ? "Sauver et quitter" : "Recommencer";
            hudRoot.Q<Button>("quit").SetEnabled(game.State==Phase.Planification && !saveFailed);
            if (rewards) DrawRewardsUI();
            if (showMap && !rewards) DrawMapUI();
        }

        static string IconFor(Upgrade upgrade) => upgrade==Upgrade.Triple ? "triple" : upgrade==Upgrade.Explosif ? "explosion" :
            upgrade==Upgrade.Flaque ? "puddle" : upgrade==Upgrade.WagonActions ? "tendons" :
            upgrade==Upgrade.Repair || upgrade==Upgrade.WagonRepair ? "repair" : upgrade==Upgrade.Vitality ? "heart" : "shield";

        void DrawRewardsUI()
        {
            var cards=hudRoot.Q("cards"); cards.Clear();
            for (int i=0;i<game.Offers.Count;i++)
            {
                int choice=i; var offer=game.Offers[i];
                var item=UiRuntime.Template("RewardCard"); var button=item.Q<Button>("button");
                button.EnableInClassList("selected",rewardChoice==i);
                UiRuntime.SetArt(item.Q("icon"),"ivory_reward_"+IconFor(offer));
                item.Q<Label>("title").text=RewardTitle(offer); item.Q<Label>("detail").text=RewardDetail(offer);
                button.clicked+=()=> { rewardChoice=choice; rewardCar=selected>0 && selected<game.CarCount ? selected : 0; };
                cards.Add(item);
            }
            bool chosen=rewardChoice>=0 && rewardChoice<game.Offers.Count;
            var wagons=hudRoot.Q("reward-wagons"); wagons.Clear();
            string instruction="Sélectionne une amélioration.";
            if (chosen && RewardNeedsWagon(game.Offers[rewardChoice]))
            {
                instruction="Choisis un wagon compatible :";
                for (int i=1;i<game.CarCount;i++)
                {
                    int car=i; var item=UiRuntime.Template("Action"); var button=item.Q<Button>("button");
                    button.text=(game.IsGastric(car) ? "Gastrique " : "Baliste ")+car;
                    button.SetEnabled(CanApplyReward(game.Offers[rewardChoice],car));
                    button.EnableInClassList("selected",rewardCar==car);
                    button.clicked+=()=>rewardCar=car;
                    wagons.Add(item);
                }
            }
            else if (chosen) instruction="Cette amélioration s'applique à la locomotive.";
            hudRoot.Q<Label>("reward-instruction").text=instruction;
            hudRoot.Q<Button>("reward-confirm").SetEnabled(chosen && CanApplyReward(game.Offers[rewardChoice],rewardCar));
        }

        void DrawMapUI()
        {
            var area=hudRoot.Q("map-area"); area.Clear();
            foreach (Hex h in tiles.Keys)
            {
                Color color=Color.clear;
                if (game.Explored(h)) color=new Color(.18f,.22f,.25f);
                if (game.IsRail(h)) color=new Color(.65f,.69f,.71f);
                if (game.Nests.ContainsKey(h) && game.Explored(h)) color=new Color(.7f,.25f,.85f);
                if (game.HasSwitch && h.Equals(game.AlternateBranch)) color=game.RouteObjectiveComplete ? Color.green : new Color(1f,.65f,.1f);
                if (game.HasSwitch && !game.SwitchLocked && h.Equals(game.BranchStart)) color=Color.yellow;
                for (int i=0;i<game.CarCount;i++) if (h.Equals(game.Car(i)) || h.Equals(game.Rear(i))) color=i==0 ? Color.red : Color.cyan;
                if (color.a==0) continue;
                var item=UiRuntime.Template("MapCell");
                item.style.position=Position.Absolute; item.style.left=0; item.style.top=0;
                item.style.width=Length.Percent(100); item.style.height=Length.Percent(100);
                item.pickingMode=PickingMode.Ignore;
                var cell=item.Q("cell"); cell.pickingMode=PickingMode.Ignore;
                cell.style.left=Length.Percent(100f*h.Q/settings.width);
                cell.style.top=Length.Percent(100f*(settings.height-1-h.Row)/settings.height);
                cell.style.width=Length.Percent(90f/settings.width);
                cell.style.height=Length.Percent(90f/settings.height);
                cell.style.backgroundColor=color;
                area.Add(cell);
            }
        }
    }
}
