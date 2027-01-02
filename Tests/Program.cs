using System;
using System.Linq;
using Tactical;
using static Tactical.Phase;

void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    Console.WriteLine("OK " + name);
}
void ResolveRewards(Battle battle)
{
    while (battle.PendingRewards>0 && battle.State==Planification)
        {
            bool chosen=false;
            for (int offer=0;offer<battle.Offers.Count && !chosen;offer++)
                for (int car=0;car<battle.CarCount && !chosen;car++)
                    chosen=battle.ChooseUpgrade(offer,car);
            if (!chosen) throw new Exception("reward");
        }
}
void CompleteTurn(Battle battle)
{
    ResolveRewards(battle);
    battle.Resolve().ToList();
    ResolveRewards(battle);
}
Battle Empty() => new Battle(new Rules { allSkillsForTesting=true, initial=0, wave=0 });
var b = Empty();
var center = Hex.Cell(7,10);
var axes = Enumerable.Range(0,6);
Check(axes.Select(d=>center.Step(d)).Distinct().Count()==6 &&
    axes.All(d=>center.Step(d).Distance(center)==1 && center.Step(d).Step((d+3)%6).Equals(center)), "neighbors");
Check(b.Track.All(b.Inside) && b.Track.Distinct().Count()==b.Track.Count, "route");
for (int i=0;i<8;i++) CompleteTurn(b);
Check(axes.All(d=>b.Ray(1,b.Car(1).Step(d,2)).Last().Equals(b.Car(1).Step(d,2))),"axes");
Check(!b.Fire(1,b.Car(1).Step(0,8)) && b.Fire(1,b.Car(1).Step(1)) && b.Fire(1,b.Car(1).Step(2)) && !b.Fire(1,b.Car(1)),"action points");
var paths=0;
var route=Empty();
while (route.State==Planification)
{
    for (int car=1;car<=2;car++)
    {
        double oq=(route.Car(car).Q+route.Rear(car).Q)*.5, orr=(route.Car(car).R+route.Rear(car).R)*.5;
        for(int x=0;x<15;x++)
        for(int y=0;y<25;y++)
        {
            var h=Hex.Cell(x,y);
            double dx=1.5*(x-oq), dz=Math.Sqrt(3)*(h.R-orr+.5*(x-oq));
            bool valid=dx*dx+dz*dz<=147.000001;
            if (route.InRange(car,h)!=valid) throw new Exception("disk");
            if (!valid) continue;
            var path=route.Ray(car,h).ToArray();
            if (route.At(path.First())!=car || !path.Last().Equals(h)) throw new Exception("endpoints");
            // Sample nearest centres in world space, retaining ties along shared edges.
            var sampled=new System.Collections.Generic.HashSet<Hex>();
            for(int k=0;k<256;k++)
            {
                double t=(k+.5)/256;
                int q=(int)Math.Floor(oq+t*(h.Q-oq)), r=(int)Math.Floor(orr+t*(h.R-orr));
                double best=double.MaxValue;
                var nearest=new System.Collections.Generic.List<Hex>();
                for(int u=q;u<=q+1;u++)
                for(int v=r;v<=r+1;v++)
                {
                    double dist=Math.Pow(dx*t-1.5*(u-oq),2)+Math.Pow(dz*t-Math.Sqrt(3)*(v-orr+.5*(u-oq)),2);
                    if(dist<best-1e-9) { best=dist; nearest.Clear(); }
                    if(Math.Abs(dist-best)<1e-9) nearest.Add(new Hex(u,v));
                }
                sampled.UnionWith(nearest.Where(route.Inside));
            }
            if(!sampled.SetEquals(path)) throw new Exception("trajectory");
            paths++;
        }
    }
    CompleteTurn(route);
}
Console.WriteLine($"Hex: {paths} trajectories OK");
var phases = b.Resolve().GetEnumerator();
phases.MoveNext();
Check(!b.Fire(1,b.Car(1)) && !b.Resolve().Any(),"lock");
while (phases.MoveNext()) {}
Check(b.ActionPoints[1]==2,"recharge");
b=Empty();
Check(b.Ray(2,b.Car(2).Step(0,6)).Count()==7 && !b.Ray(1,b.Car(1).Step(0,8)).Any(),"train and range");
var near=b.Car(1).Step(1,2).Step(0);
var far=b.Car(1).Step(1,4).Step(0,2);
var beyond=far.Step(1);
b.Enemies.AddRange(new[]{near,far,beyond});
b.Fire(1,far);
var firing=b.Resolve().GetEnumerator();
while (firing.MoveNext() && firing.Current!=Convoi) {}
Check(b.Shot.Last().Equals(far) && b.Enemies.SequenceEqual(new[]{beyond}),"off-axis piercing stops at target");
b=Empty();
b.Enemies.Add(b.Track[8]);
CompleteTurn(b);
Check(b.Hp[0]==23 && b.Head==8 && b.Enemies.Count==0,"collision");
for (int car=0;car<3;car++)
{
    b=Empty();
    var enemy=b.Track[8-2*car].Step(2);
    b.Enemies.Add(enemy);
    int before=b.Hp[car];
    CompleteTurn(b);
    Check(b.Hp[car]==before-1,"attack "+car);
}
b=Empty();
b.Hp[1]=b.Hp[2]=0;
Check(!b.Fire(1,near) && !b.Fire(2,near),"wrecks");
while (b.State==Planification)
{
    var cells = Enumerable.Range(0,3).SelectMany(i=>new[]{b.Car(i),b.Rear(i)}).ToArray();
    if (cells.Distinct().Count()!=6 || cells.Any(h=>!b.Inside(h)||b.At(h)<0)) throw new Exception("footprint");
    int head=b.Head;
    CompleteTurn(b);
    if (b.Head!=head+1 || b.Car(1).Distance(b.Car(0))!=2 || b.Car(2).Distance(b.Car(1))!=2)
        throw new Exception("convoy");
}
Check(b.State==Victoire && !b.Resolve().Any(),"turns, bends, victory");
b=Empty();
b.Hp[0]=1;
b.Enemies.Add(b.Track[8]);
CompleteTurn(b);
Check(b.State==Défaite && b.Head==7,"defeat");
b=Empty();
var distant=b.Track[8].Step(1,3);
b.Enemies.Add(distant);
CompleteTurn(b);
Check(b.Enemies.Single().Distance(b.Car(0))==2 && b.Hp.Sum()==44,"move without attack");
b=new Battle(new Rules { allSkillsForTesting=true,initial=0});
CompleteTurn(b);
CompleteTurn(b);
Check(b.Enemies.Count==5 && b.Enemies.Any(b.Track.Contains) && b.Enemies.All(h=> Enumerable.Range(0,3).All(i=>b.Gap(i,h)>=3)), "reinforcements");
Check(new Battle(new Rules { allSkillsForTesting=true }).Enemies.SequenceEqual(new Battle(new Rules { allSkillsForTesting=true }).Enemies),"reproducibility");
b=Empty();
b.Enemies.Add(b.Track[8]);
b.Fire(1,b.Track[8]);
CompleteTurn(b);
Check(b.Shot.Last().Equals(b.Track[8]) && b.Hp[0]==24 && b.Enemies.Count==0,"over engine");
b=Empty();
b.Enemies.AddRange(new[]{b.Track[8],b.Track[8].Step(1),b.Track[8].Step(5)});
CompleteTurn(b);
Check(b.Enemies.Count==2 && !b.Enemies.Contains(b.Track[8]),"only front cell crushed");
int wins=0;
for (int seed=0;seed<50;seed++)
{
    b=new Battle(new Rules { allSkillsForTesting=true,seed=seed});
    while (b.State==Planification)
    {
        for (int i=1;i<=2;i++)
            foreach (var h in b.Enemies.OrderByDescending(h=>h.Row))
                if (b.Fire(i,h)) break;
        ResolveRewards(b);
        foreach (var phase in b.Resolve())
            if (b.Enemies.Distinct().Count()!=b.Enemies.Count || b.Enemies.Any(h=>!b.Inside(h)||b.At(h)>=0))
                throw new Exception("overlap "+seed);
    }
    ResolveRewards(b);
    if (b.State==Victoire) wins++;
    var idle=new Battle(new Rules { allSkillsForTesting=true,seed=seed});
    while (idle.State==Planification) CompleteTurn(idle);
    if (seed==new Rules { allSkillsForTesting=true }.seed) Check(idle.State==Défaite && b.State==Victoire,"default scenario with and without shooting");
}
Console.WriteLine("50 simulations, no overlaps, wins: "+wins);
b=new Battle(new Rules { allSkillsForTesting=true });
Check(b.Head==7 && b.Turn==1 && b.State==Planification && b.Hp.Sum()==44 &&
    b.ActionPoints.Skip(1).All(d=>d==2) && b.Enemies.Count==12,"fresh game");

