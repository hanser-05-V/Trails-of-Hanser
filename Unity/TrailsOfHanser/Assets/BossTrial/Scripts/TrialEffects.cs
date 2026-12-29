using UnityEngine;

namespace Hanser.Battle
{
    public sealed partial class EclipseTrial
    {
        void WorldEffects()
        {
            Dust(.72f);
            if(page!=Page.Fight) return;
            var a=act;
            if(a==null)
            {
                UnitLabels();
                ShowTargeting();
                return;
            }
            int caster=a.owner;
            Color tone=a.move==Move.Echo ? Gold : Tones[caster];
            Vector2 start=centers[caster];
            Vector2 finish=centers[a.target>=0 ? a.target : Boss];
            if(a.plan!=null && SkillPlan.GroundSkill(a.skill))
                finish=GroundPoint(V(a.plan.pointX,a.plan.pointZ))-V(0,a.skill==6?28:62);
            float wind=a.Wind, tail=a.Tail;
            float bright=Mathf.Sin(a.Progress*Mathf.PI);
            if(a.move==Move.Skill)
            {
                Glow(start,255,A(tone,.62f*bright));
                switch(a.skill)
                {
                    case 0:
                    case 1:
                        Vector2 origin=GroundPoint(a.before[0].p)-V(0,71);
                        Beam(origin,start,24,tone,bright);
                        if(wind>.52f) Cut(finish,(wind-.52f)*.64f+tail*.69f,tone,a.skill==1);
                        break;
                    case 2:
                        Barrier(0,wind,tail,Ice);
                        break;
                    case 3:
                    case 5:
                        Bolt(start+V(32,-11),finish,wind,tone,a.skill==5 ? 40 : 14,1-tail);
                        if(a.skill==5)
                        {
                            Bolt(start+V(32,-8),finish,wind,tone,19,1-tail,-85);
                            Bolt(start+V(32,5),finish,wind,tone,19,1-tail,85);
                        }
                        break;
                    case 4:
                        Rain(finish,wind,tail,16);
                        break;
                    case 6:
                        Spiral(finish,wind+tail,tone);
                        for(int j=3;j<6;j++) if(a.before[j].hp>0)
                            Beam(centers[j],finish,14,tone,bright);
                        break;
                    case 7:
                        Bolt(start,finish,wind,Green,19,1-tail,-95);
                        Barrier(a.target,wind,tail,Green);
                        break;
                    case 8:
                        for(int j=0;j<3;j++) if(b.units[j].Alive) Barrier(j,wind,tail,Ice);
                        break;
                }
            }
            if(a.move==Move.Final)
            {
                float p=S((wind-.59f)*2.44f);
                if(caster==0 && p>0)
                {
                    Beam(start,finish,84,tone,bright);
                    Cut(finish,p*.33f+tail*.6f,tone,true);
                    Cut(finish+V(-50,30),p*.48f+tail*.48f,Gold,false);
                }
                if(caster==1)
                    for(int i=3;i<6;i++) if(a.before[i].hp>0) Rain(centers[i],p,tail,14);
                if(caster==2)
                    for(int i=0;i<3;i++) if(b.units[i].Alive) Barrier(i,p,tail,Ice);
            }
            if(a.move==Move.Clock) BossEffects(a,bright);
            if(a.move==Move.Echo)
            {
                if(hits>0)
                {
                    Dial(finish,180+tail*147,A(Gold,1-tail),a.time);
                    for(int i=0;i<3;i++) if(b.units[i].Alive) Barrier(i,wind,tail,Ice);
                }
            }
            if(!a.struck) return;
            if(a.move==Move.Final || a.broke)
                Box(Canvas,A(tone,lowMotion?0:.21f*Sqr(1-tail)));
            for(int i=0;i<6;i++)
            {
                Unit u=b.units[i];
                int diff=u.hp-a.before[i].hp;
                int shieldChange=u.shield-a.before[i].shield;
                bool resummon=i>Boss && a.before[i].hp<=0 && u.Alive;
                bool guarded=a.move==Move.Clock && i<Boss && a.atRisk[i] && diff==0;
                bool affected=diff!=0 || shieldChange>0 || guarded;
                if(!affected) continue;
                Color hue=diff<0 ? i<Boss?Red:tone : guarded || shieldChange>0 ? Ice : Green;
                Vector2 p=centers[i];
                Burst(p,tail,hue,a.move==Move.Final || a.broke || !u.Alive);
                Vector2 loc=p+V(0,-27-54*S(tail*1.53f));
                if(i>Boss) loc+=V((i==4?-34:34),34);
                loc.y=Mathf.Max(loc.y,162);
                float opacity=1-S((tail-.71f)*3.45f);
                float size=29+12*Mathf.Sin(Mathf.Clamp01(tail*3)*Mathf.PI)+(a.move==Move.Final ? 10 : 0);
                string value=resummon ? "复生" : guarded ? "格挡" : diff==0 ? "护盾 +"+shieldChange :
                    diff>0 ? "+"+diff : diff.ToString();
                Label(loc.x,loc.y,value,size,A(diff<0 && i>=Boss ? White : hue,opacity),true);
                if(shieldChange>0 && diff!=0) Label(loc.x,loc.y+33,"护盾 +"+shieldChange,22,A(Ice,opacity),true);
                if(!u.Alive) Label(loc.x,loc.y+36,i>=Boss ? "击破" : "倒下",21,A(Gold,opacity),true);
            }
        }

