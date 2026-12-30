using System;
using System.Collections.Generic;

namespace Hanser.Battle
{
    public enum Charm
    {
        Hammer, Boots, Cannon, Duet, Honey, Star, Seal, Encore, Ticket
    }

    public sealed class Prize
    {
        public readonly string name, type, brief, effect;
        public readonly uint color;
        public Prize(string name, string type, string brief, string effect, uint color)
        {
            this.name=name; this.type=type; this.brief=brief; this.effect=effect; this.color=color;
        }

        public static readonly Prize[] All =
        {
            new Prize("软糖重锤","强攻","两费牌重击","两费牌伤害 +8，削韧 +9",0xffa776),
            new Prize("兔兔短靴","位移","移动牌追击","位移牌伤害 +9，自己加 8 盾",0x99ffea),
            new Prize("糖果炮台","部署","开局架炮","开局在首领脚下架炮，追击 +5",0x81e8ff),
            new Prize("合奏徽章","接力","接力免伤","三人接力时全队加 12 盾，得 20 共鸣",0x99dfed),
            new Prize("蜂蜜罐","续航","回合治疗","每轮开始全队回复 8 生命",0xffdd78),
            new Prize("许愿星","防守","终结加护","放终结技时全队回复 12，再加 18 盾",0xb8ef9b),
            new Prize("小熊印章","印记","自动标记","每轮首张攻击附标记，打有标记的敌人 +7",0xff99c7),
            new Prize("返场铃","共鸣","开局蓄能","开局 55 共鸣，每次终结技返还 20",0xd2a3ff),
            new Prize("交换券","换牌","多一次换牌","每轮可换牌两次，换牌时得 12 共鸣",0x8bcaff)
        };
    }

    // 每次出发单独生成路线和奖励。重试复用本关开局，不消耗或重抽奖励。
    public sealed class Journey
    {
        public readonly int[] team;
        public readonly int[] route;
        public readonly bool expert;
        public readonly int seed;
        public readonly int[][] offers;
        public int charms { get; private set; }
        public int leg { get; private set; }
        public int stage => route[leg];
        public bool Chain => route.Length>1;
        public bool Last => leg==route.Length-1;
        public int totalRounds { get; private set; }
        public int totalRelays { get; private set; }
        public int totalBreaks { get; private set; }

        public Journey(int start, int[] heroes, bool chain, bool hard, int seed)
        {
            this.seed=seed;
            expert=hard;
            team=(int[])heroes.Clone();
            route=new int[chain ? 3 : 1];
            route[0]=start;
            if(!chain) return;
            var rng=new Random(seed);
            var pool=new List<int>();
            for(int j=0;j<Roster.Stages.Length;j++) if(j!=start) pool.Add(j);
            for(int n=1;n<route.Length;n++)
            {
                int pick=rng.Next(pool.Count);
                route[n]=pool[pick];
                pool.RemoveAt(pick);
            }
            offers=new[]{new int[3],new int[3]};
            for(int col=0;col<3;col++)
            {
                int pick=rng.Next(3);
                offers[0][col]=col*3+pick;
                offers[1][col]=col*3+(pick+1+rng.Next(2))%3;
            }
        }
        public BattleModel Begin() => new BattleModel(seed+leg*913,team,stage,expert,charms);
        public bool Advance(BattleModel completed,int index,int breaks)
        {
            if(Last || completed==null || !completed.won || completed.stage!=stage ||
               index<0 || index>=3) return false;
            totalRounds+=completed.round;
            totalRelays+=completed.relays;
            totalBreaks+=breaks;
            charms|=1<<offers[leg][index];
            leg++;
            return true;
        }
    }

    public partial class BattleModel
    {
        public readonly int[] team;
        public readonly int stage, charms;
        public readonly bool expert;
        public Champion Hero(int slot) => Roster.Heroes[team[slot]];
        public Encounter Stage => Roster.Stages[stage];
        public int relays, switches, distinct, weak, turretCharges;
        public float turretX, turretZ, turretRadius;
        int mask, attacks;
        public bool rodeWave { get; private set; }
        public int Revision { get; private set; }
        public bool Has(Charm charm) => (charms & (1<<(int)charm))!=0;
        public bool Used(int owner) => (mask & (1<<owner))!=0;
        public bool WouldRelay(int owner) => distinct==2 && !Used(owner);
        public int BonusHit => Has(Charm.Cannon)?14:9;
        public int Resistance => stage==4 ? Wedges*4 : 0;
        public int Regenerate => stage==2 && intent.kind!=4 ? Wedges*8 : 0;
        public bool InTurret(Unit unit) => turretCharges>0 &&
            DistanceSq(turretX,turretZ,unit)<=turretRadius*turretRadius;

