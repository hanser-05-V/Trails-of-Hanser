using UnityEngine;

namespace Hanser.Battle
{
    public sealed partial class EclipseTrial
    {
        Material[] linkPanels;
        Font brush;
        GUIStyle linkStyle;
        static readonly Vector2[] LinkEyes={new Vector2(.581f,.356f),new Vector2(.648f,.424f),new Vector2(.505f,.325f)};
        static readonly string[] LinkTags={"R E W R I T E","S A L V O","E N C O R E"};
        static readonly int[] PanelOrder={1,2,0};

        void SetupLink()
        {
            brush=Own(Font.CreateDynamicFontFromOSFont(new[] {
                "FZShuTi","STXingkai","KaiTi","STKaiti","STSong","Microsoft YaHei","Arial" },90));
            var shader=Resources.Load<Shader>("Eclipse/StarTide");
            if(!shader || !shader.isSupported) return;
            linkPanels=new Material[3];
            for(int i=0;i<3;i++) linkPanels[i]=Own(new Material(shader));
        }

        // 眼睛是画面的锚点。共用工程原始立绘，整张取景，不改变人物比例。
        void PanelArt(int id,Vector2 eye,float width,float left,float right,float tilt,
            float t,float sweep,float shine,float opacity,bool mirror=false,bool solo=false)
        {
            if(opacity<=.001f || right<=left) return;
            float sign=mirror?-1:1;
            Vector2 face=LinkEyes[id]-V(.5f,.5f);
            Vector2 c=eye-V(face.x*sign,face.y)*width;
            Texture tex=heroes[SoloOrder[id]].texture;
            if(linkPanels==null)
            {
                float x=Mathf.Max(0,left), w=Mathf.Min(W,right)-x;
                if(w<=0) return;
                Box(R(x,0,w,H),A(Ink,opacity));
                Glow(eye,width,A(LinkColors[id],opacity*.57f));
                float sx=Mathf.Max(x,c.x-width*.5f), ex=Mathf.Min(x+w,c.x+width*.5f);
                if(ex>sx) Crop(tex,R(sx,c.y-width*.5f,ex-sx,width),
                    .5f+sign*(sx-c.x)/width,0,sign*(ex-sx)/width,1,A(Color.white,opacity));
                Box(R(x,0,3,H),A(White,opacity));
                return;
            }
            var mat=linkPanels[id];
            mat.SetColor("_Tint",LinkColors[id]);
            mat.SetVector("_Face",new Vector4(c.x,c.y,sign/width,1/width));
            mat.SetVector("_Cut",new Vector4(left,right,tilt,t));
            mat.SetVector("_Timing",new Vector4(sweep,shine,opacity,solo?1:0));
            GUI.color=Color.white;
            Graphics.DrawTexture(Px(Canvas),tex,mat);
        }

