using UnityEngine;

namespace Hanser.Battle
{
    public sealed partial class EclipseTrial
    {
        Camera cam;
        SpriteRenderer court, phantom, selectedGlow;
        readonly SpriteRenderer[] figures = new SpriteRenderer[6], shadows = new SpriteRenderer[6],
            aura = new SpriteRenderer[6], spots = new SpriteRenderer[6], haloes = new SpriteRenderer[6],
            afterimage = new SpriteRenderer[4];
        readonly Vector2[] feet = new Vector2[6], centers = new Vector2[6];
        readonly Rect[] bounds = new Rect[6];
        readonly float[] delayed = new float[6], height = { 133,133,133,205,90,90 };
        readonly int[] order = { 0, 1, 2, 3, 4, 5 };
        readonly Vector2[] positions = new Vector2[6];
        Quaternion face;
        Vector3 look, normal;
        readonly Quaternion floor = Quaternion.Euler(90,0,0);
        float zoom = 1;
        static Vector3 Ground(Vector2 p) => new Vector3(.875f*p.x,0,.875f*p.y);
        Vector2 ScreenPoint(Vector3 world)
        {
            Vector3 v = cam.WorldToViewportPoint(world);
            return V(v.x*W, (1-v.y)*H);
        }
        Vector2 GroundPoint(Vector2 pos) => ScreenPoint(Ground(pos));
        SpriteRenderer Figure(string name, Texture2D tex, int layer, bool basePivot=false)
        {
            Transform o = new GameObject(name).transform;
            o.SetParent(transform,false);
            var sprite = o.gameObject.AddComponent<SpriteRenderer>();
            sprite.sprite = Own(Sprite.Create(tex,R(0,0,tex.width,tex.height), V(.5f,basePivot ? 0 : .5f),
                                             100,0,SpriteMeshType.FullRect));
            sprite.sortingOrder = layer;
            return sprite;
        }
        void Place(SpriteRenderer sr, Vector3 pos, float w, float h, Color tint, bool flat=false)
        {
            sr.enabled = tint.a > .002f && w > 0 && h > 0;
            if (!sr.enabled) return;
            sr.transform.SetPositionAndRotation(pos,flat ? floor : face);
            sr.transform.localScale = new Vector3(100*w/sr.sprite.rect.width,100*h/sr.sprite.rect.height,1);
            sr.color = tint;
        }
        void SetupStage()
        {
            cam = Camera.main;
            if (!cam)
            {
                cam = new GameObject("Trial Camera").AddComponent<Camera>();
                cam.gameObject.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Night;
            cam.nearClipPlane=.1f; cam.farClipPlane=80;
            normal = new Vector3(0,-.77f,.638f).normalized;
            face = Quaternion.LookRotation(normal,Vector3.up);
            look = new Vector3(0,0,-.255f);
            court = Figure("挑战场地",field,-100);
            arenas[0]=court.sprite;
            phantom = Figure("落点预演",disc,-7,true);
            selectedGlow = Figure("出手角色",disc,-10,true);
            SetupRanges();
            for (int i=0;i<6;i++)
            {
                figures[i]=Figure(b.units[i].name,disc,i,true);
                shadows[i]=Figure("影",bloom,-49);
                aura[i]=Figure("辉光",bloom,-34);
                spots[i]=Figure("标记",disc,-54);
                haloes[i]=Figure("目标",ring,-46);
            }
            for (int i=0;i<4;i++) afterimage[i]=Figure("残影",disc,-20,true);
            DressStage();
        }
        void DressStage()
        {
            shownPortrait=-1;
            portraitAlpha=0;
            for(int i=0;i<6;i++)
            {
                var sr=figures[i];
                sr.name=b.units[i].name;
                height[i]=i<Boss ? 171 : i==Boss ? 220 : 90;
                sr.sprite=i<Boss ? heroes[b.team[i]] : i==Boss ? monsters[b.stage] : adds[b.stage];
                if(i>=Boss) continue;
                Tones[i]=Hex(b.Hero(i).color);
                Bases[i]=Color.Lerp(Night,Tones[i],.32f);
            }
            SnapBars();
        }
        void SnapBars()
        {
            for(int i=0;i<6;i++) delayed[i]=(float)b.units[i].hp/b.units[i].maxHp;
        }
        void UpdateBars(float dt)
        {
            for(int i=0;i<6;i++) delayed[i]=Mathf.MoveTowards(delayed[i],
                (float)b.units[i].hp/b.units[i].maxHp,dt*.84f);
        }

        void DrawStage()
        {
            bool home = Camp || page==Page.Reward;
            Action a = act;
            float t = a == null ? 0 : a.Progress;
            float force = a == null || !a.struck ? 0 : Sqr(1-a.Tail);
            // 只在确认后推动机位。瞄准期间保持投影完全固定，鼠标所指即为落点。
            var plan = a == null ? null : a.plan;
            int map=Camp?chosen:page==Page.Reward?run.route[run.leg+1]:b.stage;
            court.sprite=arenas[map];
            Vector3 target = look;
            float pitch=50.4f, yaw=0;
            zoom=1;
            int slot=Busy ? -1 : FocusCard;
            preview=slot<0 ? null : ResolvePlan(slot);
            bool aimValid=preview!=null;
            int caster=aimValid ? preview.skill/3 : -1;
            if(home)
            {
                zoom=1.08f;
                pitch=36.87f;
                target=Quaternion.Euler(pitch,0,0)*Vector3.up*.36f;
            }
            if(page==Page.Rhythm) zoom=1.06f;
            if(Linking) LinkCamera(a,ref target,ref pitch,ref yaw);
            else if (a!=null && !lowMotion)
            {
                float dolly=S(a.time/.24f)*(1-S((a.Tail-.43f)/.57f));
                float impact=S((a.Wind-.45f)/.55f);
                float forceScale=a.move==Move.Final ? 1.62f : a.move==Move.Clock ? 1.17f : 1;
                Vector2 start=a.before[a.owner].p;
                Vector2 end=plan!=null ? V(plan.pointX,plan.pointZ) : a.target<0 ? Vector2.zero : a.before[a.target].p;
                if(plan!=null && a.skill==8) end=Vector2.zero;
                if(plan!=null && a.skill==2) end=a.land;
                if(a.move==Move.Clock && a.warning.kind<=1) end=V(a.warning.x,a.warning.z);
                Vector2 track=Vector2.Lerp(start,end,.25f+.55f*impact);
                if(a.move==Move.Final) track=Vector2.Lerp(start,end,S((a.Wind-.45f)/.47f));
                float longShot=Mathf.Clamp01((start-end).magnitude/8);
                float close=(a.move==Move.Clock && a.warning.kind>=2 ? .12f : .39f-.12f*longShot);
                zoom=1+close*dolly*forceScale;
                pitch-=Mathf.Min(8,close*18)*dolly*forceScale;
                yaw=(end.x>start.x ? -1:1)*9f*dolly*close*2.6f;
                target.x+=Mathf.Clamp(track.x*.51f,-1.75f,1.75f)*dolly;
                target.z+=Mathf.Clamp(track.y*.61f+.62f,-.97f,1.58f)*dolly;
                if(a.skill!=7 && a.skill!=8 && a.skill!=2 && (a.move!=Move.Clock || a.warning.Attacks))
                    target+=face*new Vector3(Mathf.Sin(a.time*103),Mathf.Cos(a.time*82),0)*.054f*forceScale*force;
            }
            face=Quaternion.Euler(pitch,yaw,0);
            normal=face*Vector3.forward;
            cam.orthographicSize=4.5f/zoom;
            cam.transform.SetPositionAndRotation(target-normal*20,face);
            Color wash=Color.Lerp(Color.white,Hex(b.Stage.color),.25f);
            Color tone=wash*(b.phase==2 && !home ? new Color(.94f,.66f,.80f) : new Color(.80f,.84f,.94f));
            if(map!=0) tone=home?Color.white:b.phase==2?new Color(1,.8f,.97f):new Color(1,.97f,1);
            if(a!=null && a.move==Move.Final) tone*=Color.Lerp(Color.white,new Color(.52f,.53f,.72f),1-a.Tail);
            if(Linking) tone*=Color.Lerp(new Color(.34f,.39f,.61f),Color.white,S(a.Tail));
            if(aimValid || finalPick>=0 || linkPick) tone*=new Color(.71f,.75f,.84f);
            if(home) Place(court,target+normal*12,16.08f,9.045f,tone);
            else Place(court,look-Vector3.up*.01f,16.5f,12.02f,tone,true);

            foreach (var sr in afterimage) sr.enabled = false;
            for (int i = 0; i < 6; i++)
            {
                Unit u = b.units[i];
                bool boss = i == Boss;
                bool shown = !home && (u.Alive || (a != null && a.before[i].hp>0));
                figures[i].enabled = shadows[i].enabled = spots[i].enabled = aura[i].enabled = haloes[i].enabled = shown;
                if (!shown) continue;
                DressActor(i,a);
                Vector2 p = Pos(u);
                float lift = i < Boss ? 0 : (boss ? .105f : .15f) + .065f * Mathf.Sin(clock*2.4f+i*5);
                float size = height[i]*.01f;
                float opacity = 1;
                if (a != null)
                {
                    if(Linking && !a.still) LinkMotion(a,i,ref lift,ref opacity);
                    if (a.owner == i && a.move == Move.Skill)
                    {
                        float stride = S((a.Wind-.19f)/.77f);
                        p = Vector2.Lerp(a.before[i].p,a.land,stride);
                        if(a.skill==0)
                        {
                            Vector2 tip=a.before[i].p+V(a.plan.dirX,a.plan.dirZ)*a.plan.length;
                            p=Vector2.Lerp(a.before[i].p,tip,stride);
                            if(a.struck) p=Vector2.Lerp(tip,a.land,S(a.Tail*2.65f));
                        }
                        if ((a.land-a.before[i].p).sqrMagnitude>.1f || a.plan.card.variation==Cadenza.Return)
                            lift += Mathf.Sin(stride*Mathf.PI) * (a.skill==1 ? .73f : .34f);
                        if ((a.land-a.before[i].p).sqrMagnitude>.1f && a.Wind>.1f && a.Tail<.24f)
                        {
                            for (int k=0;k<4;k++)
                            {
                                Vector2 trail = Vector2.Lerp(a.before[i].p,p,Mathf.Clamp01(1-(k+1)*.073f));
                                afterimage[k].sprite=figures[i].sprite;
                                afterimage[k].flipX=a.before[i].p.x>a.land.x;
                                Place(afterimage[k],Ground(trail) + cam.transform.up*lift,
                                    size*Ratio(i),size,A(Tones[i],.3f*(1-k*.22f)*(1-a.Tail*4)));
                            }
                        }
                    }
                    if (a.skill == 6 && i>Boss && a.struck)
                        p=Vector2.Lerp(a.before[i].p,p,S(a.Tail*2.6f));
                    if (a.move==Move.Clock && i==Boss && b.stage==3 && a.warning.kind==5 && !a.warning.blocked)
                    {
                        var end=V(a.warning.endX,a.warning.endZ);
                        p=Vector2.Lerp(a.before[i].p,end,S((a.Wind-.48f)*1.92f));
                        if(a.struck) p=Vector2.Lerp(end,Pos(u),S(a.Tail*3.2f));
                    }
                    if (a.move == Move.Final && a.owner == i)
                        lift+=.54f*Mathf.Sin(a.Progress*Mathf.PI);
                    if (a.move == Move.Clock && i == Boss && a.warning.kind!=4)
                        lift+=.225f * Mathf.Sin(a.Wind*Mathf.PI);
                    if (a.before[i].hp>u.hp && a.struck)
                    {
                        p.x += force * (i>=Boss ? .28f : -.31f);
                        if (!u.Alive) { opacity = 1-S(a.Tail); lift+= .39f*S(a.Tail); }
                    }
                    if (a.before[i].hp==0 && u.Alive) opacity=S(a.Tail*1.8f);
                }
                positions[i] = p;
                Vector3 root = Ground(p), basePos = root+cam.transform.up*lift;
                Vector2 pos=ScreenPoint(basePos);
                float w=size*Ratio(i);
                feet[i]=ScreenPoint(root);
                bounds[i]=R(pos.x-w*50*zoom,pos.y-size*100*zoom,w*100*zoom,size*100*zoom);
                centers[i]=bounds[i].center;
                bool focused = aimValid && (preview.hit[i] || i==caster) || finalPick==i || linkPick;
                bool threatened = !home && !Linking && !linkPick && i<Boss && ForecastDamage(i)>0 && (a==null || !a.struck);
                Color col = Tones[i];
                Color tint = Color.white;
                if (aimValid && !focused) tint = new Color(.69f,.73f,.8f,.78f);
                if (a!=null && a.struck && a.before[i].hp > u.hp)
                    tint = Color.Lerp(Color.white,new Color(1,.46f,.5f),force);
                float faceX = i<Boss ? b.units[Boss].x : b.units[0].x;
                if(aimValid && i==caster) faceX=preview.pointX;
                if(a!=null && a.plan!=null && a.owner==i)
                    faceX=p.x + (a.plan.pointX<a.before[i].p.x?-1:1);
                figures[i].flipX = i<Boss ? p.x>faceX : p.x<faceX;
                Place(figures[i],basePos,w,size,A(tint,opacity));
                float sw = i < Boss ? 1.59f : boss ? 2.68f : 1.25f;
                Place(shadows[i],root,sw,sw*.54f,A(Color.black,.98f*opacity),true);
                Place(aura[i],basePos+cam.transform.up*(size*.5f),w*1.47f,size*1.34f,
                    A(col,(focused ? .75f : home ? .34f : .2f)*opacity));
                Color sign=threatened ? Red : col;
                bool cursor = !Busy && pointed == i;
                float brightness = focused || cursor ? .98f : threatened ? .91f : i<Boss ? .47f : .18f;
                if (aimValid && preview.hit[i] && i>=Boss) sign=Gold;
                float d = sw*(i<Boss ? .71f : .66f);
                Place(spots[i],root,d,d*.92f,A(sign,home?0:.17f*brightness*opacity),true);
                Place(haloes[i],root,d,d*.92f,A(sign,home?0:brightness*opacity),true);
            }
            // 先画远处单位。悬浮和攻击轨迹不改变脚下的深度顺序。
            for (int i=1;i<order.Length;i++)
            {
                int x=order[i],j=i;
                while(j>0 && positions[order[j-1]].y<positions[x].y)
                { order[j]=order[j-1];j--; }
                order[j]=x;
            }
            for(int i=0;i<6;i++) figures[order[i]].sortingOrder=i+1;
            if(a!=null && (a.move==Move.Skill || a.move==Move.Final)) figures[a.owner].sortingOrder=9;
            RenderRanges();
        }
        float Ratio(int i) => figures[i].sprite.rect.width/figures[i].sprite.rect.height;
    }
}
