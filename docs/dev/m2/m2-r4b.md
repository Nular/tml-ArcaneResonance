# M2-R4b：独眼巨鹿"炉心篝火"、通用爆发

分支 `m2/r4b`（worktree `..\ArcaneResonance-wt\r4b\ArcaneResonance`），从 main `9a01558` 开，最终编译前 `git merge main` 快进到 `a7a3103`（含 CounterKit 执行端和 PickRecipe 决胜）。没合并 main，没 push，没进游戏。

## 1. 改动文件

只加了 `Content/Ritual/Arcana/**`，没改任何已有文件。

| 文件 | 内容 |
|---|---|
| `Content/Ritual/Arcana/Hearth/HearthRite.cs` | 研究 ID、克制 Debuff `HearthfireDebuff`、`HearthRite`（配方、签名、CounterKit 登记）、秘印 `HearthSigil`、巨鹿身上的克制绘制 `DeerclopsHearthGlobalNPC`（只画，不改行为） |
| `Content/Ritual/Arcana/Hearth/HearthfireProj.cs` | 通用效果弹幕 `HearthfireProj`、火光查询 `HearthLight`、玩家增益 `HearthPlayer` |
| `Content/Ritual/Arcana/Hearth/HearthSigil.png`、`HearthfireDebuff.png` | 占位图 |
| `Content/Ritual/Arcana/Burst/BurstRite.cs` | 研究 ID、三角基座 `BurstPedestalTile` / `BurstPedestalItem`、`BurstRite`（登记 `RitePartKind.BurstPedestal` 和配方）、秘印 `BurstSigil` |
| `Content/Ritual/Arcana/Burst/BurstProj.cs` | 通用效果弹幕 `BurstProj` |
| `Content/Ritual/Arcana/Burst/BurstSigil.png`、`BurstPedestalItem.png`、`BurstPedestalTile.png` | 占位图 |
| `docs/dev/m2/m2-r4b.md` | 本报告 |

## 2. 巨鹿克制的依据（反编译 tML 1.4.4.9）

用 `ilspycmd` 反编译 `tModLoader.dll` 的 `Terraria.NPC`、`Terraria.Entity`、`Terraria.ID.ProjectileID`（输出在 worktree 外的临时目录，没提交）。

| 招式 | 代码位置 | 弹幕 | 来源 |
|---|---|---|---|
| 暗影之手（被动） | `SpawnPassiveShadowHands`：只在专家及以上、`Main.netMode != 1`；每 40-80 帧（血越少越快）对 1200 px 内的玩家各发 1 只 | `965` = `ProjectileID.InsanityShadowHostile`，伤害 10 | `GetSpawnSource_ForProjectile()` |
| 暗影之手（招式） | `AI_123_Deerclops` 状态 `ai[0] == 5`，`ai[1] == 30` 时对目标发 6 只 | `965`，伤害 15 | 同上 |
| 冰刺 | 状态 1（向前）、4（两侧）调 `AI_123_Deerclops_MakeSpikesForward / BothSides` → `TryMakingSpike` | `961` = `ProjectileID.DeerclopsIceSpike` | 同上 |
| 碎石（不动它） | 状态 2 `ShootRubbleUp` | `962` = `DeerclopsRangedProjectile` | 同上 |

- `NPC.GetSpawnSource_ForProjectile()` 返回 `GetSource_FromAI()`；`Entity.GetSource_FromAI(context)` 返回 `new EntitySource_Parent(this, context)`。所以三种弹幕的来源都是 `EntitySource_Parent`，父实体就是巨鹿本体。
- 所有发射都在 `Main.netMode != 1` 分支里，只在服务器 / 单机发。CounterKit 的 `ProjectileBlock` 执行端（`CounterKitProjectiles.OnSpawn`）也只在服务器 / 单机跑，对得上。
- 本秘仪不写 `ai[]`，也不读。只用 CounterKit 登记。