        void UnitLabels()
        {
            for (int i=0;i<6;i++)
            {
                Unit u=b.units[i];
                if(!u.Alive) continue;
                var p=feet[i];
                if(i>Boss && (preview==null || !preview.hit[i]))
                {
                    float y=p.y+1;
                    Rect r=Mid(p.x,y,124,40);
                    Box(r,A(Night,.82f));
                    Label(p.x,y-6,"时之楔   "+u.hp,16,White,true);
                    Bar(R(p.x-52,y+9,104,5),u.hp/(float)u.maxHp,Amber,delayed[i]);
                }
                if(i<Boss)
                {
                    bool threatened=b.Threatened(i);
                    float y=Mathf.Min(617,p.y+19);
                    string status=threatened ? "预警 "+b.intent.damage : u.name;
                    Color c=threatened ? Hex(0xffadb0):Tones[i];
                    Box(Mid(p.x,y,90,29),A(threatened?Hex(0x671c35):Night,.88f));
                    Label(p.x,y-1,status,16,c,true);
                    if(u.shield>0) Barrier(i,1,.61f,Ice);
                }
                if(u.mark>0)
                {
                    var c=centers[i]+V(43,-34);
                    Gem(c.x,c.y,20,Red); Gem(c.x,c.y,16,Ink);
                    Label(c.x,c.y-1,"印",18,White,true);
                }
                if(pointed==i && pick<0 && i>Boss)
                    Ribbon("时之楔会增强首领的攻击，消灭后立即降低本轮伤害",551,Amber);
            }
        }
        readonly Vector2[] tagPositions=new Vector2[6];
        int tagCount;
        Vector2 PositionTag(Vector2 pos)
        {
            for(int i=0;i<tagCount;i++)
            {
                if(Mathf.Abs(pos.y-tagPositions[i].y)<39 && Mathf.Abs(pos.x-tagPositions[i].x)<112)
                    pos.x=tagPositions[i].x+(pos.x<tagPositions[i].x ? -119:119);
            }
            tagPositions[tagCount++]=pos;
            return pos;
        }
        void ShowTargeting()
        {
            if(preview==null) return;
            tagCount=0;
            int id=preview.skill, owner=id/3;
            Vector2 land=V(preview.x,preview.z);
            var start=Pos(b.units[owner]);
            Color c=Tones[owner];
            var beacon=V(centers[owner].x,bounds[owner].yMin-21+4*Mathf.Sin(clock*4));
            Gem(beacon.x,beacon.y,12,c);
            Gem(beacon.x,beacon.y,7,Ink);
            Star(beacon,21,White);
            Line(beacon+V(-15,3),beacon+V(0,15),3,c);
            Line(beacon+V(15,3),beacon+V(0,15),3,c);
            if((land-start).sqrMagnitude>.08f)
            {
                var q=GroundPoint(land);
                bool circle=b.intent.kind==1;
                bool risk=circle && Vector2.Distance(land,V(b.intent.x,b.intent.z))<=b.intent.radius;
                string label=risk ? "留在危险区":circle && b.Threatened(owner) ? "脱离落钟":"落点";
                float y=q.y+25;
                Box(Mid(q.x,y,103,29),A(Night,.92f));
                Label(q.x,y-1,label,17,risk?Red:c,true);
            }
            for(int i=0;i<6;i++)
            {
                if(!preview.hit[i]) continue;
                Unit u=b.units[i];
                int value=Power[id]+(id==5 && u.mark>0 ? 24 : 0);
                if(id==7) value=Mathf.Min(value,u.maxHp-u.hp);
                bool lethal=i>=Boss && u.hp<=value;
                Color mark=lethal ? Hex(0xff8894) : i>=Boss ? Gold : Green;
                Rect target=Pad(bounds[i],i==Boss ? -35 : -6);
                float extra=6+4*Pulse(clock*6);
                foreach(float sx in new[]{-1f,1f})
                foreach(float sy in new[]{-1f,1f})
                {
                    Vector2 v=target.center+V(sx*(target.width*.5f+extra),sy*(target.height*.5f+extra));
                    Line(v,v-V(sx*17,0),3,mark);
                    Line(v,v-V(0,sy*17),3,mark);
                }
                string amount=i>=Boss?"−"+value+(lethal?" 击杀":""):
                    id==7?"生命 +"+value:"护盾 +"+value;
                float y=i==Boss ? Mathf.Max(149,target.yMin-16) : Mathf.Max(135,target.yMin-25);
                Vector2 anchor=PositionTag(V(centers[i].x,y)); y=anchor.y;
                Box(Mid(anchor.x,y,lethal || i<Boss?115:77,34),A(Night,.9f));
                Label(anchor.x,y-1,amount,19,mark,true);
            }
            if(freeAim && pick>=0)
            {
                Vector2 m=GroundPoint(V(preview.pointX,preview.pointZ));
                Tex(ring,Mid(m.x,m.y,29,21),White);
                Star(m,34,White);
            }
        }

