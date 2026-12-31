using UnityEngine;

namespace Hanser.Battle
{
    public sealed partial class EclipseTrial
    {
        void Dial(Vector2 p,float radius,Color c,float rotation=0,int ticks=60)
        {
            Tex(ring,Mid(p.x,p.y,radius*2,radius*2),A(c,.55f));
            for (int i=0;i<ticks;i++)
            {
                Vector2 dir=Dir(Mathf.PI*2*i/ticks+rotation);
                bool major=i%5==0;
                Line(p+dir*radius*.98f,p+dir*radius*(major?.84f:.935f),major?2.2f:1.25f,
                    A(c,major?.91f:.58f));
            }
        }
        void Dust(float power)
        {
            for(int i=0;i<51;i++)
            {
                float n=P(i*.59813f);
                float k=P(.19673f*i+clock*(.021f+.029f*n));
                float x=P(.44295f*i)*W+29*Mathf.Sin(clock*.42f+i*2f);
                float z=898-k*872;
                float fade=Mathf.Sin(k*Mathf.PI)*(.44f+.56f*Pulse(clock*2+n*24));
                Star(V(x,z),4+n*n*16,A(i%3==0?Ice:Gold,fade*power));
            }
        }
        void OverlayUI()
        {
            Box(Canvas,A(Night,.8f));
            alpha=1;
            if(panel==Overlay.Piles) { PilesUI(); return; }
            if(panel==Overlay.Help)
            {
                Frame(R(207,87,1186,737),Gold);
                Label(800,146,"战 斗 指 南",40,Gold,true,true);
                Rule(263,196,1074,Gold);
                GuideLine(267,243,"01   出牌与换牌","共享 4 行动点，每轮发 5 张。点击或拖动瞄准。","按 R 再选牌免费换一张，已选中时按 R 直接换。");
                GuideLine(267,379,"02   看准预警","红色区域会在回合结束时命中，位移可以躲开。","锁定攻击会跟人。护盾能抵挡伤害，本轮结束清空。");
                GuideLine(267,515,"03   三人接力","同一轮三人各出过牌，立刻返还 1 行动点。","标记可跨角色引爆，冰蓝炮圈会追击两次。");
                GuideLine(831,243,"04   击破","随从强化首领攻击，消灭随从立刻降低伤害。","韧性清零时取消首领本轮动作，获得 20 共鸣。");
                GuideLine(831,379,"05   终结技","满 100 共鸣按 Q W E 预览，再按一次释放。","公式憨、银狼、迷城骇兔全员在场可按 L 合击一次。");
                GuideLine(831,515,"06   合拍","首领半血时，等光环与金圈重合，按空格或点击。","每次命中造成 12 伤害并给全队 6 护盾，失误可继续。");
                Label(800,621,"选牌后按 F 或点击右侧变奏，切换这张牌的效果。全队每轮共享一次，确认出牌才消耗。",18,Gold,true);
                Rule(263,649,1074,A(Gold,.56f));
                Label(800,681,"1 – 5 选牌    /    F 变奏    /    D 牌堆    /    Tab 换目标    /    Enter 出牌    /    右键取消    /    空格结束回合",19,Muted);
                if(Camp ? hard : b.expert)
                    Label(800,718,"进阶    ·    每轮首领攻击时对全队额外造成 16 伤害。接力、破韧或护盾拦截可解除。",17,Red,true);
                Button(BackBox,"返回",true);
            }
            else if(panel==Overlay.Pause)
            {
                Frame(R(525,145,550,614),Gold);
                if(run!=null && run.Chain)
                {
                    Frame(R(1094,215,455,484),Ice);
                    Left(1121,254,"三连战路线",24,White,true);
                    for(int i=0;i<3;i++)
                        Left(1121,300+i*39,"0"+(i+1)+"     "+Roster.Stages[run.route[i]].name+
                            (i<run.leg?"    已过关":i==run.leg?"    挑战中":""),19,i==run.leg?Gold:Muted);
                    Rule(1121,414,390,Ice);
                    Left(1121,453,"已获强化",21,Ice,true);
                    int pos=0;
                    for(int i=0;i<Prize.All.Length;i++)
                    {
                        if(!b.Has((Charm)i)) continue;
                        Prize item=Prize.All[i];
                        Left(1121,500+pos*92,item.name,19,Hex(item.color),true);
                        Left(1121,534+pos*92,item.effect,17,White);
                        pos++;
                    }
                    if(pos==0) Left(1121,515,"通过第一战后，挑选一件强化。",18,Muted);
                }
                Label(800,215,"暂 停",43,Gold,true,true);
                Button(MenuBox(0),"继续战斗",true);
                Button(MenuBox(1),"战斗指南");
                Button(MenuBox(2),lowMotion?"跟拍镜头    关":"跟拍镜头    开");
                Button(MenuBox(3),muted?"声音    关":"声音    开");
                Button(MenuBox(4),"重新挑战");
                Button(MenuBox(5),"返回标题");
            }
            else if(panel==Overlay.Restart)
            {
                Frame(R(526,254,548,370),Gold);
                Label(800,326,"重新挑战？",36,Gold,true);
                Label(800,384,"重新开始本场，保留本次连战已获得的强化。",20,White);
                Button(MenuBox(2),"重新挑战",true);
                Button(MenuBox(3),"继续当前战斗");
            }
        }
        void PilesUI()
        {
            Frame(R(150,62,1300,771),Gold);
            Left(208,122,"队伍牌堆",36,White,true);
            ShowModes(PileModes);
            Right(1390,122,"手牌 "+b.hand.Count+"     /     抽牌堆 "+b.drawCount+"     /     弃牌堆 "+b.discardCount,21,Gold,true);
            Rule(207,164,1186,Gold);
            Left(219,200,"出牌者",18,Muted);
            Left(451,200,"费用    技能",18,Muted);
            Left(691,200,inspectVariants?"变奏效果  ·  全队每轮共享一次":"基础效果",18,inspectVariants?Gold:Muted);
            string[] headers={"手牌","待抽","已弃"};
            for(int j=0;j<3;j++) Label(1160+94*j,200,headers[j],18,Muted);
            for(int i=0;i<3;i++)
            {
                var card=b.Hero(i);
                var tone=Tones[i];
                float y=230+146*i;
                Soft(R(198,y,1202,134),A(Bases[i],.65f));
                Stamp(heroes[b.team[i]],R(213,y+12,95,95),b.units[i].Alive?Color.white:Color.gray);
                Left(319,y+41,card.name,20,White,true);
                Left(319,y+83,b.units[i].Alive?card.role:"离场",16,tone);
                for(int k=0;k<3;k++)
                {
                    int id=3*i+k;
                    var c=inspectVariants?Roster.Reprise(b.team[i],k):b.cards[id];
                    float py=y+26+41*k;
                    Gem(468,py,15,tone);
                    Text(Mid(468,py,31,30),c.cost.ToString(),16,Night,TextAnchor.MiddleCenter,true,false);
                    Left(505,py,c.name,19,tone,true);
                    Left(689,py,c.description,17,White);
                    for(int col=0;col<3;col++)
                    {
                        int num=b.Copies(id,col);
                        Label(1160+94*col,py,num==0?"–":num.ToString(),19,num==0?A(Muted,.46f):col==0?Gold:White,true);
                    }
                }
            }
            Label(800,697,inspectVariants?"变奏仍使用同一张原牌，费用不变。F 切换，确认出牌后消耗次数。":
                "每种技能各两张。抽空后洗回弃牌，倒下的队员暂时移出牌堆。换牌先抽后弃。",18,Muted);
            Button(BackBox,"返回战斗   D",true);
        }
        void GuideLine(int x,int y,string title,string a,string detail)
        {
            Left(x,y,title,24,Gold,true);
            Left(x,y+39,a,19,White);
            Left(x,y+70,detail,18,Muted);
        }
        void Interlude()
        {
            Box(Canvas,A(Night,.69f));
            Tex(fadeUp,R(0,0,W,300),A(Hex(0x4e102c),.64f));
            Button(PauseBox,"II",false,false,21);
            Label(800,101,"II    /    首领转阶段",23,Gold,true);
            Label(800,166,b.Stage.verse,53,White,true,true);
            Label(800,227,"等外圈缩至金环，按空格或点击任意位置    ·    共三拍",24,White);
            int n=0;
            while(n<3 && pageTime>BeatAt(n)+.47f) n++;
            n=Mathf.Min(n,2);
            float d=BeatAt(n)-pageTime;
            bool match=Mathf.Abs(d)<=Window && beats[n]==0;
            Color c=beats[n]==1 ? Green : beats[n]<0 ? Red : match?Ice:Gold;
            var center=V(800,465);
            Glow(center,538,A(c,.27f));
            Tex(disc,Mid(800,465,294,294),A(Ink,.93f));
            Dial(center,148,Gold,-.45f*clock);
            float r=Mathf.Clamp(148+d*69,106,238);
            if(beats[n]==0)
            {
                Tex(ring,Mid(800,465,2*r,2*r),match ? Green : Ice);
                Tex(rim,Mid(800,465,2*r,2*r),A(Ice,match?.58f:.21f));
                Star(center+Dir(-Mathf.PI*.5f-Mathf.Clamp(d,-.3f,1.4f)*4.49f)*r,41,White);
            }
            Label(800,431,"第  "+(n+1)+"  拍",21,Gold);
            string prompt=beats[n]==1?"命中":beats[n]<0?"错过":match?"现在！":"等待";
            Label(800,489,prompt,45,c,true,true);
            for(int i=0;i<3;i++)
            {
                var x=800+(i-1)*65;
                Gem(x,702,18,beats[i]==1 ? Green : beats[i]==-1 ? Red : Gold);
                Gem(x,702,12,beats[i]==0 ? Ink : White);
            }
            Label(800,779,"命中  "+hits+"  /  3        首领伤害  "+(hits*12)+"        全队护盾  +"+(hits*6),24,Gold,true);
        }