**依赖的 CounterKit 执行端**：只有 `ProjectileBlock`（`Content/Ritual/Counters/CounterKitRuntime.cs` 的 `CounterKitProjectiles.OnSpawn`，`a7a3103`）。执行端按登记顺序取第一条对上的规则，所以下面两条暗影之手规则用互补的 `when`，任何时候只有一条生效。

| 规则 | 弹幕 | keep | when |
|---|---|---|---|
| 1 | 暗影之手 965 | 0（不生成） | 巨鹿本体或它的目标玩家站在任一炉心篝火的火光里（半径 25 格） |
| 2 | 暗影之手 965 | 0.5（伤害减半） | 规则 1 的反面 |
| 3 | 冰刺 961 | 0.75（伤害 −25%） | 无 |

设计原文是"暗影之手在火光内减半，冰刺伤害 −25%"。CounterKit 只能"删掉"或"减伤害"，不能"删一半数量"，所以做成：火光里一只都不出，火光外伤害减半。站在火边才安全，对上图录暗示"寒夜里只有一堆火是安全的"。

## 3. 数值

### 炉心篝火

| 项 | 值 |
|---|---|
| 法阵 | 领域形，M1 重岩基座（只读复用）每侧 ≥ 2，粉笔 ≥ 6 |
| 阵核 | 必须有：含火，并含签名第 2 个魔素（固定世界 = 生，即火·生晶）。不对也能做，只出残印 |
| 祭品 | 木材 ×100、烈焰花 ×3、热汤药剂 ×1（B1） |
| 天时 / 地利 | 下雨（雪原里就是下雪）／ 阵心周围 41×31 格内雪块、冰块 ≥ 40 |
| 构建 | 40 秒 |
| 签名 | 巨鹿：火（固定）＋ 生 / 风 / 律 随机一个（关随机时 = 火·生），领域形 |
| 克制时长 | 20 秒；专家 ×0.8 = 16 秒，大师 ×0.65 = 13 秒；3 个魔素都对上 ×1.3（2 魔素签名不会出现）。适应、每场一枚、全队上限走 `TryApplyCounter` |
| 通用效果 | 原地篝火 20 秒，半径 25 格；里面的玩家：舒适篝火＋保暖（原版 Buff）、生命再生 +3/秒；里面的敌人：每秒烧一次（秘印伤害 24，魔法）并点燃 3 秒；对 Boss 总伤害 ≤ 最大血量 6% |

### 通用爆发

| 项 | 值 |
|---|---|
| 法阵 | 爆发形，新三角基座 `BurstPedestal` 每侧 ≥ 1，粉笔 ≥ 3 |
| 阵核 | 不要，也不消耗（阵心里有核心就留着） |
| 祭品 | 坠落之星 ×3、炸弹 ×5、火把 ×20 |
| 天时 / 地利 | 无 |
| 构建 | 30 秒 |
| 签名 | 无。秘印数据固定为"无核心、爆发形、残印"，`TryApplyCounter` 永远对不上，连以后的爆发形 Boss（史莱姆皇后）也不会被它克制 |
| 通用效果 | 光标处（离玩家 ≤ 30 格）立三角法阵，蓄力 0.75 秒，之后每 0.33 秒爆一次，共 3 次，半径 16 格；秘印伤害 60、击退 7；对 Boss 总伤害 ≤ 最大血量 6% |
| 每场一枚 | Boss 战里放它也会用掉本人这场的一枚（chosen-design 4.7 规则照旧） |

### 三角基座

1×2，16 px 帧＋2 px 间隔。配方：石块 ×10、坠落之星 ×1，工作台，需要研究 `C.M2r.DiagramBurst`。

## 4. 特效

都按 `docs/dev/conventions.md` 第 7 节和 plan.md 第 8 节写：