        void BossEffects(Action a,float intensity)
        {
            float w=a.Wind, t=a.Tail;
            Vector2 c=centers[Boss];
            int type=a.warning.kind;
            if(type==4) { Spiral(c,w+t,Gold); return; }
            Dial(c,Mathf.Lerp(119,69,w),A(Red,.72f*(1-t)),w*1.7f);
            Glow(c,340,A(Red,.63f*intensity));
            if(type==3)
            {
                for(int i=4;i<6;i++) if(b.units[i].Alive && a.before[i].hp==0)
                    Spiral(centers[i],t*2,Amber);
            }
            if(type==2)
            {
                float spread=180+1350*Mathf.Pow(w,.94f);
                Tex(rim,Mid(c.x,c.y,spread,spread*.72f),A(Red,.7f*(1-t)));
            }
            if(type==1)
            {
                Vector2 p=GroundPoint(V(a.warning.x,a.warning.z));
                float radius=175*a.warning.radius*zoom*(1+t*.37f);
                Tex(rim,Mid(p.x,p.y,radius,radius*.72f),A(Red,1-t));
                Beam(p-V(0,610),p-V(0,610*(1-w*w)),97+70*w,Red,intensity*(1-t));
                if(a.struck) Burst(p,t,Red,true);
            }
            if(type<3)
            {
                for(int i=0;i<3;i++) if(a.atRisk[i])
                {
                    if(type!=1) Bolt(c,centers[i],w,Red,34,1-t,-119);
                    if(a.struck && a.before[i].shield>0) Barrier(i,1,t,Ice);
                }
            }
        }
        void CaptionAction()
        {
            var a=act;
            float t=a.Progress;
            Color color=a.move==Move.Clock?Red:Tones[a.owner];
            if (a.move==Move.Final && a.time<1.16f)
            {
                float appear=S(a.time*5f),exit=S((a.time-.84f)*3.25f);
                float start=lowMotion ? 0 : (1-appear)*W-exit*W;
                Box(Canvas,A(Night,.63f*appear*(1-exit)));
                alpha=appear*(1-exit);
                Rect artBand=R(start,201,W,493);
                Crop(trinity,artBand,.011f+(1-t)*.008f,a.owner/3f+.015f,.97f,.299f,Color.white);
                Tex(fadeDown,R(start,364,W,330),A(Night,.94f));
                Box(R(start,200,W,3),Gold); Box(R(start,694,W,3),Gold);
                Box(Mid(start+1194,510,300,41),A(Night,.82f));
                Label(start+1194,510,"共 鸣 终 结     /     "+b.units[a.owner].name,26,color,true);
                Label(start+1194,590,a.name,74,White,true,true);
                alpha=1;
                return;
            }
            if(a.broke) Ribbon("韧性击破    ·    本轮攻击已打断    /    共鸣 +20",697,Gold);
            else if(a.move==Move.Echo) Ribbon("逆奏  "+hits+" / 3     ·     首领 −"+hits*12+"     /     全队护盾 +"+hits*6,697,Gold);
            else if(a.move==Move.Clock && a.struck && a.warning.kind==1 && !a.atRisk[0] && !a.atRisk[1] && !a.atRisk[2])
                Ribbon("落钟未命中    ·    成功闪避",697,Green);
            else Ribbon(b.units[a.owner].name+"     /     "+a.name,666+64*SmoothShot(),color);
        }

