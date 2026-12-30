using UnityEngine;

namespace Hanser.Battle
{
    // 水浪、数据与火力的运动都由当前技能的真实起点、命中名单和落点驱动。
    public sealed partial class EclipseTrial
    {
        static readonly Color Aqua=Hex(0x42deff), Iris=Hex(0xbc83ff), Fire=Hex(0xff9444);
        void FlashArt(int tile,Vector2 p,float size,float opacity,bool left=false)
        {
            if(opacity<=.01f || size<2) return;
            float x=(tile%2)*.5f+.003f, y=(tile/2)*.5f+.003f;
            Crop(burstSheet,Mid(p.x,p.y,size,size),x+(left?.494f:0),y,left?-.494f:.494f,.494f,A(Color.white,opacity));
        }
        Vector2 DroneAt(Vector2 center)
        {
            // 炮台悬在攻击圈的侧上方，留出中心给目标、标记和伤害数字。
            float side=center.x>=0 ? 1 : -1;
            return GroundPoint(center)+V(side*130*zoom,(-47+4*Mathf.Sin(clock*4))*zoom);
        }
        void ShowDrone(Vector2 pos,float size,float opacity)
        {
            Glow(pos,size*1.77f,A(Aqua,opacity*.72f));
            Stamp(drone,Mid(pos.x,pos.y,size,size*.89f),A(Color.white,opacity));
        }
        void DroneDisplay(Action a)
        {
            bool follow=a!=null && a.plan!=null && (a.plan.follow || a.plan.salvo>0);
            if(b.turretCharges<=0 && !follow) return;
            Vector2 center=follow?a.cannon:V(b.turretX,b.turretZ);
            Vector2 at=DroneAt(center);
            if(preview!=null && !preview.follow && preview.salvo==0) return;
            float fade=follow && b.turretCharges==0 ? 1-a.Tail:1;
            if(a==null)
            {
                Vector2 anchor=GroundPoint(center);
                Line(at,anchor,1.6f,A(Aqua,.54f));
                Star(anchor,22,Ice);
            }
            ShowDrone(at,72*zoom,fade);
            if(!follow) return;
            float launch=Mathf.Clamp01((a.Wind-.51f)*2.25f);
            for(int i=Boss;i<6;i++)
            {
                if(!a.plan.hit[i] || (a.before[i].p-center).sqrMagnitude>b.turretRadius*b.turretRadius) continue;
                Bolt(at,centers[i],launch,Ice,33,1-a.Tail,-60);
            }
            if(a.plan.salvo>0 && a.struck)
                FlashArt(3,GroundPoint(center)-V(0,51),288,1-S(a.Tail*1.28f));
        }

