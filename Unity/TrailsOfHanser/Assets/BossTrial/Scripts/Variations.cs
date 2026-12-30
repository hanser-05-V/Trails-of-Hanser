using System;

namespace Hanser.Battle
{
    // 变奏保留原牌的手牌位置、归属和费用。出牌后原牌照常进弃牌堆。
    public enum Cadenza { None, Form, Return, Freeze, Recall, Crossfire, Decoy, Clue, Evidence, Discharge, Scope }

    public static partial class Roster
    {
        static Card As(Card card,Cadenza mode)
        {
            card.variation=mode;
            return card;
        }
        // 与 Heroes 的角色下标一致，每条路线只替换本次打出的那张牌。
        static readonly Card[][] Reprises=
        {
            new[] { // 流光
                C(9,"离刃",1,16,17,"直线 16 · 标记","原地放出剑气，贯穿并标记直线上的敌人",mark:1,radius:9),
                C(0,"贯月",2,30,31,"穿越 30 · 引爆 +17","穿越 30，沿途引爆印记额外造成 17",burst:17,radius:9),
                C(1,"迎锋",1,12,10,"近身 12 · 自盾 19","向前突进并横扫，获得 19 护盾",self:19,radius:28)
            },
            new[] { // 绯弦
                C(5,"焰心",1,23,14,"原地 23 · 蓄能 9","原地射击 23，额外 9 共鸣，不加标记",charge:9),
                C(4,"绯羽阵",2,18,17,"范围 18 · 群标记","扩大箭雨，标记范围内所有敌人",mark:1,radius:36),
                C(9,"穿云矢",2,27,27,"贯穿 27 · 引爆 +20","直线贯穿 27，引爆每个印记再加 20",burst:20,radius:11)
            },
            new[] { // 澜星
                C(4,"星落",1,14,13,"范围 14 · 降攻 10","在落点造成 14 伤害，首领本轮降攻 10",weaken:10,radius:21),
                C(8,"分星",1,6,0,"群疗 14 · 群盾 6","全队回复 14，并获得 6 护盾",heal:14),
                C(7,"守望",1,6,0,"回复 6 · 单盾 38","为一名队友回复 6，加 38 护盾",self:38)
            },
            new[] { // 公式憨
                As(C(0,"回潮",1,31,18,"往返 31 · 回原位","沿途 31 伤害，折返原位，不再额外蓄能",radius:10),Cadenza.Return),
                C(6,"涡流合奏",2,17,15,"全敌 17 · 聚拢","全敌 17，拖动漩涡聚拢随从，不加盾"),
                C(7,"独奏救援",1,24,0,"单疗 24 · 护盾 18","为一名队友回复 24 生命并加 18 护盾",self:18)
            },
            new[] { // 侦探憨
                As(C(5,"补充调查",1,11,11,"标记 · 换牌 +1","单体 11 并标记，额外获得一次换牌",mark:1),Cadenza.Clue),
                C(3,"侧写",1,14,14,"侧移 14 · 标记","侧移射击 14 并挂上印记",mark:1),
                As(C(5,"证词拼图",2,35,26,"每位队友 +11","基础 35，每位已出牌的队友额外加 11"),Cadenza.Evidence)
            },
            new[] { // 花信憨
                C(4,"桃源",1,13,9,"范围 13 · 群疗 9","指定范围造成 13 伤害，全队回复 9",heal:9,radius:26),
                C(1,"落英",1,15,14,"扇形 15 · 引爆 +15","近身横扫 15，改为引爆印记再加 15",burst:15,radius:31),
                C(2,"归燕",1,14,0,"后撤 · 群疗 12","移至指定空位，自身 14 盾，全队回复 12",heal:12)
            },
            new[] { // 银狼
                C(4,"漏洞扩散",1,11,10,"范围 11 · 群标记","圆形范围 11 伤害，标记命中的敌人",mark:1,radius:32),
                As(C(5,"强制中断",2,24,0,"耗印 · 封招 1 轮","首领受到 24 伤害，耗印取消本轮攻击"),Cadenza.Freeze),
                As(C(8,"缓存回读",1,8,0,"群盾 8 · 回收牌","全队 8 盾，取回本轮上一张打出的牌"),Cadenza.Recall)
            },
            new[] { // 迷城骇兔
                C(9,"穿甲光束",1,21,18,"直线 21 · 不侧移","原地贯穿整条直线，造成 21 伤害",radius:10),
                As(C(4,"交叉火力",2,25,22,"双圈 · 耗尽炮弹","轰炸 25，炮圈打空余弹，重叠处叠伤",radius:24),Cadenza.Crossfire),
                As(C(4,"诱导信标",1,8,5,"移走预警 · 范围 8","改引主红区，落点 8 伤害，可投空地",radius:15),Cadenza.Decoy)
            },
            new[] { // 理之律者
                C(10,"构造哨塔",1,11,9,"部署 11 · 追击两次","构造炮塔造成 11 伤害，炮圈追击两次",radius:22),
                C(7,"定向壁垒",1,8,0,"治疗 8 · 单盾 35","为一名队友回复 8 并加 35 盾",self:35),
                As(C(9,"解构射线",2,28,28,"消耗盾 · 直线炮","消耗自身至多 32 盾，等量增伤，基础 28",radius:11),Cadenza.Discharge)
            },
            new[] { // 草莓憨
                C(4,"果酱弹",1,14,10,"范围 14 · 群盾 6","范围伤害 14，为全队增加 6 盾",shield:6,radius:24),
                C(7,"糖心急救",1,32,0,"单疗 32 · 共鸣 8","为一名队友回复 32，额外获得 8 共鸣",charge:8),
                C(8,"分享时刻",2,18,0,"群疗 23 · 群盾 18","放弃伤害，全队回复 23 并获得 18 护盾",heal:23)
            },
            new[] { // 雪地狙击
                C(3,"移镜",1,16,12,"侧移 16 · 降攻 7","侧移射击 16，首领本轮降攻 7",weaken:7),
                As(C(4,"冰镜折射",1,7,5,"移走预警 · 范围 7","投出冰镜改引主红区，落点 7 伤害",radius:16),Cadenza.Decoy),
                As(C(5,"极远视界",2,28,26,"远距增伤 · 至多 60","离目标越远伤害越高，28 至 60，不耗印"),Cadenza.Scope)
            },
            new[] { // 雨夜工匠
                C(0,"突围",1,15,13,"穿越 15 · 自盾 17","穿过敌阵造成 15 伤害，获得 17 护盾",self:17,radius:9),
                C(6,"磁力锤",2,18,23,"聚敌 18 · 标记","将随从拉向落点，全敌 18 并标记",mark:1),
                As(C(4,"雷桩引爆",1,12,13,"双圈 · 耗尽炮弹","轰击 12，炮圈打空余弹，重叠处叠伤",radius:22),Cadenza.Crossfire)
            }
        };

