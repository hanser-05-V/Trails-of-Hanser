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
        void Title()
        {
            Tex(fadeSide,R(0,0,1140,900),A(Night,.99f));
            Tex(fadeSide,R(0,0,940,900),A(Ink,.78f));
            Tex(fadeDown,R(0,466,W,434),A(Night,.9f));
            Tex(fadeUp,R(0,0,W,180),A(Night,.48f));
            Dust(1);
            Dial(V(122,108),35,Gold,-clock*.14f,30);
            Star(V(122,108),43,Gold);
            Left(178,94,"憨 之 轨 迹",27,White,true);
            Left(179,127,"T R A I L S   O F   H A N S E R",13,Gold);
            Button(SoundBox,muted?"已静音":"声音  开",false,false,18);
            Rule(129,233,86,Gold);
            Left(240,232,"秘 境 挑 战    /    蚀 月 钟 庭",21,Gold,true);
            float reveal=S(pageTime*1.8f);
            alpha=.72f+.28f*reveal;
            Text(R(113,244,748,146),"失律司钟人",100,White,TextAnchor.MiddleLeft,true,true,true);
            Left(132,409,"躲开落钟，击碎时之楔。",26,White);
            Left(132,450,"在第三声钟响之前，夺回属于你的节拍。",23,Muted);
            alpha=1;
            for(int i=0;i<3;i++)
            {
                Rect r=R(127+i*179,511,164,80);
                Box(Pad(r,4),Night);
                Portrait(i,r,Color.white,.082f);
                Tex(fadeDown,R(r.x,r.y+34,r.width,46),A(Night,.93f));
                Stroke(r,A(Tones[i],.83f),1.5f);
                Left(r.x+10,r.yMax-17,b.units[i].name,18,White,true);
                Gem(r.xMax-15,r.yMax-16,6,Tones[i]);
            }
            Button(StartBox,"开始挑战",true,false,29);
            Button(GuideBox,"战斗指南",false,false,22);
            Left(129,759,"按 Enter 开始     ·     单场挑战     /     两个阶段",18,Muted);
            Rule(124,831,1348,A(Gold,.58f));
            Right(1471,861,"B O S S    T R I A L      /      0 1",14,Gold);
        }

        void OverlayUI()
        {
            Box(Canvas,A(Night,.8f));
            alpha=1;
            if(panel==Overlay.Help)
            {
                Frame(R(207,87,1186,737),Gold);
                Label(800,146,"战 斗 指 南",40,Gold,true,true);
                Rule(263,196,1074,Gold);
                GuideLine(267,243,"01   出牌","每回合抽 5 张，共享 4 点行动点。","点牌或拖牌瞄准。地面亮起后点目标或落点施放。");
                GuideLine(267,379,"02   移动与防御","红圈在回合结束时落下，位移到圈外就能躲开。","追魂针会锁定角色。护盾能抵挡伤害，回合后清空。");
                GuideLine(267,515,"03   连携","「引星」聚怪，再瞄准首领用「弧月斩」横扫。","「绯印」给敌人标记，「破晓」引爆追加 24 伤害。");
                GuideLine(831,243,"04   击破","时之楔会强化首领攻击，摧毁它们可降低伤害。","击破韧性就能打断本轮攻击，并获得 20 共鸣。");
                GuideLine(831,379,"05   终结技","每花 1 点行动点获得 10 共鸣。满 100 点头像预览。","流光单攻，绯弦群攻，澜星群疗。再次点击确认。");
                GuideLine(831,515,"06   逆奏","首领半血时，等光环与金圈重合，按空格或点击。","每次成功造成 12 伤害并给全队 6 护盾，失误可继续。");
                Rule(263,639,1074,A(Gold,.56f));
                Label(800,681,"1 – 5 选牌    /    Tab 换目标    /    Enter 出牌    /    右键取消    /    空格结束回合    /    Q W E 终结技",19,Muted);
                Button(BackBox,"返回",true);
            }
            else if(panel==Overlay.Pause)
            {
                Frame(R(525,145,550,614),Gold);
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
                Label(800,384,"当前进度将结束，重新抽取后续手牌。",20,White);
                Button(MenuBox(2),"重新挑战",true);
                Button(MenuBox(3),"继续当前战斗");
            }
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
            Label(800,101,"II    /    月 蚀",23,Gold,true);
            Label(800,166,"钟 声 逆 奏",53,White,true,true);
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
            Label(800,148,b.won?"星 辰 重 归 轨 迹":"此 刻 钟 声 沉 寂",23,edge,true);
            Label(800,251,b.won?"挑战成功":"挑战未果",83,White,true,true);
            Label(800,347,b.won?"失律司钟人已击败    /    蚀月钟庭":"三名队员均已倒下    /    蚀月钟庭",24,edge);
            Frame(R(319,421,962,137),edge,.84f);
            string[] labels={"战斗回合","使用卡牌","终结技","击破次数","逆奏命中"};
            string[] counts={b.round.ToString(),casts.ToString(),finals.ToString(),breaks.ToString(),
                            b.phase==1?"—":hits+" / 3"};
            for(int i=0;i<5;i++)
            {
                Label(416+192*i,468,counts[i],34,White,true);
                Label(416+192*i,520,labels[i],19,Muted);
                if(i!=0) Box(R(320+192*i,451,1,78),A(edge,.38f));
            }
            Label(800,606,b.won ? "成功躲开范围攻击  "+avoided+"  次    ·    再次挑战将重新洗牌" :
                  "引星配合范围攻击可以同时清理时之楔。共鸣满时也能用澜星保护全队。",21,White);
            Button(RetryBox,"再战一场",true);
            Button(HomeBox,"返回标题");
            alpha=1;
        }
    }
}