        bool Signature(Action a,Vector2 start,Vector2 finish)
        {
            if(a.move!=Move.Final && a.move!=Move.Skill) return false;
            int style=TideId(b.team[a.owner]);
            if(style<0) return false;
            bool final=a.move==Move.Final;
            float w=final?Mathf.Clamp01((a.Wind-.57f)/.43f):a.Wind;
            float t=a.Tail;
            if(w<=0) return true;
            float scaleFX=final?1.28f:1;
            if(!lowMotion && (a.plan?.Varied==true || final))
            {
                float k=.20f*Mathf.Sin((w+t)*Mathf.PI*.5f);
                Tex(fadeUp,R(0,0,W,300),A(Night,k));
                Tex(fadeDown,R(0,450,W,450),A(Night,k));
            }
            if(a.plan!=null && a.plan.pearlHit>0)
                Bolt(start-V(0,37),centers[Boss],w,Gold,37,1-t,-160);
            if(a.plan!=null && a.plan.pearlGuard>0 && a.struck)
                for(int i=0;i<Boss;i++) if(b.units[i].Alive) Barrier(i,1,t,Gold);
            if(style==0) ConductorFX(a,start,finish,w,t,final);
            if(style==1) CipherFX(a,start,finish,w,t,final);
            if(style==2) GunnerFX(a,start,finish,w,t,final);

            // 命中不到的目标不会冒出冲击特效。
            float burst=S((w-.84f)*6.25f)*(1-S((t-.13f)*1.55f));
            if(burst>0)
                for(int i=Boss;i<6;i++)
                {
                    if(a.before[i].hp<=0 || (final ? i!=Boss && style==1 : !a.plan.hit[i])) continue;
                    float size=(i==Boss?222:145)*scaleFX;
                    var point=centers[i]+V(0,i==Boss?27:10);
                    if(style==0) point=feet[i]-V(0,size*.33f);
                    if(style==2 && a.skill==10) size*=.63f;
                    FlashArt(style+1,point,size,.94f*burst);
                }
            return true;
        }
        void ConductorFX(Action a,Vector2 start,Vector2 finish,float w,float t,bool final)
        {
            float intensity=S(w*2.9f)*(1-t);
            if(a.skill==0)
            {
                var origin=GroundPoint(a.before[a.owner].p);
                var crest=feet[a.owner];
                bool left=a.plan.dirX<0;
                if(a.struck && a.plan.card.variation==Cadenza.Return) left=!left;
                Vector2 delta=crest-origin;
                Vector2 axis=delta.normalized;
                Vector2 side=V(-axis.y,axis.x);
                float depth=Mathf.Min(delta.magnitude*.21f,44);
                for(int j=0;j<3;j++)
                {
                    Vector2 prev=origin;
                    for(int n=1;n<=18;n++)
                    {
                        float f=n/18f;
                        float bend=Mathf.Sin(f*Mathf.PI)*(j-1)*depth;
                        var next=origin+f*delta+side*bend+V(0,-17*Mathf.Sin(f*6.28f+w*4)*f);
                        Line(prev,next,j==1?7:3,A(j==1?Ice:j==0?Gold:Aqua,intensity*.83f));
                        if(n%4==1) Star(next,18+16*f,A(White,intensity));
                        prev=next;
                    }
                }
                FlashArt(0,crest+V(left?-33:33,-59),196,.85f*intensity,left);
                return;
            }
            if(a.skill==7 || a.skill==8 || final)
            {
                for(int j=0;j<3;j++)
                {
                    if(!b.units[j].Alive || a.skill==7 && j!=a.target) continue;
                    var center=centers[j];
                    Bolt(start,center,w,Gold,24,1-t,-109);
                    Barrier(j,S(w*1.2f),t,a.skill==7?Green:Ice);
                    for(int n=0;n<9;n++)
                    {
                        float theta=2*Mathf.PI*n/9+4*(w+t);
                        var point=center+V(Mathf.Sin(theta)*70,Mathf.Cos(theta)*32+96-178*P(.18f*n+(w+t)*.62f));
                        Star(point,25,A(n%3==0?Gold:Ice,intensity));
                    }
                }
                if(!final) return;
            }
            if(final)
            {
                for(int i=Boss;i<6;i++) if(a.before[i].hp>0)
                {
                    Bolt(start,centers[i],w,Aqua,50,1-t,-168);
                    FlashArt(0,Vector2.Lerp(start,centers[i],S(w)),191,.81f*intensity,centers[i].x<start.x);
                }
                return;
            }
            Vector2 p=GroundPoint(V(a.plan.pointX,a.plan.pointZ));
            Bolt(start,p,w,Gold,35,1-t,-166);
            if(a.skill==6)
                for(int i=4;i<=5;i++) if(a.before[i].hp>0)
                    Bolt(centers[i],p,w,Aqua,32,1-t,-48);
            // 两道浪头沿地面反向收束，实际半径与预览一致。
            float radius=a.plan.radius*87*zoom*(1-.77f*S(w));
            for(int n=0;n<2;n++)
            {
                float angle=(w+t*.36f)*4.62f+n*Mathf.PI;
                var point=p+V(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius*.73f-56);
                FlashArt(0,point,208,.86f*intensity,n==1);
            }
            Star(p-V(0,32),124,A(Gold,intensity));
            if(a.plan.card.partyShield>0 && a.struck)
                for(int j=0;j<3;j++) if(b.units[j].Alive) Barrier(j,1,t,Ice);
        }

