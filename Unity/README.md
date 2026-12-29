# 《憨之轨迹》Unity 试玩 · 失律司钟人

在 Unity Hub 添加 [TrailsOfHanser](TrailsOfHanser/)，版本选 [Unity 2022.3.62f2](TrailsOfHanser/ProjectSettings/ProjectVersion.txt)。使用内置渲染管线与内置模块。没有安装额外插件，也不需要另行下载游戏素材。

1. 在另一台电脑按[换机步骤](../docs/development-handoff.md#4-在其他电脑取得项目)克隆或更新仓库。Hub 选择的目录是 `Unity/TrailsOfHanser`，这一级直接包含 `Assets`、`Packages` 和 `ProjectSettings`。Codex 打开整个仓库。
2. 等待导入和编译结束。通过顶部菜单 **Trails of Hanser → 打开战斗场景**，或在 Project 窗口双击 [BattlePrototype.unity](TrailsOfHanser/Assets/Scenes/BattlePrototype.unity)。
3. 点 **Play**，进入 Game 视图，选择 **开始挑战**。推荐 16∶9、1280 × 720 或更大。编辑状态仍保留[白盒台面](battle-entry.png)。开始播放后由运行时接管。若更新后仍是旧画面，先退出 Play，点 **Assets → Refresh**，编译结束后重新播放。

![流光选中弧月斩，左侧显示角色立绘，战场显示扇形预览、落点和三名命中目标](BossTrialPreview/sword.png)

[战场全景](BossTrialPreview/field.png) · [澜星选中引星](BossTrialPreview/star.png) · [绯弦选中绯印](BossTrialPreview/bow.png) · [确认后跟拍](BossTrialPreview/follow.png)

## 第一回合

用「引星」点首领，把两只时之楔牵到首领身边。再选「弧月斩」，将鼠标从空地移到首领，观察扇形、命中数和标出的落点。确认横扫后用「穿光」穿到首领身后。按这条路线，首领应剩 **446 / 500**，两只时之楔倒下，队员全部离开落钟范围。结束回合后保留新站位。

| 时机 | 操作与反馈 |
| --- | --- |
| 看牌、选择 | 悬停快速看对应角色立绘，点牌或按 1～5 锁定。移动光标时保持已选角色，立绘和镜头不会跟着预览目标切换。 |
| 瞄准 | 直接拖牌到目标，或点牌再点击战场。扇形、直线、圆形和落点随鼠标更新。Tab 切换锁定目标，Enter 或再次点牌确认。右键或 Esc 取消，不扣点数。 |
| 出手 | 确认后镜头跟拍，结束后回到全场。暂停菜单可关闭跟拍。红色区域在回合末结算，锁定攻击会追踪角色。 |
| 资源 | 三名角色共用 4 点行动点，每轮抽 5 张。未选牌时按空格结束回合。每花 1 点获得 10 共鸣，削空韧性会打断首领本轮行动并增加 20 共鸣。 |
| 终结技 | 共鸣满 100 后点头像或按 Q、W、E 预览，确认后分别发动单体、群攻或群疗加护盾。 |
| 半血逆奏 | 看到光环与金圈重合时点鼠标或按空格，共三拍。每次成功造成 12 伤害并为全队增加 6 护盾。全部错过也能继续。 |
| 选项 | F1 查看指南，M 切换声音，右上可快放或暂停。结算后可再战或回标题。 |

## 设计与维护

用户认可本次三人战斗的整体设计方向。选牌先看范围、确认再跟拍，以及选中卡牌时展示对应角色立绘，均为明确要求。流光、绯弦、澜星与首领均为测试设定。当前是一场独立遭遇，未接入主线、正式角色、长期构筑或存档。选牌立绘为透明插画配合进退场效果，终结技使用独立横幅。音频包含交互、打击与钟声反馈，未包含配乐。

- [入口与流程](TrailsOfHanser/Assets/BossTrial/Scripts/EclipseTrial.cs) 只在战斗场景启动。编辑态场景文件保持原有结构。
- [战斗规则](TrailsOfHanser/Assets/BossTrial/Scripts/BattleModel.cs) 与[技能判定](TrailsOfHanser/Assets/BossTrial/Scripts/SkillPlan.cs) 共用命中名单和落点。贴边避让只改变收招位置，攻击方向仍由玩家决定。
- [场地与相机](TrailsOfHanser/Assets/BossTrial/Scripts/TrialStage.cs)、[范围绘制](TrailsOfHanser/Assets/BossTrial/Scripts/TrialRanges.cs)、[选牌界面](TrailsOfHanser/Assets/BossTrial/Scripts/TrialHUD.cs) 及[素材与生成说明](BossTrialArt.md)可分别迭代。

## 验证记录 · 2026-12-29

在 Windows 的 Unity 2022.3.62f2 独立副本内进入 Play。最终界面在 1920 × 1080 的测试中完成 4 场，394 项运行时检查通过。覆盖 9 张技能牌、3 种终结技、选牌立绘切换与锁定、空地转向、取消、拖放、确认跟拍、位置保留、击破、三拍全中与全失、胜负、重试和返回标题。三局胜利分别用了 6、8、9 回合，跳过行动的一局在第 5 回合战败。以上使用临时输入脚本触发实际操作处理逻辑，不代表玩家胜率。上图为 Game 视图实机截图。

另以 5,000 场规则模拟检查空放、贴边、伤害、扣费及落点，147,747 次直接指定敌人的判定未发生目标漏判。旧 HTML 测试不计入本版结果。

从仓库根目录管理 Git。工程的 `Assets` 及其 `.meta`、`Packages` 和 `ProjectSettings` 一同纳入版本控制。当前包锁仅引用内置模块。[忽略规则](TrailsOfHanser/.gitignore) 排除导入缓存、日志、用户配置、IDE 文件和构建产物。

最初建工程的电脑将工程放在仓库的同级目录，通过本地目录联接映射到 `Unity/TrailsOfHanser`。两个入口对应同一份文件，请只从一个入口打开。GitHub 存储实际文件，其他电脑克隆后无需创建联接，也无需复制缓存。
