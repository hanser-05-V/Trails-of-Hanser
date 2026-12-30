using System;

namespace Hanser.Battle
{
    public partial class BattleModel
    {
        public int Wedges => (units[4].Alive?1:0)+(units[5].Alive?1:0);
        // 0 锁人，1 圆形，2 全体，3 复生，4 失衡，5 航道，6 圆环，
        // 7 双圈，8 十字，9 扇区。交叠区只判定一次。红区锁地，锁人技随角色移动。
        static readonly int[,,] Patterns =
        {
            {{1,0,3,2,2},{3,2,1,0,2}},
            {{5,6,1,3,2},{6,5,3,2,6}},
            {{7,0,1,3,2},{3,7,2,0,7}},
            {{5,9,2,5,3},{9,5,3,9,2}},
            {{8,1,3,0,2},{8,3,2,8,0}}
        };
        static readonly string[,] Names =
        {
            {"追魂针","落钟","震音","逆时","","","","","",""},
            {"","水泡弹","满潮","召唤水铃","","破浪航道","回音浪环","","",""},
            {"尖刺","荆棘牢笼","花粉风暴","萌芽","","","","双生花阵","",""},
            {"","","熔炉过热","添柴","","焦糖冲锋","","","","吐息扇面"},
            {"脉冲","数据崩塌","全域重置","镜像备份","","","","","交叉光束",""}
        };
        static readonly string[] Scopes={"锁定","圈内","全队","","","航道","环内","双圈","十字","扇形"};

        static float RayToEdge(float x,float z,float dx,float dz)
        {
            float tx=Math.Abs(dx)<.0001f ? 100 : (dx>0 ? 6.1f-x : -6.1f-x)/dx;
            float tz=Math.Abs(dz)<.0001f ? 100 : (dz>0 ? 3.1f-z : -3.1f-z)/dz;
            return Math.Min(tx,tz);
        }

        public bool Threatened(int id) => id>=0 && id<Boss && units[id].Alive &&
            ThreatAt(id,units[id].x,units[id].z);
        public bool ThreatAt(int id,float x,float z)
        {
            if(won || lost || id<0 || id>=Boss || intent==null) return false;
            return InArea(intent,id,x,z);
        }
        static bool InArea(Intent a,int id,float x,float z)
        {
            if(((a.ripples&1)!=0 && Norm(x-a.leftX,z-a.leftZ)<=RippleRadius) ||
               ((a.ripples&2)!=0 && Norm(x-a.rightX,z-a.rightZ)<=RippleRadius)) return true;
            float dx=x-a.x,dz=z-a.z,d2=dx*dx+dz*dz,r=a.radius;
            switch(a.kind)
            {
                case 0: return a.target==id;
                case 1: return d2<=r*r;
                case 2: return true;
                case 5:
                    float along=dx*a.dirX+dz*a.dirZ;
                    return along>=0 && along<=a.length && Math.Abs(dx*a.dirZ-dz*a.dirX)<=r;
                case 6: return d2<=r*r && d2>=a.inner*a.inner;
                case 7: return d2<=r*r || Norm(x-a.endX,z-a.endZ)<=r;
                case 8: return Math.Abs(dx)<=r || Math.Abs(dz)<=r;
                case 9: return d2<=r*r && dx*a.dirX+dz*a.dirZ>=Math.Sqrt(d2)*Math.Cos(a.angle);
                default: return false;
            }
        }

        // 拦截随位置与护盾即时变化，既可主动上盾，也可把带盾队员移动到冲锋线上。
        bool CanBlock(SkillPlan plan=null,Card card=null)
        {
            if(stage!=3 || intent.kind!=5) return false;
            Intent attack=plan?.redirect??intent;
            for(int i=0;i<Boss;i++)
            {
                Unit ally=units[i];
                if(!ally.Alive) continue;
                float x=ally.x,z=ally.z;
                int shield=ally.shield;
                if(plan!=null)
                {
                    shield+=card.partyShield;
                    if(card.shape==8) shield+=card.power;
                    if(plan.relay && Has(Charm.Duet)) shield+=12;
                    if(card.shape==7 && plan.target==i) shield+=card.self;
                    if(card.owner==i)
                    {
                        x=plan.x; z=plan.z;
                        shield-=plan.discharge;
                        if(card.shape!=7) shield+=card.self;
                        if(card.shape==2) shield+=card.power;
                        if(plan.moveBonus) shield+=8;
                    }
                }
                if(shield>=15 && InArea(attack,i,x,z)) return true;
            }
            return false;
        }
        public bool LaserHits(int id,SkillPlan plan=null)
        {
            var hazard=Forecast(plan);
            if(stage!=4 || hazard.kind!=8 || id<=Boss || id>=units.Length || !units[id].Alive) return false;
            if(plan!=null && plan.useful && plan.card.shape==6)
                return InArea(hazard,0,plan.wedgeX[id-4],plan.wedgeZ[id-4]);
            return InArea(hazard,0,units[id].x,units[id].z);
        }
        public int LaserDamage => Math.Min(18,intent.damage);

