using System;
using System.Linq;
using Tactical;
using static Tactical.Phase;

void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    Console.WriteLine("OK " + name);
}
Battle Empty() => new Battle(new Rules { initial=0, wave=0 });
var b = Empty();
var center = Hex.Cell(7,10);
var axes = Enumerable.Range(0,6);
Check(axes.Select(d=>center.Step(d)).Distinct().Count()==6 &&
    axes.All(d=>center.Step(d).Distance(center)==1 && center.Step(d).Step((d+3)%6).Equals(center)), "neighbors");
Check(b.Track.All(b.Inside) && b.Track.Distinct().Count()==b.Track.Count, "route");
for (int i=0;i<8;i++) b.Resolve().ToList();
Check(axes.All(d=>b.Ray(1,d).First().Equals(b.Car(1).Step(d))),"axes");
Check(!b.Plan(1,6) && b.Plan(1,1) && b.Plan(1,2),"edit aim");
var phases = b.Resolve().GetEnumerator();
phases.MoveNext();
Check(!b.Plan(1,0) && !b.Resolve().Any(),"lock");
int shots=0;
while (phases.MoveNext()) if (phases.Current==Tir) shots++;
Check(shots==1 && b.Aim[1]==-1,"single shot");
b=Empty();
Check(b.Ray(2,0).Count()==2 && b.Ray(1,1).Count()==7,"train and range");
var near=b.Car(1).Step(1,2);
var far=b.Car(1).Step(1,3);
b.Enemies.AddRange(new[]{near,far});
b.Plan(1,1);
var firing=b.Resolve().GetEnumerator();
while (firing.MoveNext() && firing.Current!=Convoi) {}
Check(b.Shot.Last().Equals(near) && b.Enemies.SequenceEqual(new[]{far}),"first hit");
b=Empty();
b.Enemies.Add(b.Track[9]);
b.Resolve().ToList();
Check(b.Hp[0]==23 && b.Head==8 && b.Enemies.Count==0,"collision");
for (int car=0;car<3;car++)
{
    b=Empty();
    var enemy=b.Track[8-3*car].Step(1,2);
    b.Enemies.Add(enemy);
    int before=b.Hp[car];
    b.Resolve().ToList();
    Check(b.Hp[car]==before-1,"attack "+car);
}
b=Empty();
b.Hp[1]=b.Hp[2]=0;
Check(!b.Plan(1,1) && !b.Plan(2,0),"wrecks");
while (b.State==Planification)
{
    var cells = Enumerable.Range(0,3).SelectMany(i=>axes.Select(d=>b.Car(i).Step(d)).Append(b.Car(i))).ToArray();
    if (cells.Distinct().Count()!=21 || cells.Any(h=>!b.Inside(h)||b.At(h)<0)) throw new Exception("footprint");
    int head=b.Head;
    b.Resolve().ToList();
    if (b.Head!=head+1 || b.Car(1).Distance(b.Car(0))!=3 || b.Car(2).Distance(b.Car(1))!=3)
        throw new Exception("convoy");
}
Check(b.State==Victoire && !b.Resolve().Any(),"turns, bends, victory");
b=Empty();
b.Hp[0]=1;
b.Enemies.Add(b.Track[9]);
b.Resolve().ToList();
Check(b.State==Défaite && b.Head==7,"defeat");
b=Empty();
var distant=b.Track[8].Step(1,3);
b.Enemies.Add(distant);
b.Resolve().ToList();
Check(b.Enemies.Single().Distance(b.Car(0))==2 && b.Hp.Sum()==44,"move without attack");
b=new Battle(new Rules {initial=0});
b.Resolve().ToList();
b.Resolve().ToList();
Check(b.Enemies.Count==5 && b.Enemies.Any(b.Track.Contains) && b.Enemies.All(h=> Enumerable.Range(0,3).All(i=>h.Distance(b.Car(i))>=4)), "reinforcements");
Check(new Battle(new Rules()).Enemies.SequenceEqual(new Battle(new Rules()).Enemies),"reproducibility");
b=Empty();
b.Enemies.Add(b.Track[9]);
b.Plan(1,0);
b.Resolve().ToList();
Check(b.Shot.Last().Equals(b.Track[9]) && b.Hp[0]==24 && b.Enemies.Count==0,"over engine");
b=Empty();
b.Enemies.AddRange(new[]{b.Track[9],b.Track[8].Step(1),b.Track[8].Step(5)});
b.Resolve().ToList();
Check(b.Hp[0]==21 && b.Enemies.Count==0,"full width crush");
int wins=0;
for (int seed=0;seed<50;seed++)
{
    b=new Battle(new Rules {seed=seed});
    while (b.State==Planification)
    {
        for (int i=1;i<=2;i++)
            foreach (int d in axes)
                if (b.Ray(i,d).Any(b.Enemies.Contains)) { b.Plan(i,d); break; }
        foreach (var phase in b.Resolve())
            if (b.Enemies.Distinct().Count()!=b.Enemies.Count || b.Enemies.Any(h=>!b.Inside(h)||b.At(h)>=0))
                throw new Exception("overlap "+seed);
    }
    if (b.State==Victoire) wins++;
    var idle=new Battle(new Rules {seed=seed});
    while (idle.State==Planification) idle.Resolve().ToList();
    if (seed==new Rules().seed) Check(idle.State==Défaite && b.State==Victoire,"default scenario with and without shooting");
}
Console.WriteLine("50 simulations, no overlaps, wins: "+wins);
b=new Battle(new Rules());
Check(b.Head==7 && b.Turn==1 && b.State==Planification && b.Hp.Sum()==44 &&
    b.Aim.All(d=>d==-1) && b.Enemies.Count==12,"fresh game");

SquareTests.Run();
