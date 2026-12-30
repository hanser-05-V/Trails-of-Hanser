using System;

namespace Hanser.Battle
{
    // 造型、战斗定位与数值只用于独立挑战，未写入剧情人物关系。
    public sealed class Champion
    {
        public readonly string name, role, guide;
        public readonly uint color;
        public readonly int hp, sheet, tile; // 技能图集编号、行号。列号由卡牌在本人牌组中的序号决定。
        public readonly Card[] deck;
        public readonly Finisher final;

        public Champion(string name, string role, string guide, uint color, int hp,
                        int sheet, int tile, Finisher final, params Card[] deck)
        {
            this.name=name; this.role=role; this.guide=guide; this.color=color;
            this.hp=hp; this.sheet=sheet; this.tile=tile; this.final=final; this.deck=deck;
        }
    }

    public sealed class Finisher
    {
        public string name, description;
        public int single, area, heal, shield, stun, weaken, explode;
        public bool mark, turret, revive;
    }

    public sealed class Encounter
    {
        public string name, arena, minion, gimmick, hint, verse;
        public int hp, armor, addHp;
        public uint color;
        public int[] recommended;
        public Encounter(string name, string arena, string minion, string gimmick, string hint,
                         string verse, int hp, int armor, int addHp, uint color, params int[] recommended)
        {
            this.name=name; this.arena=arena; this.minion=minion;
            this.gimmick=gimmick; this.hint=hint; this.verse=verse;
            this.hp=hp; this.armor=armor; this.addHp=addHp;
            this.color=color; this.recommended=recommended;
        }
    }

