using UnityEngine;

namespace Hanser.Battle
{
    public sealed partial class EclipseTrial
    {
        void BattleUI()
        {
            UpdatePortrait();
            if(portraitAlpha>.002f) DrawSelectionArt();
            Tex(fadeUp,R(0,0,W,185),A(Night,.76f));
            Tex(fadeDown,R(0,577,W,266),A(Night,.98f));
            Box(R(0,843,W,57),A(Night,.98f));
            if(act!=null && !lowMotion)
            {
                float bars=24*SmoothShot();
                Box(R(0,0,W,bars),A(Night,.84f));
                Box(R(0,H-bars,W,bars),A(Night,.84f));
            }
            Head();
            float slide=act==null || lowMotion ? 0 : 236*SmoothShot();
            var saved=GUI.matrix;
            GUI.matrix=Matrix4x4.Translate(new Vector3(0,slide*scale,0))*saved;
            if(act!=null) alpha=1-.54f*SmoothShot();
            Party();
            Hand();
            if(act!=null) alpha=1-.54f*SmoothShot();
            Decisions();
            GUI.matrix=saved;
            alpha=1;
            if(act!=null) CaptionAction();
            else if(toastTime>0) Ribbon(toast,587,Gold);
            else if(VisibleOwner>=0) CastInfo();
        }
        float SmoothShot() => act==null ? 0 : S(act.time/.21f)*(1-S((act.Tail-.41f)/.59f));
        void Head()
        {
            bool late=b.phase==2;
            Color phase=late ? Hex(0xff9284) : Gold;
            Tex(fadeSide,R(0,0,327,92),A(Night,.27f));
            Dial(V(67,57),39,Gold,clock*.078f,30);
            Label(67,55,b.round.ToString("00"),30,White,true);
            Left(125,39,"第 "+b.round+" 回合",24,White,true);
            string turn=act!=null && act.move==Move.Clock ? "首领行动" : "我方行动";
            Left(125,72,turn,18,act!=null ? Gold : Ice);
            HudControl(PaceBox,isFast?"快放":"常速",isFast);
            HudControl(SoundBox,muted?"静音":"声音",!muted);
            HudControl(HelpBox,"?");
            HudControl(PauseBox,"II");

            Unit boss=b.units[Boss];
            var hp=R(463,58,674,17);
            Label(800,29,"失 律 司 钟 人",28,White,true,true);
            Left(464,32,late?"II  月蚀":"I  暮钟",19,phase,true);
            Right(1135,32,boss.hp+"  /  "+boss.maxHp,21,White,true);
            Bar(hp,boss.hp/(float)boss.maxHp,late?Hex(0xe13d50):Hex(0xce485f),delayed[Boss]);
            Stroke(Pad(hp,3),A(phase,.84f),1.5f);
            Gem(451,66,11,Gold); Gem(1149,66,11,Gold);
            for(int i=1;i<10;i++) Box(R(hp.x+hp.width*i/10,59,1.5f,15),A(Ink,.48f));
            Gem(800,74,5,phase);
            var poise=R(464,89,507,7);
            Bar(poise,b.poise/(float)b.maxPoise,Hex(0xe5af65));
            Right(1135,92,b.poise==0?"失衡  ·  停手":"韧性   "+b.poise+" / "+b.maxPoise,17,Gold,true);
            if(act!=null && (act.move==Move.Clock && act.struck || !lowMotion && SmoothShot()>.2f)) return;
            Intent info=b.intent;
            Color tint=info.kind>=3 ? (info.kind==4?Green:Gold) : Hex(0xff938c);
            Rect r=R(1242,99,337,89);
            GUI.color=A(Night,.93f);
            GUI.DrawTextureWithTexCoords(Px(r),fadeSide,new Rect(1,0,-1,1));
            Box(R(r.xMax-4,r.y+5,3,r.height-10),tint);
            Right(1555,124,info.name,23,tint,true);
            string range=info.kind==1?"区域攻击":info.kind==0?"锁定攻击":info.kind==2?"全体攻击":
                info.kind==3?"召唤":"已击破";
            Right(1555-info.name.Length*24-28,125,range,16,Muted);
            Gem(1555-info.name.Length*24-14,125,4,tint);
            Right(1555,162,info.description,18,White,true);
        }
        void HudControl(Rect r, string label, bool lit=false)
        {
            bool hot=Over(r);
            Tex(fadeDown,r,A(Night,hot?.86f:.32f));
            Text(r,label,19,hot?White:lit?Gold:Muted,TextAnchor.MiddleCenter,true);
            Box(R(r.x+6,r.yMax-2,r.width-12,hot?2f:1.2f),A(hot?White:Gold,hot?.94f:.53f));
        }
        void Party()
        {
            bool charged=b.charge>=100;
            Color shared=charged ? Gold : Ice;
            Left(31,674,charged?"共鸣已满   ·   终结技":"队伍共鸣",18,shared,true);
            Right(359,674,b.charge+" / 100",17,White,true);
            Bar(R(30,696,328,5),b.charge*.01f,shared);
            for(int i=0;i<3;i++)
            {
                Rect row=RowBox(i);
                Unit u=b.units[i];
                bool hot=(hotHero==i || finalPick==i || VisibleOwner==i) && !Busy;
                bool ready=b.CanUltimate(i);
                Color edge=!u.Alive?Muted:ready?Gold:Tones[i];
                Rect face=R(row.x,row.y-(hot?6:0),row.width,90);
                if(hot || ready) Glow(face.center,172,A(edge,ready?.62f:.4f));
                Box(Pad(face,2),A(Night,.91f));
                Portrait(i,face,u.Alive?Color.white:Color.gray,.195f);
                Tex(fadeDown,R(face.x,face.y+33,face.width,57),A(Night,.97f));
                Stroke(face,A(edge,hot || ready ? 1:.57f),hot||ready?2f:1.2f);
                Left(row.x+8,face.yMax-17,u.name,16,White,true);
                if(ready)
                {
                    Star(V(face.xMax-5,face.y+3),29+Pulse(clock*6)*22,Gold);
                    Gem(face.x+10,face.y+10,13,Gold);
                    Text(Mid(face.x+10,face.y+10,27,24),KeyNames[i],14,Ink,TextAnchor.MiddleCenter,true,false);
                }
                if(b.Threatened(i))
                {
                    Gem(face.xMax-13,face.y+14,11,Red);
                    Label(face.xMax-13,face.y+13,"!",15,White,true);
                }
                if(!u.Alive) { Label(row.center.x,844,"已倒下",18,Muted); continue; }
                if(u.shield>0) Right(row.xMax-6,face.yMax-17,"+"+u.shield,16,Ice,true);
                Bar(R(row.x,821,row.width,7),u.hp/(float)u.maxHp,u.hp*4<=u.maxHp?Red:Tones[i],delayed[i]);
                if(u.shield>0) Bar(R(row.x,831,row.width,3),u.shield/(float)u.maxHp,Ice);
                Label(row.center.x,851,u.hp+" / "+u.maxHp,17,White,true);
            }
        }
        void Hand()
        {
            if(act!=null && act.move==Move.Clock && !act.struck)
            {
                alpha=.39f;
            }
            int upper=Busy ? -1 : FocusCard;
            for(int k=0;k<b.hand.Count;k++)
            {
                int i=k%2==0 ? k/2 : b.hand.Count-1-k/2;
                if(i!=upper) DrawCard(i,false);
            }
            if(upper>=0 && upper<b.hand.Count) DrawCard(upper,true);
            alpha=1;
            if(b.hand.Count==0) Label(793,741,"本轮手牌已用尽",22,Muted);

            if(act!=null || toastTime>0 || finalPick>=0) return;
            if(hotHero>=0 && pick<0)
            {
                Ribbon(KeyNames[hotHero]+"   "+FinalNames[hotHero]+"     ·     "+FinalHelp[hotHero]+
                    (b.charge<100 ? "     /     需要 100 共鸣":""),570,Tones[hotHero]);
            }
            else if(upper<0)
            {
                string tip;
                if(b.charge>=100) tip="终结技就绪     ·     点左下头像释放     /     Q   W   E";
                else if(b.energy==0) tip="行动点已用尽     ·     空格结束回合";
                else if(casts==0 && b.round==1) tip="试试先用「引星」聚怪，再对首领使用「弧月斩」";
                else if(b.intent.kind==1) tip="红圈将在回合结束时落下，位移可避开";
                else tip="点击或拖动卡牌      /      右键取消      /      空格结束回合";
                Label(800,639,tip,19,b.charge>=100 ? Gold : White,true);
            }
        }
        // 悬停时快速浏览立绘，锁定一张牌后始终以那张牌的角色为准。
        readonly Texture2D[] portraits=new Texture2D[3];
        Material portraitPaint;
        Texture2D portraitShade;
        int shownPortrait=-1, portraitFrame=-1;
        float portraitAlpha;
        int VisibleOwner
        {
            get
            {
                if(page!=Page.Fight || act!=null) return -1;
                if(finalPick>=0) return finalPick;
                int index=FocusCard;
                return index>=0 && index<b.hand.Count ? b.cards[b.hand[index]].owner : -1;
            }
        }
        void UpdatePortrait()
        {
            if(portraitFrame==Time.frameCount) return;
            portraitFrame=Time.frameCount;
            int owner=VisibleOwner;
            if(owner>=0 && shownPortrait!=owner)
            {
                shownPortrait=owner;
                portraitAlpha=lowMotion?1:.3f;
            }
            float dt=Mathf.Min(Time.unscaledDeltaTime,.08f);
            portraitAlpha=Mathf.MoveTowards(portraitAlpha,owner>=0?1:0,lowMotion?1:dt*(owner<0?9f:6.4f));
            if(shownPortrait>=0 && portraitPaint==null)
            {
                var shader=Resources.Load<Shader>("Eclipse/PortraitEdge");
                if(shader!=null) portraitPaint=Own(new Material(shader));
                portraitShade=Pattern(180,176,(x,y)=>S((y+1)*.92f)*(1-S((x+.04f)*1.01f)));
            }
            if(shownPortrait>=0 && portraits[shownPortrait]==null)
                portraits[shownPortrait]=LoadInk("portrait_"+(shownPortrait==0?"sword":shownPortrait==1?"bow":"star"));
        }
        void DrawSelectionArt()
        {
            if(shownPortrait<0) return;
            int i=shownPortrait;
            Color accent=Tones[i];
            float a=S(portraitAlpha);
            // 左缘的立绘与真实角色分别绘制。靠近左侧边界时，留出鼠标瞄准的位置。
            float limit=392;
            for(int n=0;n<6;n++)
                if(b.units[n].Alive && feet[n].x<465) limit=Mathf.Min(limit,feet[n].x-29);
            if(pick>=0 && freeAim && mouse.y>168 && mouse.y<618) limit=Mathf.Min(limit,mouse.x-18);
            limit=Mathf.Clamp(limit,285,392);
            float stay=lowMotion?0:2.4f*Mathf.Sin(clock*1.8f);
            float width=i==0?482:i==1?443:457;
            float right=limit-(1-a)*103;
            float top=(i==0?100:i==1?101:95)+stay;
            Rect pose=R(right-width,top,width,width*1.5f);
            float was=alpha;
            alpha*=a;
            Tex(fadeSide,R(0,0,right+173,900),A(Night,.92f));
            Glow(V(128,344),642,A(accent,.53f));
            Dial(V(147,330),222,A(accent,.48f),clock*.054f);
            for(int n=0;n<8;n++)
            {
                float y=200+P(clock*.17f+n*.29f)*359;
                Beam(V(-46,y+60),V(301,y-117),3+n%4*2,accent,.3f);
            }
            Texture2D art=portraits[i];
            // 只将插图右侧和腰部羽化，人物比例与原图保持一致。
            if(portraitPaint && portraitPaint.shader.isSupported)
            {
                portraitPaint.SetFloat("_Opacity",alpha);
                Graphics.DrawTexture(Px(pose),art,portraitPaint);
            }
            else Tex(art,pose,Color.white);
            for(int n=0;n<11;n++)
            {
                float u=P(.279f*n+clock*.102f);
                Star(V(P(n*.773f)*right,562-399*u),6+18*Pulse(clock*2+n),A(accent,Mathf.Sin(u*Mathf.PI)));
            }
            alpha=was;
        }
        void CastInfo()
        {
            int owner=VisibleOwner;
            bool ultimate=finalPick>=0;
            Card card=ultimate ? null : b.cards[b.hand[FocusCard]];
            Color edge=Tones[owner];
            bool ready=ultimate || preview!=null && preview.useful;
            string move=ultimate?FinalNames[owner]:card.name;
            string scope=ultimate ? "共鸣终结技" : card.id==0?"直线穿越":card.id==1?"扇形横扫":
                card.id==4?"范围射击":card.id==6?"聚拢":card.id==2?"后撤":
                card.id==8?"全队护盾":card.id==7?"治疗":"锁定";
            string detail=ultimate ? FinalHelp[owner] : preview==null ? "行动点不足" :
                !preview.useful ? "范围内没有敌人" : ShortHelp[card.id]+"    ·    "+preview.count+" 个目标";
            string hint=ultimate?"点击战场或按 Enter 释放":pick<0?"点击选牌，也可拖向战场":
                SkillPlan.GroundSkill(card.id)?"移动鼠标瞄准，左键施放":
                card.target==0?"点击战场或按 Enter 施放":card.target==2?"点队友或头像施放":"点击敌人，Tab 切换";
            Tex(portraitShade,R(0,403,423,262),A(Night,.86f));
            Gem(35,502,5,edge);
            Left(53,501,b.units[owner].name+"     /     "+scope,20,edge,true);
            Text(R(26,509,342,70),move,47,White,TextAnchor.MiddleLeft,true,true,true);
            Rule(35,581,273,A(edge,.81f));
            Left(33,607,detail,18,ready?White:Red,true);
            Left(33,638,hint,16,Muted);
            if(pick>=0 || ultimate)
            {
                Right(1558,589,"右键取消   /   Enter 确认",17,White,true);
                if(dragging) Star(mouse,35,Gold);
            }
        }
        void DrawCard(int index,bool top)
        {
            var c=b.cards[b.hand[index]];
            int id=c.id, owner=c.owner;
            bool on=pick==index, playable=c.cost<=b.energy, over=top && playable;
            Rect real=CardBox(index);
            Matrix4x4 oldMatrix=GUI.matrix;
            if(!top && !Busy && pick<0)
            {
                var pivot=(Vector3)(real.center*scale+offset);
                GUI.matrix=oldMatrix * Matrix4x4.Translate(pivot) *
                    Matrix4x4.Rotate(Quaternion.Euler(0,0,FanAngle(index))) * Matrix4x4.Translate(-pivot);
            }
            var corner=(Vector3)(real.position*scale+offset);
            GUI.matrix=GUI.matrix * Matrix4x4.Translate(corner) *
                Matrix4x4.Scale(new Vector3(real.width/169,real.height/216,1)) * Matrix4x4.Translate(-corner);
            Rect r=R(real.x,real.y,169,216);
            float y=r.y;
            if(roundTime<.42f && !lowMotion && !top)
                r.y=y+=74*(1-S((roundTime-.035f*index)*3.8f));
            Color edge=over?Gold:Tones[owner];
            if(on) Tex(bloom,Pad(r,62),A(edge,.64f));
            Box(Pad(r,4),A(Color.black,.66f));
            Box(r,Ink);
            var picture=R(r.x+3,y+3,r.width-6,103);
            Crop(deck,picture,(id%3)/3f+.008f,(id/3)/3f+.013f,.318f,.307f,Color.white);
            Tex(fadeDown,R(r.x+3,y+55,r.width-6,53),A(Night,.96f));
            Box(R(r.x+2,y+106,r.width-4,108),A(Bases[owner],.67f));
            Tex(fadeDown,R(r.x+2,y+106,r.width-4,108),A(Night,.82f));
            Box(R(r.x+2,y+104,r.width-4,1.7f),A(edge,.68f));
            Stroke(r,A(edge,over?1:.86f),over?2.9f:1.6f);
            Stroke(Pad(r,-4),A(Gold,.27f),1);
            Gem(r.x+21,y+22,21,Gold);
            Gem(r.x+21,y+22,18,Bases[owner]);
            Label(r.x+21,y+21,c.cost.ToString(),24,White,true);
            Right(r.xMax-12,y+86,b.units[owner].name,16,Tones[owner],true);
            Label(r.center.x,y+127,c.name,23,White,true);
            Label(r.center.x,y+159,ShortHelp[id],id==3?14:15,White);
            Box(R(r.x+14,y+178,r.width-28,1),A(edge,.33f));
            string effect=id==2||id==8?"本轮有效":id==7?"指定队友":"削韧 "+Stagger[id];
            if(id==5 && b.units[Boss].mark>0) effect="引爆削韧 32";
            Left(r.x+17,y+194,effect,15,edge,true);
            Right(r.xMax-17,y+194,(index+1).ToString(),16,Muted,true);
            if(!playable)
            {
                Box(r,A(Night,.52f));
                Label(r.center.x,y+53,"行动点不足",17,White,true);
            }
            if(on)
            {
                Star(V(r.x+3,y+2),36,White);
                Star(V(r.xMax-2,r.yMax-2),36,White);
            }
            GUI.matrix=oldMatrix;
        }
        void Decisions()
        {
            Left(1282,641,"行动点",19,White,true);
            Right(1554,641,b.energy+" / "+b.maxEnergy,20,Gold,true);
            for(int i=0;i<4;i++)
            {
                float x=1303+74*i;
                if(i<b.energy) Glow(V(x,681),71,A(Gold,.58f));
                Gem(x,681,18,i<b.energy ? Gold : Muted);
                Gem(x,681,15,i<b.energy ? Amber : Ink);
                if(i<b.energy) Star(V(x,681),34,White);
                if(i<3) Box(R(x+27,681,20,1),A(Gold,.62f));
            }
            if(finalPick>=0 && !Busy) Button(ApplyBox,"释放 "+FinalNames[finalPick],true,true,22);
            else if(pick>=0 && !Busy)
            {
                Card c=b.cards[b.hand[pick]];
                string against=freeAim ? (preview!=null && preview.useful ? "确认落点":"未命中") : aim<0 ? "施放" : b.units[aim].name;
                Button(ApplyBox,c.name+"   ·   "+against,false,true,20);
            }
            else
            {
                Left(1283,742,"抽牌堆  "+b.drawCount,17,Muted);
                Right(1554,742,"弃牌堆  "+b.discardCount,17,Muted);
            }
            if(Busy) alpha=.48f;
            bool glow=Over(EndBox) || b.energy==0 && !Busy;
            var rect=EndBox;
            Tex(fadeSide,rect,A(glow?Hex(0xe5b971):Ink,.98f));
            Box(rect,A(glow?Gold:Ink,glow?.81f:.64f));
            Color foreground=glow ? Ink : Gold;
            Box(R(rect.x,rect.y,rect.width,1.7f),Gold);
            Box(R(rect.x,rect.yMax,rect.width,1.7f),Gold);
            Gem(rect.x,rect.y,5,Gold);
            Gem(rect.xMax,rect.yMax,5,Gold);
            Vector2 hub=V(rect.x+39,rect.center.y);
            Dial(hub,24,foreground,clock*.12f,20);
            Line(hub,hub+Dir(clock*.82f)*16,2,foreground);
            Line(hub,hub+Dir(-clock*.14f)*11,2,foreground);
            Text(R(rect.x+57,rect.y,rect.width-73,rect.height),Busy?"行动中":"结束回合",25,
                foreground,TextAnchor.MiddleCenter,true,!glow);
            alpha=1;
        }
        void Ribbon(string text,float y,Color edge)
        {
            float width=Mathf.Clamp(text.Length*20+105,330,890);
            Rect r=Mid(800,y,width,48);
            Box(r,A(Night,.91f)); Box(R(r.x,r.yMax-1,width,1),A(edge,.62f));
            Gem(r.x+14,y,5,edge); Gem(r.xMax-14,y,5,edge);
            Label(800,y,text,19,White,true);
        }
    }
}
