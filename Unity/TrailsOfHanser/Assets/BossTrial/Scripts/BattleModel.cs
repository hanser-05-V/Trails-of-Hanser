using System;
using System.Collections.Generic;

namespace Hanser.Battle
{
    public class Unit
    {
        public int id, hp, maxHp, shield, mark;
        public string name;
        public float x, z;
        public bool Alive { get { return hp > 0; } }
    }

    public class Card
    {
        public int id, owner, cost, target;
        public string name, description;
    }

    public class Intent
    {
        public string name, description;
        public int kind, target = -1, damage;
        public float x, z, radius;
    }

    // 单场战斗。手牌中保存技能 ID，外部操作使用手牌下标。所有坐标为战场坐标。
    public partial class BattleModel
    {
        public Unit[] units;
        public List<int> hand = new List<int>(5);
        public Card[] cards;
        public Intent intent;
        public int round = 1, phase = 1, energy, maxEnergy = 4, charge;
        public int poise, maxPoise = 170, drawCount, discardCount;
        public bool won, lost, interlude;

        const int Boss = 3;
        const float Sweep = 3.82f, Rain = 2.62f;
        readonly Random random;
        readonly List<int> draw = new List<int>();
        readonly List<int> discard = new List<int>();
        int phaseStart, baseDamage, wedgeBonus;

        public BattleModel(int seed = 1)
        {
            random = new Random(seed);
            units = new[]
            {
                Fighter(0, "流光", 108, -1.18f, -0.73f),
                Fighter(1, "绯弦", 84, -3.58f, 1.52f),
                Fighter(2, "澜星", 90, 1.48f, -2.38f),
                Fighter(3, "失律司钟人", 500, 2.42f, 1.19f),
                Fighter(4, "时之楔", 34, -.65f, 2.51f),
                Fighter(5, "时之楔", 34, -4.52f, -1.33f)
            };
            cards = new[]
            {
                Skill(0, 1, 1, "穿光", "穿越目标，沿途敌人受到20伤害"),
                Skill(1, 2, 1, "弧月斩", "接近目标，扇形范围内造成25伤害"),
                Skill(2, 1, 0, "折影", "后撤，本回合自身获得28护盾"),
                Skill(3, 1, 1, "绯印", "侧移射击，16伤害并标记"),
                Skill(4, 2, 1, "流火雨", "箭雨覆盖大范围，造成24伤害"),
                Skill(5, 2, 1, "破晓", "32伤害，引爆标记再加24"),
                Skill(6, 1, 0, "引星", "牵引时之楔到指定位置，全敌9伤害"),
                Skill(7, 1, 2, "星愈", "恢复一名友方30生命"),
                Skill(8, 1, 0, "星幕", "全队获得16护盾，持续本回合")
            };
            energy = maxEnergy;
            poise = maxPoise;
            hand.AddRange(new[] { 6, 1, 0, 3, 5 });
            foreach (Card card in cards)
            {
                draw.Add(card.id);
                if (!hand.Contains(card.id)) draw.Add(card.id);
            }
            Shuffle();
            drawCount = draw.Count;
            PlanAttack();
        }

        static Unit Fighter(int id, string name, int hp, float x, float z)
        {
            return new Unit { id = id, name = name, hp = hp, maxHp = hp, x = x, z = z };
        }

        static Card Skill(int id, int cost, int target, string name, string text)
        {
            return new Card { id = id, owner = id / 3, cost = cost, target = target,
                              name = name, description = text };
        }

        bool Active { get { return !won && !lost && !interlude; } }

        bool ValidTarget(Card card, int id)
        {
            if (card.target == 0) return id == -1;
            return id >= 0 && id < units.Length && units[id].Alive &&
                   (card.target == 1 ? id >= Boss : id < Boss);
        }

        public bool CanPlay(int handIndex, int targetId)
        {
            if (!Active || handIndex < 0 || handIndex >= hand.Count) return false;
            Card card = cards[hand[handIndex]];
            return units[card.owner].Alive && energy >= card.cost && ValidTarget(card, targetId);
        }

        static float DistanceSq(float x, float z, Unit other)
        {
            float dx = x - other.x, dz = z - other.z;
            return dx * dx + dz * dz;
        }

        bool Free(int mover, float x, float z)
        {
            foreach (Unit u in units)
                if (u.id != mover && u.Alive && DistanceSq(x, z, u) < 1.6f)
                    return false;
            return true;
        }

        // 优先保留技能设定的落点。若被占用，沿周围的圆弧寻找空位，无需格子。
        void Landing(int mover, ref float x, ref float z, bool retreat = false)
        {
            float cx = x, cz = z;
            bool dodge = retreat && intent.kind == 1 && Threatened(mover);
            for (int i = 0; i <= 36; i++)
            {
                double angle = i * Math.PI / 6;
                float r = i == 0 ? 0 : 1.4f + (i - 1) / 12 * 0.8f;
                x = Math.Max(-5.87f, Math.Min(5.87f, cx + r * (float)Math.Cos(angle)));
                z = Math.Max(-2.85f, Math.Min(2.85f, cz + r * (float)Math.Sin(angle)));
                float dx = x - intent.x, dz = z - intent.z;
                if (dodge && dx * dx + dz * dz <= intent.radius * intent.radius) continue;
                if (Free(mover, x, z)) return;
            }
        }