        public static Card Reprise(int hero,int skill) => Reprises[hero][skill];
        public static Card Alternate(int hero,int id)
        {
            Card other=Reprise(hero,id%3).ForSlot(id);
            if(other.variation==Cadenza.None) other.variation=Cadenza.Form;
            return other;
        }
    }

    public partial class BattleModel
    {
        public const int PearlDamage=18, PearlShield=16;
        public const float RippleRadius=1.65f;
        readonly Card[] variations=new Card[9];
        public bool varied { get; private set; }
        public int pearls { get; private set; }
        int previousPlay=-1;

        public Card InSlot(int slot,bool vary=false)
        {
            if(slot<0 || slot>=hand.Count) return null;
            return (vary?variations:cards)[hand[slot]];
        }
        // null 表示当前可用。预览、切换和实际落牌均检查，不在预览时扣除次数。
        public string VariationLock(int slot)
        {
            Card card=InSlot(slot,true);
            if(card==null) return "这张牌没有变奏";
            if(varied) return "本轮变奏已用";
            switch(card.variation)
            {
                case Cadenza.Freeze:
                    if(!intent.Attacks) return "首领本轮没有攻击";
                    if(units[Boss].mark==0) return "先给首领挂上标记";
                    break;
                case Cadenza.Recall:
                    if(previousPlay<0 || !discard.Contains(previousPlay)) return "本轮先出另一张牌";
                    break;
                case Cadenza.Crossfire:
                    if(turretCharges==0) return "先部署炮台";
                    break;
                case Cadenza.Decoy:
                    if(!intent.Area) return "仅能改引地面预警";
                    break;
            }
            return null;
        }

