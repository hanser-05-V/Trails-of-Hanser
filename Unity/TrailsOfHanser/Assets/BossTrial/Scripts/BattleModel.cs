using System;
using System.Collections.Generic;

namespace Hanser.Battle
{
    public class Unit
    {
        public int id, hp, maxHp, shield, mark;
        public string name;
        public float x, z;
        public bool Alive { get { return hp > 0; } }
    }

    public class Card
    {
        public int id, owner, cost, target;
        public string name, description, brief;
        public int shape, power, stagger, burst, charge, partyHeal, partyShield, weaken, self;
        public bool mark;
        public Cadenza variation;
        public float radius;
        public bool Attacks => shape!=2 && shape!=7 && shape!=8;
        public bool Moves => shape>=0 && shape<=3;
        public Card ForSlot(int index)
        {
            var card=(Card)MemberwiseClone();
            card.id=index;
            card.owner=index/3;
            return card;
        }
    }

    public class Intent
    {
        public string name, description;
        public int kind, target = -1, damage;
        public float x, z, radius, inner, endX, endZ, dirX, dirZ, angle, length;
        public bool Area => kind==1 || kind>=5;
        public bool Attacks => kind!=3 && kind!=4;
        public bool blocked, sealedMove, decoy;
        public int ripples;
        public float leftX, leftZ, rightX, rightZ;
        public Intent Copy() => (Intent)MemberwiseClone();
    }

    // 单场战斗。手牌中保存技能 ID，外部操作使用手牌下标。所有坐标为战场坐标。
    public partial class BattleModel
    {
        public Unit[] units;
        public List<int> hand = new List<int>(5);
        public Card[] cards;
        public Intent intent;
        public int round = 1, phase = 1, energy, maxEnergy = 4, charge;
        public int poise, maxPoise = 170, drawCount, discardCount;
        public bool won, lost, interlude;

        const int Boss = 3;
        const float Sweep = 3.82f, Rain = 2.62f;
        readonly Random random;
        readonly List<int> draw = new List<int>();
        readonly List<int> discard = new List<int>();
        int phaseStart, baseDamage, wedgeBonus;

        public BattleModel(int seed=1,int[] team=null,int encounter=0,bool expert=false,int charms=0)
        {
            if(encounter<0 || encounter>=Roster.Stages.Length) throw new ArgumentOutOfRangeException("encounter");
            stage=encounter;
            this.expert=expert;
            this.charms=charms;
            this.team=(int[])(team??Stage.recommended).Clone();
            if(this.team.Length!=3 || new HashSet<int>(this.team).Count!=3 ||
                Array.Exists(this.team,k=>k<0 || k>=Roster.Heroes.Length))
                throw new ArgumentException("需要三名不同的队员","team");
            random=new Random(seed);
            units=new[]
            {
                Fighter(0, Hero(0).name, Hero(0).hp, -1.18f, -.73f),
                Fighter(1, Hero(1).name, Hero(1).hp, -3.58f, 1.52f),
                Fighter(2, Hero(2).name, Hero(2).hp, 1.48f, -2.38f),
                Fighter(3, Stage.name, Stage.hp*(expert?120:100)/100, 2.42f, 1.19f),
                Fighter(4, Stage.minion, Stage.addHp+(expert?6:0), -.65f, 2.51f),
                Fighter(5, Stage.minion, Stage.addHp+(expert?6:0), -4.52f, -1.33f)
            };
            cards=new Card[9];
            for(int i=0;i<9;i++)
            {
                cards[i]=Hero(i/3).deck[i%3].ForSlot(i);
                variations[i]=Roster.Alternate(this.team[i/3],i);
            }
            poise=maxPoise=Stage.armor+(expert?20:0);
            if(Has(Charm.Encore)) GainCharge(55);
            if(Has(Charm.Cannon)) Deploy(units[Boss].x,units[Boss].z,2.4f);
            RoundStart();
            // 三人首轮均有牌，优先给出可串联的两组基础技能。
            hand.AddRange(new[]{Opening(2,0),Opening(0,1),Opening(0,0),Opening(1,0),Opening(1,1)});
            foreach (Card card in cards)
            {
                draw.Add(card.id);
                if (!hand.Contains(card.id)) draw.Add(card.id);
            }
            Shuffle();
            drawCount = draw.Count;
            PlanAttack();
        }

        static readonly int[,] StartPair=
        {
            {0,1},{0,2},{0,2},{0,1},{0,2},{0,1},
            {0,1},{2,1},{0,1},{0,1},{1,2},{2,1}
        };
        int Opening(int slot,int index) => slot*3+StartPair[team[slot],index];

        static Unit Fighter(int id, string name, int hp, float x, float z)
        {
            return new Unit { id = id, name = name, hp = hp, maxHp = hp, x = x, z = z };
        }

        bool Active { get { return !won && !lost && !interlude; } }

        bool ValidTarget(Card card, int id)
        {
            if (card.target == 0) return id == -1;
            return id >= 0 && id < units.Length && units[id].Alive &&
                   (card.target == 1 ? id >= Boss : id < Boss);
        }

