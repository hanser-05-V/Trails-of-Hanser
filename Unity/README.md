# 《憨之轨迹》Unity 战斗场景入口

**Unity 2022.3.62f2** · 内置渲染管线 · [工程目录](TrailsOfHanser/) · [编辑器版本记录](TrailsOfHanser/ProjectSettings/ProjectVersion.txt)

## 在另一台电脑打开

1. 按[换机步骤](../docs/development-handoff.md#4-在其他电脑取得项目)克隆仓库或快进更新 `main`。设计资料和工程在同一个仓库，拉取一次即可。
2. 用 Unity Hub 添加本地项目，选择仓库下的 **`Unity/TrailsOfHanser`**。这一层能同时看到 `Assets`、`Packages` 和 `ProjectSettings`。Codex 仍然打开整个仓库。
3. 选择 **2022.3.62f2**，等首次导入和脚本编译结束。若 Hub 提示升级，先检查本机编辑器版本。
4. 从顶部菜单选择 **Trails of Hanser → 打开战斗场景**，或在 Project 窗口双击 [Assets/Scenes/BattlePrototype.unity](TrailsOfHanser/Assets/Scenes/BattlePrototype.unity)。首次打开若显示空场景，直接用这个入口。
5. 切到 Game 视图并按 Play。选择 16∶9 时可对照下图。再次按 Play 退出。

![战斗场景的实际运行画面，斜俯视蓝色台面，中心和边缘有金色定位点](battle-entry.png)

## 交付范围

2026-12-29 已用上述版本打开战斗场景，核对 [Build Settings](TrailsOfHanser/ProjectSettings/EditorBuildSettings.asset) 中首个启用场景的路径及 GUID，进入并退出 Play 模式。上图来自主相机在 Play 模式下的 1280 × 720 渲染。

- `Main Camera` 是斜俯视正交相机，`Directional Light` 提供场景光照。
- `StageBlockout` 包含整组占位几何体，供检查取景和中心位置。可整组隐藏。金色标记没有出生点、战斗站位或规则含义。
- [BattleSceneEntry.cs](TrailsOfHanser/Assets/Editor/BattleSceneEntry.cs) 仅用于编辑器打开场景。当前没有战斗运行时代码、卡牌、角色或剧情。点击 Play 后看见静止台面即符合本次预期。

## 继续开发

从仓库根目录管理 Git。工程的 `Assets` 及其 `.meta`、`Packages` 和 `ProjectSettings` 一同纳入版本控制。当前包锁仅引用内置模块。[忽略规则](TrailsOfHanser/.gitignore) 排除导入缓存、日志、用户配置、IDE 文件和构建产物。

最初建工程的电脑将工程放在仓库的同级目录，通过本地目录联接映射到 `Unity/TrailsOfHanser`。两个入口对应同一份文件，请只从一个入口打开。GitHub 存储实际文件，其他电脑克隆后无需创建联接，也无需复制缓存。
