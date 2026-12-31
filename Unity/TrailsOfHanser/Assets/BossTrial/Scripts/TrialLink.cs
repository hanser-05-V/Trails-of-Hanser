using UnityEngine;

namespace Hanser.Battle
{
    public sealed partial class EclipseTrial
    {
        const string LinkName="星潮齐奏";
        // 三次独奏、三联立绘、回到战场合流、命中。快放只影响时钟，不改变结算顺序。
        const float LinkStart=.4f, SoloTime=2f, TrioTime=6.4f, ReturnTime=8.8f, LinkHit=10.4f;
        static readonly int[] SoloOrder={6,7,3};
        static readonly Color[] LinkColors={Hex(0xce7cff),Hex(0x55eeff),Hex(0xffc766)};
        static readonly Rect PracticeBox=R(560,316,203,50), LinkBox=R(30,589,326,59),
            LinkGo=R(1233,688,291,79), LinkBack=R(1233,782,291,52),
            SkipLinkBox=R(1330,22,179,53);
        bool linkPick,rehearsal;
        bool Linking => act!=null && act.move==Move.Link;
        bool OfferPractice => chosen==1 && BattleModel.LinkTeam(party);
        bool ShowLinkButton => !Busy && !swapping && pick<0 && finalPick<0 &&
            !linkPick && BattleModel.LinkTeam(b.team) && !b.linkUsed;

        void PracticeLink()
        {
            if(!OfferPractice) return;
            marathon=false;
            NewRun(true);
        }
        void DoLink()
        {
            if(Busy) return;
            if(!b.CanLink)
            {
                Message(!BattleModel.LinkTeam(b.team)?"需要公式憨、银狼和迷城骇兔组队":
                    b.linkUsed?"本场已发动过星潮齐奏":b.charge<100?"共鸣达到 100 后可发动合击":"三人都在场才能合击");
                return;
            }
            if(linkPick) { Begin(Move.Link,System.Array.IndexOf(b.team,3),-1,Boss); return; }
            ClearSelection();
            linkPick=true;
            portraitAlpha=toastTime=0;
            PlaySound(Cue.Pick);
        }
        void SkipLink()
        {
            if(!Linking || act.struck) return;
            act.linkCue=LinkTimes.Length;
            act.time=act.strike;
        }
        void LinkControl()
        {
            bool on=b.CanLink;
            Color edge=on?Gold:Muted;
            var r=LinkBox;
            if(on) Glow(r.center,315,A(Gold,lowMotion?.35f:.3f+.22f*Pulse(clock*6)));
            Soft(r,A(Over(r)?Ink:Night,.93f),12);
            Box(R(r.x+2,r.y+8,4,r.height-16),edge);
            for(int i=0;i<3;i++) Gem(r.x+24+i*13,r.center.y,8,on?LinkColors[i]:A(Muted,.52f));
            Left(100,r.center.y,LinkName,22,edge,true);
            Right(339,r.center.y,on?"合击    L":"合击  ·  100",18,edge,true);
        }
        void LinkPreview()
        {
            Tex(fadeDown,R(0,483,W,182),Night);
            Box(R(0,662,W,238),Night);
            for(int i=Boss;i<6;i++)
            {
                if(!b.units[i].Alive) continue;
                Vector2 q=centers[i];
                float y=Mathf.Clamp(bounds[i].y-21,129,571);
                int damage=i==Boss?b.LinkDamage:BattleModel.LinkSplash;
                bool lethal=damage>=b.units[i].hp+b.units[i].shield;
                string info=(lethal?"击倒  ":i==Boss?"首领  ":"")+"−"+damage;
                Soft(Mid(q.x,y,lethal||i==Boss?172:88,42),A(Night,.95f));
                Label(q.x,y,info,22,Gold,true);
            }
            for(int i=0;i<3;i++)
            {
                float x=53+121*i;
                Color edge=LinkColors[i];
                var rect=R(x,687,110,134);
                Box(Pad(rect,2),edge);
                Box(rect,Ink);
                Stamp(heroes[SoloOrder[i]],rect,Color.white,.7f,.035f);
                Label(x+55,849,Roster.Heroes[SoloOrder[i]].name,18,edge,true);
            }
            Left(469,690,"R E L I N K      /      三人合击     ·     每场一次",18,Gold,true);
            Left(465,743,LinkName,49,White,true);
            Left(719,750,"共鸣 100     /     不消耗行动点",21,Gold,true);
            Left(469,800,"首领 "+b.LinkDamage+(b.units[Boss].mark>0?"（引爆标记 +20）":"")+
                "     ·     随从各 "+BattleModel.LinkSplash+"     ·     削韧 "+BattleModel.LinkStun,23,White,true);
            Left(469,844,rehearsal?"演练已充满共鸣，本场不计纪录。":b.Has(Charm.Star)?"许愿星生效，全队回复 12 并获得 18 盾。":
                "也可以按 Q、W、E，改用单人终结技。",18,Muted);
            Button(LinkGo,"确认合击    L",true,true,25);
            Button(LinkBack,"取消     Esc",false,false,20);
        }