        public bool CanPlay(int handIndex, int targetId, bool vary=false)
        {
            if (!Active || handIndex < 0 || handIndex >= hand.Count) return false;
            Card card=InSlot(handIndex,vary);
            if(card==null || (vary && (VariationLock(handIndex)!=null ||
                card.variation==Cadenza.Freeze && targetId!=Boss))) return false;
            return units[card.owner].Alive && energy >= card.cost && ValidTarget(card, targetId);
        }

        static float DistanceSq(float x, float z, Unit other)
        {
            float dx = x - other.x, dz = z - other.z;
            return dx * dx + dz * dz;
        }

        bool Free(int mover, float x, float z)
        {
            foreach (Unit u in units)
                if (u.id != mover && u.Alive && DistanceSq(x, z, u) < 1.6f)
                    return false;
            return true;
        }

        // 优先保留技能设定的落点。若被占用，沿周围的圆弧寻找空位，无需格子。
        void Landing(int mover, ref float x, ref float z, bool retreat = false)
        {
            float cx = x, cz = z;
            bool dodge=retreat && intent.Area && Threatened(mover);
            // 先寻找能脱离预警的空位；无解时优先保证不叠人。
            for(int pass=dodge ? 0 : 1;pass<=1;pass++)
            for(int i=0;i<=72;i++)
            {
                double angle=i*Math.PI/6;
                float r=i==0 ? 0 : 1.4f+(i-1)/12*.8f;
                x=Clip(cx+r*(float)Math.Cos(angle),5.87f);
                z=Clip(cz+r*(float)Math.Sin(angle),2.85f);
                if(pass==0 && ThreatAt(mover,x,z)) continue;
                if(Free(mover,x,z)) return;
            }
            x=units[mover].x;
            z=units[mover].z;
        }

        public void Preview(int handIndex, int targetId, out float x, out float z, out float radius)
        {
            var plan = Plan(handIndex, targetId);
            x = plan == null ? 0 : plan.x;
            z = plan == null ? 0 : plan.z;
            radius = plan == null ? 0 : plan.radius;
        }

        public void Play(int handIndex, int targetId)
        {
            Play(Plan(handIndex, targetId));
        }

        // 施放时复用瞄准时计算好的几何区域、命中名单和落点。
        public void Play(SkillPlan plan)
        {
            if(plan==null || plan.revision!=Revision || !plan.useful || plan.card==null ||
               !CanPlay(plan.slot,plan.target,plan.Varied) || InSlot(plan.slot,plan.Varied)!=plan.card ||
               hand[plan.slot]!=plan.skill) return;
            Revision++;
            Card c=plan.card;
            ResolveVariation(plan);
            Unit actor=units[c.owner];
            actor.x=plan.x;
            actor.z=plan.z;
            hand.RemoveAt(plan.slot);
            discard.Add(c.id);
            previousPlay=c.id;
            discardCount=discard.Count;
            energy-=c.cost;
            GainCharge(10*c.cost+c.charge);
            Rally(c.owner);
            if(plan.surf)
            {
                rodeWave=true;
                GainCharge(20);
            }
            if(c.shape==6)
            {
                for(int i=4;i<=5;i++) if(units[i].Alive)
                {
                    units[i].x=plan.wedgeX[i-4];
                    units[i].z=plan.wedgeZ[i-4];
                }
            }
            if(c.Attacks)
            {
                attacks++;
                for(int i=Boss;i<units.Length;i++) if(plan.hit[i])
                {
                    Unit foe=units[i];
                    if(c.burst>0 || c.variation==Cadenza.Freeze) foe.mark=0;
                    Hit(foe,plan.value[i],plan.stagger);
                    if(plan.mark && foe.Alive) foe.mark=1;
                }
                if(plan.salvo>0) turretCharges=0;
                else if(plan.follow) turretCharges--;
                if(c.shape==10) Deploy(plan.pointX,plan.pointZ,plan.radius);
            }
            else if(c.shape==7) Heal(units[plan.target],c.power);
            else if(c.shape==8) Protect(0,c.power);
            else actor.shield+=c.power;
            if(plan.moveBonus) actor.shield+=8;
            units[c.shape==7 ? plan.target : c.owner].shield+=c.self;
            Protect(c.partyHeal,c.partyShield+plan.pearlGuard);
            weak+=c.weaken;
            CheckBoss();
        }

        // 星潮齐奏与单人终结技共用一条共鸣槽。阵容认角色，不认出场顺序。
        public const int LinkPower=128, LinkMark=20, LinkSplash=50, LinkStun=72;
        public bool linkUsed { get; private set; }
        public static bool LinkTeam(int[] ids) => ids!=null && ids.Length==3 &&
            Array.IndexOf(ids,3)>=0 && Array.IndexOf(ids,6)>=0 && Array.IndexOf(ids,7)>=0;
        public bool CanLink => !linkUsed && LinkTeam(team) && CanUltimate(0) &&
            units[1].Alive && units[2].Alive;
        public int LinkDamage => LinkPower+(units[Boss].mark>0?LinkMark:0);