        void PlanAttack()
        {
            bool late=phase==2;
            int step=late ? (round-phaseStart)%5 : (round-1)%5;
            int kind=Patterns[stage,phase-1,step];
            if(kind==3 && Wedges==2) kind=2;
            var a=intent=new Intent { kind=kind, name=Names[stage,kind] };
            if(stage==0 && late)
                a.name=kind==0?"终刻":kind==1?"崩落钟摆":kind==2?"丧钟齐鸣":a.name;
            if(kind==3)
            {
                a.description="复生"+Stage.minion+"，最多 2 只";
                return;
            }
            int focus=stage==0 && kind==1 ? 0 : (round-1)%Boss;
            while(!units[focus].Alive) focus=(focus+1)%Boss;
            Unit target=units[focus],boss=units[Boss];
            a.x=target.x; a.z=target.z;
            switch(kind)
            {
                case 0:
                    a.target=focus;
                    baseDamage=late?52:40;
                    break;
                case 1:
                    a.radius=late?2.65f:2.25f;
                    baseDamage=late?58:38;
                    break;
                case 2:
                    baseDamage=late?41:25;
                    break;
                case 5:
                case 9:
                    a.x=boss.x; a.z=boss.z;
                    float dx=target.x-a.x, dz=target.z-a.z;
                    float d=Math.Max(.01f,Norm(dx,dz));
                    a.dirX=dx/d; a.dirZ=dz/d;
                    a.length=RayToEdge(a.x,a.z,a.dirX,a.dirZ);
                    a.radius=kind==5 ? (late?1.25f:.96f) : Math.Min(8f,Math.Max(4.9f,d+.65f));
                    a.angle=late?1.01f:.76f;
                    a.endX=Clip(a.x+a.dirX*a.length,5.87f);
                    a.endZ=Clip(a.z+a.dirZ*a.length,2.85f);
                    baseDamage=late?46:32;
                    break;
                case 6:
                    // 近身安全区与外缘同时存在，至少一名队员通常会在浪环上。
                    a.x=boss.x; a.z=boss.z;
                    a.inner=late?1.9f:2.18f;
                    a.radius=late?6.58f:5.85f;
                    baseDamage=late?42:27;
                    break;
                case 7:
                    int next=(focus+1)%Boss;
                    while(!units[next].Alive) next=(next+1)%Boss;
                    a.endX=units[next].x; a.endZ=units[next].z;
                    a.radius=late?2.02f:1.67f;
                    baseDamage=late?41:26;
                    break;
                case 8:
                    a.radius=late?1.12f:.83f;
                    baseDamage=late?48:35;
                    break;
            }
            RaiseRipples(a);
            baseDamage+=Math.Max(0,round-5)*(expert?12:10)+(expert?6:0);
            wedgeBonus=(late?10:8)/(kind==2 || kind==6 || kind==7 ? 2 : 1);
            UpdateWarning();
        }
        // 进阶的追加伤害独立于地面范围，三人接力、拦截或破韧均可解除。
        public int EncoreDamage => expert && intent.Attacks && !intent.blocked && distinct<3 ? 16 : 0;

        void UpdateWarning()
        {
            if(!intent.Attacks) return;
            if(intent.kind==0)
            {
                intent.x=units[intent.target].x;
                intent.z=units[intent.target].z;
            }
            intent.blocked=CanBlock();
            if(intent.blocked)
            {
                intent.damage=0;
                intent.description="拦截成立    全队免伤";
                return;
            }
            intent.damage=Math.Max(0,baseDamage+wedgeBonus*Wedges-weak);
            string target=intent.kind==0 ? units[intent.target].name : Scopes[intent.kind];
            intent.description=target+"  "+intent.damage+" 伤害"+
                (weak>0 ? "  ↓"+weak : Wedges==0 ? "" : "  含协击 "+wedgeBonus*Wedges);
        }

        void RecallAdd(int id)
        {
            Unit wedge=units[id];
            if(wedge.Alive) return;
            wedge.hp=wedge.maxHp;
            wedge.mark=wedge.shield=0;
            wedge.x=id==4 ? -.65f : -4.52f;
            wedge.z=id==4 ? 2.51f : -1.33f;
            Landing(id,ref wedge.x,ref wedge.z);
        }

        public void EndTurn()
        {
            if(!Active) return;
            Revision++;
            if(intent.kind==3)
            {
                for(int i=4;i<units.Length;i++) RecallAdd(i);
            }
            for(int i=0;i<Boss;i++)
            {
                if(Threatened(i)) Damage(units[i],intent.damage);
                if(units[i].Alive && EncoreDamage>0) Damage(units[i],EncoreDamage);
                units[i].shield=0;
            }
            if(stage==4 && intent.kind==8)
                for(int n=4;n<units.Length;n++) if(LaserHits(n)) Damage(units[n],LaserDamage);
            var boss=units[Boss];
            if(Regenerate>0) Heal(boss,Regenerate);
            if(stage==3 && intent.kind==5 && !intent.blocked)
            {
                float x=intent.endX,z=intent.endZ;
                Landing(Boss,ref x,ref z);
                boss.x=x; boss.z=z;
            }
            lost=!units[0].Alive && !units[1].Alive && !units[2].Alive;
            if(lost) return;
            if(poise==0) poise=maxPoise;
            round++;
            // 第一轮新招开始时至少有一只水铃施放余波，不改动合拍前已锁定的红区。
            if(stage==1 && phase==2 && round==phaseStart && Wedges==0) RecallAdd(4);
            RoundStart();
            Deal();
            PlanAttack();
        }
    }
}