        void Beam(Vector2 p,Vector2 q,float width,Color c,float light)
        {
            Line(p,q,width,A(c,.7f*light),slash);
            Line(p,q,width*.29f,A(White,light),slash);
        }
        void Bolt(Vector2 start,Vector2 end,float t,Color c,float width,float power,float arc=0)
        {
            t=S(t);
            Vector2 p=Vector2.Lerp(start,end,t)+V(0,arc*4*t*(1-t));
            Vector2 from=Vector2.Lerp(start,end,Mathf.Max(0,t-.32f));
            Beam(from,p,width,c,power);
            Star(p,width*2.7f,A(White,power));
            Glow(p,width*4,A(c,power));
        }
        void Barrier(int id,float f,float t,Color c)
        {
            Vector2 p=centers[id];
            float s=208*f, light=(1-t)*f;
            Tex(rim,Mid(p.x,p.y,s*.87f,s*1.14f),A(c,light*.57f));
            Tex(ring,Mid(p.x,p.y,s*.87f,s*1.14f),A(c,light));
            for(int i=0;i<7;i++)
            {
                var at=p+V(124*P(i*.372f)-62,118-219*P(i*.47f+clock*.88f));
                Star(at,21,A(White,light));
            }
        }
        void Cut(Vector2 p,float t,Color c,bool wide)
        {
            float left=wide?241:129, fade=Mathf.Clamp01(1-t);
            Vector2 dir=wide?V(-1,.24f):V(.73f,-.76f);
            Beam(p-dir*left,p+dir*left,wide?75:44,c,fade);
            Vector2 last=p;
            for(int i=0;i<=24;i++)
            {
                float k=i/24f;
                float arc=-2.9f+(k+t)*3.86f;
                Vector2 pos=p+V(Mathf.Cos(arc)*left,Mathf.Sin(arc)*left*(wide?.38f:.81f));
                if(i>0) Line(last,pos,3+Mathf.Sin(k*Mathf.PI)*14,A(c,fade));
                last=pos;
            }
            Star(last,90,A(White,fade));
        }
        void Rain(Vector2 p,float w,float tail,int count)
        {
            for(int i=0;i<count;i++)
            {
                Vector2 end=p+V(444*(P(.618f*i)-.5f),109*(P(.414f*i)-.4f));
                float t=Mathf.Clamp01((w+tail*.8f-.37f*P(.364f*i))*1.24f);
                if(t<1) Bolt(end-V(202,460),end,t,Amber,21,1-tail);
                else Star(end,46,A(Gold,1-tail));
            }
        }
        void Spiral(Vector2 p,float time,Color c)
        {
            float r=196*Mathf.Clamp01(1.25f-time*.64f);
            float opacity=Mathf.Clamp01(2-time);
            Glow(p,339,A(c,.69f*opacity));
            for(int i=0;i<35;i++)
            {
                float k=i/35f;
                Vector2 v=Dir(k*16-time*4)*r*(.34f+k);
                Star(p+v,11+32*k,A(c,opacity));
            }
        }
        void Burst(Vector2 p,float t,Color c,bool large)
        {
            float rad=large ? 233 : 126;
            float e=1-Sqr(1-t);
            Glow(p,rad*2.47f,A(c,1-t));
            Star(p,rad*1.64f,A(White,Sqr(1-t)));
            Tex(ring,Mid(p.x,p.y,rad*2*e,rad*2*e),A(c,.86f*Sqr(1-t)));
            for(int i=0;i<(large?29:15);i++)
            {
                float r=rad*(.36f+P(.382f*i));
                Vector2 v=Dir(i*2.39f)*r;
                Vector2 at=p+v*e+V(0,73*t*t);
                Beam(at-v*((1-t)*.39f),at,9,c,1-t);
                Star(at,8+i%5*5,A(i%2==0?White:c,1-t));
            }
        }
    }
}