        public void Preview(int handIndex, int targetId, out float x, out float z, out float radius)
        {
            var plan = Plan(handIndex, targetId);
            x = plan == null ? 0 : plan.x;
            z = plan == null ? 0 : plan.z;
            radius = plan == null ? 0 : plan.radius;
        }

        public void Play(int handIndex, int targetId)
        {
            Play(Plan(handIndex, targetId));
        }

        // 施放时复用瞄准时计算好的几何区域、命中名单和落点。
        public void Play(SkillPlan plan)
        {
            if (plan == null || !CanPlay(plan.slot, plan.target) || !plan.useful ||
                hand[plan.slot] != plan.skill) return;
            Card card = cards[plan.skill];
            Unit actor = units[card.owner];
            Unit target = plan.target < 0 ? null : units[plan.target];
            actor.x = plan.x;
            actor.z = plan.z;
            hand.RemoveAt(plan.slot);
            discard.Add(card.id);
            discardCount = discard.Count;
            energy -= card.cost;
            GainCharge(10 * card.cost);
            switch (card.id)
            {
                case 0: StrikeArea(plan, 20, 14); break;
                case 1: StrikeArea(plan, 25, 22); break;
                case 2: actor.shield += 28; break;
                case 3:
                    Hit(target, 16, 10);
                    if (target.Alive) target.mark = 1;
                    break;
                case 4: StrikeArea(plan, 24, 20); break;
                case 5:
                    bool marked = target.mark > 0;
                    target.mark = 0;
                    Hit(target, marked ? 56 : 32, marked ? 32 : 20);
                    break;
                case 6:
                    for (int i=4; i<=5; i++) if (units[i].Alive)
                    {
                        units[i].x=plan.wedgeX[i-4];
                        units[i].z=plan.wedgeZ[i-4];
                    }
                    StrikeArea(plan, 9, 10);
                    break;
                case 7: Heal(target, 30); break;
                case 8: Protect(0, 16); break;
            }
            CheckBoss();
        }

        void StrikeArea(SkillPlan plan, int damage, int stagger)
        {
            for (int i=Boss;i<units.Length;i++) if(plan.hit[i]) Hit(units[i],damage,stagger);
        }

        public bool CanUltimate(int owner)
        {
            return Active && charge >= 100 && owner >= 0 && owner < Boss && units[owner].Alive;
        }

        public void Ultimate(int owner)
        {
            if (!CanUltimate(owner)) return;
            charge = 0;
            switch (owner)
            {
                case 0: Hit(units[Boss], 80, 30); break;
                case 1: Area(null, 0, 54, 24); break;
                case 2: Protect(36, 24); break;
            }
            CheckBoss();
        }

        static void Heal(Unit target, int amount)
        {
            target.hp = Math.Min(target.maxHp, target.hp + amount);
        }

        void Protect(int heal, int shield)
        {
            for (int i = 0; i < Boss; i++)
            {
                if (!units[i].Alive) continue;
                Heal(units[i], heal);
                units[i].shield += shield;
            }
        }

        void GainCharge(int amount) { charge = Math.Min(100, charge + amount); }

        void Area(Unit center, float radius, int damage, int stagger)
        {
            for (int i = Boss; i < units.Length; i++)
                if (units[i].Alive && (center == null || DistanceSq(center.x, center.z, units[i]) <= radius * radius))
                    Hit(units[i], damage, stagger);
        }

        static void Damage(Unit target, int amount)
        {
            int absorbed = Math.Min(target.shield, amount);
            target.shield -= absorbed;
            target.hp = Math.Max(0, target.hp - (amount - absorbed));
            if (!target.Alive) target.mark = 0;
        }

        void Hit(Unit target, int damage, int stagger)
        {
            Damage(target, damage);
            if (target.id != Boss || poise == 0 || !target.Alive) return;
            poise = Math.Max(0, poise - stagger);
            if (poise == 0)
            {
                intent = new Intent { kind = 4, name = "失衡", description = "本轮停手，充能+20" };
                GainCharge(20);
            }
        }

        void CheckBoss()
        {
            Unit boss = units[Boss];
            won = !boss.Alive;
            if (won) return;
            UpdateWarning();
            if (phase == 1 && boss.hp * 2 <= boss.maxHp)
            {
                phase = 2;
                phaseStart = round + 1;
                interlude = true;
            }
        }

