using System.Collections.Generic;
using UnityEngine;

namespace Hanser.Battle
{
    // 战斗界面以 1600 × 900 排版，文字在实际屏幕分辨率栅格化。
    public sealed partial class EclipseTrial
    {
        static readonly Color White = Hex(0xfff9eb), Gold = Hex(0xf8d899), Muted = Hex(0xb3c5df),
            Ink = Hex(0x221f46), Night = Hex(0x110e29), Amber = Hex(0xffb35b),
            Ice = Hex(0x8be9ff), Red = Hex(0xff6477), Green = Hex(0x76ffcb);
        readonly Color[] Tones =
        {
            Hex(0x68f4d7), Hex(0xff956b), Hex(0x9eaeff), Hex(0xff647b), Hex(0xffb167), Hex(0xffb167)
        };
        readonly Color[] Bases = { Hex(0x0d4d51), Hex(0x7c2931), Hex(0x343774) };
        static Color Hex(uint rgb) => new Color(((rgb >> 16) & 255) / 255f,
            ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        static Color A(Color c, float alpha) { c.a *= Mathf.Clamp01(alpha); return c; }
        static float L(float a, float b, float t) => Mathf.Lerp(a, b, t);
        static float S(float t) => Mathf.SmoothStep(0, 1, t);
        static float P(float x) => x - Mathf.Floor(x);
        static float Pulse(float x) => .5f + .5f * Mathf.Sin(x);
        static float Sqr(float x) => x * x;
        static Rect R(float x, float y, float w, float h) => new Rect(x, y, w, h);
        static Rect Mid(float x, float y, float w, float h) => R(x - w * .5f, y - h * .5f, w, h);
        static Rect Pad(Rect r, float p) => R(r.x - p, r.y - p, r.width + 2*p, r.height + 2*p);
        static Vector2 V(float x, float y) => new Vector2(x, y);
        static Vector2 Dir(float rad) => V(Mathf.Cos(rad), Mathf.Sin(rad));
        static readonly Rect Canvas = new Rect(0, 0, W, H);
        readonly List<Object> owned = new List<Object>();
        readonly Sprite[] heroes=new Sprite[12], monsters=new Sprite[5], adds=new Sprite[5];
        Texture2D field, bloom, disc, ring, rim, slash, fadeDown, fadeUp, fadeSide, dust;
        Font chinese, display;
        GUIStyle caption;
        float scale, alpha = 1;
        Vector2 offset;
        U Own<U>(U item) where U : Object { owned.Add(item); return item; }
        Texture2D Pattern(int w, int h, System.Func<float,float,float> pattern)
        {
            var tex = Own(new Texture2D(w, h, TextureFormat.RGBA32, false));
            tex.wrapMode = TextureWrapMode.Clamp;
            var data = new Color32[w*h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float a = pattern(2f*x/(w - 1) - 1f, 1f - 2f*y/(h - 1));
                data[y*w+x] = new Color32(255,255,255,(byte)(255f * Mathf.Clamp01(a)));
            }
            tex.SetPixels32(data);
            tex.Apply(false, true);
            return tex;
        }

        Texture2D LoadInk(string asset)
        {
            Texture2D tex = Resources.Load<Texture2D>("Eclipse/" + asset);
            if (!tex) throw new System.InvalidOperationException("Missing trial artwork " + asset);
            return tex;
        }
        void SetupArt()
        {
            field=LoadInk("field");
            Texture2D beasts=LoadInk("tideSentinels"), minions=LoadInk("tideFamiliars");
            for(int k=0;k<4;k++)
            {
                int stage=k==0 ? 0:k+1;
                monsters[stage]=Cell(beasts,k);
                adds[stage]=Cell(minions,k);
            }
            SetupTides();
            SetupLink();
            portraitShade=Pattern(180,176,(x,y)=>S((y+1)*.92f)*(1-S((x+.04f)*1.01f)));
            chinese = Own(Font.CreateDynamicFontFromOSFont(new[] {
               "Microsoft YaHei", "Microsoft YaHei UI", "DengXian", "SimHei",
               "PingFang SC", "Noto Sans CJK SC", "Arial" }, 24));
            display = Own(Font.CreateDynamicFontFromOSFont(new[] {
                "SimSun", "STSong", "Songti SC", "Microsoft YaHei", "Arial" }, 46));
            bloom = Pattern(150,150,(x,y)=> Sqr(1 - Mathf.Min(1, Mathf.Sqrt(x*x+y*y))));
            disc = Pattern(190,190,(x,y)=> (1 - x*x-y*y) * 37f);
            ring = Pattern(380,380,(x,y)=> (1 - Mathf.Abs(.966f - x*x-y*y)*33)*2.1f);
            rim = Pattern(460,460,(x,y)=> Mathf.Pow(x*x+y*y, 6)*Mathf.Clamp01((1 - x*x-y*y)*50));
            slash = Pattern(200,24,(x,y)=> Mathf.Max(0,1f-Mathf.Abs(y)) * Mathf.Max(0,1f-x*x));
            fadeDown = Pattern(2,96,(x,y)=> (y+1)*.5f);
            fadeUp = Pattern(2,96,(x,y)=> (1-y)*.5f);
            fadeSide = Pattern(128,2,(x,y)=> (1-x)*.5f);
            dust = Pattern(48,48,(x,y)=> Mathf.Exp(-8f*Mathf.Abs(x*y)*8)*(1-x*x-y*y));
        }
        void DisposeArt()
        {
            foreach (var o in owned) if (o) Destroy(o);
            owned.Clear();
        }
        void SetScreen()
        {
            scale = Mathf.Max(.05f, Mathf.Min(Screen.width / W, Screen.height / H));
            offset = V((Screen.width - W*scale) * .5f, (Screen.height - H*scale) * .5f);
            cam.rect = R(offset.x / Screen.width, offset.y / Screen.height,
                W*scale / Screen.width, H*scale / Screen.height);
            cam.aspect = W/H;
        }
        Rect Px(Rect r) => R(r.x*scale+offset.x, r.y*scale+offset.y, r.width*scale, r.height*scale);
        bool Over(Rect r) => r.Contains(mouse);
        void Tex(Texture t, Rect r, Color tint)
        {
            if (r.width <= 0 || r.height <= 0 || tint.a <= .001f) return;
            GUI.color = A(tint, alpha);
            GUI.DrawTexture(Px(r), t, ScaleMode.StretchToFill, true);
        }
        void Crop(Texture t, Rect r, float x, float y, float width, float height, Color color)
        {
            GUI.color = A(color, alpha);
            GUI.DrawTextureWithTexCoords(Px(r), t, R(x, 1-y-height, width, height));
        }
        Sprite Cell(Texture2D sheet,int id,int rows=2)
        {
            float w=sheet.width*.5f,h=(float)sheet.height/rows;
            var tile=R(w*(id%2),h*(rows-1-id/2),w,h);
            return Own(Sprite.Create(sheet,Pad(tile,-1.5f),V(.5f,0),100,0,SpriteMeshType.FullRect));
        }
        void Stamp(Sprite item, Rect r, Color tint, float fraction=1, float y=0)
        {
            var sheet=item.texture;
            Rect src=item.rect;
            float ratio=(r.width/r.height)/(src.width/src.height);
            float width=Mathf.Min(1,fraction*ratio);
            float height=width/ratio;
            float u=(src.x+src.width*(1-width)*.5f)/sheet.width;
            float v=1-(src.yMax-y*src.height)/sheet.height;
            Crop(sheet,r,u,v,src.width*width/sheet.width,src.height*height/sheet.height,tint);
        }
        void Portrait(int id,Rect r,Color tint)
        {
            Stamp(heroes[b.team[id]],r,tint,.68f,.035f);
        }
        void Soft(Rect box, Color color, float radius=15)
        {
            GUI.color=Color.white;
            GUI.DrawTexture(Px(box),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
                A(color,alpha),0,radius*scale);
        }
        void Box(Rect r, Color c) => Tex(Texture2D.whiteTexture,r,c);
        void Glow(Vector2 p, float size, Color c) => Tex(bloom,Mid(p.x,p.y,size,size),c);
        void Line(Vector2 from, Vector2 to, float w, Color c, Texture texture = null)
        {
            if (c.a < .01f || w <= 0) return;
            var delta = to - from;
            var center = (from + to)*.5f;
            Matrix4x4 saved = GUI.matrix;
            var axis=(Vector3)(center*scale+offset);
            GUI.matrix=saved * Matrix4x4.Translate(axis) *
                Matrix4x4.Rotate(Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg)) *
                Matrix4x4.Translate(-axis);
            Tex(texture ? texture : Texture2D.whiteTexture,Mid(center.x,center.y,delta.magnitude,w),c);
            GUI.matrix = saved;
        }
        void Gem(float x, float y, float size, Color color)
        {
            var p = V(x,y); var half = V(.354f,.354f)*size;
            Line(p-half,p+half,size,color);
        }
        void Star(Vector2 p, float size, Color c) => Tex(dust,Mid(p.x,p.y,size,size),c);
        void Stroke(Rect r, Color c, float t = 1.4f)
        {
            Box(R(r.x,r.y,r.width,t),c); Box(R(r.x,r.yMax-t,r.width,t),c);
            Box(R(r.x,r.y,t,r.height),c); Box(R(r.xMax-t,r.y,t,r.height),c);
        }
        void Rule(float x, float y, float w, Color c)
        {
            Box(R(x,y,w,1.3f),A(c,.6f));
            Gem(x,y,4,c); Gem(x+w,y,4,c);
        }

