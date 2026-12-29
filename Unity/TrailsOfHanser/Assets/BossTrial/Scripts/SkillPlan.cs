using System;

namespace Hanser.Battle
{
    // 平面坐标是规则的唯一依据。角色锁定、自由瞄准、预览和实际结算共用一次计算。
    public sealed class SkillPlan
    {
        public int skill, slot, target, count;
        public bool useful;
        public float x, z, pointX, pointZ, dirX, dirZ, length, radius, angle;
        public readonly bool[] hit = new bool[6];
        public readonly float[] wedgeX = new float[2], wedgeZ = new float[2];
        public static bool GroundSkill(int id) => id == 0 || id == 1 || id == 2 || id == 4 || id == 6;
    }

    public partial class BattleModel
    {
        static float Norm(float x, float z) => (float)Math.Sqrt(x*x+z*z);
        static float Clip(float x, float r) => Math.Min(r,Math.Max(-r,x));

        public SkillPlan Plan(int slot, int target, bool free=false, float px=0, float pz=0)
        {
            if(!CanPlay(slot,target)) return null;
            Card card=cards[hand[slot]];
            Unit hero=units[card.owner];
            var p=new SkillPlan { skill=card.id, slot=slot, target=target, x=hero.x, z=hero.z };
            if(!free || !SkillPlan.GroundSkill(card.id))
            {
                Unit focus=units[target<0 ? (card.id==6 ? Boss : card.owner) : target];
                px=focus.x; pz=focus.z;
            }
            p.pointX=Clip(px,5.87f);
            p.pointZ=Clip(pz,2.85f);
            p.dirX=p.pointX-hero.x;
            p.dirZ=p.pointZ-hero.z;
            p.length=Norm(p.dirX,p.dirZ);
            if(p.length<.001f) { p.dirX=1; p.dirZ=0; }
            else { p.dirX/=p.length; p.dirZ/=p.length; }

            switch(card.id)
            {
                case 0:
                case 1:
                    bool cut=card.id==0;
                    float travel=cut ? p.length+1.44f : Math.Max(0,p.length-1.64f);
                    p.x=hero.x+p.dirX*travel;
                    p.z=hero.z+p.dirZ*travel;
                    Landing(hero.id,ref p.x,ref p.z);
                    if(cut)
                    {
                        // 穿光的伤害轨迹始终朝向准星。贴墙时避让只改变收招站位。
                        p.length=travel;
                        p.radius=.75f;
                    }
                    else
                    {
                        p.dirX=p.pointX-p.x; p.dirZ=p.pointZ-p.z;
                        float n=Math.Max(.001f,Norm(p.dirX,p.dirZ));
                        p.dirX/=n; p.dirZ/=n;
                        p.radius=Sweep;
                        p.angle=1.34f;
                    }
                    break;
                case 2:
                    float step=Math.Min(p.length,3.7f);
                    p.x=free ? hero.x+step*p.dirX : -2.9f;
                    p.z=free ? hero.z+step*p.dirZ : hero.z>=0 ? -2.25f : 2.25f;
                    Landing(hero.id,ref p.x,ref p.z,!free);
                    break;
                case 3:
                    p.z=hero.z>=0?-1.95f:1.95f;
                    Landing(hero.id,ref p.x,ref p.z);
                    break;
                case 4: p.radius=Rain; break;
                case 6:
                    p.radius=1.8f;
                    for(int id=4;id<=5;id++) if(units[id].Alive) GatherDestination(p,id);
                    break;
            }
            foreach(var u in units)
            {
                if(!u.Alive) continue;
                bool hit;
                float dx=u.x-p.x, dz=u.z-p.z;
                switch(card.id)
                {
                    case 0:
                        float sx=u.x-hero.x, sz=u.z-hero.z;
                        float along=sx*p.dirX+sz*p.dirZ;
                        float cross=sx*p.dirZ-sz*p.dirX;
                        hit=u.id>=Boss && along>=-.02f && along<=p.length+.02f && Math.Abs(cross)<=p.radius;
                        break;
                    case 1:
                        hit=u.id>=Boss && dx*dx+dz*dz<=p.radius*p.radius &&
                            dx*p.dirX+dz*p.dirZ>=Norm(dx,dz)*Math.Cos(p.angle);
                        break;
                    case 2: hit=u.id==hero.id; break;
                    case 4:
                        hit=u.id>=Boss && DistanceSq(p.pointX,p.pointZ,u)<=p.radius*p.radius;
                        break;
                    case 6: hit=u.id>=Boss; break;
                    case 8: hit=u.id<Boss; break;
                    default: hit=u.id==target; break;
                }
                p.hit[u.id]=hit;
                if(hit) p.count++;
            }
            p.useful=p.count>0;
            return p;
        }

        // 牵引只移动时之楔，先排在聚拢点两侧，受阻时沿环向寻找最近的空位。
        void GatherDestination(SkillPlan p, int id)
        {
            float dx=p.pointX-units[0].x,dz=p.pointZ-units[0].z;
            double forward=Math.Atan2(dz,dx);
            int side=id-4;
            p.wedgeX[side]=units[id].x; p.wedgeZ[side]=units[id].z;
            for(int i=0;i<36;i++)
            {
                double angle=forward+(side==0 ? 2.17 : -.89)+(side==0 ? 1 : -1)*(i%12)*Math.PI/6;
                float r=1.63f+i/12*.52f;
                float x=Clip(p.pointX+r*(float)Math.Cos(angle),5.87f);
                float z=Clip(p.pointZ+r*(float)Math.Sin(angle),2.85f);
                bool open=true;
                for(int j=0;j<4;j++)
                    if(units[j].Alive && DistanceSq(x,z,units[j])<1.6f) open=false;
                if(side==1 && units[4].Alive && Norm(x-p.wedgeX[0],z-p.wedgeZ[0])<1.42f) open=false;
                if(!open) continue;
                p.wedgeX[side]=x; p.wedgeZ[side]=z;
                return;
            }
        }
    }
}
