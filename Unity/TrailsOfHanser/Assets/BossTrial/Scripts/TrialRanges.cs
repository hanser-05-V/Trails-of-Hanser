using System.Collections.Generic;
using UnityEngine;

namespace Hanser.Battle
{
    public sealed partial class EclipseTrial
    {
        // 所有范围都是战场 XZ 平面内的网格。与人物共用同一个三维相机，跟拍时不会在屏幕上滑移。
        sealed class FloorInk
        {
            readonly Mesh mesh;
            readonly List<Vector3> vertices=new List<Vector3>(6000);
            readonly List<Color32> colors=new List<Color32>(6000);
            readonly List<int> indices=new List<int>(9000);
            public FloorInk(Mesh m) { mesh=m; mesh.MarkDynamic(); }
            public void Begin() { vertices.Clear(); colors.Clear(); indices.Clear(); }
            public void Present()
            {
                mesh.Clear();
                if(vertices.Count==0) return;
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices,0,true);
            }
            void Vertex(Vector2 p,Color c)
            {
                vertices.Add(Ground(p)); colors.Add(c);
            }
            void Tri(Vector2 p,Vector2 q,Vector2 r,Color c)
            {
                int j=vertices.Count;
                Vertex(p,c); Vertex(q,c); Vertex(r,c);
                indices.Add(j); indices.Add(j+1); indices.Add(j+2);
            }
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color near,Color far)
            {
                int j=vertices.Count;
                Vertex(a,near); Vertex(b,near); Vertex(c,far); Vertex(d,far);
                indices.Add(j); indices.Add(j+1); indices.Add(j+2);
                indices.Add(j); indices.Add(j+2); indices.Add(j+3);
            }
            public void Stroke(Vector2 p,Vector2 q,float width,Color c)
            {
                Vector2 direction=(q-p).normalized;
                Vector2 n=V(-direction.y,direction.x)*(width*.5f);
                Quad(p+n,p-n,q-n,q+n,c,c);
            }
            public void Path(Vector2 p,Vector2 q,Color c,float t,float width=.29f)
            {
                Vector2 dir=(q-p).normalized, n=V(-dir.y,dir.x)*width*.5f;
                float length=(q-p).magnitude;
                if(length<.12f) return;
                Stroke(p,q,width,A(c,.28f));
                Stroke(p,q,.034f,A(c,.85f));
                for(float f=P(t*1.63f)*.54f;f<length-.24f;f+=.54f)
                {
                    var a=p+dir*f;
                    Stroke(a+n,a+dir*.16f,.042f,c);
                    Stroke(a-n,a+dir*.16f,.042f,c);
                }
                Tri(q,q-dir*.34f+n*1.46f,q-dir*.34f-n*1.46f,c);
            }
            public void Lane(Vector2 start,Vector2 end,float halfWidth,Color c,float t)
            {
                Vector2 d=(end-start).normalized;
                Vector2 side=V(-d.y,d.x)*halfWidth;
                Quad(start-side,start+side,end+side,end-side,A(c,.12f),A(c,.42f));
                Stroke(start+side,end+side,.043f,c); Stroke(start-side,end-side,.043f,c);
                Stroke(end+side,end-side,.028f,c);
                Path(start,end,c,t,.52f);
            }
            public void RingZone(Vector2 p,float inner,float outer,Color color,float pulse)
            {
                for(int j=0;j<96;j++)
                {
                    Vector2 d=Dir(j*Mathf.PI/48),e=Dir((j+1)*Mathf.PI/48);
                    Quad(p+d*inner,p+e*inner,p+e*outer,p+d*outer,A(color,.27f+.12f*pulse),A(color,.32f));
                }
                Sector(p,inner,Green,.06f);
                Sector(p,outer,color,0,0,Mathf.PI,true,pulse);
            }
            public void Sector(Vector2 p,float radius,Color c,float fill=.18f,float heading=0,
                               float half=Mathf.PI,bool teeth=false,float phase=0)
            {
                if(radius<.018f) return;
                int count=half>=3 ? 96 : 52;
                Vector2 prev=Dir(heading-half);
                for(int i=1;i<=count;i++)
                {
                    Vector2 next=Dir(heading-half+2*half*i/count);
                    Vector2 q=p+prev*radius, r=p+next*radius;
                    if(fill>0)
                    {
                        Tri(p,q,r,A(c,fill));
                        Quad(p+prev*radius*.73f,p+next*radius*.73f,r,q,A(c,0),A(c,.25f));
                    }
                    float thickness=Mathf.Min(.042f,radius*.065f);
                    Quad(q,r,r-next*thickness,q-prev*thickness,c,c);
                    if(teeth && i%4==0)
                    {
                        Vector2 perp=V(next.y,-next.x);
                        float l=i%12==0?.16f:.077f;
                        Stroke(r-next*.045f,r-next*(l+.05f),i%12==0?.036f:.022f,A(c,.89f));
                        if(i%12==0) Tri(r+perp*.067f,r-perp*.067f,r-next*(.11f+.07f*phase),c);
                    }
                    prev=next;
                }
                if(half<3.14f)
                {
                    Stroke(p,p+Dir(heading-half)*radius,.041f,c);
                    Stroke(p,p+Dir(heading+half)*radius,.041f,c);
                }
            }
        }

        FloorInk ink;
        void SetupRanges()
        {
            var o=new GameObject("施法指示与危险区域");
            o.transform.SetParent(transform,false);
            var mesh=Own(new Mesh { name="战场预览" });
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mr=o.AddComponent<MeshRenderer>();
            mr.sharedMaterial=Own(new Material(court.sharedMaterial));
            mr.sortingOrder=-62;
            mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows=false;
            ink=new FloorInk(mesh);
        }

        void RenderRanges()
        {
            phantom.enabled=selectedGlow.enabled=false;
            ink.Begin();
            if(page!=Page.Fight || Linking) { ink.Present(); return; }
            if(linkPick)
            {
                for(int i=0;i<6;i++)
                    if(b.units[i].Alive)
                        ink.Sector(Pos(b.units[i]),i==Boss?1.63f:1.04f,i<Boss?Tones[i]:Gold,.32f,0,Mathf.PI,true);
                ink.Present(); return;
            }
            if(b.phase==2 && b.units[Boss].Alive)
            {
                var anchor=Pos(b.units[Boss]);
                Color color=A(Hex(0xff9058),.73f);
                ink.Sector(anchor,1.54f,color,.08f,0,Mathf.PI,true,.5f);
                ink.Sector(anchor,1.36f,color,0);
                ink.Stroke(anchor,anchor+Dir(-clock*.87f)*1.31f,.042f,color);
                ink.Stroke(anchor,anchor+Dir(-clock*.11f)*.92f,.06f,color);
            }
            if(b.turretCharges>0)
            {
                var center=V(b.turretX,b.turretZ);
                ink.Sector(center,b.turretRadius,Ice,.08f);
                for(int n=0;n<6;n++)
                {
                    Vector2 d=Dir(n*Mathf.PI/3+clock*.7f);
                    ink.Stroke(center+d*(b.turretRadius-.28f),center+d*b.turretRadius,.085f,Ice);
                }
                ink.Sector(center,.39f,Ice,.5f);
            }
            if(finalPick>=0)
            {
                for(int i=0;i<6;i++)
                {
                    if(!b.units[i].Alive) continue;
                    var f=b.Hero(finalPick).final;
                    bool hit=i==Boss && f.single>0 || i>=Boss && f.area>0 ||
                             i<Boss && (f.heal>0 || f.shield>0 || b.Has(Charm.Star));
                    if(!hit) continue;
                    ink.Sector(Pos(b.units[i]),i==Boss?1.53f:1.06f,Tones[finalPick],.36f,0,Mathf.PI,true);
                }
                ink.Present(); return;
            }
            Intent danger=act!=null && act.move==Move.Clock ? act.warning : b.Forecast(act!=null && !act.struck?act.plan:preview);
            float pulse=Pulse(clock*5);
            if((act==null || !act.struck) && danger!=null)
            {
                Color alarm=danger.blocked?Ice:Hex(0xff4054);
                Vector2 at=V(danger.x,danger.z);
                Vector2 end=V(danger.endX,danger.endZ);
                float r=danger.radius;
                if(danger.ripples!=0)
                {
                    for(int i=0;i<2;i++) if((danger.ripples&(1<<i))!=0)
                    {
                        Vector2 q=i==0 ? V(danger.leftX,danger.leftZ) : V(danger.rightX,danger.rightZ);
                        ink.Sector(q,BattleModel.RippleRadius,Hex(0xff724b),.14f+.12f*pulse,0,Mathf.PI,true,pulse);
                        ink.Sector(q,BattleModel.RippleRadius*.9f,A(Gold,.71f),0);
                        ink.Stroke(Pos(b.units[i+4]),q,.04f,Gold);
                    }
                }
                if(danger.kind==5)
                {
                    var tip=at+V(danger.dirX,danger.dirZ)*danger.length;
                    ink.Lane(at,tip,r,alarm,clock);
                    if(b.stage==3) ink.Sector(end,.5f,alarm,.49f,0,Mathf.PI,true,pulse);
                }
                if(danger.kind==6) ink.RingZone(at,danger.inner,r,alarm,pulse);
                if(danger.kind==7) ink.Sector(end,r,alarm,.23f+.12f*pulse,0,Mathf.PI,true,pulse);
                if(danger.kind==8)
                {
                    ink.Lane(V(-6.75f,at.y),V(6.75f,at.y),r,alarm,clock);
                    ink.Lane(V(at.x,3.45f),V(at.x,-3.45f),r,alarm,clock);
                }
                if(danger.kind==9)
                    ink.Sector(at,r,alarm,.24f+.13f*pulse,Mathf.Atan2(danger.dirZ,danger.dirX),danger.angle,true,pulse);
                if(danger.kind==1 || danger.kind==7)
                {
                    ink.Sector(at,danger.radius,alarm,.19f+.11f*pulse,0,Mathf.PI,true,pulse);
                    ink.Sector(at,danger.radius*(.73f+.24f*P(clock*.62f)),A(alarm,.41f),0);
                }
                if(danger.kind==0)
                {
                    ink.Sector(at,.83f,alarm,.26f,0,Mathf.PI,true,pulse);
                    ink.Stroke(Pos(b.units[Boss]),at,.06f,A(alarm,.8f));
                }
                if(danger.kind==2)
                    for(int i=0;i<3;i++) if(b.units[i].Alive)
                        ink.Sector(Pos(b.units[i]),.76f,alarm,.21f,0,Mathf.PI,true,pulse);
            }

            var plan=preview;
            if(act!=null && !act.struck && act.move==Move.Skill) plan=act.plan;
            if(plan==null) { ink.Present(); return; }
            var card=plan.card;
            int owner=card.owner;
            Vector2 caster=Pos(b.units[owner]);
            Vector2 land=V(plan.x,plan.z), point=V(plan.pointX,plan.pointZ);
            Color c=plan.useful ? card.Attacks?Green:Ice : Muted;
            if(plan.Varied) c=card.Attacks?Gold:Ice;
            if(act!=null) c=A(c,.66f*(1-act.Wind));
            if(plan.salvo>0)
            {
                Vector2 cannon=V(b.turretX,b.turretZ);
                ink.Sector(cannon,b.turretRadius,Gold,.18f,0,Mathf.PI,true,pulse);
                ink.Path(cannon,point,Ice,clock);
            }
            ink.Sector(caster,.78f,c,.2f,0,Mathf.PI,true,pulse);

            if((land-caster).sqrMagnitude>.08f)
            {
                if(card.shape!=0) ink.Path(caster,land,c,clock);
                ink.Sector(land,.57f,c,.27f);
                if(act==null)
                {
                    phantom.sprite=figures[owner].sprite;
                    phantom.flipX=land.x>point.x;
                    float size=height[owner]*.01f;
                    Place(phantom,Ground(land),size*Ratio(owner),size,A(c,.42f+.14f*pulse));
                }
            }
            if(act==null)
            {
                var body=figures[owner];
                selectedGlow.sprite=body.sprite;
                selectedGlow.flipX=body.flipX;
                float size=height[owner]*.0106f;
                Place(selectedGlow,body.transform.position-cam.transform.up*.042f,size*Ratio(owner),size,A(c,.83f));
            }
            switch(card.shape)
            {
                case 0:
                case 9:
                    Vector2 tip=caster+V(plan.dirX,plan.dirZ)*plan.length;
                    ink.Lane(caster,tip,plan.radius,c,clock);
                    if(card.variation==Cadenza.Return)
                    {
                        Vector2 shift=V(-plan.dirZ,plan.dirX)*plan.radius*.6f;
                        ink.Path(tip+shift,land+shift,Ice,clock);
                    }
                    else if(card.shape==0 && (tip-land).sqrMagnitude>.12f) ink.Path(tip,land,c,clock);
                    break;
                case 1:
                    ink.Sector(land,plan.radius,c,.3f,Mathf.Atan2(plan.dirZ,plan.dirX),plan.angle,true,pulse);
                    ink.Stroke(land,land+V(plan.dirX,plan.dirZ)*plan.radius,.025f,A(c,.66f)); break;
                case 2: ink.Sector(caster,3.7f,A(c,.38f),.035f); break;
                case 3:
                case 5:
                case 7:
                    ink.Path(land,point,c,clock,.19f);
                    ink.Sector(point,.81f,c,.21f);
                    break;
                case 4:
                case 10:
                    ink.Sector(point,plan.radius,c,.26f,0,Mathf.PI,true,pulse);
                    ink.Sector(point,plan.radius*.64f,A(c,.61f),.04f);
                    ink.Path(caster,point,A(c,.71f),clock,.13f);
                    break;
                case 6:
                    ink.Sector(point,plan.radius,c,.24f,0,Mathf.PI,true,pulse);
                    for(int i=4;i<=5;i++) if(b.units[i].Alive)
                    {
                        Vector2 p=V(plan.wedgeX[i-4],plan.wedgeZ[i-4]);
                        ink.Path(Pos(b.units[i]),p,c,clock,.26f);
                        ink.Sector(p,.44f,c,.22f);
                    }
                    break;
                case 8:
                    for(int i=0;i<3;i++) if(b.units[i].Alive)
                    {
                        ink.Sector(Pos(b.units[i]),.88f,c,.29f);
                        ink.Stroke(caster,Pos(b.units[i]),.046f,c);
                    }
                    break;
            }
            ink.Present();
        }
    }
}
