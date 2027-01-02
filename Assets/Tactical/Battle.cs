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
        public bool allSkillsForTesting;
        public bool gastricEnabled = true;
        public bool variedEnemies;
        // Off for older saved runs; enabled explicitly for newly started campaigns.
        public bool variableEnemyHealth;
        public int minimumShotDamage = 5, maximumShotDamage = 15;
        public bool enableSwitch;
        public bool enableFog;
        public int visionRange = 6;
        public int nestCount;
        public int nestInterval = 2;
        public int corpseLifetime = 2;
        public int obstacleCount;
        public int objectiveReward = 5;
        public int startingWagons = 2;
        public int width = 15, height = 25, seed = 31;
        public int initial = 12, wave = 5, interval = 2, clearance = 3;
        public int engine = 24, wagon = 10, range = 7, collision = 1, attack = 1;
    }

    public enum EnemyKind { Grouillant, Coureur, Cracheur, Explosif }

    public enum Upgrade { Hull, Repair, WagonActions, WagonRepair, WagonHealth, Triple, Explosif, Flaque, Vitality }

    public enum BallistaSkill { Trait, Triple, Explosif, Crachat, Flaque }

    public enum Phase { Planification, Validation, Tir, Convoi, Monstres, Renforts, Bilan, Victoire, Défaite }

    // Presentation data for a resolved enemy action; it does not change the combat rules.
    public sealed class EnemyAction
    {
        public EnemyKind Kind { get; }
        public Hex[] Path { get; }
        public int Target { get; }
        public bool Attacked => Target>=0;
        public bool Removed { get; }
        public EnemyAction(EnemyKind kind, Hex[] path, int target, bool removed)
        { Kind=kind; Path=path; Target=target; Removed=removed; }
    }

    public class Battle
    {
        readonly Rules rules;
        readonly Random random;
        readonly Random rewardRandom;
        readonly Random damageRandom;
        public readonly List<Hex> Track = new List<Hex>();
        public bool HasSwitch => rules.enableSwitch;
        public int SwitchIndex => DepartureIndex+1;
        public Hex BranchStart => Track[SwitchIndex];
        public Hex DefaultBranch { get; private set; }
        public Hex AlternateBranch { get; private set; }
        public Hex BranchEnd => Track[SwitchIndex+2];
        public Hex Lever { get; private set; }
        public bool AlternateSelected { get; private set; }
        public bool SwitchLocked => Head>=SwitchIndex;
        public bool IsRail(Hex h) => Track.Contains(h) ||
            HasSwitch && (h.Equals(DefaultBranch) || h.Equals(AlternateBranch));
        public readonly List<Hex> Enemies = new List<Hex>();
        public readonly List<EnemyAction> LastEnemyActions = new List<EnemyAction>();
        public readonly Dictionary<Hex,int> Nests = new Dictionary<Hex,int>();
        public readonly Dictionary<Hex,int> Obstacles = new Dictionary<Hex,int>();
        // Each value is the turn at the end of which one corpse expires.
        public readonly Dictionary<Hex,List<int>> Corpses = new Dictionary<Hex,List<int>>();
        readonly Dictionary<Hex,EnemyKind> enemyKinds = new Dictionary<Hex,EnemyKind>();
        readonly Dictionary<Hex,int> enemyHealth = new Dictionary<Hex,int>();
        public int LastShotDamage { get; private set; }
        public int EnemyMaxHealth(Hex cell)
        {
            if (!rules.variableEnemyHealth) return 1;
            switch (KindAt(cell))
            {
                case EnemyKind.Coureur: return 8;
                case EnemyKind.Cracheur: return 10;
                case EnemyKind.Explosif: return 12;
                default: return 5;
            }
        }
        public int EnemyHealth(Hex cell) => !Enemies.Contains(cell) ? 0 :
            enemyHealth.TryGetValue(cell,out int health) ? health : EnemyMaxHealth(cell);
        public EnemyKind KindAt(Hex cell) => enemyKinds.TryGetValue(cell,out var kind) ? kind : EnemyKind.Grouillant;
        public bool AddEnemy(Hex cell, EnemyKind kind)
        {
            if (!Enum.IsDefined(typeof(EnemyKind),kind) || !Inside(cell) || At(cell)>=0 || Nests.ContainsKey(cell) || Obstacles.ContainsKey(cell) || Enemies.Contains(cell)) return false;
            Enemies.Add(cell);
            if (kind!=EnemyKind.Grouillant) enemyKinds[cell]=kind;
            enemyHealth[cell]=EnemyMaxHealth(cell);
            return true;
        }
        void LeaveCorpse(Hex cell)
        {
            if (rules.corpseLifetime<=0) return;
            if (!Corpses.TryGetValue(cell,out var remains))
                Corpses[cell]=remains=new List<int>();
            remains.Add(Turn+rules.corpseLifetime);
        }

        int RemoveEnemies(Predicate<Hex> predicate, bool leaveCorpse = true)
        {
            var defeated=Enemies.Where(h=>predicate(h)).ToArray();
            foreach (var cell in defeated)
            {
                enemyKinds.Remove(cell);
                enemyHealth.Remove(cell);
                if (leaveCorpse) LeaveCorpse(cell);
            }
            return Enemies.RemoveAll(predicate);
        }

        int DamageEnemies(Predicate<Hex> affected, int damage)
        {
            var defeated=new HashSet<Hex>();
            foreach (var cell in Enemies.Where(h=>affected(h)))
            {
                int remaining=Math.Max(0,EnemyHealth(cell)-damage);
                if (remaining==0) defeated.Add(cell);
                else enemyHealth[cell]=remaining;
            }
            return RemoveEnemies(h=>defeated.Contains(h));
        }

        void ConsumeCorpse(Hex cell)
        {
            if (!Corpses.TryGetValue(cell,out var remains)) return;
            Biomass+=remains.Count;
            Corpses.Remove(cell);
        }

        void ExpireCorpses()
        {
            foreach (var cell in Corpses.Keys.ToArray())
            {
                Corpses[cell].RemoveAll(expiry=>expiry<=Turn);
                if (Corpses[cell].Count==0) Corpses.Remove(cell);
            }
        }

        public readonly int[] Hp;
        public readonly int[] ActionPoints;
        public readonly int[] MaximumActions;
        public readonly int[] MaximumHealth;
        readonly HashSet<BallistaSkill>[] learned;
        public readonly List<Upgrade> Offers = new List<Upgrade>();
        public int PendingRewards { get; private set; }
        public readonly Dictionary<Hex,int> Acid = new Dictionary<Hex,int>();
        public int Experience { get; private set; }
        public int Biomass { get; private set; }
        public int InitialNests { get; private set; }
        public int DestroyedNests { get; private set; }
        public bool NestObjectiveComplete => InitialNests>0 && DestroyedNests>=InitialNests;
        public bool RouteObjectiveComplete { get; private set; }
        public readonly int[] WagonLevels;
        public bool Supports(int car, BallistaSkill skill) =>
            Compatible(car,skill) && learned[car].Contains(skill);
        public bool CanReceive(int car, Upgrade upgrade)
        {
            if (car<1 || car>=CarCount) return false;
            var skill=upgrade==Upgrade.Triple ? BallistaSkill.Triple :
                      upgrade==Upgrade.Explosif ? BallistaSkill.Explosif : BallistaSkill.Flaque;
            return Compatible(car,skill) && !learned[car].Contains(skill);
        }
        public int Level { get; private set; } = 1;
        public int UltimateCharge { get; private set; }
        public bool UltimateUsed { get; private set; }
        public bool IsGastric(int car) => rules.gastricEnabled && car>0 && car%2==0;
        public bool Compatible(int car, BallistaSkill skill) => car>0 && car<CarCount &&
            (IsGastric(car) ? skill==BallistaSkill.Crachat || skill==BallistaSkill.Flaque :
             skill==BallistaSkill.Trait || skill==BallistaSkill.Triple || skill==BallistaSkill.Explosif);

        public const int MaxWagons = 5;
        public int CarCount { get; private set; }
        public int DepartureIndex { get; }
        public const int StartIndex = 7;
        public int Head { get; private set; }
        public int Index(int i) => Head - 2*i;
        public int Turn { get; private set; } = 1;
        public Phase State { get; private set; }
        public Hex[] Shot { get; private set; }
        public Hex Car(int i) => Track[Index(i)];
        public Hex Rear(int i) => Track[Index(i)-1];
        public int Gap(int i, Hex h) => Math.Min(Car(i).Distance(h),Rear(i).Distance(h));
        public int Shooter { get; private set; }
        readonly HashSet<Hex> explored = new HashSet<Hex>();
        public bool Visible(Hex cell) => Inside(cell) && (!rules.enableFog ||
            Enumerable.Range(0,CarCount).Any(i=>Gap(i,cell)<=Math.Max(1,rules.visionRange)));
        public bool Explored(Hex cell) => Inside(cell) && (!rules.enableFog || explored.Contains(cell));
        void Reveal()
        {
            if (!rules.enableFog) return;
            for (int x=0;x<rules.width;x++)
            for (int y=0;y<rules.height;y++)
            {
                var cell=Hex.Cell(x,y);
                if (Visible(cell)) explored.Add(cell);
            }
        }


        // Doubled axial coordinates keep the midpoint between cells exact.
        Hex Midpoint2(int i) => new Hex(Car(i).Q+Rear(i).Q,Car(i).R+Rear(i).R);
        public bool Inside(Hex h) => h.Q >= 0 && h.Q < rules.width && h.Row >= 0 && h.Row < rules.height;
        public int At(Hex h)
        {
            for (int i=0; i<CarCount; i++) if (Gap(i,h)==0) return i;
            return -1;
        }

        public Battle(Rules settings)
        {
            rules = settings;
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (settings.width<9 || settings.height<21)
                throw new ArgumentOutOfRangeException(nameof(settings), "La carte doit faire au moins 9 × 21 cases.");
            random = new Random(rules.seed);
            rewardRandom = new Random(unchecked(rules.seed ^ 0x39A74C1));
            // Separate stream keeps wave generation stable and makes replays deterministic.
            damageRandom = new Random(unchecked(rules.seed ^ 0x2B63F197));
            CarCount = 1 + Math.Max(0, Math.Min(MaxWagons, rules.startingWagons));
            DepartureIndex = Math.Max(StartIndex, 2*CarCount-1);
            Head = DepartureIndex;
            Hp = Enumerable.Repeat(rules.wagon, CarCount).ToArray();
            Hp[0] = rules.engine;
            ActionPoints = new int[CarCount];
            WagonLevels = new int[CarCount];
            MaximumActions = Enumerable.Repeat(2,CarCount).ToArray();
            MaximumHealth = (int[])Hp.Clone();
            learned = new HashSet<BallistaSkill>[CarCount];
            for (int car=1;car<CarCount;car++)
                {
                learned[car]=new HashSet<BallistaSkill> { IsGastric(car) ? BallistaSkill.Crachat : BallistaSkill.Trait };
                if (rules.allSkillsForTesting)
                    foreach (BallistaSkill skill in Enum.GetValues(typeof(BallistaSkill)))
                        if (Compatible(car,skill)) learned[car].Add(skill);
            }
            RestoreActions();
            Hex p = Hex.Cell(rules.width/2, 0);
            Track.Add(p);
            void Run(int direction, int length)
            {
                for (int i=0; i<length; i++) Track.Add(p = p.Step(direction));
            }
            Run(0, DepartureIndex+2);
            Run(1,2);
            Run(0,3);
            Run(5,4);
            Run(0,3);
            Run(1,2);
            Run(0,rules.height-2-p.Row);
            if (HasSwitch)
            {
                DefaultBranch=Track[SwitchIndex+1];
                AlternateBranch=BranchStart.Step(1);
                Lever=BranchStart.Step(4);
                if (!Inside(AlternateBranch) || !Inside(Lever) || Track.Contains(AlternateBranch) || Track.Contains(Lever))
                    throw new InvalidOperationException("Emplacement d’aiguillage invalide.");
            }
            Reveal();
            CreateNests();
            InitialNests=Nests.Count;
            CreateObstacles();
            Spawn(rules.initial);
        }

        public bool InRange(int car, Hex target)
        {
            var centre=Midpoint2(car);
            int q=2*target.Q-centre.Q, r=2*target.R-centre.R;
            // Squared Euclidean distance in units of neighbouring centre spacing.
            return Inside(target) && q*q+q*r+r*r<=4*rules.range*rules.range;
        }

        // Clip a segment against the three pairs of parallel hex sides.
        // A shared edge counts for both cells, an isolated vertex for neither.
        static bool Clip(int slope, int offset, ref double enter, ref double exit)
        {
            if (slope==0) return Math.Abs(offset)<=2;
            double a=(offset-2)/(double)slope, b=(offset+2)/(double)slope;
            enter=Math.Max(enter,Math.Min(a,b));
            exit=Math.Min(exit,Math.Max(a,b));
            return enter<exit;
        }

        public IEnumerable<Hex> Ray(int car, Hex target)
        {
            if (!InRange(car,target)) yield break;
            var centre=Midpoint2(car);
            int dq=2*target.Q-centre.Q, dr=2*target.R-centre.R;
            var hits=new List<(double time, Hex cell)>();
            int minQ=Math.Min(target.Q,Math.Min(Car(car).Q,Rear(car).Q));
            int maxQ=Math.Max(target.Q,Math.Max(Car(car).Q,Rear(car).Q));
            int minR=Math.Min(target.R,Math.Min(Car(car).R,Rear(car).R));
            int maxR=Math.Max(target.R,Math.Max(Car(car).R,Rear(car).R));
            for (int x=minQ;x<=maxQ;x++)
            for (int y=minR;y<=maxR;y++)
            {
                var cell=new Hex(x,y);
                if (!Inside(cell)) continue;
                int q=2*x-centre.Q, r=2*y-centre.R;
                double enter=0, exit=1;
                if (Clip(2*dq+dr,2*q+r,ref enter,ref exit) &&
                    Clip(dq+2*dr,q+2*r,ref enter,ref exit) &&
                    Clip(dq-dr,q-r,ref enter,ref exit))
                    hits.Add((enter,cell));
            }
            foreach (var hit in hits.OrderBy(h=>h.time).ThenBy(h=>h.cell.Q).ThenBy(h=>h.cell.R))
            {
                yield return hit.cell;
                if (Obstacles.ContainsKey(hit.cell)) yield break;
            }
        }

        void RestoreActions()
        {
            for (int car=1; car<CarCount; car++) ActionPoints[car]=MaximumActions[car];
        }

        public bool CanAct => State==Phase.Planification && PendingRewards==0 && (UltimateCharge>=5 && !UltimateUsed ||
            Enumerable.Range(1,CarCount-1).Any(car=>Hp[car]>0 && ActionPoints[car]>0));

        public int Cost(BallistaSkill skill) => skill==BallistaSkill.Trait || skill==BallistaSkill.Crachat ? 1 : 2;

        public bool CanTarget(int car, Hex target, BallistaSkill skill)
        {
            if (!Enum.IsDefined(typeof(BallistaSkill),skill) || !Supports(car,skill) ||
                !InRange(car,target) || !Visible(target)) return false;
            if (skill!=BallistaSkill.Triple) return true;
            var centre=Midpoint2(car);
            int q=2*target.Q-centre.Q, r=2*target.R-centre.R;
            return q*q+q*r+r*r<=64;
        }

        // Ray order is deterministic even when the trajectory runs along a shared edge.
        public Hex ExplosiveImpact(int car, Hex target)
        {
            foreach (var cell in Ray(car,target))
                if (Enemies.Contains(cell) || Nests.ContainsKey(cell) || Obstacles.ContainsKey(cell)) return cell;
            return target;
        }

        // The visible projectiles use the same targets as the damage calculation.
        public Hex[] ProjectileTargets(int car, Hex target, BallistaSkill skill)
        {
            if (!CanTarget(car,target,skill)) return Array.Empty<Hex>();
            if (skill==BallistaSkill.Explosif) return new[]{ExplosiveImpact(car,target)};
            if (skill!=BallistaSkill.Triple) return new[]{target};
            var centre=Midpoint2(car);
            int dq=2*target.Q-centre.Q, dr=2*target.R-centre.R;
            var candidates=Enumerable.Range(0,6).Select(d=>target.Step(d))
                .Where(h=>CanTarget(car,h,skill)).ToArray();
            int Cross(Hex h) => (h.Q-target.Q)*dr-(h.R-target.R)*dq;
            var neighbours=new List<Hex>();
            var left=candidates.Where(h=>Cross(h)>0).OrderBy(h=>Cross(h)).ToArray();
            var right=candidates.Where(h=>Cross(h)<0).OrderBy(h=>-Cross(h)).ToArray();
            if (left.Length>0) neighbours.Add(left[0]);
            if (right.Length>0) neighbours.Add(right[0]);
            return new[]{target}.Concat(neighbours).ToArray();
        }

        public IEnumerable<Hex> Affected(int car, Hex target, BallistaSkill skill)
        {
            var targets=ProjectileTargets(car,target,skill);
            if (targets.Length==0) return Enumerable.Empty<Hex>();
            if (skill==BallistaSkill.Explosif || skill==BallistaSkill.Crachat || skill==BallistaSkill.Flaque)
            {
                Hex impact=targets[0];
                return Enumerable.Range(0,6).Select(d=>impact.Step(d)).Append(impact).Where(Inside).Distinct();
            }
            return targets.SelectMany(h=>Ray(car,h)).Distinct();
        }

        public bool Fire(int car, Hex target, BallistaSkill skill = BallistaSkill.Trait)
        {
            if (State!=Phase.Planification || PendingRewards>0 || !CanTarget(car,target,skill) ||
                Hp[car]<=0 || ActionPoints[car]<Cost(skill)) return false;
            bool activatesSwitch=HasSwitch && target.Equals(Lever) && !SwitchLocked &&
                skill==BallistaSkill.Trait;
            Shooter=car;
            Shot=Affected(car,target,skill).ToArray();
            ActionPoints[car]-=Cost(skill);
            if (activatesSwitch && Shot.Contains(Lever))
            {
                AlternateSelected=!AlternateSelected;
                Track[SwitchIndex+1]=AlternateSelected ? AlternateBranch : DefaultBranch;
            }
            // Consume existing remains before creating new casualties.
            if (skill==BallistaSkill.Explosif)
                foreach (var remains in Corpses.Keys.Where(h=>Shot.Contains(h)).ToArray())
                    ConsumeCorpse(remains);
            int minimum=Math.Max(1,Math.Min(rules.minimumShotDamage,1000));
            int maximum=Math.Max(minimum,Math.Min(rules.maximumShotDamage,1000));
            LastShotDamage=rules.variableEnemyHealth ? damageRandom.Next(minimum,maximum+1) : 1;
            int defeated=DamageEnemies(h=>Shot.Contains(h),LastShotDamage);
            foreach (var obstacle in Obstacles.Keys.Where(h=>Shot.Contains(h)).ToArray())
            {
                Obstacles[obstacle]--;
                if (Obstacles[obstacle]<=0) Obstacles.Remove(obstacle);
            }
            foreach (var nest in Nests.Keys.Where(h=>Shot.Contains(h)).ToArray())
            {
                Nests[nest]--;
                if (Nests[nest]<=0)
                {
                    Nests.Remove(nest);
                    Biomass+=3;
                    DestroyedNests++;
                    if (NestObjectiveComplete) Biomass+=Math.Max(0,rules.objectiveReward);
                }
            }
            GainExperience(defeated);
            if (skill==BallistaSkill.Flaque)
                foreach (var cell in Shot) Acid[cell]=2;
            return true;
        }

        void GainExperience(int amount)
        {
            Experience+=amount;
            Biomass+=amount;
            while (Experience>=Level*5)
            {
                Experience-=Level*5;
                Level++;
                PendingRewards++;
            }
            if (PendingRewards>0 && Offers.Count==0) RollOffers();
        }

        void RollOffers()
        {
            var pool = new List<Upgrade> { Upgrade.Hull, Upgrade.Vitality };
            if (Hp[0]<MaximumHealth[0]) pool.Add(Upgrade.Repair);
            if (CarCount>1)
            {
                pool.AddRange(new[] { Upgrade.WagonActions, Upgrade.WagonHealth });
                if (Enumerable.Range(1,CarCount-1).Any(car=>Hp[car]<MaximumHealth[car])) pool.Add(Upgrade.WagonRepair);
            }
            foreach (var upgrade in new[]{Upgrade.Triple, Upgrade.Explosif, Upgrade.Flaque})
                if (Enumerable.Range(1,CarCount-1).Any(car=>CanReceive(car,upgrade))) pool.Add(upgrade);
            Offers.Clear();
            while (Offers.Count<3)
            {
                if (pool.Count==0) pool.Add(Upgrade.Repair);
                int index=rewardRandom.Next(pool.Count);
                Offers.Add(pool[index]);
                pool.RemoveAt(index);
            }
        }

        public bool ChooseUpgrade(int offer, int car)
        {
            if (State!=Phase.Planification || PendingRewards==0 || offer<0 || offer>=Offers.Count) return false;
            Upgrade upgrade=Offers[offer];
            bool skill=upgrade==Upgrade.Triple || upgrade==Upgrade.Explosif || upgrade==Upgrade.Flaque;
            bool wagon=skill || upgrade==Upgrade.WagonActions || upgrade==Upgrade.WagonRepair || upgrade==Upgrade.WagonHealth;
            if (skill && !CanReceive(car,upgrade)) return false;
            if (wagon && (car<1 || car>=CarCount)) return false;
            if (upgrade==Upgrade.WagonRepair && Hp[car]>=MaximumHealth[car]) return false;
            switch (upgrade)
            {
                case Upgrade.Triple: learned[car].Add(BallistaSkill.Triple); break;
                case Upgrade.Explosif: learned[car].Add(BallistaSkill.Explosif); break;
                case Upgrade.Flaque: learned[car].Add(BallistaSkill.Flaque); break;
                case Upgrade.Hull: MaximumHealth[0]+=3; Hp[0]+=3; break;
                case Upgrade.Vitality: MaximumHealth[0]+=1; Hp[0]+=1; break;
                case Upgrade.Repair: Hp[0]=Math.Min(MaximumHealth[0],Hp[0]+5); break;
                case Upgrade.WagonActions: MaximumActions[car]++; ActionPoints[car]++; break;
                case Upgrade.WagonRepair: Hp[car]=Math.Min(MaximumHealth[car],Hp[car]+5); break;
                case Upgrade.WagonHealth: MaximumHealth[car]+=3; Hp[car]+=3; break;
            }
            PendingRewards--;
            Offers.Clear();
            if (PendingRewards>0) RollOffers();
            return true;
        }

        public int WagonLevelCost(int car) =>
            car>0 && car<CarCount ? 3 + WagonLevels[car]*2 : int.MaxValue;

        public bool UpgradeWagon(int car)
        {
            if (State!=Phase.Planification || PendingRewards>0 || car<1 || car>=CarCount ||
                Biomass<WagonLevelCost(car)) return false;
            Biomass-=WagonLevelCost(car);
            WagonLevels[car]++;
            MaximumHealth[car]+=2;
            Hp[car]+=2;
            return true;
        }

        public bool UseUltimate()
        {
            if (State!=Phase.Planification || PendingRewards>0 || UltimateUsed || UltimateCharge<5) return false;
            UltimateUsed=true;
            UltimateCharge=0;
            GainExperience(RemoveEnemies(h=>Gap(0,h)<=2));
            return true;
        }

        public IEnumerable<Hex> Danger(bool visibleOnly = false)
        {
            return Enemies.Where(enemy=>!visibleOnly || Visible(enemy)).SelectMany(enemy =>
            {
                int range=KindAt(enemy)==EnemyKind.Cracheur ? 3 : 1;
                var cells=new List<Hex>();
                for (int x=0;x<rules.width;x++)
                for (int y=0;y<rules.height;y++)
                {
                    var cell=Hex.Cell(x,y);
                    if (enemy.Distance(cell)<=range) cells.Add(cell);
                }
                return cells;
            }).Where(cell=>!visibleOnly || Visible(cell)).Distinct();
        }

        void CreateNests()
        {
            var candidates=new List<Hex>();
            for (int y=0;y<rules.height;y++)
            for (int x=0;x<rules.width;x++)
            {
                var h=Hex.Cell(x,y);
                if (!IsRail(h) && (!HasSwitch || !h.Equals(Lever)) && Enumerable.Range(0,CarCount).Min(i=>Gap(i,h))>=5)
                    candidates.Add(h);
            }
            for (int i=0;i<Math.Max(0,rules.nestCount) && candidates.Count>0;i++)
            {
                int chosen=random.Next(candidates.Count);
                Hex cell=candidates[chosen];
                Nests[cell]=2;
                candidates.RemoveAll(h=>h.Distance(cell)<4);
            }
        }

        void CreateObstacles()
        {
            var candidates=new List<Hex>();
            for (int y=0;y<rules.height;y++)
            for (int x=0;x<rules.width;x++)
            {
                var cell=Hex.Cell(x,y);
                if (!IsRail(cell) && !Nests.ContainsKey(cell) &&
                    (!HasSwitch || !cell.Equals(Lever)) &&
                    Enumerable.Range(0,CarCount).Min(i=>Gap(i,cell))>=3)
                    candidates.Add(cell);
            }
            for (int i=0;i<Math.Max(0,rules.obstacleCount) && candidates.Count>0;i++)
            {
                int index=random.Next(candidates.Count);
                var cell=candidates[index];
                Obstacles[cell]=2;
                candidates.RemoveAll(h=>h.Distance(cell)<2);
            }
        }

        void SpawnFromNests()
        {
            foreach (var nest in Nests.Keys.OrderBy(h=>h.Q).ThenBy(h=>h.R))
            {
                var candidates=Enumerable.Range(0,6).Select(d=>nest.Step(d))
                    .Where(h=>Inside(h) && At(h)<0 && !Enemies.Contains(h) && !Nests.ContainsKey(h) && !Obstacles.ContainsKey(h)).ToArray();
                if (candidates.Length==0) continue;
                Hex cell=candidates[random.Next(candidates.Length)];
                AddEnemy(cell,rules.variedEnemies ? (EnemyKind)random.Next(4) : EnemyKind.Grouillant);
            }
        }

        void Spawn(int count)
        {
            for (int i=0; i<count; i++)
            {
                var options = new List<Hex>();
                for (int y=0; y<rules.height; y++)
                {
                    int rail = Track.First(h=>h.Row==Math.Min(y,Track.Last().Row)).Q;
                    for (int x=0; x<rules.width; x++)
                    {
                        var h = Hex.Cell(x,y);
                        bool onRail = IsRail(h);
                        if (i==0 ? !onRail : onRail || (x-rail)*(i%2==0 ? -1 : 1)<=0) continue;
                        if (Enemies.Contains(h) || Nests.ContainsKey(h) || Obstacles.ContainsKey(h) || HasSwitch && h.Equals(Lever)) continue;
                        int distance = Enumerable.Range(0,CarCount).Min(j=>Gap(j,h));
                        if (distance>=Math.Max(1,rules.clearance) && distance<=Math.Max(6,rules.clearance))
                            options.Add(h);
                    }
                }
                if (options.Count==0 && i==0) count++;
                if (options.Count>0)
                {
                    var cell=options[random.Next(options.Count)];
                    var kind=rules.variedEnemies ? (EnemyKind)random.Next(4) : EnemyKind.Grouillant;
                    AddEnemy(cell,kind);
                }
            }
        }

        // Breadth-first search carries the first step to a free attack position.
        Hex Approach(Hex start, int target)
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
                    if (!Inside(h) || At(h)>=0 || Nests.ContainsKey(h) || Obstacles.ContainsKey(h) || !seen.Add(h)) continue;
                    var first = node.cell.Equals(start) ? h : node.first;
                    if (Gap(target,h)==1) return first;
                    queue.Enqueue((h,first));
                }
            }
            return start;
        }

        void DamageTrain(int target, int amount)
        {
            int damage=Math.Min(Hp[target],amount);
            Hp[target]-=damage;
            UltimateCharge=Math.Min(5,UltimateCharge+damage);
            if (target==0 || Hp[target]>0) return;
            for (int car=target; car<CarCount; car++)
            {
                Hp[car]=0;
                ActionPoints[car]=0;
            }
            CarCount=target;
            if (PendingRewards>0) RollOffers();
        }

        void Act()
        {
            LastEnemyActions.Clear();
            for (int i=0; i<Enemies.Count && Hp[0]>0; i++)
            {
                var cell=Enemies[i];
                var path=new List<Hex> {cell};
                var kind=KindAt(cell);
                int target=Enumerable.Range(0,CarCount).Where(j=>Hp[j]>0)
                    .OrderBy(j=>Gap(j,cell)).First();
                int distance=Gap(target,cell);
                if (distance==1 || kind==EnemyKind.Cracheur && distance<=3)
                {
                    DamageTrain(target,rules.attack);
                    LastEnemyActions.Add(new EnemyAction(kind,path.ToArray(),target,kind==EnemyKind.Explosif));
                    if (kind==EnemyKind.Explosif)
                    {
                        enemyKinds.Remove(cell);
                        enemyHealth.Remove(cell);
                        Enemies.RemoveAt(i--);
                        LeaveCorpse(cell);
                    }
                    continue;
                }

                int steps=kind==EnemyKind.Coureur ? 2 : 1;
                for (int step=0;step<steps;step++)
                {
                    var next=Approach(cell,target);
                    if (next.Equals(cell)) break;
                    enemyKinds.Remove(cell);
                    if (enemyHealth.TryGetValue(cell,out int health))
                    {
                        enemyHealth.Remove(cell);
                        enemyHealth[next]=health;
                    }
                    Enemies[i]=next;
                    path.Add(next);
                    if (kind!=EnemyKind.Grouillant) enemyKinds[next]=kind;
                    cell=next;
                    if (Gap(target,cell)==1) break;
                }
                LastEnemyActions.Add(new EnemyAction(kind,path.ToArray(),-1,false));
            }
        }

        public IEnumerable<Phase> Resolve()
        {
            if (State!=Phase.Planification || PendingRewards>0) yield break;
            yield return State = Phase.Validation;
            int crushed = RemoveEnemies(h=>h.Equals(Track[Head+1]),false);
            int collisionDamage=Math.Min(Hp[0],crushed*rules.collision);
            Hp[0] -= collisionDamage;
            UltimateCharge=Math.Min(5,UltimateCharge+collisionDamage);
            GainExperience(crushed);
            if (Hp[0]>0)
            {
                Head++;
                if (HasSwitch && AlternateSelected && !RouteObjectiveComplete && Car(0).Equals(AlternateBranch))
                {
                    RouteObjectiveComplete=true;
                    Biomass+=Math.Max(0,rules.objectiveReward);
                }
                ConsumeCorpse(Car(0));
                Reveal();
                yield return State = Phase.Convoi;
                GainExperience(DamageEnemies(h=>Acid.ContainsKey(h),rules.variableEnemyHealth ? 5 : 1));
                foreach (var cell in Acid.Keys.ToArray())
                {
                    Acid[cell]--;
                    if (Acid[cell]<=0) Acid.Remove(cell);
                }
                Act();
                yield return State = Phase.Monstres;
                if (Turn%Math.Max(1,rules.interval)==0) Spawn(rules.wave);
                if (Turn%Math.Max(1,rules.nestInterval)==0) SpawnFromNests();
                yield return State = Phase.Renforts;
            }
            ExpireCorpses();
            yield return State = Phase.Bilan;
            if (Hp[0]==0) State = Phase.Défaite;
            else if (Head==Track.Count-1) State = Phase.Victoire;
            else { Turn++; UltimateUsed=false; RestoreActions(); State = Phase.Planification; }
        }
    }
}