        void Deploy(float x,float z,float radius)
        {
            turretX=x; turretZ=z; turretRadius=radius;
            turretCharges=2;
        }
        void RoundStart()
        {
            attacks=mask=distinct=weak=0;
            previousPlay=-1;
            varied=false;
            rodeWave=false;
            energy=maxEnergy;
            switches=Has(Charm.Ticket)?2:1;
            if(Has(Charm.Honey)) Protect(8,0);
        }
        void Rally(int owner)
        {
            if(Used(owner)) return;
            mask|=1<<owner;
            if(++distinct<3) return;
            energy++;
            relays++;
            if(Has(Charm.Duet)) { Protect(0,12); GainCharge(20); }
        }

        // 先抽再弃，避免刚换掉的牌立即回手。场上只余一人时仍保留六张牌。
        public bool Exchange(int slot)
        {
            if(!Active || switches<=0 || slot<0 || slot>=hand.Count) return false;
            if(draw.Count==0)
            {
                draw.AddRange(discard);
                discard.Clear();
                previousPlay=-1;
                Shuffle();
            }
            if(draw.Count==0) return false;
            int pick=draw.Count-1;
            for(int n=pick;n>=0;n--)
            {
                if(draw[n]==hand[slot]) continue;
                pick=n;
                if(!hand.Contains(draw[n])) break;
            }
            discard.Add(hand[slot]);
            hand[slot]=draw[pick];
            draw.RemoveAt(pick);
            drawCount=draw.Count;
            discardCount=discard.Count;
            switches--;
            if(Has(Charm.Ticket)) GainCharge(12);
            Revision++;
            return true;
        }
        void Revive()
        {
            for(int i=0;i<Boss;i++)
            {
                var ally=units[i];
                if(ally.Alive) continue;
                ally.hp=1;
                Landing(i,ref ally.x,ref ally.z);
                // 倒下的同伴已在发牌时被移除，归队后从下一次抽牌起重新参与。
                for(int n=0;n<6;n++) draw.Add(3*i+n%3);
                drawCount=draw.Count;
                Shuffle();
                return;
            }
        }

        // 护盾、每个受击者的最终伤害、引爆与削韧均在瞄准时算定，执行时沿用。
        void Evaluate(SkillPlan p, Card c)
        {
            p.revision=Revision;
            p.relay=WouldRelay(c.owner);
            p.surf=c.Moves && stage==1 && !rodeWave && intent.Area && Threatened(c.owner) &&
                !ThreatAt(c.owner,p.x,p.z);
            if(pearls>0)
            {
                if(p.hit[Boss]) p.pearlHit=PearlDamage;
                else if(!c.Attacks) p.pearlGuard=PearlShield;
            }
            if(c.variation==Cadenza.Discharge) p.discharge=Math.Min(32,units[c.owner].shield);
            p.moveBonus=c.Moves && Has(Charm.Boots);
            p.mark=c.mark || (attacks==0 && Has(Charm.Seal) && c.Attacks);
            p.stagger=c.stagger+p.pearlHit+(c.cost==2 && Has(Charm.Hammer)?9:0);
            if(c.Attacks && p.hit[Boss] && units[Boss].mark>0 && c.burst>0) p.stagger+=12;
            for(int i=0;i<units.Length;i++)
            {
                if(!p.hit[i]) continue;
                var u=units[i];
                int value=c.power+p.discharge;
                if(c.variation==Cadenza.Evidence) value+=11*(distinct-(Used(c.owner)?1:0));
                if(c.variation==Cadenza.Scope)
                    value+=Math.Min(32,(int)(Norm(p.x-u.x,p.z-u.z)*5));
                if(i>=Boss)
                {
                    if(c.cost==2 && Has(Charm.Hammer)) value+=8;
                    if(p.moveBonus) value+=9;
                    if(u.mark>0) value+=c.burst+(Has(Charm.Seal)?7:0);
                    if(InTurret(u))
                    {
                        if(p.salvo>0)
                        {
                            bool overlap=DistanceSq(p.pointX,p.pointZ,u)<=p.radius*p.radius;
                            value=(overlap?value:0)+(BonusHit+5)*p.salvo;
                        }
                        else
                        {
                            value+=BonusHit;
                            p.follow=true;
                        }
                    }
                    if(i==Boss) value=Math.Max(1,value+p.pearlHit-Resistance);
                }
                p.value[i]=value;
                if(stage==2 && i>Boss && value>=u.hp) p.blossom=true;
            }
            if(stage==3 && intent.kind==5 && c.variation!=Cadenza.Freeze && !(p.hit[Boss] && p.stagger>=poise))
                p.intercept=CanBlock(p,c);
            ForecastWarning(p,c);
        }
    }
}