SquareTests.Run();

var full = new Battle(new Rules { allSkillsForTesting=true, startingWagons=5, initial=0, wave=0 });
while (full.State==Planification)
{
    var occupied=Enumerable.Range(0,full.CarCount)
        .SelectMany(i=>new[]{full.Car(i),full.Rear(i)}).ToArray();
    if (full.CarCount!=6 || occupied.Distinct().Count()!=12 ||
        occupied.Any(h=>!full.Inside(h)))
        throw new Exception("five-wagon occupancy");
    CompleteTurn(full);
}
Check(full.State==Victoire,"five wagons through all bends");

foreach (int broken in new[]{3,1})
{
    var convoy=new Battle(new Rules { allSkillsForTesting=true, startingWagons=5, initial=0, wave=0 });
    for (int i=broken;i<convoy.CarCount;i++)
        if (!convoy.Fire(i,convoy.Car(i),convoy.IsGastric(i) ? BallistaSkill.Crachat : BallistaSkill.Trait)) throw new Exception("prepare wagon shot");
    convoy.Hp[broken]=1;
    var next=convoy.Track[convoy.Index(broken)+1];
    convoy.Enemies.Add(next.Step(2));
    CompleteTurn(convoy);
    Check(convoy.CarCount==broken && convoy.Hp.Skip(broken).All(hp=>hp==0) &&
        !convoy.Fire(broken,next) && convoy.At(next)==-1,"cascade at wagon "+broken);
    convoy.Enemies.Clear();
    while (convoy.State==Planification) CompleteTurn(convoy);
    Check(convoy.State==Victoire,"continues after cascade at wagon "+broken);
}

var actions = new Battle(new Rules { allSkillsForTesting=true, initial=0, wave=0 });
var victim = actions.Car(1).Step(1,2);
actions.Enemies.Add(victim);
Check(actions.Fire(1,victim) && !actions.Enemies.Contains(victim) &&
    actions.ActionPoints[1]==1 && actions.ActionPoints[2]==2, "immediate independent shot");