        static readonly float[] LinkTimes={.4f,1.34f,1.87f,2.4f,3.34f,3.86f,4.4f,5.34f,5.87f,
            6.4f,6.58f,6.76f,7.1f,8.58f,9.49f,10.13f};
        static readonly Cue[] LinkCues={Cue.Swish,Cue.Glitch,Cue.Hit,Cue.Swish,Cue.Volley,Cue.Hit,
            Cue.Swish,Cue.Surf,Cue.Crash,Cue.Draw,Cue.Draw,Cue.Lock,Cue.Open,Cue.Lift,Cue.Surf,Cue.Tick};
        void LinkSounds(Action a)
        {
            while(a.linkCue<LinkTimes.Length && a.time>=LinkTimes[a.linkCue])
                PlaySound(LinkCues[a.linkCue++]);
        }
        static int LinkPart(float t) => Mathf.Clamp(Mathf.FloorToInt((t-LinkStart)/SoloTime),0,2);
        static float SoloAge(float t) => t-LinkStart-LinkPart(t)*SoloTime;
        static int LinkPose(Action a,int hero)
        {
            if(a.still) return a.struck?1:2;
            if(a.time>=TrioTime) return a.Tail>.64f?0:a.time<ReturnTime+.61f?2:1;
            if(SoloOrder[LinkPart(a.time)]!=hero) return 2;
            return SoloAge(a.time)<1.14f?2:1;
        }
        void LinkMotion(Action a,int i,ref float lift,ref float opacity)
        {
            int part=LinkPart(a.time);
            float u=SoloAge(a.time);
            bool solo=a.time<TrioTime;
            if(i<Boss)
            {
                bool focus=solo && b.team[i]==SoloOrder[part];
                if(solo && !focus) opacity=1-.73f*S(a.time/.34f);
                lift+=focus?.38f*Mathf.Sin(Mathf.Clamp01((u-.64f)/1.36f)*Mathf.PI):
                    solo?0:.37f*(1-S(a.Tail*1.65f));
            }
            else if(i>Boss) opacity=1-.8f*S(a.time/.31f)*(1-S(a.Tail));
            else if(solo) lift+=.16f*Mathf.Sin(Mathf.Clamp01((u-1.46f)*2.2f)*Mathf.PI);
        }
        void LinkCamera(Action a,ref Vector3 target,ref float pitch,ref float yaw)
        {
            if(a.still) return;
            float t=a.time, u=SoloAge(t);
            int part=LinkPart(t);
            Vector3 boss=Ground(a.before[Boss].p)+Vector3.up*1.12f;
            Vector3 from=Ground(a.before[System.Array.IndexOf(b.team,SoloOrder[part])].p)+Vector3.up*.95f;
            if(t<TrioTime)
            {
                float start=S(t/.55f), pan=S((u-1.12f)/.56f);
                zoom=L(1,1.72f+.53f*pan-.22f*S(u-1.55f),start);
                pitch-=start*(14-6*pan);
                yaw=start*(part==1?-1:1)*L(-12,10,pan);
                target=Vector3.Lerp(look,Vector3.Lerp(from,boss,.12f+.81f*pan),start);
            }
            else
            {
                float p=S((t-ReturnTime)/1.47f), release=S((a.Tail-.26f)/.74f);
                zoom=1+(.22f+.91f*p-.39f*S(a.Tail*3))*(1-release);
                pitch-=L(4,14,p)*(1-release);
                yaw=L(-5,12,p)*(1-release);
                target=Vector3.Lerp(look,boss,(.28f+.72f*p)*(1-release));
                if(a.struck)
                    target+=new Vector3(Mathf.Sin(t*91),Mathf.Cos(t*68),0)*.11f*Sqr(1-S(a.Tail*2.75f));
            }
        }
    }
}