        void Results()
        {
            float f=S(pageTime*2.7f);
            Color edge=b.won ? Gold : Red;
            Box(Canvas,A(Night,f*.79f));
            Dust(.88f);
            alpha=f;
            Dial(V(800,323),268,A(edge,.21f),clock*.049f);
            bool full=run.Chain && run.Last && b.won;
            Label(800,148,rehearsal?"连 携 演 练    ·    不 计 纪 录":run.Chain?"三 连 战     /     0"+(run.leg+1)+"   ·   03":b.expert?"进 阶 挑 战":"单 场 挑 战",23,edge,true);
            Label(800,251,full?"三战全胜":b.won?"挑战成功":"挑战未果",78,White,true);
            Label(800,347,b.Stage.name+(b.won?" 已击败":"    ·    全队倒下")+"     /     "+b.Stage.arena,24,edge);
            Frame(R(244,421,1112,137),edge,.84f);
            string[] labels={"战斗回合","使用卡牌","三人接力","换牌","终结技","击破次数","合拍命中"};
            string[] counts={b.round.ToString(),casts.ToString(),b.relays.ToString(),exchanged.ToString(),
                finals.ToString(),breaks.ToString(),b.phase==1?"—":hits+" / 3"};
            for(int i=0;i<7;i++)
            {
                Label(324+158.5f*i,468,counts[i],34,White,true);
                Label(324+158.5f*i,520,labels[i],19,Muted);
                if(i!=0) Box(R(245+158.5f*i,451,1,78),A(edge,.38f));
            }
            string summary=full ? "三场合计    "+(run.totalRounds+b.round)+" 回合     /     "+
                (run.totalRelays+b.relays)+" 次接力     /     "+(run.totalBreaks+breaks)+" 次击破" :
                RouteContinues?"下一战   ·   "+Roster.Stages[run.route[run.leg+1]].name+"     /     选择强化后满状态出发":
                !b.won?b.Stage.hint:"全队躲开范围攻击  "+avoided+"  次    ·    再次挑战将重新洗牌";
            Label(800,606,summary,21,White);
            Button(RetryBox,RouteContinues?"选择强化  ›":full?"再来三战":run.Chain?"重试本关":"再战一场",true);
            Button(HomeBox,run.Chain&&!full?"结束连战":"返回选关");
            alpha=1;
        }
    }
}