Check(actions.Fire(1,victim) && !actions.Fire(1,victim) && actions.CanAct,
    "exhaustion does not block other wagon");
Check(actions.Fire(2,actions.Car(2),BallistaSkill.Crachat) && actions.Fire(2,actions.Car(2),BallistaSkill.Crachat) &&
    !actions.CanAct, "all wagons exhausted");
var headBeforeActions=actions.Head;
CompleteTurn(actions);
Check(actions.Head==headBeforeActions+1 && actions.ActionPoints[1]==2 &&
    actions.ActionPoints[2]==2 && actions.CanAct, "turn reset");
var abilities = new Battle(new Rules { allSkillsForTesting=true,initial=0,wave=0});
var blast = abilities.Car(1).Step(1,3);
var area = abilities.Affected(1,blast,BallistaSkill.Explosif).ToArray();
Check(area.Length==7 && area.Contains(blast), "explosion preview");
abilities.Enemies.AddRange(new[]{blast,blast.Step(0),blast.Step(1,2)});
Check(abilities.Fire(1,blast,BallistaSkill.Explosif) && abilities.Enemies.Count==1 &&
    abilities.ActionPoints[1]==0, "explosion cost and damage");
var triple = abilities.Car(2).Step(1,3);
Check(abilities.CanTarget(1,triple,BallistaSkill.Triple) &&
    !abilities.CanTarget(1,abilities.Car(1).Step(1,6),BallistaSkill.Triple),
    "triple range");
var fan=abilities.Affected(1,triple,BallistaSkill.Triple).ToArray();
Check(fan.Contains(triple) && fan.Length>abilities.Ray(1,triple).Count() &&
    !abilities.Fire(1,triple,BallistaSkill.Triple) && abilities.ActionPoints[1]==0,
    "triple preview and cost");
var gastric = new Battle(new Rules { allSkillsForTesting=true,initial=0,wave=0});
var pool = gastric.Car(2).Step(1,3);
Check(!gastric.Fire(2,pool,BallistaSkill.Triple) &&
    gastric.Fire(2,pool,BallistaSkill.Flaque) && gastric.Acid.Count==7,
    "gastric skill and pool");
gastric.Enemies.Add(pool);
CompleteTurn(gastric);
Check(!gastric.Enemies.Contains(pool) && gastric.Acid.Count==7 &&
    gastric.Experience==1, "pool damage and experience");
CompleteTurn(gastric);
Check(gastric.Acid.Count==0, "pool expires");
var ultimate = new Battle(new Rules { allSkillsForTesting=true,initial=0,wave=0});
Check(!ultimate.UseUltimate(),"ultimate requires charge");
for (int i=0;i<5;i++)
{
    ultimate.Enemies.Add(ultimate.Track[ultimate.Head+1]);
    CompleteTurn(ultimate);
}
Check(ultimate.UltimateCharge==5 && ultimate.CanAct,"ultimate charged by damage");
ultimate.Enemies.Add(ultimate.Car(0).Step(1,2));
Check(ultimate.UseUltimate() && ultimate.Enemies.Count==0 &&
    !ultimate.UseUltimate(),"ultimate consumes charge");
var progression = new Battle(new Rules { allSkillsForTesting=true, initial=0, wave=0 });
foreach (var cell in progression.Affected(2,progression.Car(2).Step(1,3),BallistaSkill.Crachat).Take(5))
    progression.Enemies.Add(cell);
Check(progression.Fire(2,progression.Car(2).Step(1,3),BallistaSkill.Crachat) &&
    progression.Level==2 && progression.PendingRewards==1 && progression.Offers.Count==3,
    "level reward");
Check(!progression.Fire(2,progression.Car(2),BallistaSkill.Crachat) &&
    !progression.Resolve().Any(), "reward locks actions and turn");
Check(progression.ChooseUpgrade(0,1) && progression.PendingRewards==0,
    "reward choice unlocks play");
var unlock = new Battle(new Rules { initial=0, wave=0 });
Check(!unlock.Supports(1,BallistaSkill.Triple) && unlock.Supports(1,BallistaSkill.Trait) &&
    !unlock.Supports(2,BallistaSkill.Flaque), "initial skills");
var unlockTarget=unlock.Car(1).Step(1,3);
unlock.Enemies.AddRange(unlock.Affected(1,unlockTarget,BallistaSkill.Trait)
    .Where(h=>unlock.At(h)<0).Take(5));
unlock.Fire(1,unlockTarget);
if (unlock.PendingRewards==0)
{
    // Produce a level with individual shots when the line has fewer than five free cells.
    foreach (var cell in unlock.Affected(2,unlock.Car(2).Step(1,3),BallistaSkill.Crachat).Where(h=>unlock.At(h)<0).Take(5))
        if (!unlock.Enemies.Contains(cell)) unlock.Enemies.Add(cell);
    unlock.Fire(2,unlock.Car(2).Step(1,3),BallistaSkill.Crachat);
}
Check(unlock.PendingRewards>0,"unlock reward available");
unlock.Offers.Clear();
unlock.Offers.Add(Upgrade.Triple);
Check(!unlock.ChooseUpgrade(0,2) && unlock.ChooseUpgrade(0,1) &&
    unlock.Supports(1,BallistaSkill.Triple) && !unlock.Supports(2,BallistaSkill.Triple),
    "skill assigned to compatible wagon");