        // 转阶段保留本轮原有预警、手牌、能量和击破状态，下一轮开始新招式。
        public void ResolveInterlude(int hits)
        {
            if (!interlude) return;
            interlude = false;
            hits = Math.Max(0, Math.Min(3, hits));
            Damage(units[Boss], 12 * hits);
            Protect(0, 6 * hits);
            CheckBoss();
        }

        public bool Threatened(int unitId)
        {
            if (won || lost || unitId < 0 || unitId >= Boss || !units[unitId].Alive) return false;
            switch (intent.kind)
            {
                case 0: return intent.target == unitId;
                case 1: return DistanceSq(intent.x, intent.z, units[unitId]) <= intent.radius * intent.radius;
                case 2: return true;
                default: return false;
            }
        }

        public void EndTurn()
        {
            if (!Active) return;
            if (intent.kind == 3)
            {
                for (int i = 4; i < units.Length; i++)
                {
                    Unit wedge = units[i];
                    if (wedge.Alive) continue;
                    wedge.hp = wedge.maxHp;
                    wedge.mark = wedge.shield = 0;
                    wedge.x = i == 4 ? -.65f : -4.52f;
                    wedge.z = i == 4 ? 2.51f : -1.33f;
                    Landing(i, ref wedge.x, ref wedge.z);
                }
            }
            for (int i = 0; i < Boss; i++)
            {
                if (Threatened(i)) Damage(units[i], intent.damage);
                units[i].shield = 0;
            }
            lost = !units[0].Alive && !units[1].Alive && !units[2].Alive;
            if (lost) return;
            if (poise == 0) poise = maxPoise;
            round++;
            energy = maxEnergy;
            Deal();
            PlanAttack();
        }

        int Wedges { get { return (units[4].Alive ? 1 : 0) + (units[5].Alive ? 1 : 0); } }

        void PlanAttack()
        {
            bool late = phase == 2;
            int step = late ? (round - phaseStart) % 5 : (round - 1) % 5;
            int kind;
            if (late)
                kind = step == 0 && Wedges < 2 ? 3 : step == 2 ? 1 : step == 3 ? 0 : 2;
            else
                kind = step == 0 ? 1 : step == 1 ? 0 : step == 2 && Wedges < 2 ? 3 : 2;

            intent = new Intent { kind = kind };
            if (kind == 3)
            {
                intent.name = "逆时";
                intent.description = "复生时之楔，最多2只";
                return;
            }
            int focus = kind == 1 ? 0 : (round - 1) % Boss;
            while (!units[focus].Alive) focus = (focus + 1) % Boss;
            if (kind == 1)
            {
                intent.name = late ? "崩落钟摆" : "落钟";
                intent.x = units[focus].x;
                intent.z = units[focus].z;
                intent.radius = late ? 2.65f : 2.25f;
                baseDamage = late ? 58 : 38;
            }
            else if (kind == 0)
            {
                intent.name = late ? "终刻" : "追魂针";
                intent.target = focus;
                baseDamage = late ? 52 : 40;
            }
            else
            {
                intent.name = late ? "丧钟齐鸣" : "震音";
                baseDamage = late ? 41 : 25;
            }
            // 久战后逐步提高压力，时之楔的协击合并在预警内。
            baseDamage += Math.Max(0, round - 5) * 10;
            wedgeBonus = (late ? 10 : 8) / (kind == 2 ? 2 : 1);
            UpdateWarning();
        }

        void UpdateWarning()
        {
            if (intent.kind >= 3) return;
            if (intent.kind == 0)
            {
                intent.x = units[intent.target].x;
                intent.z = units[intent.target].z;
            }
            intent.damage = baseDamage + wedgeBonus * Wedges;
            string scope = intent.kind == 0 ? "锁定" + units[intent.target].name :
                           intent.kind == 1 ? "圈内" : "全队";
            intent.description = scope + intent.damage + "伤害" + (Wedges == 0 ? "" : "（含楔+" + wedgeBonus * Wedges + "）");
        }

        void Shuffle()
        {
            for (int i = draw.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                int saved = draw[i];
                draw[i] = draw[j];
                draw[j] = saved;
            }
        }

        bool Unavailable(int id) { return !units[cards[id].owner].Alive; }

        void Deal()
        {
            discard.AddRange(hand);
            hand.Clear();
            // 每人六张牌，阵亡后永久移除该角色的牌，单人存活时仍足够发满五张。
            draw.RemoveAll(Unavailable);
            discard.RemoveAll(Unavailable);
            while (hand.Count < 5)
            {
                if (draw.Count == 0)
                {
                    draw.AddRange(discard);
                    discard.Clear();
                    Shuffle();
                }
                // 牌堆里还有不同技能时优先抽取，剩余牌少时允许同名牌。
                int pick = draw.Count - 1;
                while (pick > 0 && hand.Contains(draw[pick])) pick--;
                hand.Add(draw[pick]);
                draw.RemoveAt(pick);
            }
            drawCount = draw.Count;
            discardCount = discard.Count;
        }
    }
}