        void Calligraphy(Vector2 at,string words,float size,Color ink,float opacity,float lean=.16f)
        {
            if(opacity<.005f) return;
            var saved=GUI.matrix;
            var matrix=Matrix4x4.identity;
            matrix.m01=-lean;
            matrix.m03=(at.y*scale+offset.y)*lean;
            GUI.matrix=matrix*saved;
            var bounds=Px(Mid(at.x,at.y,Mathf.Max(800,size*words.Length*1.4f),size*1.48f));
            if(linkStyle==null)
                linkStyle=new GUIStyle(GUI.skin.label) {font=brush,alignment=TextAnchor.MiddleCenter,
                    fontStyle=FontStyle.Bold,clipping=TextClipping.Overflow,
                    richText=false,wordWrap=false,padding=new RectOffset()};
            var style=linkStyle;
            style.fontSize=Mathf.RoundToInt(size*scale);
            GUI.color=Color.white;
            style.normal.textColor=A(Night,opacity);
            GUI.Label(new Rect(bounds.x+7*scale,bounds.y+7*scale,bounds.width,bounds.height),words,style);
            style.normal.textColor=A(ink,opacity);
            GUI.Label(new Rect(bounds.x-2*scale,bounds.y+3*scale,bounds.width,bounds.height),words,style);
            style.normal.textColor=A(White,opacity);
            GUI.Label(bounds,words,style);
            GUI.matrix=saved;
        }
        void LinkMotes(float time,float power)
        {
            for(int n=0;n<54;n++)
            {
                float k=P(.1723f*n-time*(.19f+.07f*(n%5)));
                float x=1710*k-55, y=P(.6873f*n+.3f)*1100-x*.17f;
                Vector2 p=V(x,y);
                Color col=n%4==0?White:LinkColors[n%3];
                float v=(1-Mathf.Abs(2*k-1))*power;
                if(n%4==1) Star(p,17+36*Pulse(time*4+n),A(col,v));
                else Line(p,p+V(1,-.29f)*(13+55*P(n*.73f)),2+n%3,A(col,v*.74f),slash);
            }
        }
        void SoloCard(int part,float u)
        {
            var color=LinkColors[part];
            var data=Roster.Heroes[SoloOrder[part]];
            float enter=S(u/.145f), quit=S((u-.83f)/.22f), alpha=enter*(1-quit);
            float drift=1-S(u/.27f);
            float x=1197+248*(1-enter)+105*quit;
            PanelArt(part,V(503+drift*109-u*63,303+u*23),1070+435*drift+64*u,-380,
                L(-230,1910,enter)-quit*2010,.42f,u,u,drift*.43f,1,false,true);
            LinkMotes(u,alpha);
            if(alpha<=0) return;
            Glow(V(x,467),902,A(color,.26f*alpha));
            Beam(V(x-395,505),V(x+471,429),73,color,alpha);
            Line(V(x-207,305),V(x+207,305),2,A(color,.8f*alpha));
            Label(x,270,"0"+(part+1)+"     /     03         "+LinkTags[part],22,A(color,alpha),true);
            Label(x,352,data.name,34,A(White,alpha),true);
            Calligraphy(V(x,458),data.final.name,123,color,alpha);
            Rule(x-115,562,230,A(color,.85f*alpha));
            Star(V(x+56,562),64,A(color,alpha));
        }
        void Trinity(float age,bool still)
        {
            float exit=still?0:S((age-2.18f)/.26f);
            float tilt=.254f;
            for(int k=0;k<3;k++)
            {
                int id=PanelOrder[k];
                float u=age-(k==1?.36f:k==2?.18f:0);
                if(u<0) continue;
                float reveal=still?1:S(u/.24f);
                float focus=still?0:1-S(u/.42f);
                float x=k==0?301:k==2?1360:829;
                float y=k==1?302:319;
                float width=k==1?1170:1087;
                x+=(k==2?1:-1)*(focus*73+13*age);
                float left=k==0?-310:k==1?505:1098;
                float right=k==0?505:k==1?1098:1950;
                var c=V(x,y+19*focus);
                PanelArt(id,c,width+222*focus+35*age,L(right,left,reveal),right,tilt,age,
                    u*.53f,focus*.32f,1-exit,k==2);
            }
            LinkMotes(age,1-exit);
            float show=(still?1:S((age-.49f)/.24f))*(1-exit);
            if(show<=0) return;
            float tight=still?0:1-S((age-.51f)/.38f);
            Tex(fadeDown,R(0,450,W,450),A(Night,show*.78f));
            Beam(V(70,726),V(1530,655),182,Ice,show);
            Beam(V(202,730),V(1402,651),101,Gold,show);
            Label(800,546,"F U L L     L I N K",30,A(Gold,show),true);
            Calligraphy(V(800,666),LinkName,175+tight*65,Amber,show);
            string names="迷 城 骇 兔          /          公 式 憨          /          银 狼";
            Label(800,809,names,23,A(White,show),true);
            Rule(198,810,260,A(Gold,show));
            Rule(1142,810,260,A(Gold,show));
            Star(V(305+age*401,721),104,A(White,.68f*show));
        }
        void SoloStrike(Action a,int part,float u)
        {
            var c=LinkColors[part];
            int actor=System.Array.IndexOf(b.team,SoloOrder[part]);
            Vector2 p=centers[actor], q=centers[Boss];
            float fire=S((u-1.09f)/.49f);
            float end=S((u-1.55f)/.53f);
            float envelope=S((u-.71f)*3)*(1-end);
            Glow(p,420,A(c,envelope));
            Dial(p,185+34*fire,A(c,envelope),u*1.6f,30);
            if(part==0)
            {
                // 三层数据框依次收拢，光刃穿透目标。
                for(int n=0;n<3;n++)
                {
                    float w=S((u-1.03f-.085f*n)/.36f);
                    var at=Vector2.Lerp(p,q,w);
                    float side=126+122*w-42*n;
                    Stroke(Mid(at.x,at.y,side,side),A(n==1?White:c,envelope),4);
                    Beam(p,at,53,c,envelope);
                }
                for(int n=0;n<45;n++)
                {
                    float w=P(u*1.65f+n*.743f);
                    var z=Vector2.Lerp(p,q,w)+V(99*(P(n*.53f)-.5f),171*(P(n*.61f)-.5f));
                    int width=n%3==0?19:9;
                    Box(Mid(z.x,z.y,width,width),A(n%3==0?c:Ice,envelope));
                }
                Cut(q,fire*.41f+end*.59f,c,true);
            }
            else if(part==1)
            {
                for(int n=-1;n<=1;n++)
                {
                    var at=Vector2.Lerp(p+V(130*n,-113),q+V(n*247,-272+85*Mathf.Abs(n)),S((u-.9f)*2.5f));
                    ShowDrone(at,n==0?157:117,1-end);
                    float w=S((u-1.24f-.046f*(n+1))*4.3f);
                    if(w<=0) continue;
                    Beam(at,Vector2.Lerp(at,q,w),104,c,1-end);
                    Bolt(at,q,w,Fire,71,1-end);
                }
                Dial(q,241-88*fire,A(c,envelope),-u,32);
            }
            else
            {
                for(int n=-1;n<=1;n++)
                {
                    float w=S((u-1.03f-.06f*n)/.56f);
                    Vector2 at=Vector2.Lerp(p,q,w)-V(0,4*w*(1-w)*n*127);
                    Beam(p,at,72,n==0?Gold:Aqua,envelope);
                    FlashArt(0,at,201+118*w,envelope,at.x<p.x);
                    Star(at,125,A(c,envelope));
                }
                for(int i=0;i<18;i++)
                {
                    float f=P(u*.88f+i*.783f);
                    var d=Dir(i*2.4f+u);
                    Star(Vector2.Lerp(p,q,f)+d*99,58,A(c,envelope));
                }
            }
            if(u>1.49f)
            {
                float tail=S((u-1.49f)*1.96f);
                FlashArt(part==0?1:part==1?2:0,q,290+342*tail,(1-tail)*.95f);
                Burst(q,tail,c,true);
                Glow(q,740,A(c,.74f*(1-tail)));
            }
            Tex(fadeUp,R(0,0,W,180),A(Night,.88f));
            Tex(fadeDown,R(0,682,W,218),Night);
            Left(65,788,"0"+(part+1)+"   /   03      "+Roster.Heroes[SoloOrder[part]].name,23,c,true);
            Left(64,841,Roster.Heroes[SoloOrder[part]].final.name,39,White,true);
            for(int i=0;i<3;i++)
            {
                Vector2 at=V(1325+i*76,809);
                bool on=i<part || i==part && u>=1.49f;
                if(on) Glow(at,174,A(LinkColors[i],.8f));
                Gem(at.x,at.y,22,on?LinkColors[i]:Muted);
                Gem(at.x,at.y,18,on?White:Ink);
                if(on) Star(at,78,White);
            }
        }