var intercept = new Battle(new Rules {initial=0,wave=0,allSkillsForTesting=true});
var destination=intercept.Car(1).Step(1,6);
var line=intercept.Ray(1,destination).Where(h=>intercept.At(h)<0).ToArray();
var first=line[1];
var second=line.Last();
intercept.Enemies.Add(first);
intercept.Enemies.Add(second);
var projectileImpact=intercept.ProjectileTargets(1,destination,BallistaSkill.Explosif);
Check(projectileImpact.Length==1 && projectileImpact[0].Equals(intercept.ExplosiveImpact(1,destination)),
    "explosive projectile ends at intercepted impact");
var preview=intercept.Affected(1,destination,BallistaSkill.Explosif).ToArray();
Check(intercept.ExplosiveImpact(1,destination).Equals(first) &&
    preview.Contains(first) && !preview.Contains(second),"explosive intercept preview");
Check(intercept.Fire(1,destination,BallistaSkill.Explosif) &&
    !intercept.Enemies.Contains(first) && intercept.Enemies.Contains(second) &&
    intercept.Shot.ToHashSet().SetEquals(preview),"explosive impact matches preview");
var alone = new Battle(new Rules {startingWagons=0, initial=0, wave=0});
alone.Hp[0]=20;
for (int i=0;i<5;i++)
{
    alone.Enemies.Add(alone.Track[alone.Head+1]);
    alone.Resolve().ToList();
}
Check(alone.Offers.Count==3 && alone.Offers.Distinct().Count()==3 &&
    alone.Offers.All(o=>o==Upgrade.Hull || o==Upgrade.Repair || o==Upgrade.Vitality),
    "solo rewards remain distinct and usable");
var economy = new Battle(new Rules { initial=0, wave=0, allSkillsForTesting=true });
var spray = economy.Car(2).Step(1,3);
economy.Enemies.AddRange(economy.Affected(2,spray,BallistaSkill.Crachat).Where(h=>economy.At(h)<0).Take(4));
int kills=economy.Enemies.Count;
Check(economy.Fire(2,spray,BallistaSkill.Crachat) && economy.Biomass==kills,
    "biomass awarded once per defeated enemy");
int oldHealth=economy.MaximumHealth[1];
Check(economy.UpgradeWagon(1) && economy.Biomass==kills-3 &&
    economy.WagonLevels[1]==1 && economy.MaximumHealth[1]==oldHealth+2,
    "wagon biomass upgrade");
Check(!economy.UpgradeWagon(0) && !economy.UpgradeWagon(1),
    "invalid or unaffordable upgrades rejected");
var healOffers = new Battle(new Rules {initial=0,wave=0,allSkillsForTesting=true});
var rewardTarget=healOffers.Car(2).Step(1,3);
healOffers.Enemies.AddRange(healOffers.Affected(2,rewardTarget,BallistaSkill.Crachat).Where(h=>healOffers.At(h)<0).Take(5));
healOffers.Fire(2,rewardTarget,BallistaSkill.Crachat);
Check(healOffers.PendingRewards>0 && !healOffers.Offers.Contains(Upgrade.Repair) &&
    !healOffers.Offers.Contains(Upgrade.WagonRepair), "no full-health healing offers");

var variants = new Battle(new Rules { initial=0, wave=0 });
var spitter = variants.Track[variants.Head+1].Step(1,3);
Check(variants.AddEnemy(spitter,EnemyKind.Cracheur) && variants.KindAt(spitter)==EnemyKind.Cracheur &&
    variants.Danger().Contains(variants.Track[variants.Head+1]),"spitter danger range");
variants.Resolve().ToList();
Check(variants.Hp[0]==23 && variants.Enemies.Contains(spitter),"spitter attacks at range");
Check(variants.LastEnemyActions.Count==1 && variants.LastEnemyActions[0].Attacked &&
    variants.LastEnemyActions[0].Kind==EnemyKind.Cracheur && variants.LastEnemyActions[0].Path.SequenceEqual(new[]{spitter}) &&
    variants.LastEnemyActions[0].Target==0,"spitter animation event matches attack");
var bomber = new Battle(new Rules { initial=0, wave=0 });
var bomberCell = bomber.Track[bomber.Head+1].Step(2);
Check(bomber.AddEnemy(bomberCell,EnemyKind.Explosif),"spawn explosive");
bomber.Resolve().ToList();
Check(bomber.Hp[0]==23 && !bomber.Enemies.Contains(bomberCell),"explosive self destructs");
Check(bomber.LastEnemyActions.Single().Removed && bomber.LastEnemyActions.Single().Path.Single().Equals(bomberCell),
    "explosive animation event marks removal");
var runner = new Battle(new Rules {initial=0,wave=0});
var runnerCell=runner.Track[runner.Head+1].Step(1,4);
Check(runner.AddEnemy(runnerCell,EnemyKind.Coureur),"spawn runner");
runner.Resolve().ToList();
Check(runner.Enemies.Count==1 && runner.Enemies[0].Distance(runnerCell)==2 &&
    runner.KindAt(runner.Enemies[0])==EnemyKind.Coureur && runner.Hp[0]==24,
    "runner moves twice without attacking");