    public static partial class Roster
    {
        // 0 穿越，1 突进扇形，2 后撤，3 侧移射击，4 圆形，5 锁定，6 聚拢，
        // 7 单体回复，8 全体护盾，9 直线射击，10 部署支援。
        public static readonly string[] Shapes={"穿越","横扫","后撤","侧移","圆形","锁定","聚拢","治疗","全队","直线","部署"};
        static Card C(int shape,string name, int cost, int power, int stagger, string shortText, string description,
            int mark=0, int burst=0, int charge=0, int heal=0, int shield=0,
            int weaken=0, int self=0, int radius=0)
        {
            return new Card { shape=shape,name=name,cost=cost,power=power,stagger=stagger,
                target=shape==7 ? 2 : shape==2 || shape==6 || shape==8 ? 0 : 1,
                brief=shortText,description=description, mark=mark>0, burst=burst,
                charge=charge, partyHeal=heal, partyShield=shield, weaken=weaken,
                self=self,radius=radius*.1f };
        }
        static Finisher U(string name,string desc, int single=0,int area=0,int heal=0,
            int shield=0,int stun=0,int weaken=0,int explode=0,bool mark=false,bool turret=false,bool revive=false)
        {
            return new Finisher {name=name,description=desc,single=single,area=area,
                heal=heal,shield=shield,stun=stun,weaken=weaken,explode=explode,
                mark=mark,turret=turret,revive=revive};
        }
        public static readonly Champion[] Heroes =
        {
            new Champion("流光","游击剑士","突进横扫，穿越敌阵躲开红区。",0x6af3cf,108,3,0,
                U("天隙流光","首领 80 伤害 · 削韧 30",single:80,stun:30),
                C(0,"穿光",1,20,14,"穿越 · 沿途 20","沿途敌人受到 20 伤害"),
                C(1,"弧月斩",2,25,22,"扇形 · 25 伤害","自动接近，扇形内造成 25 伤害"),
                C(2,"折影",1,28,0,"后撤 · 自身 28 盾","后撤并给自己 28 护盾")),
            new Champion("绯弦","印记射手","先标记，再用破晓引爆。",0xff956b,84,3,1,
                U("朱羽焚天","全敌 54 伤害 · 削韧 24",area:54,stun:24),
                C(3,"绯印",1,16,10,"侧移 · 16 + 标记","侧移射击，16 伤害并标记",mark:1),
                C(4,"流火雨",2,24,20,"范围 · 24 伤害","箭雨覆盖大范围，造成 24 伤害"),
                C(5,"破晓",2,32,20,"32 · 引爆 +24","32 伤害，引爆标记再加 24",burst:24)),
            new Champion("澜星","控场星术师","聚拢随从，治疗和护盾保全队。",0xb6b5ff,90,3,2,
                U("星海回响","全队治疗 36 · 护盾 24",heal:36,shield:24),
                C(6,"引星",1,9,10,"聚敌 · 全敌 9","牵引随从到指定位置，全敌 9 伤害"),
                C(7,"星愈",1,30,0,"单体 · 回复 30","回复一名友方 30 生命"),
                C(8,"星幕",1,16,0,"全队 · 16 护盾","全队获得 16 护盾，持续本轮")),
            new Champion("公式憨","潮声指挥","踏浪避险。变奏可折返、聚敌或单体急救。",0x62daff,103,0,0,
                U("全场安可","全敌 45 · 全队 14 盾",area:45,shield:14,stun:25),
                C(0,"踏浪",1,19,13,"穿越 19 · 共鸣 +6","穿越沿途造成 19 伤害，额外获得 6 共鸣",charge:6),
                C(4,"蓝调浪花",2,25,19,"范围 25 · 群盾 8","范围 25 伤害，全队获得 8 护盾",shield:8,radius:25),
                C(8,"和弦",1,12,0,"群盾 12 · 共鸣 +10","全队 12 护盾，额外获得 10 共鸣",charge:10)),
            new Champion("侦探憨","线索追击","为队伍挂上标记，也能引爆队友的标记。",0xffcc79,95,1,0,
                U("真相揭晓","首领 70 · 引爆再加 38",single:70,stun:35,explode:38),
                C(5,"勘迹",1,18,12,"单体 18 · 标记","指出破绽，18 伤害并标记",mark:1),
                C(9,"封锁线",1,16,12,"直线 16 · 降攻 5","直线 16 伤害，首领本轮攻击降低 5",weaken:5),
                C(5,"最后证词",2,34,22,"34 · 引爆 +26","34 伤害，引爆标记再加 26",burst:26)),
            new Champion("花信憨","花间医师","聚拢随从，用花扇为多个目标附加标记。",0xffacc7,94,1,1,
                U("芳庭长明","全敌 28 · 群疗 28 · 群盾 20",area:28,heal:28,shield:20,stun:20),
                C(6,"拢花",1,9,9,"聚敌 9 · 群疗 4","牵引随从，全敌 9 伤害，全队回复 4",heal:4),
                C(1,"流芳扇",1,15,11,"扇形 15 · 标记","靠近后扇形 15 伤害，标记命中的敌人",mark:1,radius:34),
                C(7,"春信",1,24,0,"治疗 24 · 护盾 12","为一名队友回复 24 生命并加 12 护盾",self:12)),
            new Champion("银狼","弱点击破","标记后引爆。变奏可耗印封招、回收上张牌。",0xdd9aff,92,0,1,
                U("重写规则","首领 63 · 削韧 60 · 标记",single:63,stun:60,mark:true),
                C(5,"弱点改写",1,15,24,"单体 15 · 标记","标记并造成 15 伤害，削韧 24",mark:1),
                C(0,"像素断层",2,32,30,"穿越 32 · 引爆 +14","沿途 32 伤害，引爆标记再加 14",burst:14,radius:10),
                C(2,"暂停帧",1,12,0,"后撤 12 盾 · 降攻 12","后撤获得 12 盾，首领本轮攻击降低 12",weaken:12)),
            new Champion("迷城骇兔","浮游炮手","炮圈追击两次。变奏可引爆炮台或诱导红区。",0x65f2f5,89,0,2,
                U("兔群齐射","全敌 50 · 首领脚下部署炮台",area:50,stun:22,turret:true),
                C(3,"闪步连射",1,18,12,"侧移 18 · 共鸣 +5","侧移射击造成 18 伤害，额外 5 共鸣",charge:5),
                C(4,"定点轰炸",2,26,21,"范围 26 · 引爆 +12","范围 26 伤害，引爆标记再加 12",burst:12,radius:24),
                C(10,"浮游炮",1,10,10,"范围 10 · 追击两次","部署造成 10 伤害，圈内后续两次命中各加 9",radius:24)),
            new Champion("理之律者","重装构造","直线炮击削韧，用重构壁垒保护队伍。",0x83b6ff,106,2,0,
                U("天穹再造","首领 83 · 全队 14 盾",single:83,shield:14,stun:36),
                C(9,"构造炮",1,18,21,"直线 18 · 削韧 21","直线 18 伤害，削韧 21",radius:10),
                C(8,"重构壁垒",1,14,0,"群盾 14 · 自身 +12","全队 14 护盾，自身额外 12 护盾",self:12),
                C(4,"重装超载",2,31,26,"范围 31 · 共鸣 +6","范围 31 伤害，额外获得 6 共鸣",charge:6,radius:21)),
            new Champion("草莓憨","甜点支援","边进攻边全队回血。终结技能扶起一名倒下的队友。",0xff92b3,97,1,2,
                U("糖霜奇迹","扶起一人 · 群疗 32 · 群盾 18",heal:32,shield:18,revive:true),
                C(5,"莓心弹",1,18,11,"单体 18 · 群疗 5","单体 18 伤害，全队回复 5",heal:5),
                C(8,"奶油泡泡",1,17,0,"全队 17 盾 · 共鸣 +3","全队 17 护盾，额外获得 3 共鸣",charge:3),
                C(4,"甜星派对",2,22,20,"范围 22 · 群疗 12","范围 22 伤害，全队回复 12",heal:12)),
            new Champion("雪地狙击","霜冻狙手","沿直线减攻，给敌群挂标记后击穿要害。",0xafeeff,91,2,1,
                U("白夜长镜","首领 75 · 本轮降攻 24",single:75,stun:30,weaken:24),
                C(9,"霜线",1,16,15,"直线 16 · 降攻 6","直线 16 伤害，首领本轮攻击降低 6",weaken:6),
                C(4,"凝霜",1,13,9,"范围 13 · 标记","范围 13 伤害，标记命中的敌人",mark:1,radius:22),
                C(5,"寒夜",2,33,26,"33 · 引爆 +22","单体 33 伤害，引爆标记再加 22",burst:22)),
            new Champion("雨夜工匠","雷电前锋","跳入敌阵，用雷锤破韧或用避雷桩布置追击。",0xb4ed89,112,2,2,
                U("重工雷暴","全敌 59 · 削韧 38",area:59,stun:38),
                C(3,"跳闸",1,18,14,"侧移 18 · 共鸣 +7","侧移射击造成 18 伤害，额外 7 共鸣",charge:7),
                C(1,"雷锤",2,27,36,"扇形 27 · 削韧 36","突进扇形 27 伤害，削韧 36"),
                C(10,"避雷桩",1,8,9,"范围 8 · 追击两次","部署造成 8 伤害，自身 10 盾，圈内追击两次",self:10,radius:21))
        };

        public static readonly Encounter[] Stages =
        {
            new Encounter("失律司钟人","蚀月钟庭","时之楔","落钟与追魂针","聚拢随从再横扫。红圈锁地，追魂针锁人。","钟声逆奏",500,170,34,0xffbf76,0,1,2),
            new Encounter("枕潮鲸","泡泡海湾","水铃","潮汐航道","移出红区获 20 共鸣。击破水铃，用潮珠强攻或护队。","听潮合拍",470,152,29,0x85ecff,3,6,7),
            new Encounter("蔷薇小王后","糖霜花圃","苞苞","双生花阵","苞苞每轮给王后回血，击倒苞苞可给王后挂上标记。","花与回声",510,166,31,0xffa2ca,4,5,10),
            new Encounter("熔糖巡犬","焦糖工坊","煤球","护盾拦截","让护盾至少 15 的队友站在冲锋线上，拦住巡犬保护全队。","锻火节拍",545,172,36,0xff9d61,11,9,8),
            new Encounter("零号方糖","星屑终端","棱镜","交叉光束","每只棱镜替首领减免 4 点牌伤，十字光束也会灼伤棱镜。","星屑重启",595,188,36,0xbd9afa,6,7,9)
        };
    }
}