        void Converge(float age)
        {
            var q=centers[Boss];
            float wind=S(age/.97f), close=S((age-.62f)/.77f);
            Tex(fadeUp,R(0,0,W,250),Night);
            Tex(fadeDown,R(0,641,W,259),Night);
            for(int i=0;i<3;i++)
            {
                Vector2 from=centers[System.Array.IndexOf(b.team,SoloOrder[i])];
                Color color=LinkColors[i];
                float theta=i*2.094395f-1.54f+(1-wind)*2.14f;
                Vector2 orb=q+Dir(theta)*(302*(1-close));
                Vector2 source=Vector2.Lerp(from,orb,S(age/.57f));
                Glow(source,234,A(color,.87f));
                Star(source,162,White);
                for(int j=-1;j<=1;j++)
                {
                    var target=Vector2.Lerp(source,q,wind)+V(0,j*61*(1-close));
                    Beam(from,source,j==0?91:20,color,.48f);
                    Beam(source,target,j==0?102:19,color,wind);
                    Star(target,112,A(color,wind));
                }
                for(int j=0;j<19;j++)
                {
                    float f=P(j*.7524f+age*(1.12f+.131f*(j%3)));
                    Vector2 axis=Dir(theta+(j-9)*.095f);
                    Vector2 pt=q+axis*((1-f)*1080);
                    Beam(pt,pt-axis*144,9+j%4,color,wind);
                }
            }
            Dial(q,331-250*close,A(White,wind*.78f),age*2,36);
            Glow(q,200+627*close,A(Gold,wind*.97f));
            if(age<1.25f) return;
            float hold=S((age-1.25f)/.15f);
            Box(Canvas,A(Hex(0x06051b),hold*.97f));
            Star(q,254,A(White,hold));
            for(int n=-1;n<=1;n++)
            {
                Vector2 d=Dir(n*.47f-.15f)*(190+hold*690);
                Beam(q-d,q+d,16,LinkColors[n+1],hold);
            }
        }
        void LinkResult(Action a)
        {
            float t=a.time-a.strike;
            float p=a.Tail;
            float fade=1-S((p-.77f)/.23f);
            Vector2 q=centers[Boss];
            if(!a.still)
            {
                float spread=1-Mathf.Exp(-t*3.6f);
                float force=1-S((t-.2f)/1.07f);
                float flash=1-S(t/.25f);
                for(int j=0;j<3;j++)
                {
                    var tone=LinkColors[j];
                    Vector2 d=Dir((j-1)*.78f-.14f)*1330;
                    Beam(q-d,q+d,27+240*force,tone,force);
                    float r=98+(spread*spread+spread)*(.5f+j*.16f)*1490;
                    Tex(ring,Mid(q.x,q.y,r,r),A(tone,force*.78f));
                }
                for(int i=Boss;i<6;i++) if(a.before[i].hp>0 && t<1)
                {
                    var pt=centers[i];
                    Burst(pt,Mathf.Clamp01(t),Gold,true);
                    FlashArt(3,pt,(i==Boss?1450:534)*spread,force);
                }
                for(int i=0;i<94;i++)
                {
                    var d=Dir(i*2.39996f);
                    float speed=P(i*.837f);
                    var from=q+d*((150+1076*speed)*spread)+V(0,193*t*t);
                    float energy=fade*(1-S((t-.34f)/(1.64f-speed*.67f)));
                    if(i%3==0) Star(from,21+speed*67,A(White,energy));
                    else Line(from,from+d*(14+175*force),3+speed*9,A(LinkColors[i%3],energy),slash);
                }
                Glow(q,1301,A(Gold,force*.81f));
                Box(Canvas,A(White,.83f*flash));
            }
            else Glow(q,370,A(Gold,.64f*fade));
            float show=(a.still?1:S((t-.19f)*4.5f))*fade;
            if(show<=0) return;
            int dealt=a.before[Boss].hp-b.units[Boss].hp;
            float x=a.still?800:1189+82*(1-show), y=a.still?678:616;
            Tex(fadeDown,R(0,y-194,W,900-y+194),A(Night,show*.91f));
            Beam(V(x-345,y+42),V(x+360,y-19),76,Gold,show);
            Label(x,y-93,"星 潮 齐 奏       /       首 领 伤 害",23,A(Gold,show),true);
            Label(x,y,dealt.ToString(),126,A(White,show),true);
            Rule(x-167,y+97,334,A(Gold,show));
            Label(x,y+133,b.won?"决  胜  一  击":a.broke?"韧  性  击  破":"三  人  合  击",24,A(Gold,show),true);
        }
        void LinkSequence(Action a)
        {
            float t=a.time;
            if(a.struck) LinkResult(a);
            else if(a.still) Trinity(1,true);
            else if(t<LinkStart)
            {
                Box(Canvas,A(Night,S(t/LinkStart)*.68f));
                Beam(V(0,471),V(W,431),113,Ice,S(t/.16f));
                Label(800,449,"三   人   连   携",50,White,true);
            }
            else if(t<TrioTime)
            {
                int part=LinkPart(t);
                float age=SoloAge(t);
                if(age<.23f) Box(Canvas,A(Night,.65f));
                if(age>.7f) SoloStrike(a,part,age);
                if(age<1.06f) SoloCard(part,age);
            }
            else if(t<ReturnTime+.24f)
            {
                if(t<ReturnTime-.22f) Box(Canvas,Night);
                else Converge(Mathf.Max(0,t-ReturnTime));
                Trinity(t-TrioTime,false);
            }
            else Converge(t-ReturnTime);
            if(a.struck) return;
            Soft(SkipLinkBox,A(Night,.62f),18);
            Label(SkipLinkBox.center.x,SkipLinkBox.center.y,"跳过    Space   ›",17,Over(SkipLinkBox)?Gold:White,true);
            HudControl(PauseBox,"II");
        }
    }
}