        void Text(Rect r, string s, float size, Color c, TextAnchor anchor = TextAnchor.MiddleCenter,
            bool bold = false, bool shadow = true, bool serif = false)
        {
            if (c.a < .01f || string.IsNullOrEmpty(s)) return;
            if (caption == null) caption = new GUIStyle(GUI.skin.label) { richText=false,
                wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset() };
            caption.font = serif ? display : chinese;
            caption.fontSize = Mathf.Max(4,Mathf.RoundToInt(size * scale));
            caption.alignment = anchor;
            caption.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            var d = Px(r);
            d.x = Mathf.Round(d.x); d.y = Mathf.Round(d.y);
            GUI.color = Color.white;
            if (shadow)
            {
                caption.normal.textColor = A(Color.black, c.a*alpha*.76f);
                GUI.Label(R(d.x+1,d.y+Mathf.Max(1,2*scale),d.width,d.height),s,caption);
            }
            caption.normal.textColor = A(c,alpha);
            GUI.Label(d,s,caption);
        }
        void Label(float x,float y,string s,float size,Color c,bool bold=false,bool serif=false)
            => Text(Mid(x,y,600,size*1.4f),s,size,c,TextAnchor.MiddleCenter,bold,true,serif);
        void Left(float x,float y,string s,float size,Color c,bool bold=false)
            => Text(R(x,y-size*.8f,760,size*1.6f),s,size,c,TextAnchor.MiddleLeft,bold);
        void Right(float x,float y,string s,float size,Color c,bool bold=false)
            => Text(R(x-760,y-size*.8f,760,size*1.6f),s,size,c,TextAnchor.MiddleRight,bold);
        void Frame(Rect r, Color edge, float opacity=.95f)
        {
            Box(Pad(r,3),A(Night,.66f));
            Box(r,A(Ink,opacity));
            Tex(fadeUp,r,A(edge,.08f));
            Stroke(r,A(edge,.68f));
            foreach (float x in new[] {r.x,r.xMax})
            foreach (float y in new[] {r.y,r.yMax}) Gem(x,y,4,edge);
        }
        void Button(Rect r,string title,bool primary=false,bool active=false,float size=23)
        {
            bool hi = active || Over(r);
            Color line = hi ? White : Gold;
            Box(Pad(r,3),A(Night,.8f));
            Box(r,primary ? (hi ? Hex(0xffebbf) : Hex(0xe5b971)) : (hi ? Hex(0x29405f) : Ink));
            Tex(fadeUp,r,A(primary ? White : Ice,primary ? .53f : .09f));
            Stroke(r,A(line,.88f),1.5f);
            if (primary)
            {
                Stroke(Pad(r,-4),A(Hex(0x784621),.5f),1.1f);
                Gem(r.x+17,r.center.y,5,Hex(0x83532f));
                Gem(r.xMax-17,r.center.y,5,Hex(0x83532f));
            }
            if (hi)
            {
                Star(V(r.x,r.center.y),32,White);
                Star(V(r.xMax,r.center.y),32,White);
            }
            Text(r,title,size,primary?Ink:line,TextAnchor.MiddleCenter,true,!primary);
        }
        void Bar(Rect r, float fraction, Color color, float delay=0)
        {
            Box(Pad(r,1.5f),A(Night,.98f));
            Box(r,Hex(0x28344b));
            if (delay > 0) Box(R(r.x,r.y,r.width*Mathf.Clamp01(delay),r.height),A(White,.84f));
            Rect fill = R(r.x,r.y,r.width*Mathf.Clamp01(fraction),r.height);
            Box(fill,color);
            Tex(fadeUp,fill,A(White,.32f));
        }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !cam) return;
            Matrix4x4 save = GUI.matrix;
            Color colour = GUI.color;
            alpha = 1;
            if (page == Page.Title) Title();
            else if(page==Page.Lobby) RosterUI();
            else if(page==Page.Reward) RewardsUI();
            else if(Linking) LinkSequence(act);
            else
            {
                if(!linkPick) WorldEffects();
                if (page == Page.Fight) BattleUI();
                if (page == Page.Rhythm) Interlude();
                if (page == Page.Finish) Results();
            }
            if (panel != Overlay.None) OverlayUI();
            GUI.matrix = save;
            GUI.color = Color.black;
            if (offset.x > .1f)
            {
                GUI.DrawTexture(R(0,0,offset.x,Screen.height),Texture2D.whiteTexture);
                GUI.DrawTexture(R(Screen.width-offset.x,0,offset.x,Screen.height),Texture2D.whiteTexture);
            }
            if (offset.y > .1f)
            {
                GUI.DrawTexture(R(0,0,Screen.width,offset.y),Texture2D.whiteTexture);
                GUI.DrawTexture(R(0,Screen.height-offset.y,Screen.width,offset.y),Texture2D.whiteTexture);
            }
            GUI.color = colour;
        }
    }
}
