using System;
using System.Collections.Generic;
using System.Linq;

namespace Tactical
{
    public readonly struct Hex : IEquatable<Hex>
    {
        public readonly int Q, R;
        public Hex(int q, int r) { Q = q; R = r; }
        public bool Equals(Hex other) => Q==other.Q && R==other.R;
        public override bool Equals(object obj) => obj is Hex h && Equals(h);
        public override int GetHashCode() => unchecked(Q*397 ^ R);
        public int Row => R + (Q >> 1);
        public static Hex Cell(int x, int y) => new Hex(x, y - (x >> 1));
        static readonly Hex[] Axes = {
            new Hex(0,1), new Hex(1,0), new Hex(1,-1),
            new Hex(0,-1), new Hex(-1,0), new Hex(-1,1)
        };
        public Hex Step(int d, int n = 1) => new Hex(Q + Axes[d].Q*n, R + Axes[d].R*n);
        public int Distance(Hex b)
        {
            int x = Q-b.Q, y = R-b.R;
            return (Math.Abs(x)+Math.Abs(y)+Math.Abs(x+y))/2;
        }
    }

    [Serializable]
    public class Rules
    {
        public int width = 15, height = 25, seed = 29;
        public int initial = 4, wave = 2, interval = 2, clearance = 3;
        public int engine = 10, wagon = 5, range = 4, collision = 1, attack = 1;
    }

    public enum Phase { Planification, Validation, Tir, Convoi, Monstres, Renforts, Bilan, Victoire, Défaite }

    public class Battle
    {
        readonly Rules rules;
        readonly Random random;
        public readonly List<Hex> Track = new List<Hex>();
        public readonly List<Hex> Enemies = new List<Hex>();
        public readonly int[] Hp;
        public readonly int[] Aim = { -1, -1, -1 };
        public int Head { get; private set; } = 2;
        public int Turn { get; private set; } = 1;
        public Phase State { get; private set; }
        public Hex[] Shot { get; private set; }
        public Hex Car(int i) => Track[Head-i];
        public bool Inside(Hex h) => h.Q >= 0 && h.Q < rules.width && h.Row >= 0 && h.Row < rules.height;
        public int At(Hex h)
        {
            for (int i=0; i<3; i++) if (Car(i).Equals(h)) return i;
            return -1;
        }

        public Battle(Rules settings)
        {
            rules = settings;
            random = new Random(rules.seed);
            Hp = new[] {rules.engine, rules.wagon, rules.wagon};
            Hex p = Hex.Cell(rules.width/2, 0);
            Track.Add(p);
            void Run(int direction, int length)
            {
                for (int i=0; i<length; i++) Track.Add(p = p.Step(direction));
            }
            Run(0,4);
            Run(1,2);
            Run(0,3);
            Run(5,4);
            Run(0,3);
            Run(1,2);
            Run(0,rules.height-1-p.Row);
            Spawn(rules.initial);
        }

        public IEnumerable<Hex> Ray(int car, int d)
        {
            for (int n=1; n<=rules.range; n++)
            {
                Hex h = Car(car).Step(d,n);
                if (!Inside(h)) yield break;
                yield return h;
                if (At(h)>=0 || Enemies.Contains(h)) yield break;
            }
        }

        public bool Plan(int car, int d)
        {
            if (State!=Phase.Planification || car<1 || car>2 || Hp[car]<=0 || d< -1 || d>5) return false;
            Aim[car] = d;
            return true;
        }

        void Spawn(int count)
        {
            for (int i=0; i<count; i++)
            {
                var options = new List<Hex>();
                for (int y=0; y<rules.height; y++)
                {
                    int rail = Track.First(h=>h.Row==y).Q;
                    for (int x=0; x<rules.width; x++)
                    {
                        if ((x-rail)*(i%2==0 ? -1 : 1)<=0) continue;
                        var h = Hex.Cell(x,y);
                        if (Track.Contains(h) || Enemies.Contains(h)) continue;
                        int distance = Enumerable.Range(0,3).Min(j=>Car(j).Distance(h));
                        if (distance>=Math.Max(1,rules.clearance) && distance<=Math.Max(6,rules.clearance))
                            options.Add(h);
                    }
                }
                if (options.Count>0) Enemies.Add(options[random.Next(options.Count)]);
            }
        }

        // Breadth-first search carries the first step to a free attack position.
        Hex Approach(Hex start, Hex target)
        {
            var seen = new HashSet<Hex>(Enemies);
            var queue = new Queue<(Hex cell, Hex first)>();
            queue.Enqueue((start,start));
            while (queue.Count>0)
            {
                var node = queue.Dequeue();
                for (int d=0; d<6; d++)
                {
                    var h = node.cell.Step(d);
                    if (!Inside(h) || At(h)>=0 || !seen.Add(h)) continue;
                    var first = node.cell.Equals(start) ? h : node.first;
                    if (h.Distance(target)==1) return first;
                    queue.Enqueue((h,first));
                }
            }
            return start;
        }

        void Act()
        {
            for (int i=0; i<Enemies.Count && Hp[0]>0; i++)
            {
                Hex h = Enemies[i];
                int target = Enumerable.Range(0,3).Where(j=>Hp[j]>0)
                    .OrderBy(j=>h.Distance(Car(j))).First();
                if (h.Distance(Car(target))==1)
                    Hp[target] = Math.Max(0,Hp[target]-rules.attack);
                else Enemies[i] = Approach(h,Car(target));
            }
        }

        public IEnumerable<Phase> Resolve()
        {
            if (State!=Phase.Planification) yield break;
            yield return State = Phase.Validation;
            for (int i=1; i<=2; i++)
            {
                if (Hp[i]<=0 || Aim[i]<0) continue;
                Shot = new[] {Car(i)}.Concat(Ray(i,Aim[i])).ToArray();
                yield return State = Phase.Tir;
                Enemies.Remove(Shot.Last());
                Aim[i] = -1;
            }
            if (Enemies.Remove(Track[Head+1])) Hp[0] = Math.Max(0,Hp[0]-rules.collision);
            if (Hp[0]>0)
            {
                Head++;
                yield return State = Phase.Convoi;
                Act();
                yield return State = Phase.Monstres;
                if (Turn%Math.Max(1,rules.interval)==0) Spawn(rules.wave);
                yield return State = Phase.Renforts;
            }
            yield return State = Phase.Bilan;
            if (Hp[0]==0) State = Phase.Défaite;
            else if (Head==Track.Count-1) State = Phase.Victoire;
            else { Turn++; State = Phase.Planification; }
        }
    }
}