        void CipherFX(Action a,Vector2 start,Vector2 finish,float w,float t,bool final)
        {
            float fade=S(w*4)*(1-S((t-.26f)*1.47f));
            bool shield=a.skill==8 || a.skill==2;
            if(shield)
            {
                for(int i=0;i<3;i++)
                    if(b.units[i].Alive && (i==a.owner || a.skill==8)) Barrier(i,w,t,Iris);
                finish=start;
            }
            Vector2 from=GroundPoint(a.before[a.owner].p)-V(0,69);
            bool fracture=a.skill==0;
            if(fracture || final)
            {
                Vector2 end=fracture?start:finish;
                Beam(from,end,67,Iris,fade);
                for(int n=0;n<28;n++)
                {
                    float d=P(n*.389f);
                    float step=Mathf.Clamp01(n*.036f+.09f*w);
                    Vector2 p=Vector2.Lerp(from,end,step)+V(28*(P(n*.28f)-.5f),118*(d-.5f));
                    float size=n%3==0?17:9;
                    Box(Mid(p.x,p.y,size,size),A(n%4==0?White:Iris,fade*.71f));
                }
            }
            else if(!shield) Bolt(start,finish,w,Iris,45,1-t,58);
            float rad=(final?171:108)*(1.39f-.49f*S(w));
            Color neon=Hex(0xff90ed);
            // 分段锁框与逐行扫描。封招时用双竖线给出停手信号。
            for(int i=0;i<4;i++)
            {
                var corner=finish+V(i%2==0?-rad:rad,i<2?-rad:rad);
                var delta=finish-corner;
                Line(corner,corner+V(delta.x*.34f,0),4,A(Iris,fade));
                Line(corner,corner+V(0,delta.y*.34f),4,A(Ice,fade));
            }
            Vector2 sweep=finish+V(0,(P(w*1.99f)-.5f)*rad*1.72f);
            Beam(sweep-V(rad*1.26f,0),sweep+V(rad*1.26f,0),21,neon,fade);
            for(int i=0;i<22;i++)
            {
                float u=P(.2143f*i+S(w)*.63f);
                Vector2 d=Dir(i*2.399f);
                Vector2 p=finish+d*rad*(.45f+u+S(t)*1.47f);
                float len=5+11*P(.41f*i);
                Color c=A(i%3==0?Ice:neon,fade);
                if(i%2==0) Stroke(Mid(p.x,p.y,len,len),c,2);
                else Box(Mid(p.x,p.y,len,len),c);
            }
            if(a.plan?.card.variation==Cadenza.Freeze)
            {
                for(int i=-1;i<=1;i+=2)
                    Box(Mid(finish.x+i*25,finish.y,23,99),A(White,fade));
                Tex(ring,Mid(finish.x,finish.y,188,188),A(Iris,fade));
            }
            if(final || fracture) Cut(finish,w*.42f+t*.58f,Iris,final);
        }