        void ResolveVariation(SkillPlan p)
        {
            if(p.pearlGuard+p.pearlHit>0) pearls--;
            if(!p.Varied) return;
            varied=true;
            if(p.card.variation==Cadenza.Clue) switches++;
            if(p.discharge>0) units[p.card.owner].shield-=p.discharge;
            if(p.recover>=0)
            {
                discard.RemoveAt(discard.LastIndexOf(p.recover));
                hand.Add(p.recover);
            }
            if(p.redirect!=null) intent=p.redirect.Copy();
            if(p.card.variation==Cadenza.Freeze)
                intent=new Intent {kind=4,sealedMove=true,name="封招",description="本轮停手，韧性保留"};
        }

        // 只改引主体。双生花的副圈和水铃的余波在回合开始已锁地。
        Intent Redirect(float x,float z)
        {
            Intent a=intent.Copy();
            a.decoy=true;
            if(a.kind==5 || a.kind==9)
            {
                float dx=x-a.x,dz=z-a.z,len=Norm(dx,dz);
                // 点在首领正中时反转原方向，避免零向量。
                a.dirX=len<.05f?-a.dirX:dx/len;
                a.dirZ=len<.05f?-a.dirZ:dz/len;
                a.length=RayToEdge(a.x,a.z,a.dirX,a.dirZ);
                a.endX=Clip(a.x+a.dirX*a.length,5.87f);
                a.endZ=Clip(a.z+a.dirZ*a.length,2.85f);
            }
            else { a.x=x; a.z=z; }
            return a;
        }
        void RaiseRipples(Intent a)
        {
            if(stage!=1 || phase!=2 || !a.Area) return;
            a.ripples=(units[4].Alive?1:0)|(units[5].Alive?2:0);
            a.leftX=units[4].x; a.leftZ=units[4].z;
            a.rightX=units[5].x; a.rightZ=units[5].z;
        }

        // 预览诱饵、击杀水铃、移动、拦截和打断之后的实际危险区。
        public Intent Forecast(SkillPlan plan)
        {
            if(plan==null || !plan.useful) return intent;
            return plan.after??intent;
        }

        public bool AtRiskAfter(SkillPlan plan,int id)
        {
            if(id<0 || id>=Boss || !units[id].Alive) return false;
            Intent a=Forecast(plan);
            if(a.blocked || !a.Attacks) return false;
            if(plan!=null && plan.useful && plan.card.owner==id)
                return InArea(a,id,plan.x,plan.z);
            return InArea(a,id,units[id].x,units[id].z);
        }

        void ForecastWarning(SkillPlan p,Card c)
        {
            if(!p.useful) return;
            if(c.variation==Cadenza.Freeze || p.hit[Boss] &&
               (p.value[Boss]>=units[Boss].hp || poise>0 && p.stagger>=poise))
            {
                bool seal=c.variation==Cadenza.Freeze;
                bool kill=p.value[Boss]>=units[Boss].hp;
                p.after=new Intent { kind=4, sealedMove=seal,
                    name=kill?"击倒":seal?"封招":"失衡",
                    description=kill?"预计击倒首领":seal?"预计停手，韧性保留":"预计打断，共鸣 +20" };
                return;
            }
            if(!intent.Attacks) return;
            int gone=0;
            for(int i=4;i<=5;i++) if(p.hit[i] && p.value[i]>=units[i].hp) gone|=1<<(i-4);
            if(gone==0 && p.redirect==null && p.intercept==intent.blocked && c.weaken==0 &&
               !(intent.kind==0 && intent.target==c.owner && c.Moves)) return;
            var a=p.after=(p.redirect??intent).Copy();
            a.ripples&=~gone;
            a.blocked=p.intercept;
            if(a.kind==0 && a.target==c.owner) { a.x=p.x; a.z=p.z; }
            int alive=Wedges-(gone&1)-(gone>>1);
            a.damage=a.blocked?0:Math.Max(0,baseDamage+wedgeBonus*alive-weak-c.weaken);
            a.description=a.blocked?"预计拦截，全队免伤":
                (a.kind==0?units[a.target].name:Scopes[a.kind])+"   "+a.damage+" 伤害    预计";
        }
    }
}
