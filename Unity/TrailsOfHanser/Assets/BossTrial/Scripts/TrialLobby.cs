using UnityEngine;

namespace Hanser.Battle
{
    public sealed partial class EclipseTrial
    {
        // 只记录本次播放中的单场战绩，连战的强化不会影响比较。
        readonly int[,] records=new int[2,5];
        bool inspectVariants;
        static readonly Rect SquadModes=R(921,777,238,53), PileModes=R(477,96,246,49);
        void ToggleInspect()
        {
            inspectVariants=!inspectVariants;
            PlaySound(Cue.Pick);
        }
        void ShowModes(Rect rect)
        {
            Button(rect,inspectVariants?"F   查看原牌":"F   查看变奏",false,inspectVariants,20);
        }
        static readonly Rect ChainBox=R(384,527,250,72), SquadBox=R(560,378,203,91),
            HardBox=R(665,527,166,72), CloseSquad=R(64,773,170,63),
            AutoSquad=R(260,773,186,63), DeployBox=R(1180,772,335,64),
            RandomSquad=R(472,773,185,63), RewardBox=R(604,750,392,70);
        static Rect StageBox(int i)=>R(64+298*i,710,280,132);
        static Rect TitleMember(int i)=>R(78+155*i,378,142,91);
        static Rect HeroBox(int i)=>R(64+i%4*202,190+i/4*178,186,161);
        static Rect TeamBox(int i)=>R(920+i*203,171,187,91);
        static Rect GiftBox(int i)=>R(157+i*443,309,402,336);
        int HoveredHero()
        {
            for(int i=0;i<heroes.Length;i++) if(Over(HeroBox(i))) return i;
            return party[teamSlot];
        }
        void StageSelect(int index)
        {
            chosen=(index+monsters.Length)%monsters.Length;
            if(!personalTeam) party=(int[])Roster.Stages[chosen].recommended.Clone();
            PlaySound(Cue.Tick);
        }
        void OpenSquad(int slot)
        {
            teamSlot=slot;
            inspectVariants=false;
            SetPage(Page.Lobby);
            PlaySound(Cue.Pick);
        }
        void SelectHero(int id)
        {
            int index=System.Array.IndexOf(party,id);
            if(index==teamSlot) { teamSlot=(teamSlot+1)%3; return; }
            if(index>=0) party[index]=party[teamSlot];
            party[teamSlot]=id;
            personalTeam=true;
            teamSlot=(teamSlot+1)%3;
            PlaySound(Cue.Pick);
        }
        void LobbyClick()
        {
            if(Over(GuideBox)) { Help(); return; }
            if(Over(SoundBox)) { ToggleAudio(); return; }
            if(page==Page.Title)
            {
                for(int i=0;i<5;i++) if(Over(StageBox(i))) { StageSelect(i); return; }
                for(int i=0;i<3;i++) if(Over(TitleMember(i))) { OpenSquad(i); return; }
                if(OfferPractice && Over(PracticeBox)) PracticeLink();
                else if(Over(SquadBox)) OpenSquad(0);
                else if(Over(StartBox)) { marathon=false; NewRun(); }
                else if(Over(ChainBox)) { marathon=true; NewRun(); }
                else if(Over(HardBox)) { hard=!hard; PlaySound(Cue.Pick); }
                return;
            }
            if(Over(CloseSquad)) { SetPage(Page.Title); return; }
            if(Over(AutoSquad)) { personalTeam=false; teamSlot=0; StageSelect(chosen); return; }
            if(Over(SquadModes)) { ToggleInspect();return; }
            if(Over(RandomSquad))
            {
                var rng=new System.Random(++seed+Time.frameCount);
                for(int i=0;i<3;i++)
                {
                    int hero;
                    do hero=rng.Next(heroes.Length);
                    while(System.Array.IndexOf(party,hero,0,i)>=0);
                    party[i]=hero;
                }
                personalTeam=true;
                teamSlot=0;
                PlaySound(Cue.Pick);
                return;
            }
            if(Over(DeployBox)) { SetPage(Page.Title); PlaySound(Cue.Open); return; }
            for(int i=0;i<3;i++) if(Over(TeamBox(i))) { teamSlot=i; PlaySound(Cue.Tick); return; }
            for(int i=0;i<heroes.Length;i++) if(Over(HeroBox(i))) { SelectHero(i); return; }
        }
        void Title()
        {
            var place=Roster.Stages[chosen];
            var light=Hex(place.color);
            Tex(fadeSide,Canvas,A(Night,1));
            Tex(fadeSide,R(0,0,1132,H),A(Ink,.68f));
            Tex(fadeDown,R(0,341,W,559),A(Night,1));
            Tex(fadeUp,R(0,0,W,248),A(Night,.76f));
            Dust(.83f);
            var p=V(1198,361);
            Glow(p,898,A(light,.68f));
            Dial(p,275,A(light,.59f),clock*.067f,40);
            float y=p.y+(lowMotion?0:Mathf.Sin(pageTime*1.95f)*6);
            Tex(bloom,Mid(p.x,588,406,95),A(Night,.93f));
            Stamp(monsters[chosen],Mid(p.x,y,482,482),Color.white);
            Star(V(1420,267),53,Gold);
            Star(V(976,452),37,White);
            Star(V(1009,185),24,Gold);
            Dial(V(106,69),31,Gold,-clock*.16f,20);
            Star(V(106,69),51,White);
            Left(155,54,"憨 之 轨 迹",30,White,true);
            Left(157,89,"T R A I L S   O F   H A N S E R",13,Gold,true);
            Button(SoundBox,muted?"已静音":"声音  开",false,false,18);
            Button(GuideBox,"战斗指南",false,false,19);
            Rule(80,146,66,light);
            Left(168,146,"挑战  0"+(chosen+1)+"     /     "+place.arena+"    ·    "+place.gimmick,22,light,true);
            Text(R(74,165,821,90),place.name,72,White,TextAnchor.MiddleLeft,true);
            Left(82,284,place.hint,21,White);
            if(OfferPractice) Button(PracticeBox,"连携演练    L",false,true,19);
            Left(82,495,OfferPractice?"连携演练以满共鸣开场，不计入通关纪录。":"选牌后按 F 切换变奏，三人每轮共享一次。",18,Gold,true);
            Left(81,344,personalTeam?"自选队伍":"推荐队伍",20,light,true);
            Left(212,344,"点击头像更换同伴",17,Muted);
            for(int i=0;i<3;i++) TeamPortrait(TitleMember(i),i,false);
            Button(SquadBox,"自由编队  ›",false,false,24);
            Button(StartBox,"单场挑战",true,false,29);
            Button(ChainBox,"三连战",false,false,27);
            Button(HardBox,hard?"难度  ·  进阶":"难度  ·  普通",false,hard,19);
            Left(81,629,hard || Over(HardBox)?"进阶提高敌方数值，攻击时追加全队 16 伤害。接力、破韧或拦截可解除。":
                 "三连战从这里出发，迎战三个不同首领，前两次过关各选一件强化。",18,Muted);
            Soft(Mid(p.x,614,410,51),A(Night,.87f),24);
            Label(p.x,613,"生命  "+place.hp*(hard?120:100)/100+"     /     韧性  "+(place.armor+(hard?20:0))+
                "     /     "+place.minion+" × 2",19,White,true);
            Left(65,680,"选择首领",21,Gold,true);
            Right(1534,680,"1 – 5  切换首领      T  编队      Enter  单场      C  三连战",17,Muted);
            for(int i=0;i<5;i++)
            {
                var encounter=Roster.Stages[i];
                var cell=StageBox(i);
                bool on=i==chosen, hot=Over(cell);
                var edge=Hex(encounter.color);
                if(hot || on) cell.y-=6;
                Soft(Pad(cell,2),on?Gold:hot?edge:A(Muted,.39f),19);
                Soft(cell,Color.Lerp(Night,edge,on?.29f:.08f),17);
                Stamp(monsters[i],R(cell.x+6,cell.y+16,99,99),Color.white);
                int best=records[hard?1:0,i];
                Left(cell.x+113,cell.y+27,"0"+(i+1)+(best>0?"    最佳 "+best+" 轮":on?"    选中":""),16,edge,true);
                Left(cell.x+113,cell.y+63,encounter.name,22,White,true);
                Left(cell.x+113,cell.y+98,encounter.gimmick,17,Muted);
                if(on) Star(V(cell.xMax-8,cell.y+7),37,Gold);
            }
        }
        void TeamPortrait(Rect r,int slot,bool editing)
        {
            int id=party[slot];
            var h=Roster.Heroes[id];
            var tone=Hex(h.color);
            bool current=editing && slot==teamSlot;
            Soft(Pad(r,2),current?Gold:Over(r)?White:A(tone,.63f));
            Soft(r,Color.Lerp(Night,tone,.24f),13);
            Stamp(heroes[id],R(r.x+6,r.y+2,82,79),Color.white,.85f,.01f);
            Tex(fadeDown,R(r.x+2,r.y+48,r.width-4,40),A(Ink,.91f));
            Right(r.xMax-10,r.yMax-21,h.name,18,White,true);
            Right(r.xMax-12,r.y+20,KeyNames[slot],17,current?Gold:tone,true);
            if(current) Star(V(r.xMax-3,r.y+2),33,Gold);
        }
        void RosterUI()
        {
            Box(Canvas,A(Night,.89f));
            Dust(.48f);
            Left(63,65,"自由编队",45,White,true);
            Left(281,73,Roster.Stages[chosen].name+"    /    "+(hard?"进阶":"普通")+"挑战",21,Gold,true);
            Button(SoundBox,muted?"已静音":"声音  开",false,false,18);
            Button(GuideBox,"战斗指南",false,false,19);
            Left(66,140,"先点右侧队伍位置，再点下方角色替换。选择已上阵角色可交换顺序。",20,Muted);
            for(int i=0;i<heroes.Length;i++)
            {
                Rect r=HeroBox(i);
                var h=Roster.Heroes[i];
                var tone=Hex(h.color);
                int slot=System.Array.IndexOf(party,i);
                bool on=slot>=0, hot=Over(r);
                Soft(Pad(r,2),hot?White:on?Gold:A(tone,.28f));
                Soft(r,Color.Lerp(Ink,tone,hot?.31f:on?.21f:.10f),13);
                Stamp(heroes[i],Mid(r.center.x,r.y+61,114,114),Color.white);
                Soft(R(r.x+6,r.yMax-47,r.width-12,41),A(Night,.75f),12);
                Label(r.center.x,r.yMax-27,h.name,21,White,true);
                if(on)
                {
                    Gem(r.x+19,r.y+19,19,Gold);
                    Text(Mid(r.x+19,r.y+19,33,32),KeyNames[slot],17,Night,TextAnchor.MiddleCenter,true,false);
                }
            }
            Left(920,135,"上阵队伍   ·   选择 "+KeyNames[teamSlot]+" 位",20,Gold,true);
            for(int i=0;i<3;i++) TeamPortrait(TeamBox(i),i,true);
            int show=HoveredHero();
            Champion entry=Roster.Heroes[show];
            Color edge=Hex(entry.color);
            Stamp(heroes[show],R(917,284,128,128),Color.white);
            Left(1061,311,entry.name,32,White,true);
            Left(1063,352,entry.role+"     /     生命  "+entry.hp,19,edge,true);
            Left(1063,390,inspectVariants?"下列为变奏效果，每轮全队共享一次。":entry.guide,16,inspectVariants?Gold:Muted);
            Rule(922,425,585,A(edge,.67f));
            for(int n=0;n<3;n++)
            {
                var c=inspectVariants?Roster.Reprise(show,n):entry.deck[n];
                float y=463+n*61;
                Gem(941,y,18,edge);
                Text(Mid(941,y,33,32),c.cost.ToString(),18,Night,TextAnchor.MiddleCenter,true,false);
                Left(975,y,c.name,20,inspectVariants?Gold:White,true);
                Left(1105,y,c.description,16,Muted);
            }
            Soft(R(914,629,605,79),Color.Lerp(Ink,edge,.16f));
            Left(932,668,"终结技",19,edge,true);
            Left(1032,668,entry.final.name,21,White,true);
            Left(1167,668,entry.final.description,17,White);
            Button(CloseSquad,"返回");
            Button(AutoSquad,"推荐队伍");
            Button(RandomSquad,"随机编队");
            Button(DeployBox,"确定阵容   ›",true);
            ShowModes(SquadModes);
        }
        void RewardClick()
        {
            if(Over(RewardBox)) { TakePrize(); return; }
            for(int i=0;i<3;i++) if(Over(GiftBox(i))) { reward=i; PlaySound(Cue.Pick); return; }
        }
        void TakePrize()
        {
            if(reward<0 || !run.Advance(b,reward,breaks)) return;
            StartFight();
        }
        void RewardsUI()
        {
            Box(Canvas,A(Night,.88f));
            Dust(.79f);
            int next=run.route[run.leg+1];
            var place=Roster.Stages[next];
            Label(800,86,"第 "+(run.leg+1)+" 战胜利     /     选择一件强化",42,White,true);
            Label(800,153,"队员满状态进入下一场，强化持续到本次三连战结束。",21,Muted);
            Stamp(monsters[next],R(485,185,86,86),Color.white);
            Left(589,227,"下一战     "+place.name+"     /     "+place.gimmick,25,Hex(place.color),true);
            for(int i=0;i<3;i++)
            {
                var r=GiftBox(i);
                var charm=Prize.All[run.offers[run.leg][i]];
                var color=Hex(charm.color);
                bool on=reward==i;
                if(on) r.y-=12;
                Soft(Pad(r,3),on?Gold:Over(r)?White:A(color,.54f),28);
                Soft(r,Color.Lerp(Night,color,on?.22f:.11f),25);
                var p=V(r.center.x,r.y+80);
                Dial(p,49,color,clock*.22f,16);
                Gem(p.x,p.y,25,color);
                Text(Mid(p.x,p.y,45,45),(i+1).ToString(),23,Night,TextAnchor.MiddleCenter,true,false);
                Label(p.x,r.y+159,charm.type+"   /   "+charm.brief,19,color,true);
                Label(p.x,r.y+213,charm.name,36,White,true);
                Label(p.x,r.y+274,charm.effect,18,White);
            }
            Label(800,696,place.hint,20,White,true);
            Button(RewardBox,reward<0?"选择上方一件强化":"带上「"+Prize.All[run.offers[run.leg][reward]].name+"」出发",reward>=0);
            Label(800,859,"1 – 3  选择强化      Enter  确认      右键  返回结算",17,Muted);
        }
    }
}
