using UnityEngine;

namespace Hanser.Battle
{
    public sealed partial class EclipseTrial
    {
        void PartnerEffects(Action a,Vector2 from,Vector2 target)
        {
            bool ult=a.move==Move.Final;
            int hero=b.team[a.owner];
            Color c=Tones[a.owner];
            float w=ult?S((a.Wind-.55f)*2.22f):a.Wind,t=a.Tail;
            float fade=S(w*3)*(1-S((t-.18f)*1.27f));
            if(fade<.005f) return;
            if(a.plan?.card.variation==Cadenza.Decoy)
                Bolt(centers[Boss],target,w,Ice,34,fade,-147);
            if(!ult && !a.plan.card.Attacks) target=a.skill==7?centers[a.target]:from;
            if(ult && b.Hero(a.owner).final.single+b.Hero(a.owner).final.area==0) target=from;
            switch(hero)
            {
                case 0:
                    if(!ult && !a.plan.card.Attacks) break;
                    Vector2 dash=GroundPoint(a.before[a.owner].p)-V(0,49);
                    for(int k=-1;k<2;k++)
                        Beam(dash+V(0,16*k),Vector2.Lerp(dash,target+V(0,39*k),S(w*1.23f)),22,c,fade);
                    if(a.struck) Cut(target,t,Ice,false);
                    break;
                case 1:
                    if(a.skill!=4)
                        for(int k=-1;k<=1;k++)
                            Bolt(from,target,Mathf.Clamp01((w-.09f*(k+1))*1.33f),Fire,36,fade,k*83);
                    if(a.struck) FlashArt(3,target,ult?293:167,fade*.8f);
                    break;
                case 2:
                    // 旋转五芒星。回复以队友为心，牵引以落点为心。
                    float r=(ult?175:105)*S(w*1.6f);
                    for(int n=0;n<5;n++)
                    {
                        float theta=n*1.256637f+w+t*.45f;
                        Vector2 point=target+Dir(theta)*r;
                        Line(point,target+Dir(theta+2.513274f)*r,3,A(Gold,fade));
                        Star(point,41,A(White,fade));
                    }
                    break;
                case 4:
                case 10:
                    // 金色取证镜与银白瞄准镜。
                    float size=(hero==4?116:156)*(1.26f-.61f*S(w));
                    Dial(target,size,A(c,fade),-w*1.7f,24);
                    for(int i=0;i<4;i++)
                    {
                        Vector2 d=Dir(i*Mathf.PI*.5f);
                        Line(target+d*size*.55f,target+d*size*1.21f,2.6f,A(c,fade));
                    }
                    if(hero==4) Line(target+V(.7f,.7f)*size,target+V(1.26f,1.26f)*size,12,A(Gold,fade));
                    else if(w>.6f) Beam(from,target,44,White,fade);
                    break;
                case 5:
                case 9:
                    for(int k=0;k<19;k++)
                    {
                        float u=P(k*.63f+(w+t)*.46f);
                        float theta=k*2.4f;
                        Vector2 d=Dir(theta);
                        Vector2 center=target+d*(62+104*u)-V(0,u*97);
                        Color col=A(k%4==0?White:c,fade*(1-u));
                        if(hero==5)
                        {
                            Line(center,center+Dir(theta+w*4)*21,9,col,slash);
                            Star(center,22,col);
                        }
                        else
                        {
                            float width=17+P(k*.47f)*21;
                            Tex(ring,Mid(center.x,center.y,width,width),col);
                            Star(center-V(width*.27f,width*.26f),20,col);
                        }
                    }
                    break;
                case 8:
                    for(int k=0;k<8;k++)
                    {
                        Vector2 q=target+Dir(k*.7854f+w)*((1-S(w))*146+73+t*116);
                        Gem(q.x,q.y,27,A(Aqua,fade));
                        Gem(q.x,q.y,18,A(Ink,fade));
                        Star(q,22,A(White,fade));
                    }
                    if(a.struck && a.plan?.discharge>0) FlashArt(2,target,197,fade*.8f);
                    break;
                case 11:
                    for(int i=-1;i<2;i++)
                    {
                        Vector2 last=target+V(i*166,-465);
                        for(int j=1;j<=12;j++)
                        {
                            float u=j/12f;
                            Vector2 q=target+V(i*166+83*Mathf.Sin(j*14+i*27+Mathf.Floor(w*9)), -465)*(1-u);
                            Line(last,q,6,A(Gold,fade));
                            Line(last,q,2,A(White,fade));
                            last=q;
                        }
                    }
                    if(a.struck) FlashArt(3,target,195,fade*.62f);
                    break;
            }
        }
        void EnemyAccent(Action a)
        {
            float w=a.Wind,t=a.Tail;
            float fade=S(w*3)*(1-S(t*1.3f));
            Intent attack=a.warning;
            if(!attack.Attacks) return;
            var anchor=GroundPoint(V(attack.x,attack.z));
            if(b.stage==0)
            {
                if(attack.kind==2) anchor=centers[Boss];
                Dial(anchor,166,A(Gold,fade),-3.14f*w,30);
                Line(anchor,anchor+Dir(w*7.6f)*127,5,A(Gold,fade));
                Line(anchor,anchor+Dir(w*.75f)*79,9,A(Gold,fade));
            }
            if(b.stage==2)
            {
                for(int n=0;n<3;n++) if(a.atRisk[n])
                {
                    var c=centers[n];
                    for(int j=0;j<16;j++)
                    {
                        var d=Dir(j*2.39996f+w);
                        var point=c+d*(174-96*S(w)+t*146);
                        Line(point,point+V(-d.y,d.x)*31,19,A(j%2==0?Red:Gold,fade),slash);
                    }
                }
            }
            if(b.stage==3 && attack.kind==5)
            {
                Vector2 tip=GroundPoint(V(attack.endX,attack.endZ));
                Beam(anchor,Vector2.Lerp(anchor,tip,S(w)),94,Fire,fade);
                if(a.struck) FlashArt(3,tip-V(0,54),231,fade);
            }
            if(b.stage==4 && attack.kind==8)
            {
                for(int n=0;n<24;n++)
                {
                    float u=(P(n*.139f+w*.54f)-.5f)*12;
                    Vector2 q=GroundPoint(n%2==0 ? V(u,attack.z):V(attack.x,u*.54f));
                    Box(Mid(q.x,q.y,18,18),A(Iris,fade));
                    Star(q,28,A(White,fade));
                }
            }
        }
    }
}