var runnerAction=runner.LastEnemyActions.Single();
Check(runnerAction.Path.Length==3 && runnerAction.Path[0].Equals(runnerCell) &&
    runnerAction.Path[^1].Equals(runner.Enemies[0]) && runnerAction.Path.Zip(runnerAction.Path.Skip(1),
    (a,b)=>a.Distance(b)==1).All(x=>x),"runner animation follows both actual steps");
var shotVisual=Empty();
var shotTarget=shotVisual.Car(1).Step(1,3);
var shotEnds=shotVisual.ProjectileTargets(1,shotTarget,BallistaSkill.Triple);
Check(shotEnds.Length==3 && shotEnds[0].Equals(shotTarget) &&
    shotEnds.SelectMany(h=>shotVisual.Ray(1,h)).ToHashSet().SetEquals(shotVisual.Affected(1,shotTarget,BallistaSkill.Triple)),
    "triple projectile targets match damage rays");
for (int seed=0;seed<20;seed++)
{
    var encounter = new Battle(new Rules {variedEnemies=true, seed=seed});
    int turns=0;
    while (encounter.State==Planification && turns++<40)
    {
        ResolveRewards(encounter);
        for (int car=1;car<encounter.CarCount;car++)
        {
            var basic=encounter.IsGastric(car) ? BallistaSkill.Crachat : BallistaSkill.Trait;
            foreach (var enemy in encounter.Enemies.ToArray())
                if (encounter.Fire(car,enemy,basic)) break;
        }
        ResolveRewards(encounter);
        foreach (var phase in encounter.Resolve())
        {
            Check(encounter.Enemies.Distinct().Count()==encounter.Enemies.Count &&
                encounter.Enemies.All(h=>encounter.Inside(h) && encounter.At(h)<0),
                "varied wave occupancy");
            if (phase==Monstres)
                Check(encounter.LastEnemyActions.All(a=>a.Path.Length>0 &&
                    a.Path.Zip(a.Path.Skip(1),(from,to)=>from.Distance(to)==1).All(step=>step) &&
                    (a.Removed || encounter.Enemies.Contains(a.Path[^1]))), "enemy movement events match resolved positions");
        }
        ResolveRewards(encounter);
    }
    if (turns>40) throw new Exception("varied encounter did not finish");
}
Console.WriteLine("20 varied encounters completed without overlaps");
var nestGame=new Battle(new Rules {nestCount=2,initial=0,wave=0,seed=17});
var nestRepeat=new Battle(new Rules {nestCount=2,initial=0,wave=0,seed=17});
Check(nestGame.Nests.Count==2 && nestGame.Nests.Keys.SequenceEqual(nestRepeat.Nests.Keys) &&
    nestGame.Nests.Keys.All(h=>!nestGame.Track.Contains(h) && nestGame.At(h)<0), "seeded nests off rails");
CompleteTurn(nestGame);
var spawning=nestGame.Resolve().GetEnumerator();
while (spawning.MoveNext() && spawning.Current!=Renforts) {}
Check(nestGame.Enemies.Count==2 &&
    nestGame.Enemies.All(h=>nestGame.Nests.Keys.Any(n=>h.Distance(n)==1)), "nests produce reinforcements");
while (spawning.MoveNext()) {}
var training=new Battle(new Rules {nestCount=1, initial=0,wave=0,range=30});
var nest=training.Nests.Keys.Single();
Check(training.Fire(1,nest) && training.Nests[nest]==1,"nest first hit");
Check(training.Fire(1,nest) && !training.Nests.ContainsKey(nest) && training.Biomass==8,"nest destroyed and biomass");
CompleteTurn(training);
CompleteTurn(training);
Check(training.Enemies.Count==0,"destroyed nest stops spawning");

for (int wagons=0; wagons<=5; wagons++)
for (int width=9; width<=16; width++)
{
    var routeSwitch=new Battle(new Rules {startingWagons=wagons,width=width,height=30,
        initial=0,wave=0,enableSwitch=true});
    var original=routeSwitch.DefaultBranch;
    var alternative=routeSwitch.AlternateBranch;
    Check(original.Distance(routeSwitch.BranchStart)==1 && alternative.Distance(routeSwitch.BranchStart)==1 &&
        original.Distance(routeSwitch.BranchEnd)==1 && alternative.Distance(routeSwitch.BranchEnd)==1,
        "switch branch adjacency");
    if (wagons>0)
    {
        Check(routeSwitch.CanTarget(1,routeSwitch.Lever,BallistaSkill.Trait) &&
            routeSwitch.Fire(1,routeSwitch.Lever) && routeSwitch.AlternateSelected &&
            routeSwitch.Track[routeSwitch.SwitchIndex+1].Equals(alternative), "lever switches branch");
    }
    while (routeSwitch.State==Planification)
    {
        var occupied=Enumerable.Range(0,routeSwitch.CarCount)
            .SelectMany(i=>new[]{routeSwitch.Car(i),routeSwitch.Rear(i)}).ToArray();
        if (occupied.Distinct().Count()!=2*routeSwitch.CarCount || occupied.Any(h=>!routeSwitch.Inside(h)))
            throw new Exception("switch occupancy");
        for (int i=1;i<occupied.Length;i++)
            if (occupied[i-1].Distance(occupied[i])!=1) throw new Exception("switch continuity");
        CompleteTurn(routeSwitch);
    }
    Check(routeSwitch.State==Victoire && routeSwitch.SwitchLocked,"switch locked and finish");
}
var protectedRails=new Battle(new Rules {enableSwitch=true,nestCount=8,initial=0,wave=0,seed=31});
Check(!protectedRails.Nests.ContainsKey(protectedRails.AlternateBranch) &&
    !protectedRails.Nests.ContainsKey(protectedRails.DefaultBranch) &&
    !protectedRails.Nests.ContainsKey(protectedRails.Lever), "switch cells protected from nests");