        void GunnerFX(Action a,Vector2 start,Vector2 finish,float w,float t,bool final)
        {
            float fade=S(w*3)*(1-t);
            if(a.skill==10 || a.plan?.redirect!=null)
            {
                Vector2 center=V(a.plan.pointX,a.plan.pointZ);
                Vector2 point=GroundPoint(center);
                var end=a.skill==10?DroneAt(center):point-V(0,75);
                Vector2 bot=Vector2.Lerp(start,end,S(w))-V(0,151*4*w*(1-w));
                if(!a.struck || a.skill!=10) ShowDrone(bot,86,fade);
                Beam(bot,point,39,Aqua,fade);
                Tex(ring,Mid(point.x,point.y,173*w,129*w),A(Aqua,fade));
                if(a.plan.redirect!=null)
                {
                    Bolt(centers[Boss],bot,w,Fire,40,1-t);
                    for(int n=0;n<3;n++)
                    {
                        float d=78+P(w+t+n/3f)*149;
                        Tex(ring,Mid(bot.x,bot.y,d,d*.6f),A(Gold,.7f*fade));
                    }
                }
                return;
            }
            if(a.skill==9)
            {
                Vector2 tip=GroundPoint(a.before[a.owner].p+V(a.plan.dirX,a.plan.dirZ)*a.plan.length)-V(0,66);
                Beam(start,Vector2.Lerp(start,tip,S(w*1.2f)),95,Aqua,fade);
                Bolt(start,tip,w,Fire,52,1-t);
                return;
            }
            if(a.skill==3)
            {
                for(int n=0;n<3;n++)
                {
                    float progress=Mathf.Clamp01((w-.12f*n-.18f)*1.8f);
                    if(progress<=0) continue;
                    Bolt(start+V(0,(n-1)*15),finish,progress,n==1?Fire:Aqua,32,1-t,(n-1)*45);
                }
                return;
            }
            for(int i=Boss;i<6;i++)
            {
                if(a.before[i].hp==0 || !final && !a.plan.hit[i]) continue;
                var target=centers[i];
                float size=(final?265:177)*(1.15f-.45f*S(w));
                Dial(target,size*.5f,A(Fire,fade),-w*1.6f,24);
                for(int n=-1;n<=1;n++)
                {
                    var origin=target+V(n*172,-337);
                    if(final)
                    {
                        origin=Vector2.Lerp(start+V(n*83,0),target+V(n*136,-185),S(w*2.4f));
                        ShowDrone(origin,n==0?106:69,fade);
                    }
                    float progress=Mathf.Clamp01((w-.21f-.09f*(n+1))*1.75f);
                    if(progress<=0) continue;
                    var point=Vector2.Lerp(origin,target,progress*progress);
                    Beam(origin,point,49,n==0?Fire:Aqua,fade);
                    Star(point,79,A(White,fade));
                    Glow(point,91,A(Fire,fade));
                }
            }
        }

        void Breaker(Action a)
        {
            Intent warning=a.warning;
            float w=a.Wind,t=a.Tail;
            float fade=S(w*4)*(1-S((t-.1f)*1.49f));
            if(warning.kind==5)
            {
                Vector2 start=GroundPoint(V(warning.x,warning.z));
                Vector2 end=GroundPoint(V(warning.endX,warning.endZ));
                for(int i=0;i<3;i++)
                {
                    var p=Vector2.Lerp(start,end,S((w-.12f*i)*1.26f));
                    FlashArt(0,p-V(0,74),284-i*54,.89f*fade,end.x<start.x);
                }
            }
            if(warning.kind==6)
            {
                float r=warning.inner+(warning.radius-warning.inner)*S(w);
                for(int i=0;i<11;i++)
                {
                    var p=GroundPoint(V(warning.x,warning.z)+Dir(i*.5712f)*r);
                    FlashArt(1,p-V(0,72),178,fade*.68f);
                }
            }
            for(int i=0;i<2;i++) if((warning.ripples&(1<<i))!=0)
            {
                var at=i==0?V(warning.leftX,warning.leftZ):V(warning.rightX,warning.rightZ);
                var p=GroundPoint(at);
                Bolt(centers[i+4],p,w,Fire,39,fade,-193);
                FlashArt(1,p-V(0,95),230,fade*S((w-.45f)*2));
            }
            if(a.struck && warning.Attacks)
                for(int i=0;i<3;i++) if(a.atRisk[i])
                    FlashArt(1,feet[i]-V(0,84),227,fade);
        }
    }
}