- 法阵弹幕 `hide = true`＋`DrawBehind` 进 `behindNPCs`，只画线、符文、精灵，不填色。亮度乘 `FxSafety.Intensity`，各层之和 ≤ 1（注释里写了每层占多少）。
- 粒子数按"高"档写，走 `FxQuality.Particles`；圆周分段走 `MagicCircle` / `FxShapes`（内部用 `FxQuality.Segments`）；队友的特效粒子 ×0.5（`FxSafety.ParticleScale`）。粒子都在 `FxLayer.BehindNPCs`。
- 篝火和爆发都不动，世界粒子生成在原地不算"在移动的东西身上生成"。巨鹿身上的克制标记跟着巨鹿画（`PreDraw`，不放世界粒子）。
- 火是发光魔素：`FxColor.Glow`＋`Lighting.AddLight`。
- 震屏只给施法者自己，乘 `FxSafety.ShakeScale`，12 帧以内（上限 18）。

| 效果 | 画了什么 |
|---|---|
| 炉心篝火 | 地面扁平大法阵（3 圈环、96 刻度、24 符文、八芒星、六芒星、六边形、三角）；边上 16 条热气柱，亮带往上走；中间 7 条摇动的火舌线＋发光核心＋浮在上面的火符文；施法时一圈冲击环和约 100 颗火星；持续：每帧约 6 颗火星螺旋上升、边上火苗、从边缘飘向火心的暖光点 |
| 通用爆发 | 立着的三角法阵（外圈两个反向三角＝六芒，内圈两个小三角），蓄力时越转越快、粒子从三个角吸向中心、中心光团变大；每次爆炸：两圈扩散环、三个角各射一道光束（每波转 60°）、约 90 颗粒子＋三个角的碎片、爆炸声和小震屏 |
| 巨鹿被克制 | 身体周围 6 颗绕圈火星、头上一个火符文（亮度 ≤ 敌人身上上限的一半） |

## 5. 需集成

| # | 内容 |
|---|---|
| 1 | **PickRecipe 决胜**：炉心篝火和重山印同用重岩基座，靠 `CoreOk` 区分。main `a7a3103` 已经做了（CoreOk→拒核→Time→Site→祭品），这里不用再改 |
| 2 | **hjson**：下表的键填进中英两个文件 |
| 3 | **研究解锁**（`Content/Research/M2Unlocks.cs`）：建议 A1 的"阵学二层"给 `C.M2r.DiagramBurst`、`C.M2r.ArcanumBurst`；`C.M2r.ArcanumHearth` 挂在打过巨鹿相关的笔记（或同样挂"阵学二层"）。炉心篝火还要 M1 的 `C.Diagram.Domain` |
| 4 | **调试器"给 M2 全套"**：`HearthSigil`（`SetData(HearthSigil.Perfect)`）、`BurstSigil`（`SetData(BurstSigil.Perfect)`）、三角基座 ×2、重岩基座 ×4、木材 ×100、烈焰花 ×3、热汤药剂 ×1、坠落之星 ×3、炸弹 ×5、火把 ×20、火·生晶体（`new CrystalData(AspectRegistry.Fire, AspectRegistry.Life, 80, 3)`） |
| 5 | **图录暗示 / 学者传闻**（可选）：巨鹿的谜语"寒夜里只有一堆火是安全的"（Cold nights have one safe place: by the fire.） |
| 6 | **重新打包**：本 worktree 的 `dotnet build` 把 `Mods\ArcaneResonance.tmod` 盖成了分支版（2026-12-02 00:03，873279 字节）。集成后在 main 重新打一次 |
| 7 | **美术**：第 8 节的 5 张占位图 |

### 新文本键（`Mods.ArcaneResonance.` 下）

代码里都有英文默认值（`GetLocalization(key, () => "English")`），tML 自动补的物品名等也列在这里。