        // 三次起手蓄力，合流帧一次结算。半血转场、击破、死亡都由既有战斗逻辑处理。
        public bool CastLink()
        {
            if(!CanLink) return false;
            linkUsed=true;
            Revision++;
            charge=Has(Charm.Encore)?20:0;
            int amount=LinkDamage;
            units[Boss].mark=0;
            Hit(units[Boss],amount,LinkStun);
            for(int i=Boss+1;i<units.Length;i++)
                if(units[i].Alive) Hit(units[i],LinkSplash,0);
            if(Has(Charm.Star)) Protect(12,18);
            CheckBoss();
            return true;
        }

        public bool CanUltimate(int owner)
        {
            return Active && charge >= 100 && owner >= 0 && owner < Boss && units[owner].Alive;
        }

        public void Ultimate(int owner)
        {
            if (!CanUltimate(owner)) return;
            Revision++;
            charge=Has(Charm.Encore)?20:0;
            var f=Hero(owner).final;
            Unit boss=units[Boss];
            if(f.revive) Revive();
            if(f.single>0)
            {
                int bonus=boss.mark>0 ? f.explode : 0;
                if(f.explode>0) boss.mark=0;
                Hit(boss,f.single+bonus,f.stun);
                if(f.mark && boss.Alive) boss.mark=1;
            }
            if(f.area>0)
                for(int i=Boss;i<units.Length;i++) if(units[i].Alive) Hit(units[i],f.area,f.stun);
            if(f.turret) Deploy(boss.x,boss.z,2.4f);
            Protect(f.heal,f.shield);
            if(Has(Charm.Star)) Protect(12,18);
            weak+=f.weaken;
            CheckBoss();
        }

        static void Heal(Unit target, int amount)
        {
            target.hp = Math.Min(target.maxHp, target.hp + amount);
        }

        void Protect(int heal, int shield)
        {
            for (int i = 0; i < Boss; i++)
            {
                if (!units[i].Alive) continue;
                Heal(units[i], heal);
                units[i].shield += shield;
            }
        }

        void GainCharge(int amount) { charge = Math.Min(100, charge + amount); }

        static void Damage(Unit target, int amount)
        {
            int absorbed = Math.Min(target.shield, amount);
            target.shield -= absorbed;
            target.hp = Math.Max(0, target.hp - (amount - absorbed));
            if (!target.Alive) target.mark = 0;
        }

        void Hit(Unit target, int damage, int stagger)
        {
            Damage(target, damage);
            if(stage==1 && target.id>Boss && !target.Alive)
            {
                pearls=Math.Min(2,pearls+1);
                intent.ripples&=~(1<<(target.id-4));
            }
            if(stage==2 && target.id>Boss && !target.Alive && units[Boss].Alive)
                units[Boss].mark=1;
            if (target.id != Boss || poise == 0 || !target.Alive) return;
            poise = Math.Max(0, poise - stagger);
            if (poise == 0)
            {
                intent = new Intent { kind = 4, name = "失衡", description = "本轮停手，共鸣 +20" };
                GainCharge(20);
            }
        }

        void CheckBoss()
        {
            Unit boss = units[Boss];
            won = !boss.Alive;
            if (won) return;
            UpdateWarning();
            if (phase == 1 && boss.hp * 2 <= boss.maxHp)
            {
                phase = 2;
                phaseStart = round + 1;
                interlude = true;
            }
        }

        // 转阶段保留本轮原有预警、手牌、能量和击破状态，下一轮开始新招式。
        public void ResolveInterlude(int hits)
        {
            if (!interlude) return;
            interlude = false;
            Revision++;
            hits = Math.Max(0, Math.Min(3, hits));
            Damage(units[Boss], 12 * hits);
            Protect(0, 6 * hits);
            CheckBoss();
        }

        // 只公开各堆剩余的数量，不公开下一张牌的顺序。
        public int Copies(int id,int pile)
        {
            var source=pile==0?hand:pile==1?draw:discard;
            int amount=0;
            for(int n=0;n<source.Count;n++) if(source[n]==id) amount++;
            return amount;
        }

        void Shuffle()
        {
            for (int i = draw.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                int saved = draw[i];
                draw[i] = draw[j];
                draw[j] = saved;
            }
        }

        bool Unavailable(int id) { return !units[cards[id].owner].Alive; }

        void Deal()
        {
            discard.AddRange(hand);
            hand.Clear();
            // 每人六张牌，倒下后暂时移除该角色的牌，单人存活时仍足够发满五张。
            draw.RemoveAll(Unavailable);
            discard.RemoveAll(Unavailable);
            while (hand.Count < 5)
            {
                if (draw.Count == 0)
                {
                    draw.AddRange(discard);
                    discard.Clear();
                    Shuffle();
                }
                // 牌堆里还有不同技能时优先抽取，剩余牌少时允许同名牌。
                int pick = draw.Count - 1;
                while (pick > 0 && hand.Contains(draw[pick])) pick--;
                hand.Add(draw[pick]);
                draw.RemoveAt(pick);
            }
            drawCount = draw.Count;
            discardCount = discard.Count;
        }
    }
}
