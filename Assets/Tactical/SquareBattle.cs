using System;
using System.Collections.Generic;
using System.Linq;

namespace Tactical.Square
{
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int Q, R;
        public Cell(int q, int r) { Q = q; R = r; }
        public bool Equals(Cell other) => Q==other.Q && R==other.R;
        public override bool Equals(object obj) => obj is Cell h && Equals(h);
        public override int GetHashCode() => unchecked(Q*397 ^ R);
        static readonly Cell[] Axes = {new Cell(0,1),new Cell(1,0),new Cell(0,-1),new Cell(-1,0)};
        public Cell Step(int d, int n = 1) => new Cell(Q + Axes[d].Q*n, R + Axes[d].R*n);
        public override string ToString() => $"({Q+1}, {R+1})";
    }

    // Lower left corner and orientation of a rectangular rail position.
    public readonly struct Pose
    {
        public readonly int X,Y,Direction;
        public Pose(int x,int y,int d) { X=x; Y=y; Direction=d; }
        public int Width => Direction==0 ? 2 : 3;
        public int Height => 5-Width;
        // Twice the centre coordinates, keeping half-cell positions exact.
        public int CX => 2*X+Width-1;
        public int CY => 2*Y+Height-1;
        public int Distance(Cell h) =>
            Math.Max(0,Math.Abs(2*h.Q-CX)-Width+1)/2 +
            Math.Max(0,Math.Abs(2*h.R-CY)-Height+1)/2;
        public IEnumerable<Cell> Cells()
        {
            for (int x=X;x<X+Width;x++)
            for (int y=Y;y<Y+Height;y++) yield return new Cell(x,y);
        }
    }

    public class Battle
    {
        readonly Rules rules;
        readonly Random random;
        public readonly List<Pose> Track = new List<Pose>();
        public readonly HashSet<Cell> Rails = new HashSet<Cell>();
        public readonly List<Cell> Enemies = new List<Cell>();
        public readonly int[] Hp;
        public readonly Cell?[] Aim = new Cell?[3];
        public const int StartIndex = 9;
        public int Head { get; private set; } = StartIndex;
        public int Index(int i) => Head - 4*i;
        public int Turn { get; private set; } = 1;
        public Phase State { get; private set; }
        public Cell[] Shot { get; private set; }
        public int Shooter { get; private set; }
        public Pose Car(int i) => Track[Index(i)];
        public bool Inside(Cell h) => h.Q >= 0 && h.Q < rules.width && h.R >= 0 && h.R < rules.height;
        public int At(Cell h)
        {
            for (int i=0; i<3; i++) if (Car(i).Distance(h)==0) return i;
            return -1;
        }

        public Battle(Rules settings)
        {
            rules = settings;
            random = new Random(rules.seed);
            Hp = new[] {rules.engine, rules.wagon, rules.wagon};
            int x = rules.width/2-4;
            for (int y=0;y<=11;y++) Track.Add(new Pose(x,y,0));
            for (int j=1;j<=4;j++) Track.Add(new Pose(x+j,12,1));
            for (int y=13;y<=17;y++) Track.Add(new Pose(x+6,y,0));
            for (int j=4;j>=1;j--) Track.Add(new Pose(x+j,18,3));
            for (int y=19;y<=rules.height-3;y++) Track.Add(new Pose(x,y,0));
            foreach (var pose in Track) Rails.UnionWith(pose.Cells());
            Spawn(rules.initial);
        }

        public bool InRange(int car, Cell target)
        {
            var p=Car(car);
            int dx=2*target.Q-p.CX, dy=2*target.R-p.CY;
            return Inside(target) && dx*dx+dy*dy<=4*rules.range*rules.range;
        }

        // Grid traversal from a half-cell centre to the target centre.
        // Compare boundary crossing times by cross multiplication.
        public IEnumerable<Cell> Ray(int car, Cell target)
        {
            if (!InRange(car,target)) yield break;
            var p=Car(car);
            int dx=2*target.Q-p.CX, dy=2*target.R-p.CY;
            int sx=Math.Sign(dx), sy=Math.Sign(dy);
            int x=(p.CX+(sx>0 ? 1 : 0))/2, y=(p.CY+(sy>0 ? 1 : 0))/2;
            int tx=Math.Abs(2*x+sx-p.CX), ty=Math.Abs(2*y+sy-p.CY);
            while (true)
            {
                yield return new Cell(x,y);
                if (x==target.Q && y==target.R) yield break;
                int cmp=tx*Math.Abs(dy)-ty*Math.Abs(dx);
                if (sx!=0 && (sy==0 || cmp<=0)) { x+=sx; tx+=2; }
                if (sy!=0 && (sx==0 || cmp>=0)) { y+=sy; ty+=2; }
            }
        }

        public bool Plan(int car, Cell? target)
        {
            if (State!=Phase.Planification || car<1 || car>2 || Hp[car]<=0) return false;
            if (target.HasValue && !InRange(car,target.Value)) return false;
            Aim[car]=target;
            return true;
        }

        void Spawn(int count)
        {
            for (int i=0; i<count; i++)
            {
                var options = new List<Cell>();
                for (int y=0; y<rules.height; y++)
                {
                    int rail = Track.First(p=>y>=p.Y && y<p.Y+p.Height).X;
                    for (int x=0; x<rules.width; x++)
                    {
                        var h = new Cell(x,y);
                        bool onRail = Rails.Contains(h);
                        if (i==0 ? !onRail : onRail || (x-rail)*(i%2==0 ? -1 : 1)<=0) continue;
                        if (Enemies.Contains(h)) continue;
                        int distance = Enumerable.Range(0,3).Min(j=>Car(j).Distance(h));
                        if (distance>=Math.Max(1,rules.clearance) && distance<=Math.Max(6,rules.clearance))
                            options.Add(h);
                    }
                }
                if (options.Count==0 && i==0) count++;
                if (options.Count>0) Enemies.Add(options[random.Next(options.Count)]);
            }
        }

        // Breadth-first search carries the first step to a free attack position.
        Cell Approach(Cell start, Pose target)
        {
            var seen = new HashSet<Cell>(Enemies);
            var queue = new Queue<(Cell cell, Cell first)>();
            queue.Enqueue((start,start));
            while (queue.Count>0)
            {
                var node = queue.Dequeue();
                for (int d=0; d<4; d++)
                {
                    var h = node.cell.Step(d);
                    if (!Inside(h) || At(h)>=0 || !seen.Add(h)) continue;
                    var first = node.cell.Equals(start) ? h : node.first;
                    if (target.Distance(h)==1) return first;
                    queue.Enqueue((h,first));
                }
            }
            return start;
        }

        void Act()
        {
            for (int i=0; i<Enemies.Count && Hp[0]>0; i++)
            {
                Cell h = Enemies[i];
                int target = Enumerable.Range(0,3).Where(j=>Hp[j]>0)
                    .OrderBy(j=>Car(j).Distance(h)).First();
                if (Car(target).Distance(h)==1)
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
                if (Hp[i]<=0 || !Aim[i].HasValue) continue;
                Shooter = i;
                Shot = Ray(i,Aim[i].Value).ToArray();
                yield return State = Phase.Tir;
                Enemies.RemoveAll(h=>Shot.Contains(h));
                Aim[i] = null;
            }
            int crushed = Enemies.RemoveAll(h=>Track[Head+1].Distance(h)==0);
            Hp[0] = Math.Max(0,Hp[0]-crushed*rules.collision);
            if (Hp[0]>0)
            {
                Head++;
                // A wagon can sweep a flank that the engine cleared earlier.
                Enemies.RemoveAll(h=>At(h)>0);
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
