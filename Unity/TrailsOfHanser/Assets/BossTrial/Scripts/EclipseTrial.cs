using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hanser.Battle
{
    // 仅在原战斗入口进入运行时接管，退出播放后仍保留原来的白盒场景。
    public sealed partial class EclipseTrial : MonoBehaviour
    {
        const int Boss = 3;
        const float W = 1600, H = 900;
        const string ScenePath = "Assets/Scenes/BattlePrototype.unity";
        enum Page { Title, Lobby, Fight, Rhythm, Finish, Reward }
        enum Overlay { None, Pause, Help, Restart, Piles }
        enum Move { Skill, Final, Clock, Echo, Link }

        string FinalName(int i) => b.Hero(i).final.name;
        string FinalHelp(int i) => b.Hero(i).final.description;
        static readonly string[] KeyNames = { "Q", "W", "E" };
        static readonly KeyCode[] UltKeys = { KeyCode.Q, KeyCode.W, KeyCode.E };
        Journey run;
        int chosen=1, teamSlot, reward=-1;
        int[] party=(int[])Roster.Stages[1].recommended.Clone();
        bool marathon, hard, swapping, personalTeam;
        bool Camp => page==Page.Title || page==Page.Lobby;
        bool RouteContinues => run!=null && !run.Last && b.won;
        int exchanged;

        struct State
        {
            public int hp, shield;
            public Vector2 p;
            public State(Unit u) { hp = u.hp; shield = u.shield; p = Pos(u); }
        }
        sealed class Action
        {
            public Move move;
            public int owner, skill, hand, target, extra;
            public float time, length, strike;
            public bool struck, broke, still;
            public int linkCue;
            public Vector2 land, cannon;
            public Intent warning;
            public SkillPlan plan;
            public State[] before = new State[6];
            public bool[] atRisk = new bool[3];
            public string name;
            public float Progress => Mathf.Clamp01(time / length);
            public float Wind => Mathf.Clamp01(time / strike);
            public float Tail => Mathf.Clamp01((time - strike) / (length - strike));
        }

        Page page;
        Overlay panel, beneathHelp;
        BattleModel b;
        Action act;
        float clock, pageTime, roundTime, toastTime, speed = 1;
        string toast;
        int seed, casts, finals, breaks, hits, avoided, pick = -1, aim = -1;
        int finalPick = -1, hover = -1, pointed = -1, pressed = -1, hotHero = -1;
        bool dragging, isFast, muted, lowMotion;
        bool freeAim, vary;
        Vector2 crosshair;
        SkillPlan preview;
        Vector2 mouse, pressPoint, lastPointer;
        int sounded;
        readonly int[] beats = new int[3];
        const float FirstBeat = 2.65f, Interval = 1.42f, Window = .26f;
        static float BeatAt(int i) => FirstBeat + Interval * i;
        static Vector2 Pos(Unit u) => new Vector2(u.x, u.z);
        bool Busy => act != null || panel != Overlay.None || page != Page.Fight;
        bool Finished => b.won || b.lost;
        int FocusCard => linkPick || finalPick>=0 ? -1 : pick >= 0 ? pick : hover;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (SceneManager.GetActiveScene().path != ScenePath || FindObjectOfType<EclipseTrial>() != null) return;
            new GameObject("憨之轨迹 · Boss Trial").AddComponent<EclipseTrial>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            seed=System.Environment.TickCount & 0x3fffffff;
            var blockout = GameObject.Find("StageBlockout");
            if (blockout != null) blockout.SetActive(false);
            b=new BattleModel(seed,party,chosen,hard);
            SetupArt();
            SetupStage();
            SetupSound();
            SetPage(Page.Title);
            SetScreen();
            DrawStage();
            Debug.Log("[BossTrial] Ready | " + SceneManager.GetActiveScene().path);
            OnTrialReady();
        }

        // 验证代码不随正式玩家包发布。
        partial void OnTrialReady();
        partial void CheckFrame(ref bool handled);
        void SetPage(Page next)
        {
            page = next;
            panel = Overlay.None;
            pageTime = toastTime = 0;
            act = null;
            ClearSelection();
        }
        void NewRun(bool practice=false)
        {
            rehearsal=practice;
            run=new Journey(chosen,party,marathon,hard,seed);
            seed+=31;
            StartFight();
        }
        void ReturnHome()
        {
            rehearsal=false;
            run=null;
            SetPage(Page.Title);
            b=new BattleModel(seed,party,chosen,hard);
            DressStage();
        }
        void StartFight()
        {
            b=run.Begin();
            DressStage();
            exchanged=0;
            reward=-1;
            casts = finals = breaks = hits = avoided = sounded = 0;
            roundTime = 0;
            for (int n = 0; n < 3; n++) beats[n] = 0;
            SetPage(Page.Fight);
            SnapBars();
            if(rehearsal) { b.charge=100; DoLink(); }
            PlaySound(Cue.Open);
        }
        void ClearSelection()
        {
            linkPick=false;
            finalPick = pick = hover = pressed = aim = pointed = hotHero = -1;
            dragging = swapping = false; freeAim = vary = false; preview = null;
        }
        void Message(string text)
        {
            toastTime = 1.65f;
            toast = text;
        }
        void Update()
        {

            SetScreen();
            Vector3 mp = Input.mousePosition;
            mouse = (new Vector2(mp.x, Screen.height - mp.y) - offset) / scale;
            bool handled = false;
            CheckFrame(ref handled);
            if (!handled) ReadInput();
            if (panel == Overlay.None)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, .08f);
                speed = isFast && page == Page.Fight ? 1.65f : 1;
                clock += dt;
                pageTime += dt;
                toastTime -= dt;
                if (page == Page.Rhythm) UpdateRhythm();
                if (page == Page.Fight)
                {
                    roundTime += dt * speed;
                    if (act != null) TickMove(dt * speed);
                }
                UpdateBars(dt);
            }
            UpdateSound();
            DrawStage();
        }
        void OnApplicationFocus(bool focus)
        {
            if (!focus && page == Page.Rhythm && panel == Overlay.None)
                panel = Overlay.Pause;
            if (!focus) { dragging = false; pressed = -1; }
        }
        void OnDestroy()
        {
            DisposeArt();
            DisposeSound();
        }

        void Begin(Move kind, int owner, int slot, int target)
        {
            var a = new Action { move = kind, owner = owner, hand = slot, target = target,
                                 land = Pos(b.units[owner]), skill = -1 };
            a.cannon=V(b.turretX,b.turretZ);
            for (int i = 0; i < 6; i++) a.before[i] = new State(b.units[i]);
            for (int i = 0; i < 3; i++) a.atRisk[i] = b.Threatened(i);
            switch (kind)
            {
                case Move.Skill:
                    var card=CurrentCard(slot);
                    a.skill=card.shape;
                    a.name=card.name;
                    a.plan = ResolvePlan(slot);
                    if (a.plan == null || !a.plan.useful) return;
                    a.land = V(a.plan.x, a.plan.z);
                    a.strike = a.skill == 4 || a.skill == 6 || a.skill == 10 ? .88f : .7f;
                    if(a.plan.Varied) a.strike+=.12f;
                    a.length = a.strike + .68f;
                    int hero=b.team[owner];
                    PlaySound(hero==3 ? Cue.Swish : hero==6 ? Cue.Draw : hero==7 ? Cue.Spark :
                        owner==1 ? Cue.Draw : owner==0 ? Cue.Swish : Cue.Spark);
                    break;
                case Move.Link:
                    if(!b.CanLink) return;
                    a.name=LinkName;
                    a.still=lowMotion;
                    a.strike=a.still ? 1.48f : LinkHit;
                    a.length=a.strike+(a.still ? 1.12f : 2.4f);
                    PlaySound(Cue.Lock);
                    break;
                case Move.Final:
                    a.name=FinalName(owner);
                    a.strike = 1.55f; a.length = 2.45f;
                    PlaySound(Cue.Open);
                    break;
                case Move.Clock:
                    var plan = b.intent;
                    a.warning=plan.Copy();
                    a.extra=b.EncoreDamage;
                    a.name = plan.name;
                    a.strike = plan.kind == 4 ? .36f : .85f;
                    a.length = a.strike + .74f;
                    PlaySound(plan.kind == 4 ? Cue.Tick : Cue.Bell);
                    break;
                default:
                    a.name = hits == 0 ? "余音消散" : b.Stage.verse;
                    a.strike = .39f; a.length = 1.27f;
                    PlaySound(Cue.Spark);
                    break;
            }
            act = a;
            ClearSelection();
            toastTime = 0;
        }
        void TickMove(float dt)
        {
            var a = act;
            a.time += dt;
            if(a.move==Move.Link && !a.still) LinkSounds(a);
            if (!a.struck && a.time >= a.strike)
            {
                a.struck = true;
                int previous = b.poise;
                switch (a.move)
                {
                    case Move.Skill:
                        b.Play(a.plan);
                        casts++;
                        break;
                    case Move.Final: b.Ultimate(a.owner); finals++; break;
                    case Move.Link: if(b.CastLink()) finals++; break;
                    case Move.Clock:
                        if (a.warning.Area && a.extra==0 && !a.warning.blocked && !a.atRisk[0] && !a.atRisk[1] && !a.atRisk[2]) avoided++;
                        b.EndTurn();
                        break;
                    case Move.Echo: b.ResolveInterlude(hits); break;
                }
                a.broke = previous > 0 && b.poise == 0;
                if (a.broke) breaks++;
                bool soft=a.skill==7 || a.skill==8 || a.skill==2 ||
                    (a.move==Move.Final && b.Hero(a.owner).final.single+b.Hero(a.owner).final.area==0);
                if(a.move==Move.Link) PlaySound(Cue.Finale);
                else if (a.broke || b.won) PlaySound(Cue.Break);
                else if (a.move == Move.Clock && !a.warning.Attacks) PlaySound(Cue.Spark);
                else if(a.move==Move.Clock && b.stage==1) PlaySound(Cue.Surf);
                else if(!soft && (a.move==Move.Skill || a.move==Move.Final) && TideId(b.team[a.owner])>=0)
                    PlaySound(b.team[a.owner]==3?Cue.Surf:b.team[a.owner]==6?Cue.Glitch:Cue.Volley);
                else PlaySound(soft ? Cue.Shield : a.move == Move.Skill ? Cue.Hit : Cue.Crash);
            }
            if (a.time < a.length) return;
            act = null;
            if (Finished)
            {
                if(b.won && !run.Chain && !rehearsal)
                {
                    int difficulty=b.expert?1:0;
                    int score=records[difficulty,b.stage];
                    if(score==0 || b.round<score) records[difficulty,b.stage]=b.round;
                }
                SetPage(Page.Finish);
                PlaySound(b.won ? Cue.Open : Cue.Bell);
                return;
            }
            if (b.interlude) { SetPage(Page.Rhythm); PlaySound(Cue.Bell); return; }
            if (a.move == Move.Clock) roundTime = 0;
            if(a.move==Move.Skill && a.plan.relay && a.broke) Message("三人接力    ·    行动点 +1");
        }

        void UpdateRhythm()
        {
            if(sounded<3 && pageTime>=BeatAt(sounded))
            {
                PlaySound(Cue.Bell);
                sounded++;
            }
            for (int i = 0; i < 3; i++)
                if (beats[i] == 0 && pageTime > BeatAt(i) + Window) beats[i] = -1;
            if (pageTime < BeatAt(2) + .98f) return;
            SetPage(Page.Fight);
            Begin(Move.Echo, 2, -1, Boss);
        }
        void StrikeBeat()
        {
            for (int i = 0; i < 3; i++)
            {
                if (beats[i] != 0) continue;
                float d = pageTime - BeatAt(i);
                if (Mathf.Abs(d) <= Window)
                {
                    beats[i] = 1; hits++;
                    PlaySound(Cue.Shield);
                }
                else if (d >= -.64f && d < -Window)
                {
                    beats[i] = -1;
                    PlaySound(Cue.Tick);
                }
                return;
            }
        }
        void PlayCard(int index, int target)
        {
            if (Busy || swapping || !b.CanPlay(index, target, vary && pick==index)) return;
            aim = target;
            var plan = ResolvePlan(index);
            if (plan == null || !plan.useful)
            {
                Message("范围内没有敌人，调整方向或右键取消");
                PlaySound(Cue.Tick);
                return;
            }
            Begin(Move.Skill, CurrentCard(index).owner, index, target);
        }
        void DoFinal(int owner)
        {
            if (Busy) return;
            if (!b.CanUltimate(owner))
            {
                Message(b.units[owner].Alive ? "共鸣蓄满后可选择一人施放终结技" : "这名队员已倒下");
                return;
            }
            if(finalPick!=owner)
            {
                ClearSelection();
                finalPick=owner;
                PlaySound(Cue.Pick);
                return;
            }
            Begin(Move.Final, owner, -1, Boss);
        }
        void EndRound()
        {
            if (!Busy) Begin(Move.Clock, Boss, -1, -1);
        }
    }
}