var switchTest=new Battle(new Rules {enableSwitch=true,initial=0,wave=0});
Check(switchTest.Fire(1,switchTest.Lever) && switchTest.AlternateSelected,"switch first activation");
Check(switchTest.Fire(1,switchTest.Lever) && !switchTest.AlternateSelected,"switch second activation");
CompleteTurn(switchTest);
Check(switchTest.SwitchLocked,"switch locks before crossing");
Check(switchTest.Fire(1,switchTest.Lever) && !switchTest.AlternateSelected,"switch cannot change after lock");
var fog = new Battle(new Rules { enableFog=true,visionRange=3,initial=0,wave=0 });
var hidden = fog.Track[fog.Head+7];
var initialRear=fog.Rear(fog.CarCount-1);
Check(!fog.Visible(hidden) && !fog.Explored(hidden) &&
    !fog.CanTarget(1,hidden,BallistaSkill.Trait), "fog hides distant targets");
Check(fog.AddEnemy(hidden,EnemyKind.Cracheur) &&
    !fog.Danger(true).Contains(hidden), "fog hides danger from unseen enemy");
fog.Enemies.Clear();
for(int i=0;i<5;i++) CompleteTurn(fog);
Check(fog.Visible(hidden) && fog.Explored(hidden) && fog.Explored(initialRear),
    "fog reveals forward and remembers explored terrain");
var fogRestart = new Battle(new Rules {enableFog=true,visionRange=3,initial=0,wave=0});
Check(!fogRestart.Explored(hidden),"fog resets on new battle");
var carrion = new Battle(new Rules {initial=0,wave=0});
var onTrack=carrion.Track[carrion.Head+1];
Check(carrion.AddEnemy(onTrack,EnemyKind.Grouillant) && carrion.Fire(1,onTrack),
    "kill enemy on track");
Check(carrion.Corpses.ContainsKey(onTrack) && carrion.Biomass==1 &&
    carrion.AddEnemy(onTrack,EnemyKind.Grouillant),"corpse does not block movement");
carrion.Enemies.Clear();
CompleteTurn(carrion);
Check(!carrion.Corpses.ContainsKey(onTrack) && carrion.Biomass==2,
    "engine consumes corpse once");
var expiry = new Battle(new Rules {initial=0,wave=0,corpseLifetime=2});
var corpseCell=expiry.Car(1).Step(1,3);
expiry.AddEnemy(corpseCell,EnemyKind.Grouillant);
expiry.Fire(1,corpseCell);
CompleteTurn(expiry);
CompleteTurn(expiry);
Check(expiry.Corpses.ContainsKey(corpseCell),"corpse persists for two turns");
CompleteTurn(expiry);
Check(!expiry.Corpses.ContainsKey(corpseCell),"corpse expires");
var crushed = new Battle(new Rules {initial=0,wave=0});
crushed.AddEnemy(crushed.Track[crushed.Head+1],EnemyKind.Grouillant);
CompleteTurn(crushed);
Check(crushed.Corpses.Count==0 && crushed.Biomass==1,"crushed enemy consumed without extra biomass");
var terrain=new Battle(new Rules {initial=0,wave=0,allSkillsForTesting=true});
var farTarget=terrain.Car(1).Step(1,5);
var pathCells=terrain.Ray(1,farTarget).Where(h=>terrain.At(h)<0).ToArray();
var barrier=pathCells[1];
terrain.Obstacles[barrier]=2;
terrain.AddEnemy(farTarget,EnemyKind.Grouillant);
var blockedPreview=terrain.Affected(1,farTarget,BallistaSkill.Trait).ToArray();
Check(blockedPreview.Last().Equals(barrier) && !blockedPreview.Contains(farTarget), "barrier blocks preview");
Check(terrain.Fire(1,farTarget) && terrain.Obstacles[barrier]==1 && terrain.Enemies.Contains(farTarget), "barrier takes hit");
Check(terrain.Fire(1,farTarget) && !terrain.Obstacles.ContainsKey(barrier) && terrain.Enemies.Contains(farTarget), "barrier destroyed");
CompleteTurn(terrain);
Check(terrain.Fire(1,farTarget) && !terrain.Enemies.Contains(farTarget), "shot passes after destruction");
var generatedTerrain=new Battle(new Rules {initial=0,wave=0,nestCount=2,obstacleCount=8,enableSwitch=true});
Check(generatedTerrain.Obstacles.Count==8 && generatedTerrain.Obstacles.Keys.All(h=>
    !generatedTerrain.IsRail(h) && !generatedTerrain.Nests.ContainsKey(h) &&
    !h.Equals(generatedTerrain.Lever) && generatedTerrain.At(h)<0), "obstacles avoid rails and nests");
