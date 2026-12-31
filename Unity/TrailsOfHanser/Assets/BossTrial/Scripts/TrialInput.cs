using UnityEngine;

namespace Hanser.Battle
{
    public sealed partial class EclipseTrial
    {
        static readonly Rect StartBox=R(78,527,278,72), GuideBox=R(1161,29,169,47);
        static readonly Rect VariationBox=R(1326,417,242,82);
        static readonly Rect PileBox=R(1279,570,277,38);
        static readonly Rect ExchangeBox=R(1276,715,281,56);
        static readonly Rect PaceBox=R(1256,29,84,47), SoundBox=R(1350,29,102,47),
            HelpBox=R(1462,29,52,47), PauseBox=R(1524,29,52,47);
        static readonly Rect EndBox=R(1276,793,281,76), ApplyBox=R(1276,714,281,60);
        static readonly Rect RetryBox=R(510,666,278,69), HomeBox=R(812,666,278,69);
        static readonly Rect BackBox=R(660,729,280,64);
        static Rect MenuBox(int i)=>R(607,284+i*73,386,55);
        static Rect RowBox(int i)=>R(29+i*114,719,103,158);
        float FanAngle(int i) => FocusCard==i ? 0 : (i-(b.hand.Count-1)*.5f)*2.85f;
        Rect CardBox(int i,bool raised=true)
        {
            float n=i-(b.hand.Count-1)*.5f;
            float x=799+n*149;
            if (raised && i==FocusCard && !Busy) return R(x-101,pick==i?620:607,202,266);
            float y=666+2.55f*n*n+(pick>=0?6:0);
            return R(x-81,y,162,202);
        }
        int CardAt(Vector2 p)
        {
            int top=FocusCard;
            if(top>=0 && top<b.hand.Count && CardBox(top).Contains(p)) return top;
            int candidate=-1;
            float distance=float.MaxValue;
            for(int i=0;i<b.hand.Count;i++)
            {
                Rect r=CardBox(i,false);
                if(!Pad(r,4).Contains(p)) continue;
                float d=Mathf.Abs(r.center.x-p.x);
                if(d<distance) { distance=d; candidate=i; }
            }
            return candidate;
        }
        bool OnGround(Vector2 p) => p.y>101 && p.y<656 && p.x>40 && p.x<1560 &&
            !R(1249,0,351,191).Contains(p) && CardAt(p)<0 && !OverVariation(p);
        Card CurrentCard(int index) => b.InSlot(index,vary && index==pick);
        bool OverVariation(Vector2 p) => pick>=0 && b.InSlot(pick,true)!=null && VariationBox.Contains(p);
        void ToggleVariation()
        {
            if(Busy || swapping) return;
            if(pick<0 && hover>=0) Pick(hover,false);
            if(pick<0) { Message("先选择一张可变奏的牌"); return; }
            string reason=b.VariationLock(pick);
            if(!vary && reason!=null)
            {
                Message(reason);
                PlaySound(Cue.Tick);
                return;
            }
            Card before=CurrentCard(pick);
            vary=!vary;
            Card next=CurrentCard(pick);
            if(before.target!=next.target || !b.CanPlay(pick,aim,vary))
            {
                aim=DefaultTarget(pick);
                freeAim=false;
            }
            else if(!SkillPlan.GroundSkill(next.shape)) freeAim=false;
            toastTime=0;
            PlaySound(vary?Cue.Open:Cue.Pick);
        }
        Vector2 AimAt(Vector2 p)
        {
            Ray ray=cam.ViewportPointToRay(new Vector3(p.x/W,1-p.y/H,0));
            float d=-ray.origin.y/ray.direction.y;
            var hit=ray.GetPoint(d);
            return V(Mathf.Clamp(hit.x/.875f,-5.87f,5.87f),Mathf.Clamp(hit.z/.875f,-2.85f,2.85f));
        }
        SkillPlan ResolvePlan(int slot)
        {
            return swapping?null:b.Plan(slot,PickTarget(slot),slot==pick && freeAim,crosshair.x,crosshair.y,vary && pick==slot);
        }
        void AimFromPointer(Vector2 p)
        {
            if(pick<0 || Busy || OverVariation(p)) return;
            var card=CurrentCard(pick);
            int candidate=UnitAt(p,card.target);
            if(card.target!=0 && candidate>=0 && b.CanPlay(pick,candidate,vary))
            {
                aim=candidate;
                freeAim=false;
            }
            else if(SkillPlan.GroundSkill(card.shape) && OnGround(p))
            {
                freeAim=true;
                crosshair=candidate>=0 && card.shape==6 ? Pos(b.units[candidate]) : AimAt(p);
            }
        }
        int UnitAt(Vector2 p, int side)
        {
            int best=-1;
            float distance=float.PositiveInfinity;
            for (int i=0;i<6;i++)
            {
                if (!b.units[i].Alive || (side==1 && i<Boss) || (side==2 && i>=Boss)) continue;
                if (i<Boss && RowBox(i).Contains(p)) return i;
                Rect hit=Pad(bounds[i],i>Boss?9:i==Boss?-19:3);
                if (!hit.Contains(p) && !Mid(feet[i].x,feet[i].y,105,50).Contains(p)) continue;
                float score = ((p-centers[i])/hit.height).sqrMagnitude;
                if (i==Boss) score+=.09f;
                if (score<distance) { best=i; distance=score; }
            }
            if(side==1 && R(421,10,756,88).Contains(p)) return Boss;
            return best;
        }
        int DefaultTarget(int index)
        {
            Card c=CurrentCard(index);
            if(c.target==0) return -1;
            if(c.target==1) return Boss;
            int best=-1,missing=-1;
            for(int i=0;i<Boss;i++)
            {
                Unit u=b.units[i];
                if(u.Alive && u.maxHp-u.hp>missing) { best=i; missing=u.maxHp-u.hp; }
            }
            return best;
        }
        int PickTarget(int index)
        {
            if(pick==index && (aim==-1 || b.CanPlay(index,aim,vary))) return aim;
            return DefaultTarget(index);
        }
        void Pick(int index,bool confirm)
        {
            if (Busy || index<0 || index>=b.hand.Count) return;
            if(swapping) { SwapCard(index); return; }
            if(pick==index && confirm) { PlayCard(index,aim); return; }
            int target=DefaultTarget(index);
            if(!b.CanPlay(index,target))
            {
                Message("行动点不足，试试低费牌或结束回合");
                PlaySound(Cue.Tick);
                return;
            }
            pick=index; aim=target; freeAim=vary=false; finalPick=-1;
            toastTime=0;
            PlaySound(Cue.Pick);
        }
        void Cycle()
        {
            if(pick<0 || aim<0) return;
            for(int i=1;i<=6;i++)
            {
                int next=(aim+i)%6;
                if(b.CanPlay(pick,next,vary)) { aim=next; freeAim=false; PlaySound(Cue.Pick); return; }
            }
        }
        void Help()
        {
            beneathHelp=panel;
            panel=Overlay.Help;
            ClearSelection();
            PlaySound(Cue.Pick);
        }
        void Back()
        {
            if(panel==Overlay.Help) panel=beneathHelp;
            else if(panel==Overlay.Restart) panel=Overlay.Pause;
            else if(panel==Overlay.Pause || panel==Overlay.Piles) panel=Overlay.None;
            else if(linkPick || pick>=0 || finalPick>=0 || swapping) ClearSelection();
            else if(page==Page.Fight || page==Page.Rhythm) panel=Overlay.Pause;
            else if(page==Page.Finish) ReturnHome();
            else if(page==Page.Reward) SetPage(Page.Finish);
            else if(page==Page.Lobby) SetPage(Page.Title);
        }
        void ToggleAudio() { muted=!muted; if(!muted) PlaySound(Cue.Pick); }
        static bool Key(KeyCode key)=>Input.GetKeyDown(key);
        static bool EnterKey()=>Key(KeyCode.Return)||Key(KeyCode.KeypadEnter);
        void ReadInput()
        {
            if(Key(KeyCode.Escape) || Input.GetMouseButtonDown(1)) { Back(); return; }
            if(Key(KeyCode.M)) ToggleAudio();
            if(Key(KeyCode.F1))
            {
                if(panel==Overlay.Help) Back(); else Help();
                return;
            }
            if(panel==Overlay.None && Linking)
            {
                if(Key(KeyCode.Space) || Input.GetMouseButtonDown(0) && Over(SkipLinkBox)) SkipLink();
                else if(Input.GetMouseButtonDown(0) && Over(PauseBox)) panel=Overlay.Pause;
                return;
            }
            if(panel==Overlay.None && page==Page.Fight && !Busy && !dragging && Key(KeyCode.L))
            { DoLink(); return; }
            if(panel==Overlay.None && linkPick && !Busy)
            {
                if(Key(KeyCode.Space) || EnterKey()) DoLink();
                else if(Input.GetMouseButtonDown(0)) PointerDown(mouse);
                else for(int i=0;i<3;i++) if(Key(UltKeys[i])) { DoFinal(i); return; }
                return;
            }
            if(Key(KeyCode.F) && (panel==Overlay.Piles || page==Page.Lobby && panel==Overlay.None))
            { ToggleInspect(); return; }
            if(Key(KeyCode.D))
            {
                if(panel==Overlay.Piles) Back();
                else if(!Busy && !dragging) OpenPiles();
                return;
            }
            if(EnterKey()) { Confirm(); return; }
            if(panel==Overlay.None && page==Page.Title)
            {
                for(int i=0;i<monsters.Length;i++) if(Key(KeyCode.Alpha1+i)) { StageSelect(i); return; }
                if(Key(KeyCode.LeftArrow)) StageSelect(chosen-1);
                if(Key(KeyCode.RightArrow)) StageSelect(chosen+1);
                if(Key(KeyCode.L) && OfferPractice) { PracticeLink(); return; }
                if(Key(KeyCode.T)) { OpenSquad(0); return; }
                if(Key(KeyCode.C)) { marathon=true; NewRun(); return; }
            }
            if(panel==Overlay.None && page==Page.Reward)
                for(int i=0;i<3;i++) if(Key(KeyCode.Alpha1+i)) { reward=i; PlaySound(Cue.Pick); return; }
            if(Input.GetMouseButtonDown(0)) PointerDown(mouse);
            if(panel!=Overlay.None || page!=Page.Fight || act!=null)
            {
                if(panel==Overlay.None && page==Page.Rhythm && Key(KeyCode.Space)) StrikeBeat();
                return;
            }
            PointerMove(mouse);
            if(Input.GetMouseButtonUp(0)) PointerUp(mouse);
            if(Busy) return;
            if(Key(KeyCode.F)) { ToggleVariation(); return; }
            if(Key(KeyCode.R)) { StartSwap(); return; }
            if(Key(KeyCode.Tab)) Cycle();
            for(int i=0;i<b.hand.Count;i++) if(Key(KeyCode.Alpha1+i)) { Pick(i,true); return; }
            for(int i=0;i<3;i++) if(Key(UltKeys[i])) { DoFinal(i); return; }
            if(Key(KeyCode.Space))
            {
                if(swapping) { ClearSelection(); return; }
                if(finalPick>=0) DoFinal(finalPick);
                else if(pick>=0) PlayCard(pick,aim);
                else EndRound();
            }
        }
        void Confirm()
        {
            if(panel==Overlay.Help || panel==Overlay.Piles) { Back(); return; }
            if(panel==Overlay.Restart) { StartFight(); return; }
            if(panel==Overlay.Pause) { Back(); return; }
            if(page==Page.Title) { marathon=false; NewRun(); }
            else if(page==Page.Lobby) SetPage(Page.Title);
            else if(page==Page.Finish) AfterBattle();
            else if(page==Page.Reward) TakePrize();
            else if(page==Page.Rhythm) StrikeBeat();
            else if(linkPick) DoLink();
            else if(finalPick>=0) DoFinal(finalPick);
            else if(pick>=0) PlayCard(pick,aim);
        }
        void AfterBattle()
        {
            if(RouteContinues) { SetPage(Page.Reward); PlaySound(Cue.Open); }
            else if(!b.won && run.Chain) StartFight();
            else NewRun(rehearsal);
        }
        void OpenPiles()
        {
            ClearSelection();
            inspectVariants=false;
            panel=Overlay.Piles;
            PlaySound(Cue.Pick);
        }
        void StartSwap()
        {
            if(Busy) return;
            if(swapping) { ClearSelection(); return; }
            if(b.switches<=0 || b.hand.Count==0) { Message("本轮没有可用的换牌机会"); return; }
            if(pick>=0) { SwapCard(pick); return; }
            ClearSelection();
            swapping=true;
            PlaySound(Cue.Pick);
        }
        void SwapCard(int index)
        {
            string old=b.cards[b.hand[index]].name;
            if(!b.Exchange(index)) return;
            exchanged++;
            ClearSelection();
            Message("换牌     "+old+"   →   "+b.cards[b.hand[index]].name);
            PlaySound(Cue.Open);
        }
        void PointerDown(Vector2 at)
        {
            mouse=at;
            if (!Canvas.Contains(at)) return;
            if(panel!=Overlay.None) { PanelClick(); return; }
            if(Camp) { LobbyClick(); return; }
            if(page==Page.Reward) { RewardClick(); return; }
            if(page==Page.Finish)
            {
                if(Over(RetryBox)) AfterBattle();
                else if(Over(HomeBox)) ReturnHome();
                return;
            }
            if(Over(PauseBox)) { ClearSelection(); panel=Overlay.Pause; return; }
            if(Linking) { if(Over(SkipLinkBox)) SkipLink(); return; }
            if(page==Page.Rhythm) { StrikeBeat(); return; }
            if(Over(SoundBox)) { ToggleAudio(); return; }
            if(Over(PaceBox)) { isFast=!isFast; return; }
            if(Over(HelpBox)) { Help(); return; }
            if(Busy) return;
            if(linkPick)
            {
                if(Over(LinkGo)) DoLink();
                else if(Over(LinkBack)) ClearSelection();
                return;
            }
            if(ShowLinkButton && Over(LinkBox)) { DoLink(); return; }
            if(OverVariation(at)) { ToggleVariation(); return; }
            if(Over(EndBox)) { EndRound(); return; }
            if(Over(PileBox) && pick<0 && finalPick<0) { OpenPiles(); return; }
            if(Over(ExchangeBox) && pick<0 && finalPick<0) { StartSwap(); return; }
            if(finalPick>=0 && (Over(ApplyBox) || OnGround(at))) { DoFinal(finalPick); return; }
            if(pick>=0 && Over(ApplyBox)) { PlayCard(pick,aim); return; }
            int card=CardAt(at);
            if(card>=0)
            {
                if(pick==card) { PlayCard(card,aim); return; }
                Pick(card,false);
                if(pick==card) { pressPoint=at; pressed=card; }
                return;
            }
            if(swapping) { ClearSelection(); return; }
            if(pick>=0)
            {
                var c=CurrentCard(pick);
                int unit=c.target==0 ? -1 : UnitAt(at,c.target);
                AimFromPointer(at);
                if(OnGround(at) && (c.target==0 || SkillPlan.GroundSkill(c.shape))) PlayCard(pick,aim);
                else if(unit>=0 && b.CanPlay(pick,unit,vary)) PlayCard(pick,unit);
                else ClearSelection();
                return;
            }
            for(int i=0;i<3;i++)
                if(Over(RowBox(i))) { DoFinal(i); return; }
        }
        void PointerMove(Vector2 at)
        {
            mouse=at;
            if(linkPick) return;
            int past=hover;
            hover=dragging ? -1 : CardAt(at);
            if(hover>=0 && past!=hover && pick<0) PlaySound(Cue.Tick);
            if(pressed>=0 && Vector2.Distance(at,pressPoint)>16) dragging=true;
            hotHero=-1;
            for(int i=0;i<3;i++) if(Over(RowBox(i))) hotHero=i;
            int side=pick<0?0:CurrentCard(pick).target;
            pointed=UnitAt(at,side);
            if(pick>=0 && (at-lastPointer).sqrMagnitude>.04f) AimFromPointer(at);
            lastPointer=at;
        }
        void PointerUp(Vector2 at)
        {
            if(dragging && pressed==pick && pick>=0 && !Busy)
            {
                Card c=CurrentCard(pick);
                AimFromPointer(at);
                if(OnGround(at) && (c.target==0 || SkillPlan.GroundSkill(c.shape))) PlayCard(pick,aim);
                else if(c.target!=0)
                {
                    int target=UnitAt(at,c.target);
                    if(target>=0 && !OverVariation(at)) PlayCard(pick,target);
                }
            }
            dragging=false; pressed=-1;
        }
        void PanelClick()
        {
            if(panel==Overlay.Piles && Over(PileModes)) { ToggleInspect(); return; }
            if(panel==Overlay.Help || panel==Overlay.Piles) { if(Over(BackBox)) Back(); return; }
            if(panel==Overlay.Restart)
            {
                if(Over(MenuBox(2))) StartFight();
                else if(Over(MenuBox(3))) Back();
                return;
            }
            if(Over(MenuBox(0))) Back();
            else if(Over(MenuBox(1))) Help();
            else if(Over(MenuBox(2))) lowMotion=!lowMotion;
            else if(Over(MenuBox(3))) ToggleAudio();
            else if(Over(MenuBox(4))) panel=Overlay.Restart;
            else if(Over(MenuBox(5))) ReturnHome();
        }
    }
}