| 键 | English | 中文 |
|---|---|---|
| `Ritual.Recipes.Hearth.Name` | Hearthfire | 炉心篝火 |
| `Ritual.Recipes.Hearth.Success` | The hearth catches. A warm sigil settles in your hands. | 炉火燃起，一枚温暖的秘印落入你手中。 |
| `Ritual.Hearth.CounterLine` | The hearth burns - your shadows cannot reach the fire! | 炉火正旺——你的影子够不到火光！ |
| `Ritual.Recipes.BurstBasic.Name` | Basic Burst | 通用爆发 |
| `Ritual.Recipes.BurstBasic.Success` | The triangle closes. A burst sigil drops into your hands. | 三角合拢，一枚爆发秘印落入你手中。 |
| `Research.Names.C_M2r_ArcanumHearth` | Arcanum: Hearthfire | 秘仪：炉心篝火 |
| `Research.Names.C_M2r_DiagramBurst` | Burst Diagram | 阵图：爆发 |
| `Research.Names.C_M2r_ArcanumBurst` | Arcanum: Basic Burst | 秘仪：通用爆发 |
| `Items.HearthSigil.DisplayName` | Hearthfire Sigil | 炉心篝火秘印 |
| `Items.HearthSigil.Tooltip` | Raises a hearth for 20 seconds: warmth and healing for allies, fire for foes.\nAgainst Deerclops: its shadow hands cannot reach the firelight. | 立起一座 20 秒的篝火：队友保暖回血，敌人着火。\n对独眼巨鹿：火光里不出暗影之手。 |
| `Items.HearthSigil.CoreLine` | Core: {0} | 阵核：{0} |
| `Items.HearthSigil.ResidualLine` | Residual sigil: no counter effect | 残印：没有克制效果 |
| `Items.BurstSigil.DisplayName` | Burst Sigil | 爆发秘印 |
| `Items.BurstSigil.Tooltip` | A triangle circle at the cursor detonates three times.\nNo counter effect on any boss. | 在光标处立三角法阵，连爆三次。\n对任何 Boss 都没有克制效果。 |
| `Items.BurstSigil.CoreLine` | Core: {0} | 阵核：{0} |
| `Items.BurstSigil.ResidualLine` | Residual sigil: no counter effect | 残印：没有克制效果 |
| `Items.BurstPedestalItem.DisplayName` | Triangle Pedestal | 三角基座 |
| `Items.BurstPedestalItem.Tooltip` | Pedestal of burst-form rites | 爆发形秘仪的基座 |
| `Tiles.BurstPedestalTile.MapEntry` | Triangle Pedestal | 三角基座 |
| `Buffs.HearthfireDebuff.DisplayName` | Hearthfire | 炉心篝火 |
| `Buffs.HearthfireDebuff.Description` | The firelight keeps the shadows away | 火光逼退了暗影 |
| `Projectiles.HearthfireProj.DisplayName` | Hearthfire | 炉心篝火 |
| `Projectiles.BurstProj.DisplayName` | Arcane Burst | 奥术爆发 |

`BurstSigil` 没有核心，`CoreLine` / `ResidualLine` 实际不会显示，只是基类要这两个键。

## 6. 编译

| 项 | 结果 |
|---|---|
| 命令 | `dotnet build --no-incremental`（worktree 里，已 `git merge main` 到 `a7a3103`） |
| 时间 | 2026-12-02 00:03:54（+08），用时约 3 秒 |
| 结果 | 0 个警告，0 个错误（没有 `error CS` / `warning CS`）；打包也成功了，见需集成 #6 |
| 编码 | 4 个新 `.cs` 和本报告：UTF-8 无 BOM、CRLF、裸 LF 0 |

## 7. 提交

| sha | 内容 |
|---|---|
| `5270b96` | 两个秘仪的代码和占位图 |
| 本报告 | 单独一个提交（sha 见 work_report） |

## 8. 新占位图

PowerShell `System.Drawing` 画的纯色块，alpha 只有 0/255，只写不存在的文件。

| 文件 | 尺寸 | 帧布局 / 说明 |
|---|---|---|
| `Content/Ritual/Arcana/Hearth/HearthSigil.png` | 30×30 | 单帧。秘印，橙色圆盘十字 |
| `Content/Ritual/Arcana/Hearth/HearthfireDebuff.png` | 32×32 | Buff 图标（Boss 头上的克制 Debuff），火焰 |
| `Content/Ritual/Arcana/Burst/BurstSigil.png` | 30×30 | 单帧。秘印，红色三角 |
| `Content/Ritual/Arcana/Burst/BurstPedestalItem.png` | 16×30 | 三角基座物品 |
| `Content/Ritual/Arcana/Burst/BurstPedestalTile.png` | 18×36 | 1×2 方块，16 px 帧＋2 px 间隔，竖排 2 格 |

