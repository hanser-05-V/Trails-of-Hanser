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
        enum Page { Title, Fight, Rhythm, Finish }
        enum Overlay { None, Pause, Help, Restart }
        enum Move { Skill, Final, Clock, Echo }

        static readonly string[] FinalNames = { "天隙流光", "朱羽焚天", "星海回响" };
        static readonly string[] FinalHelp = { "首领受到 80 伤害", "全敌受到 54 伤害", "全队回复 36 并获得 24 护盾" };
        static readonly string[] KeyNames = { "Q", "W", "E" };
        static readonly KeyCode[] UltKeys = { KeyCode.Q, KeyCode.W, KeyCode.E };
        static readonly int[] Stagger = { 14, 22, 0, 10, 20, 20, 10, 0, 0 };
        static readonly int[] Power = { 20, 25, 28, 16, 24, 32, 9, 30, 16 };
        static readonly string[] ShortHelp =
        {
            "直线穿越 · 沿途 20", "突进横扫 · 扇形 25", "后撤 · 自身 28 盾",
            "侧移 · 16 伤害 + 标记", "大范围 · 24 伤害", "32 伤害 · 引爆 +24",
            "聚敌 · 全敌 9 伤害", "单体 · 回复 30 生命", "全队 · 16 护盾"
        };

        struct State
        {
            public int hp, shield;
            public Vector2 p;
            public State(Unit u) { hp = u.hp; shield = u.shield; p = Pos(u); }
        }
        sealed class Action
        {
            public Move move;
            public int owner, skill, hand, target;
            public float time, length, strike;
            public bool struck, broke;
            public Vector2 land;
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
        int seed = 19, casts, finals, breaks, hits, avoided, pick = -1, aim = -1;
        int finalPick = -1, hover = -1, pointed = -1, pressed = -1, hotHero = -1;
        bool dragging, isFast, muted, lowMotion;
        bool freeAim;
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
        int FocusCard => finalPick>=0 ? -1 : pick >= 0 ? pick : hover;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (SceneManager.GetActiveScene().path != ScenePath || FindObjectOfType<EclipseTrial>() != null) return;
            new GameObject("蚀月钟庭 · Boss Trial").AddComponent<EclipseTrial>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            var blockout = GameObject.Find("StageBlockout");
            if (blockout != null) blockout.SetActive(false);
            b = new BattleModel(seed);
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
        void StartFight()
        {
            b = new BattleModel(seed);
            seed += 31;
            casts = finals = breaks = hits = avoided = sounded = 0;
            roundTime = 0;
            for (int n = 0; n < 3; n++) beats[n] = 0;
            SetPage(Page.Fight);
            SnapBars();
            PlaySound(Cue.Open);
        }
        void ClearSelection()
        {
            finalPick = pick = hover = pressed = aim = pointed = hotHero = -1;
            dragging = false; freeAim = false; preview = null;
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
            for (int i = 0; i < 6; i++) a.before[i] = new State(b.units[i]);
            for (int i = 0; i < 3; i++) a.atRisk[i] = b.Threatened(i);
            switch (kind)
            {
                case Move.Skill:
                    a.skill = b.hand[slot];
                    a.name = b.cards[a.skill].name;
                    a.plan = ResolvePlan(slot);
                    if (a.plan == null || !a.plan.useful) return;
                    a.land = V(a.plan.x, a.plan.z);
                    a.strike = a.skill == 4 || a.skill == 6 ? .88f : .7f;
                    a.length = a.strike + .68f;
                    PlaySound(owner == 1 ? Cue.Draw : owner == 0 ? Cue.Swish : Cue.Spark);
                    break;
                case Move.Final:
                    a.name = FinalNames[owner];
                    a.strike = 1.55f; a.length = 2.45f;
                    PlaySound(Cue.Open);
                    break;
                case Move.Clock:
                    var plan = b.intent;
                    a.warning = new Intent { kind = plan.kind, target = plan.target,
                        name = plan.name, description = plan.description, damage = plan.damage,
                        x = plan.x, z = plan.z, radius = plan.radius };
                    a.name = plan.name;
                    a.strike = plan.kind == 4 ? .36f : .85f;
                    a.length = a.strike + .74f;
                    PlaySound(plan.kind == 4 ? Cue.Tick : Cue.Bell);
                    break;
                default:
                    a.name = hits == 0 ? "余音消散" : "逆奏回响";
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
            if (!a.struck && a.time >= a.strike)
            {
                a.struck = true;
                int previous = b.poise;
                switch (a.move)
                {
                    case Move.Skill: b.Play(a.plan); casts++; break;
                    case Move.Final: b.Ultimate(a.owner); finals++; break;
                    case Move.Clock:
                        if (a.warning.kind == 1 && !a.atRisk[0] && !a.atRisk[1] && !a.atRisk[2]) avoided++;
                        b.EndTurn();
                        break;
                    case Move.Echo: b.ResolveInterlude(hits); break;
                }
                a.broke = previous > 0 && b.poise == 0;
                if (a.broke) breaks++;
                bool soft = a.skill >= 7 || a.skill == 2 || (a.move == Move.Final && a.owner == 2);
                if (a.broke || b.won) PlaySound(Cue.Break);
                else if (a.move == Move.Clock && a.warning.kind >= 3) PlaySound(Cue.Spark);
                else PlaySound(soft ? Cue.Shield : a.move == Move.Skill ? Cue.Hit : Cue.Crash);
            }
            if (a.time < a.length) return;
            act = null;
            if (Finished)
            {
                SetPage(Page.Finish);
                PlaySound(b.won ? Cue.Open : Cue.Bell);
                return;
            }
            if (b.interlude) { SetPage(Page.Rhythm); PlaySound(Cue.Bell); return; }
            if (a.move == Move.Clock) roundTime = 0;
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
            if (Busy || !b.CanPlay(index, target)) return;
            aim = target;
            var plan = ResolvePlan(index);
            if (plan == null || !plan.useful)
            {
                Message("范围内没有敌人，调整方向或右键取消");
                PlaySound(Cue.Tick);
                return;
            }
            Begin(Move.Skill, b.cards[b.hand[index]].owner, index, target);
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