for (int seed=0;seed<10;seed++)
{
    var encounter=new Battle(new Rules {seed=seed,obstacleCount=8,nestCount=2,
        enableSwitch=true,enableFog=true,variedEnemies=true});
    int turns=0;
    while (encounter.State==Planification && turns++<40)
    {
        ResolveRewards(encounter);
        for (int car=1;car<encounter.CarCount;car++)
        {
            var basic=encounter.IsGastric(car) ? BallistaSkill.Crachat : BallistaSkill.Trait;
            foreach (var enemy in encounter.Enemies.ToArray())
                if (encounter.Fire(car,enemy,basic)) break;
        }
        ResolveRewards(encounter);
        foreach (var phase in encounter.Resolve())
            if (encounter.Enemies.Distinct().Count()!=encounter.Enemies.Count ||
                encounter.Enemies.Any(h=>encounter.At(h)>=0 || encounter.Obstacles.ContainsKey(h) ||
                    encounter.Nests.ContainsKey(h) || !encounter.Inside(h)))
                throw new Exception("terrain occupancy");
        ResolveRewards(encounter);
    }
    if (turns>40) throw new Exception("terrain encounter did not finish");
}
Console.WriteLine("10 terrain encounters completed without overlaps");

var targets=new Battle(new Rules {initial=0,wave=0,nestCount=2,range=30,objectiveReward=5});
var nests=targets.Nests.Keys.ToArray();
Check(targets.InitialNests==2 && !targets.NestObjectiveComplete,"nest objective initial");
foreach (var cell in nests)
{
    while (targets.Nests.ContainsKey(cell))
    {
        if (!targets.Fire(1,cell)) CompleteTurn(targets);
    }
}
Check(targets.NestObjectiveComplete && targets.DestroyedNests==2 && targets.Biomass==11,
    "nest objective rewards once");
var routeObjective=new Battle(new Rules {enableSwitch=true,initial=0,wave=0,objectiveReward=5});
Check(routeObjective.Fire(1,routeObjective.Lever),"select objective route");
while (routeObjective.Head<=routeObjective.SwitchIndex) CompleteTurn(routeObjective);
Check(routeObjective.RouteObjectiveComplete && routeObjective.Biomass==5,"alternate route objective reward");
CompleteTurn(routeObjective);
Check(routeObjective.Biomass==5,"route objective paid once");
var straightObjective=new Battle(new Rules {enableSwitch=true,initial=0,wave=0});
while (straightObjective.Head<=straightObjective.SwitchIndex) CompleteTurn(straightObjective);
Check(!straightObjective.RouteObjectiveComplete && straightObjective.Biomass==0,"default route gives no objective reward");

var remainsBlast = new Battle(new Rules {initial=0,wave=0,allSkillsForTesting=true});
var blastCell=remainsBlast.Car(1).Step(1,3);
Check(remainsBlast.AddEnemy(blastCell,EnemyKind.Grouillant) && remainsBlast.Fire(1,blastCell),
    "prepare corpse for explosion");
Check(remainsBlast.Corpses.ContainsKey(blastCell) && remainsBlast.Biomass==1,
    "corpse exists before explosion");
CompleteTurn(remainsBlast);
Check(remainsBlast.Fire(1,blastCell,BallistaSkill.Explosif) &&
    !remainsBlast.Corpses.ContainsKey(blastCell) && remainsBlast.Biomass==2,
    "explosion consumes existing corpse for biomass");
var blastNew=new Battle(new Rules {initial=0,wave=0,allSkillsForTesting=true});
var cellNew=blastNew.Car(1).Step(1,3);
blastNew.AddEnemy(cellNew,EnemyKind.Grouillant);
Check(blastNew.Fire(1,cellNew,BallistaSkill.Explosif) &&
    blastNew.Corpses.ContainsKey(cellNew) && blastNew.Biomass==1,
    "new blast casualties retain corpses");

// Experimental enemy health: partial damage follows moving enemies, with rewards only on death.
var vitalityRules=new Rules {initial=0,wave=0,allSkillsForTesting=true,gastricEnabled=false,
    variableEnemyHealth=true,minimumShotDamage=5,maximumShotDamage=5};
var vitality=new Battle(vitalityRules);
var tough=vitality.Car(1).Step(1,4);
Check(vitality.AddEnemy(tough,EnemyKind.Explosif) && vitality.EnemyHealth(tough)==12,
    "experimental enemies start with class health");
Check(vitality.Fire(1,tough,BallistaSkill.Trait) && vitality.EnemyHealth(tough)==7 &&
    vitality.Biomass==0 && vitality.Experience==0 && !vitality.Corpses.ContainsKey(tough),
    "nonlethal damage gives no kill reward or corpse");
Check(vitality.Fire(1,tough,BallistaSkill.Trait) && vitality.EnemyHealth(tough)==2,
    "damage accumulates on a surviving enemy");
vitality.Resolve().ToList();
var movedTough=vitality.Enemies.Single();
Check(vitality.EnemyHealth(movedTough)==2 && vitality.KindAt(movedTough)==EnemyKind.Explosif,
    "enemy health follows movement");
Check(vitality.Fire(1,movedTough,BallistaSkill.Trait) && vitality.EnemyHealth(movedTough)==0 &&
    vitality.Biomass==1 && vitality.Experience==1 && vitality.Corpses.ContainsKey(movedTough),
    "lethal damage awards a single kill and corpse");

