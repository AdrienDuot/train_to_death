using System;
using System.Linq;
using Tactical;
using Tactical.Square;
using Battle = Tactical.Square.Battle;

static class SquareTests
{
    static void Require(bool result,string label)
    {
        if (!result) throw new Exception(label);
    }

    static void Occupancy(Battle b)
    {
        var cells=Enumerable.Range(0,3).SelectMany(i=>b.Car(i).Cells()).ToArray();
        Require(cells.Length==18 && cells.Distinct().Count()==18 &&
            cells.All(h=>b.Inside(h) && b.At(h)>=0),"six cells per car");
        Require(b.Enemies.Distinct().Count()==b.Enemies.Count &&
            b.Enemies.All(h=>b.Inside(h) && b.At(h)<0),"enemy overlap");
    }

    public static void Run()
    {
        var b=new Battle(new Rules{ initial=0,wave=0 });
        int total=0;
        do
        {
            Occupancy(b);
            for (int i=1;i<=2;i++)
            {
                Pose p=b.Car(i);
                for (int x=0;x<15;x++)
                for (int y=0;y<25;y++)
                {
                    var h=new Cell(x,y);
                    bool valid=Math.Pow(x-p.CX/2.0,2)+Math.Pow(y-p.CY/2.0,2)<=49;
                    Require(b.Plan(i,h)==valid,"disk");
                    if (!valid) continue;
                    var line=b.Ray(i,h).Take(20).ToArray();
                    Require(line.Last().Equals(h) && p.Distance(line.First())==0,"endpoints");
                    // Independent dense sampling of the segment.
                    var sampled=Enumerable.Range(1,256).Select(k=>new Cell(
                        (int)Math.Floor(.5+p.CX/2.0+(x-p.CX/2.0)*k/256),
                        (int)Math.Floor(.5+p.CY/2.0+(y-p.CY/2.0)*k/256))).Distinct();
                    Require(line.SequenceEqual(sampled),"line traversal");
                    total++;
                }
                b.Plan(i,null);
            }
            b.Resolve().ToList();
        } while (b.State==Phase.Planification);
        Occupancy(b);
        Require(b.State==Phase.Victoire,"finish");
        Console.WriteLine($"Square: {total} rays, all turns and bends OK");
        b=new Battle(new Rules{initial=0,wave=0});
        var target=new Cell(9,6);
        var beyond=new Cell(10,6);
        b.Enemies.AddRange(new[]{new Cell(6,6),new Cell(7,6),target,beyond});
        Require(b.Plan(1,target),"aim");
        var turn=b.Resolve().GetEnumerator();
        while(turn.MoveNext() && turn.Current!=Phase.Convoi) {}
        Require(b.Enemies.SequenceEqual(new[]{beyond}),"piercing stops at target");
        b=new Battle(new Rules{initial=0,wave=0});
        b.Enemies.AddRange(new[]{new Cell(3,12),new Cell(4,12)});
        b.Resolve().ToList();
        Require(b.Hp[0]==22 && b.Enemies.Count==0,"crush");
        int wins=0;
        for(int seed=0;seed<50;seed++)
        {
            b=new Battle(new Rules{seed=seed});
            while(b.State==Phase.Planification)
            {
                for(int i=1;i<=2;i++)
                    foreach(var h in b.Enemies.OrderByDescending(c=>c.R))
                        if (b.Plan(i,h)) break;
                foreach(var phase in b.Resolve()) Occupancy(b);
            }
            if (b.State==Phase.Victoire) wins++;
            if(seed==31) Console.WriteLine("Square seed 31: "+b.State);
        }
        Console.WriteLine($"Square: 50 games without overlaps, {wins} wins");
    }
}