两个弹幕借用原版贴图（全部程序绘制），不用画。

## 9. 手测（★ 先测）

调试器：先"解锁全部 M1 研究"＋"解锁全部 M2 研究"，再给第 5 节 #4 的物品（集成前可用作弊物品给）。

| | 步 | 看什么 |
|---|---|---|
| ★ | 1 | 雪原地表，下雪时：阵心放火·生晶，左右各 2 个重岩基座，粉笔 ≥ 6，背包有木材 100、烈焰花 3、热汤药剂 1，启动 | 预览显示"炉心篝火"（不是重山印）；天时地利都满足；40 秒后得到炉心篝火秘印，提示行"阵核：火·生" |
| ★ | 2 | 同样的阵，阵心换水·土晶 | 选到重山印（M1 行为不变） |
|  | 3 | 火·生晶，但不下雪或不在雪原 | 仍选炉心篝火，产出残印（提示"残印：没有克制效果"） |
| ★ | 4 | 不打 Boss 时放炉心篝火秘印 | 脚下大法阵慢慢展开、火舌、火星上升；站在里面有舒适篝火和保暖 Buff、回血变快；怪进去着火掉血。法阵在怪和敌弹下面，看得清怪 |
| ★ | 5 | 专家模式打巨鹿，站在篝火里放秘印 | 巨鹿头上出"炉火正旺——你的影子够不到火光！"，身上绕火星；你或巨鹿在火光里时不再出暗影之手；冰刺伤害约 −25%；约 16 秒后效果消失 |
| ★ | 6 | 同一场再放一枚 | 提示"这场已经放过秘印"，不生效 |
|  | 7 | 走出火光（25 格外）等暗影之手 | 手照常出，伤害约减半（被动手 10 → 5） |
|  | 8 | 设置里把特效档位改成低 | 火星、粒子明显变少，法阵分段变粗但还在 |
| ★ | 9 | 三角基座左右各 1，粉笔 ≥ 3，背包有坠落之星 3、炸弹 5、火把 20，阵心空着启动 | 选到"通用爆发"，30 秒后得到爆发秘印；阵心里原来有晶体的话晶体还在 |
| ★ | 10 | 对一群怪放爆发秘印（光标指远处） | 光标处（最远 30 格）立三角法阵，转快、吸光，然后连爆 3 次，每次有扩散环、三道光束、震屏 |
|  | 11 | 打史莱姆王时放爆发秘印 | 只有爆炸伤害，没有克制台词；图录"尝试"里记"无共鸣" |
|  | 12 | 对 Boss 连放（调试器多给几枚，换场） | 一次秘印对 Boss 的伤害不超过它最大血量 6% |
|  | 13 | 联机两人：A 放篝火，B 站进去 | B 也得到 Buff 和回血；B 看到的特效亮度、粒子是 A 的一半 |

## 10. shortcut 和风险

- shortcut：暗影之手"减半"做成"火光里不出、火光外伤害减半"，因为 CounterKit 不能按数量删一半。要按数量减半得给 `ProjectileBlock` 加概率参数（改 CounterKit 签名，集成者定）。
- 签名开了随机（第 2 个魔素从生 / 风 / 律抽），`CoreOk` 读当前世界的签名，所以配方要的晶体跟着变。关随机时固定火·生。
- 篝火的回血、Buff 是本地玩家在自己客户端判断；`HearthLight` 每帧扫一次全部弹幕（和重山印的写法一样）。
- 火光判断用"巨鹿或它的目标"：巨鹿换目标时，以服务器看到的 `npc.target` 为准。
- 没进游戏、没联机测，克制只按反编译代码推断。碎石 962 没动（设计只说冰刺）。
- 本 worktree 编译时打包盖了 `Mods\ArcaneResonance.tmod`（需集成 #6）。