// Independent RNG makes repeated action histories reproduce the same rolls.
var randomA=new Battle(new Rules {initial=0,wave=0,variableEnemyHealth=true,seed=137});
var randomB=new Battle(new Rules {initial=0,wave=0,variableEnemyHealth=true,seed=137});
for (int turn=0;turn<6;turn++)
{
    var targetA=randomA.Car(1).Step(1,2);
    var targetB=randomB.Car(1).Step(1,2);
    Check(randomA.Fire(1,targetA) && randomB.Fire(1,targetB) &&
        randomA.LastShotDamage==randomB.LastShotDamage && randomA.LastShotDamage>=5 && randomA.LastShotDamage<=15,
        "seeded shot damage is deterministic and within range");
    if (turn<5) { CompleteTurn(randomA); CompleteTurn(randomB); }
}
var legacy=new Battle(new Rules {initial=0,wave=0});
var legacyEnemy=legacy.Car(1).Step(1,3);
Check(legacy.AddEnemy(legacyEnemy,EnemyKind.Explosif) && legacy.EnemyHealth(legacyEnemy)==1 &&
    legacy.Fire(1,legacyEnemy) && legacy.Enemies.Count==0 && legacy.LastShotDamage==1,
    "legacy runs retain one-hit enemy rules");
var acidVitals=new Battle(new Rules {initial=0,wave=0,allSkillsForTesting=true,
    variableEnemyHealth=true,minimumShotDamage=5,maximumShotDamage=5});
var acidVictim=acidVitals.Car(2).Step(1,3);
Check(acidVitals.AddEnemy(acidVictim,EnemyKind.Cracheur) && acidVitals.Fire(2,acidVictim,BallistaSkill.Flaque) &&
    acidVitals.EnemyHealth(acidVictim)==5 && acidVitals.Acid.ContainsKey(acidVictim),
    "corrosive pool applies the initial hit without killing a survivor");
acidVitals.Resolve().ToList();
Check(!acidVitals.Enemies.Contains(acidVictim) && acidVitals.Corpses.ContainsKey(acidVictim) && acidVitals.Biomass==1,
    "corrosive pool applies damage and rewards only on death");

// Exercise the same replay method used by the game, with the Unity file API shimmed.
var recorded=new RunData {rules=new Rules {variableEnemyHealth=true,seed=42,initial=12,wave=0}};
var originalRun=new Battle(recorded.rules);
for (int shot=0;shot<2;shot++)
{
    var options=originalRun.Enemies.Where(h=>originalRun.CanTarget(1,h,BallistaSkill.Trait)).ToArray();
    Check(options.Length>0,"replay scenario has a target");
    var target=options[0];
    Check(originalRun.Fire(1,target),"recorded shot succeeds");
    recorded.commands.Add(new RunCommand {action="fire",car=1,q=target.Q,r=target.R,value=(int)BallistaSkill.Trait});
}
var replayed=RunStore.Replay(recorded);
Check(originalRun.LastShotDamage==replayed.LastShotDamage && originalRun.Biomass==replayed.Biomass &&
    originalRun.Experience==replayed.Experience && originalRun.Enemies.SequenceEqual(replayed.Enemies) &&
    originalRun.Enemies.All(h=>originalRun.KindAt(h)==replayed.KindAt(h) && originalRun.EnemyHealth(h)==replayed.EnemyHealth(h)),
    "run replay restores seeded damage and enemy health");
var waveLegacy=new Battle(new Rules {seed=53,initial=0,wave=4,variedEnemies=true});
var waveExperimental=new Battle(new Rules {seed=53,initial=0,wave=4,variedEnemies=true,variableEnemyHealth=true});
Check(waveLegacy.Fire(1,waveLegacy.Car(1).Step(1,3)) && waveExperimental.Fire(1,waveExperimental.Car(1).Step(1,3)),
    "wave reproducibility scenario fires a shot");
CompleteTurn(waveLegacy); CompleteTurn(waveExperimental);
CompleteTurn(waveLegacy); CompleteTurn(waveExperimental);
Check(waveLegacy.Enemies.SequenceEqual(waveExperimental.Enemies) &&
    waveLegacy.Enemies.All(h=>waveLegacy.KindAt(h)==waveExperimental.KindAt(h)),
    "damage rolls do not change seeded wave generation");
Check(originalRun.PendingRewards==0 && originalRun.State==Planification,"replay scenario can advance");
originalRun.Resolve().ToList();
recorded.commands.Add(new RunCommand {action="turn"});
var nextTargetOptions=originalRun.Enemies.Where(h=>originalRun.CanTarget(1,h,BallistaSkill.Trait)).ToArray();
var nextTarget=nextTargetOptions.Length>0 ? nextTargetOptions[0] : originalRun.Car(1).Step(1,2);
Check(originalRun.Fire(1,nextTarget),"recorded post-move shot succeeds");
recorded.commands.Add(new RunCommand {action="fire",car=1,q=nextTarget.Q,r=nextTarget.R,value=(int)BallistaSkill.Trait});
var replayedAfterTurn=RunStore.Replay(recorded);
Check(originalRun.Head==replayedAfterTurn.Head && originalRun.Turn==replayedAfterTurn.Turn &&
    originalRun.LastShotDamage==replayedAfterTurn.LastShotDamage && originalRun.Enemies.SequenceEqual(replayedAfterTurn.Enemies) &&
    originalRun.Enemies.All(h=>originalRun.EnemyHealth(h)==replayedAfterTurn.EnemyHealth(h)),
    "run replay restores moving enemies and the next random shot");
