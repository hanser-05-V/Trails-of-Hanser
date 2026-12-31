using UnityEngine;

namespace Hanser.Battle
{
    public sealed partial class EclipseTrial
    {
        readonly Sprite[,] tideActors=new Sprite[12,3];
        readonly Texture2D[] skills=new Texture2D[4];
        Texture2D burstSheet;
        Sprite tideFury,pearl,drone;
        readonly Sprite[] arenas=new Sprite[5];
        static int TideId(int hero) => hero==3?0:hero==6?1:hero==7?2:-1;

        // 裁图按原图左上角像素标注。按导入尺寸换算，低分辨率纹理设置仍保持脚底对齐。
        Sprite Section(Texture2D sheet,int width,int height,int x,int y,int right,int bottom)
        {
            var rect=R(x*sheet.width/(float)width,(height-bottom)*sheet.height/(float)height,
                (right-x)*sheet.width/(float)width,(bottom-y)*sheet.height/(float)height);
            return Own(Sprite.Create(sheet,rect,V(.5f,0),100,0,SpriteMeshType.FullRect));
        }
        void SetHeroArt(int id,string atlas,string face,int[,] parts)
        {
            var sheet=LoadInk(atlas);
            for(int pose=0;pose<3;pose++)
                tideActors[id,pose]=Section(sheet,1774,887,parts[pose,0],parts[pose,1],
                                                 parts[pose,2],parts[pose,3]);
            var art=LoadInk(face);
            heroes[id]=Own(Sprite.Create(art,R(0,0,art.width,art.height),V(.5f,0),100,0,SpriteMeshType.FullRect));
        }
        void SetUnitArt(int id,Texture2D sheet,int x,int right,int faceX,int faceWidth)
        {
            tideActors[id,0]=Section(sheet,1774,887,x,0,right,887);
            heroes[id]=Section(sheet,1774,887,faceX,0,faceX+faceWidth,faceWidth);
        }
        // 抡锤和挥扇会伸入邻列。在载入时沿透明缝逐行取出动作帧，防止缩小时串色。
        // 每行记录 y 和两条分界线的 x。只有两张 Strike 图集需要启用 Read/Write。
        void StrikeSheet(string name,int[] order,int[,] seams)
        {
            var tex=LoadInk(name);
            var source=tex.GetPixels32();
            int rows=seams.GetLength(0);
            float sx=tex.width/1774f,sy=tex.height/887f;
            int h=Mathf.RoundToInt(seams[rows-1,0]*sy);
            for(int i=0;i<3;i++)
            {
                int left=tex.width,right=0;
                for(int r=0;r<rows;r++)
                {
                    left=Mathf.Min(left,i==0?0:Mathf.RoundToInt(seams[r,i]*sx));
                    right=Mathf.Max(right,i==2?tex.width:Mathf.RoundToInt(seams[r,i+1]*sx));
                }
                int w=right-left;
                var pixels=new Color32[w*h];
                int next=1;
                for(int y=0;y<h;y++)
                {
                    float row=y/sy;
                    while(next<rows-1 && row>seams[next,0]) next++;
                    float t=Mathf.InverseLerp(seams[next-1,0],seams[next,0],row);
                    int start=i==0?0:Mathf.RoundToInt(sx*Mathf.Lerp(seams[next-1,i],seams[next,i],t));
                    int end=i==2?tex.width:Mathf.RoundToInt(sx*Mathf.Lerp(seams[next-1,i+1],seams[next,i+1],t));
                    System.Array.Copy(source,(tex.height-1-y)*tex.width+start,pixels,(h-1-y)*w+start-left,end-start);
                }
                var tile=Own(new Texture2D(w,h,TextureFormat.RGBA32,true));
                tile.wrapMode=TextureWrapMode.Clamp;
                tile.SetPixels32(pixels);
                tile.Apply(true,true);
                tideActors[order[i],1]=Own(Sprite.Create(tile,R(0,0,w,h),V(.5f,0),100,0,SpriteMeshType.FullRect));
            }
        }
        void SetupTides()
        {
            var maps=new[]{"tideCourt","tideGarden","tideFoundry","tideTerminal"};
            for(int i=0;i<maps.Length;i++)
            {
                var tex=LoadInk(maps[i]);
                arenas[i+1]=Own(Sprite.Create(tex,R(0,0,tex.width,tex.height),V(.5f,.5f),100,0,SpriteMeshType.FullRect));
            }
            burstSheet=LoadInk("tideBursts");
            skills[0]=LoadInk("tideCards");
            skills[1]=LoadInk("tideBloomCards");
            skills[2]=LoadInk("tideSteelCards");
            skills[3]=LoadInk("cards");
            var dawn=LoadInk("tideVanguard");
            SetUnitArt(0,dawn,27,506,105,381);
            SetUnitArt(1,dawn,634,1100,692,397);
            SetUnitArt(2,dawn,1230,1714,1270,403);
            var attacks=LoadInk("tideDawn");
            tideActors[0,1]=Section(attacks,1774,887,0,79,578,866);
            tideActors[1,1]=Section(attacks,1774,887,612,11,1186,866);
            tideActors[2,1]=Section(attacks,1774,887,1211,3,1774,865);
            var bloomSheet=LoadInk("tideBloom");
            SetUnitArt(4,bloomSheet,41,530,106,373);
            SetUnitArt(5,bloomSheet,555,1152,670,393);
            SetUnitArt(9,bloomSheet,1206,1774,1298,419);
            var steel=LoadInk("tideSteel");
            SetUnitArt(8,steel,10,604,107,431);
            SetUnitArt(10,steel,648,1150,694,382);
            SetUnitArt(11,steel,1161,1735,1229,422);
            StrikeSheet("tideBloomStrike",new[]{4,5,9},new[,]
            {
                {0,598,1262},{257,598,1262},{324,570,1262},{393,518,1262},
                {422,518,1259},{434,518,1232},{495,518,1184},{862,490,1184}
            });
            StrikeSheet("tideSteelStrike",new[]{8,10,11},new[,]
            {
                {0,660,1180},{222,648,1180},{345,540,1180},
                {363,535,1164},{395,523,1070},{835,495,1049}
            });
            SetHeroArt(3,"tideConductor","tideSolo",new[,]{{85,41,479,878},{539,89,1215,872},{1285,0,1749,878}});
            SetHeroArt(6,"tideCipher","tideHack",new[,]{{68,0,512,886},{601,0,1226,885},{1250,0,1748,885}});
            SetHeroArt(7,"tideGunner","tideAim",new[,]{{58,5,503,887},{603,75,1148,883},{1166,0,1743,885}});
            var whale=LoadInk("tideGuardian");
            monsters[1]=Section(whale,1536,1024,6,181,743,920);
            tideFury=Section(whale,1536,1024,755,66,1535,971);
            var objects=LoadInk("tideRelics");
            adds[1]=Section(objects,2172,724,68,9,650,709);
            pearl=Section(objects,2172,724,747,25,1402,698);
            drone=Section(objects,2172,724,1471,8,2155,621);
        }
        void DressActor(int i,Action a)
        {
            if(i==Boss && b.stage==1)
            {
                bool late=b.phase==2;
                figures[i].sprite=late?tideFury:monsters[1];
                height[i]=late?231:215;
                return;
            }
            if(i>=Boss) return;
            int hero=b.team[i];
            int type=TideId(hero);
            int pose=0;
            if(a!=null && a.owner==i && a.Wind>.16f && a.Tail<.67f)
            {
                if(a.move==Move.Final) pose=a.Wind<.73f?2:1;
                if(a.plan!=null)
                {
                    bool setup=!a.plan.card.Attacks || a.skill==10 || a.plan.redirect!=null ||
                               a.plan.card.mark || a.plan.card.variation==Cadenza.Freeze;
                    pose=setup || a.Wind<.39f && a.skill!=0 ? 2 : 1;
                }
            }
            if(Linking) pose=LinkPose(a,hero);
            if(type<0 && pose==2) pose=1;
            figures[i].sprite=tideActors[hero,pose];
            height[i]=type==0 ? (pose==1?160:167) : type==2 && pose==1?155:171;
        }
        void CardArt(Card c,Rect r)
        {
            Champion hero=b.Hero(c.owner);
            float dx=1f/3f,dy=1f/3f;
            Crop(skills[hero.sheet],r,c.id%3*dx+.002f,hero.tile*dy+.009f,dx-.004f,dy-.018f,Color.white);
        }
        void DrawVariation()
        {
            int index=FocusCard;
            if(finalPick>=0 || swapping || Busy) return;
            bool picked=pick>=0;
            var other=b.InSlot(index,!vary);
            if(index<0)
            {
                if(b.energy>0 && b.hand.Count>0)
                {
                    var r=R(1283,485,269,34);
                    Soft(r,A(Night,.89f),12);
                    Label(r.center.x,r.center.y,b.varied?"本轮变奏已使用":"选牌后按 F 变奏   ·   每轮一次",17,b.varied?Muted:Gold,true);
                }
                return;
            }
            if(other==null) return;
            Rect rect=VariationBox;
            bool hot=picked && Over(rect);
            string reason=b.VariationLock(index);
            Color edge=reason!=null ? Muted : vary?Ice:Gold;
            Box(Pad(rect,2),A(Night,.93f));
            Box(rect,A(hot ? Bases[other.owner] : Ink,.96f));
            Tex(fadeSide,rect,A(edge,hot?.22f:.1f));
            Stroke(rect,A(edge,hot?1:.66f),hot?2:1);
            Box(R(rect.x+11,rect.y+13,30,27),edge);
            Text(R(rect.x+11,rect.y+13,30,27),"F",18,Night,TextAnchor.MiddleCenter,true,false);
            string heading=(vary?"还原":"变奏")+"   "+other.name;
            Left(rect.x+54,rect.y+25,heading,20,edge,true);
            string brief=reason??other.brief;
            if(!picked && reason==null) brief="选牌后切换   ·   每轮一次";
            Label(rect.center.x,rect.y+58,brief,16,reason==null?White:Muted);
        }
        void PearlHud()
        {
            if(b.stage!=1) return;
            float y=b.turretCharges>0 ? 147:104;
            if(b.pearls>0)
            {
                Rect chip=R(30,y,232,43);
                Soft(chip,A(Night,.94f),13);
                Stamp(pearl,R(chip.x+7,y+2,39,39),Color.white);
                string label=preview!=null && preview.pearlGuard>0 ? "全队盾 +16":
                    preview!=null && preview.pearlHit>0?"伤害削韧 +18":"击鲸或护队";
                Left(79,y+21,"×"+b.pearls+"   "+label,16,Gold,true);
                if(Over(chip) && pick<0) Ribbon("命中鲸消耗一珠，伤害和削韧各 +18    /    非攻击牌消耗一珠，全队盾 +16",497,Gold);
            }
            if(b.Forecast(preview).ripples!=0)
            {
                float yy=b.expert?273:232;
                Soft(R(1291,yy,278,34),A(Night,.89f));
                Label(1430,yy+17,"击破水铃可消除对应余波",17,Gold,true);
            }
        }
    }
}
