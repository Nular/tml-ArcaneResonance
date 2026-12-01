# M2-R5a：秘仪第 2 批 Boss——克苏鲁之脑"真视之眼"、蜂王"安眠香云"

分支 `m2/r5a`，worktree `..\ArcaneResonance-wt\r5a\ArcaneResonance`。从 main `9a01558` 开，中途 `git merge main` 快进到 `a7a3103`（M2-5b：CounterKit 执行端、PickRecipe 决胜）。没有合并到 main，没有 push，没进游戏。

## 1. 改动文件

只改了 `Content/Ritual/Arcana/TrueSight/**` 和 `Content/Ritual/Arcana/SleepCloud/**`，共享文件、调试器、hjson 都没碰。

| 文件 | 内容 |
|---|---|
| `Arcana/TrueSight/TrueSightRite.cs` | `ModSystem.OnModLoad`：研究 ID、配方、签名、`CounterKit.Reveal` 登记；英文默认文本 |
| `Arcana/TrueSight/TrueSightSigil.cs` | 秘印物品、施法者 Buff `TrueSightBuff` |
| `Arcana/TrueSight/TrueSightProj.cs` | 通用效果：跟人走的眼形法阵＋视界波 |
| `Arcana/TrueSight/BrainPhantomGlobalNPC.cs` | 克制 Debuff `TrueSightDebuff`；克脑幻影半透明（只改绘制） |
| `Arcana/SleepCloud/SleepCloudRite.cs` | `OnModLoad`：研究 ID、配方、签名、`CounterKit.SummonBlock` ×2、`CounterKit.Slow`；英文默认文本 |
| `Arcana/SleepCloud/SleepCloudSigil.cs` | 秘印物品、回血 Buff `SleepCloudRegenBuff`、克制 Debuff `SleepCloudDebuff` |
| `Arcana/SleepCloud/SleepCloudProj.cs` | 通用效果：定点香云；`SleepCloudNPC`（云内敌人减速、蜂王被克制时的绘制） |
| 4 张占位图 | 见第 8 节 |
| `docs/dev/m2/m2-r5a.md` | 本报告 |

## 2. 克制依据（反编译 tModLoader 1.4.4.9 `tModLoader.dll`，ilspycmd）

### 2.1 克苏鲁之脑（`NPCID.BrainofCthulhu` = 266，aiStyle 54；飞眼 Creeper = 267，aiStyle 55）

| 机制 | 原版代码 | 结论 |
|---|---|---|
| 一阶段 / 二阶段 | `NPC.AI` aiStyle 54：首帧（服务器）生成 `GetBrainOfCthuluCreepersCount()` 只 267；`ai[0] >= 0` 是一阶段（`dontTakeDamage`），飞眼数为 0 时 `ai[0] = -1`；`ai[0] < 0` 是二阶段，-1 追人、-2 淡出（`ai[3] += 15/25`）、到 255 瞬移、-3 淡入 | 二阶段靠淡出瞬移；一阶段本体不掉血 |
| **幻影** | 幻影**不是 NPC**。`Main.DrawNPC`（`Main.cs` 反编译第 29341 行）：`type == 266 && life < lifeMax && (expertMode || getGoodWorld)` 时，以**本地玩家**为中心镜像画 4 个本体拷贝，透明度 `((1 - life/lifeMax) ×2 专家)²` 截到 0-1 | 只有专家 / FTW 有幻影；一阶段 life 满，所以幻影只在二阶段出现。只能从绘制下手 |
| **混乱** | `Player.StatusFromNPC`（`Player.cs` 第 20662 行）：专家里碰到克脑（1/3 概率）或飞眼（必定）随机给 9 种 Debuff 之一，其中一项是 `AddBuff(31, …)`（Confused） | "免疫混乱"＝`buffImmune[BuffID.Confused]` |

做法：

- `CounterKit.Reveal(BrainofCthulhu, TrueSightDebuff, BuffID.Confused)`：真身金描边、玩家免疫混乱（M2-5b 执行端）。
- 幻影变半透明是 CounterKit 盖不到、只属于克脑的机制，写在 `BrainPhantomGlobalNPC`：克制期间 `PreDraw` 先按原版位置和帧画 4 个幻影（原透明度 ×0.35），再把 `npc.life` 临时设成 `lifeMax`，让原版这一次绘制跳过它自己的幻影；`PostDraw` 立刻还原 life。只在本客户端、只在这一次绘制调用里，不碰 `ai[]`、不碰真实血量。
- 经典模式本来没有幻影，克制只剩描边＋免疫混乱。

### 2.2 蜂王（`NPCID.QueenBee` = 222，aiStyle 43）

| 机制 | 原版代码（`NPC.AI` aiStyle 43） | 结论 |
|---|---|---|
| 招式选择 | `ai[0] == -1`（只服务器）随机选 0 / 2 / 3，不和上一招重复 | 0 冲刺、1 / 2 召唤、3 射刺 |
| **冲刺前摇** | `ai[0] == 0`：`ai[1]` 偶数＝对齐阶段，竖直靠近目标；当 `|Center.Y - 目标.Center.Y| < 20 + 20×狂暴值` 时，同一帧设冲刺速度并 `ai[1]++`（奇数＝冲刺中），之后刹车 `ai[2] = 1` 到够慢再 `ai[1]++`。狂暴值 `num725`：在地表层以上 +1、目标不在丛林 +1、FTW +0.5。这一段**每一端都跑**（不判 netMode） | "冲刺蓄好"＝`ai[0]==0`、`ai[1]` 偶数、竖直已对齐的那一帧 |
| **召唤小蜂** | `ai[0] == 1`：`ai[1]` 计到阈值后，`Main.netMode != 1` 时 `NewNPC(GetSpawnSourceForNPCFromNPCAI(), …, Main.rand.Next(210, 212))`，即 `NPCID.Bee`（210）或 `NPCID.BeeSmall`（211）。`GetSpawnSourceForNPCFromNPCAI()` 返回 `GetSource_FromAI()`，是 `EntitySource_Parent` | `CounterKitSummons.OnSpawn` 能按父实体认出来 |

做法：

- `CounterKit.SummonBlock(QueenBee, SleepCloudDebuff, Bee, 0.6)` 和 `(…, BeeSmall, 0.6)`：召唤的小蜂 60% 被清掉（服务器 / 单机）。
- `CounterKit.Slow(QueenBee, SleepCloudDebuff, 1f, 18, DashArmed)`：`DashArmed` 只读 `ai[0]`、`ai[1]`、位置、目标（照原版公式算对齐阈值）。CounterKit 在它从假变真时让 AI 停 18 帧（+0.3 秒），然后原版照常设冲刺速度。`moveScale = 1`，不减移动速度。
- 原版设完冲刺速度后会改 `Main.npc[新蜂].velocity` 等字段：被清掉的槽位改了也没事（M2-5b 第 6 节说过，手测看一眼）。

## 3. 数值

| 项 | 真视之眼 | 安眠香云 |
|---|---|---|
| 签名（默认） | 虚（固定）·混；随机池 混 / 风 / 水 | 生（固定）·风；随机池 风 / 土 / 水 |
| 形 / 基座 | 镜像 / M1 镜面基座，每侧 ≥2，粉笔 ≥4 | 领域 / M1 重岩基座，每侧 ≥2，粉笔 ≥6 |
| 阵核 `CoreOk` | 含"虚"（复合晶按基础魔素拆） | 含"生"（同上） |
| 祭品 | 椎骨 ×10、猩红矿 ×15、B2 明眸药剂 ×1、死亡草 ×3（猩红亲本占位） | 丛林孢子 ×10、蜂巢块 ×20、瓶装蜂蜜 ×3、B1 烟露草 ×2 |
| 天时 | 夜晚 | 白天 |
| 地利 | 阵心 81×61 格内猩红方块 ≥200 | 阵心 81×61 格内丛林方块（丛林草、泥、蜂巢、藤、丛林植物）≥200 |
| 构建 | 40 秒 | 40 秒 |
| 通用效果 | 20 秒：猎人＋危险感知视野、免疫混乱、暴击 +10%（施法者自己）；视界波 0.75 秒内扩到 30 格，每个敌人打一次，伤害 40，对 Boss 封顶 6% 最大血量 | 20 秒定点香云，半径 20 格：云里玩家回血 +3/秒（`lifeRegen +6`，低于 7.4 的 +4/秒）；云里非 Boss 敌人移动 −25% |
| 克制 | 20 秒：真身金描边、玩家免疫混乱、幻影透明度 ×0.35 | 20 秒：小蜂召唤 −60%、每次冲刺前摇 +0.3 秒 |
| 时长缩放 | `TryApplyCounter`：专家 ×0.8、大师 ×0.65、3 个对上 ×1.3、适应、全队上限、不叠 | 同左 |

图录：`SigilItemBase` 放秘印时记"尝试"，`CodexSystem` 看到克制 Debuff 时记"克制"，两边都按签名自动生效，不用另写。

## 4. 依赖的 CounterKit 执行端（M2-5b，`CounterKitRuntime.cs`）

| 秘仪 | 执行端 | 用途 |
|---|---|---|
| 真视之眼 | `CounterKitNPC.PreDraw`（Reveal 描边） | 真身金边 |
| 真视之眼 | `CounterKitPlayer.PostUpdateEquips`（Reveal 免疫） | 免疫 Confused |
| 安眠香云 | `CounterKitSummons.OnSpawn`（SummonBlock） | 清 60% 小蜂 |
| 安眠香云 | `CounterKitNPC.PreAI`（Slow 的 `ExtraPauseTicks`＋`When` 由假变真停一次） | 冲刺前摇 +0.3 秒 |

本目录自己写的只有：克脑幻影绘制（`BrainPhantomGlobalNPC`）、蜂王被克制时的绘制、香云对小怪的减速（通用效果，不是克制）。

## 5. 需集成

1. **研究入口**：`C.M2r.TrueSight`、`C.M2r.SleepCloud` 没有笔记解锁，只有调试器"解锁全部 M2"能拿到。需要一张笔记（例如学者 / 随机笔记）解锁，前置可用 `downedBoss2` 前、`ResearchIds.DiagramMirror` / `DiagramDomain`。
2. **调试器**：秘印 `TrueSightSigil` / `SleepCloudSigil`，数据用 `TrueSightSigil.Perfect` / `SleepCloudSigil.Perfect`（按本世界当前签名，随机部分也对得上）；全套材料见第 3 节祭品，加镜面基座 ×4、重岩基座 ×4、粉笔、一颗含虚的晶体（虚·混）和一颗含生的晶体（生·风）。
3. **hjson**：第 6 节的键。
4. **猩红亲本**：B1 的 `BiomeHerbs.Table` 还没有猩红行。加了以后，把 `TrueSightRite` 祭品里的 `ItemID.Deathweed ×3` 换成它（一行）。
5. **PickRecipe 决胜**：已在 M2-5b 落地。两个秘仪的 `CoreOk` 只认含固定魔素（虚 / 生）的核，所以：镜面基座＋含虚的核→真视之眼，否则镜光帷幕；重岩基座＋含生的核→安眠香云（巨鹿、血月的 `CoreOk` 若也认"生"，再按天时 / 地利 / 祭品分）。
6. **约定表**：`conventions.md` 研究 ID 段加 `C.M2r.TrueSight`、`C.M2r.SleepCloud`。没有新消息号、没有新存档键。
7. **打包**：worktree 里的 `dotnet build` 打包成功，`Mods\ArcaneResonance.tmod` 现在是 m2/r5a 的版本。集成后在 main 上重新打包。

## 6. 新文本键（代码里已注册英文默认值，集成照抄中文）

| 键 | 英文 | 中文 |
|---|---|---|
| `Ritual.TrueSight.CounterLine` | True sight - your phantoms fade! | 真视——你的幻影褪色了！ |
| `Ritual.Recipes.TrueSight.Name` | True Sight Eye | 真视之眼 |
| `Ritual.Recipes.TrueSight.Success` | The rite is complete. A True Sight Eye sigil appears. | 仪式完成。一枚真视之眼秘印出现了。 |
| `Research.Names.C_M2r_TrueSight` | Arcanum: True Sight Eye | 秘仪：真视之眼 |
| `Items.TrueSightSigil.CoreLine` | Core: {0} | 阵核：{0} |
| `Items.TrueSightSigil.ResidualLine` | Residual sigil: no counter effect | 残印：没有克制效果 |
| `Items.TrueSightSigil.DisplayName` | True Sight Eye（tML 自动补） | 真视之眼 |
| `Items.TrueSightSigil.Tooltip` | For 20 s you see hidden foes and traps, cannot be confused and crit more; a sight wave hits nearby enemies | 20 秒内看见隐藏的敌人和陷阱，免疫混乱，暴击提高；放出一圈视界波打击周围敌人 |
| `Buffs.TrueSightBuff.DisplayName` / `Description` | True Sight / You see what hides; no confusion; +10% crit | 真视 / 看破隐藏之物；免疫混乱；暴击 +10% |
| `Buffs.TrueSightDebuff.DisplayName` / `Description` | Seen Through / Its phantoms fade | 被看穿 / 它的幻影在褪色 |
| `Projectiles.TrueSightProj.DisplayName` | True Sight Eye | 真视之眼 |
| `Ritual.SleepCloud.CounterLine` | Sleep smoke - the hive grows quiet! | 安眠之烟——蜂巢安静了！ |
| `Ritual.Recipes.SleepCloud.Name` | Slumber Cloud | 安眠香云 |
| `Ritual.Recipes.SleepCloud.Success` | The rite is complete. A Slumber Cloud sigil appears. | 仪式完成。一枚安眠香云秘印出现了。 |
| `Research.Names.C_M2r_SleepCloud` | Arcanum: Slumber Cloud | 秘仪：安眠香云 |
| `Items.SleepCloudSigil.CoreLine` | Core: {0} | 阵核：{0} |
| `Items.SleepCloudSigil.ResidualLine` | Residual sigil: no counter effect | 残印：没有克制效果 |
| `Items.SleepCloudSigil.DisplayName` | Slumber Cloud（tML 自动补） | 安眠香云 |
| `Items.SleepCloudSigil.Tooltip` | Leaves a cloud of sleep smoke for 20 s: allies inside heal, enemies inside slow down | 留下一团 20 秒的安眠烟：云里的队友回血，云里的敌人变慢 |
| `Buffs.SleepCloudRegenBuff.DisplayName` / `Description` | Sleep Smoke / Recovering life | 安眠烟 / 正在回血 |
| `Buffs.SleepCloudDebuff.DisplayName` / `Description` | Drowsy Hive / Fewer bees, slower charges | 蜂巢昏睡 / 小蜂变少，冲刺变慢 |
| `Projectiles.SleepCloudProj.DisplayName` | Slumber Cloud | 安眠香云 |

## 7. 编译

| 次 | 开始时间 | 命令 | 结果 |
|---|---|---|---|
| 1 | 2026-12-02 00:05:57 | `dotnet build --no-incremental` | 0 error CS，0 warning CS |
| 2 | 2026-12-02 00:06:20 | 同上（`-v:n`，确认 CoreCompile 调了 csc） | 0 / 0 |
| 3（merge main `a7a3103` 之后、提交前） | 2026-12-02 00:07:08 | 同上 | 0 / 0，打包成功（游戏没开） |

编码：7 个新 `.cs` 和本报告都是 UTF-8 无 BOM、CRLF，裸 LF 为 0。

## 8. 提交和占位图

| sha | 内容 |
|---|---|
| `1a0042f` | 两个秘仪代码＋4 张占位图 |
| 本报告 | 单独一个提交（sha 见 work_report） |

新占位图（程序画的圆底＋标记，alpha 只有 0/255，交美术会话重画）：

| 文件 | 尺寸 | 描述 |
|---|---|---|
| `Content/Ritual/Arcana/TrueSight/TrueSightSigil.png` | 30×30 | 秘印：紫色圆底、金色眼形 |
| `Content/Ritual/Arcana/TrueSight/TrueSightDebuff.png` | 32×32 | 克脑被看穿 Buff 图标 |
| `Content/Ritual/Arcana/SleepCloud/SleepCloudSigil.png` | 30×30 | 秘印：绿色圆底、白色烟团 |
| `Content/Ritual/Arcana/SleepCloud/SleepCloudDebuff.png` | 32×32 | 蜂巢昏睡 Buff 图标 |

两个玩家 Buff 用原版图标（`TrueSightBuff` = 猎人，`SleepCloudRegenBuff` = 蜂蜜），美术想换就加同名 png 并删掉 `Texture` 重写。

## 9. 手测（★ 先测）

前提：服务器设置"调试工具"开；调试器"解锁全部 M2 研究"。随机签名开着时，看真名之书或用调试器给的 `Perfect` 秘印（需集成 #2 做完前，用"给 M2 全套物品"拿材料，晶体用调试器调）。

| | 步 | 看什么 |
|---|---|---|
| ★ | 1 | 猩红地表夜里，阵心左右各 2 个镜面基座、4 支粉笔，阵核放虚·混晶，看阵心预览 | 配方名是"真视之眼"，天时、地利都是"是" |
| ★ | 2 | 同一个阵放火·律晶 | 预览变回"镜光帷幕"（M1 行为不变） |
|  | 3 | 真视阵核换成生·风晶（不含虚） | 预览是"镜光帷幕"（真视的 `CoreOk` 拒了这颗核，决胜第 2 步把它去掉） |
| ★ | 4 | 完成真视之眼（40 秒），放秘印 | 身边张开一只眼形法阵并跟着人走；一圈波扩到 30 格，打到的敌人各一次；身上有"真视"Buff：看得见敌人轮廓和陷阱，暴击 +10% |
| ★ | 5 | **专家**打克脑，进二阶段（飞眼清完）后放真视秘印 | 头顶出"真视——你的幻影褪色了！"；真身有金边；4 个幻影明显变淡（约原来 1/3）；20×0.8 = 16 秒后恢复 |
| ★ | 6 | 克制期间故意碰克脑 / 飞眼 | 不会被混乱；其他 Debuff 照常 |
|  | 7 | 克制结束后再放一枚同签名秘印 | 不再生效（适应） |
| ★ | 8 | 丛林白天，阵心左右各 2 个重岩基座、6 支粉笔，阵核放生·风晶 | 预览是"安眠香云"；换水·土晶变回"重山印" |
| ★ | 9 | 放安眠香云秘印 | 原地出现蜂巢法阵＋烟团，20 秒；站在里面回血；小怪进来走得慢 |
| ★ | 10 | 打蜂王，放秘印 | "安眠之烟——蜂巢安静了！"；蜂王身边有烟团和符文；召唤阶段出来的小蜂明显少（约 4 成）；冲刺对齐后多停一下（0.3 秒）再冲 |
|  | 11 | 联机：A 放秘印，B 在旁边 | B 也看到金边 / 幻影变淡 / 蜂王烟团；B 站进香云也回血 |
|  | 12 | 设置里特效档位调到最低 | 粒子明显变少，法阵线段变少，仍看得清怪和敌弹 |

## 10. shortcut 和风险

- 克脑幻影：靠在一次绘制里借用 `npc.life`（`PreDraw` 设满、`PostDraw` 还原）跳过原版幻影。别的 mod 若在这次绘制里读克脑血量，会读到满血。要更干净得 IL 改 `Main.DrawNPC`。
- 香云"敌人攻速变慢"只做了移动 −25%：原版没有共用的攻击计时器。手测觉得不够再按怪种补。
- 克制"在云里"才生效没做：克制按 Debuff 走，放秘印时蜂王在 150 格内就生效，20 秒内全程有效。
- 猩红亲本用死亡草占位；"蜂蜡"由蜂王自己掉，改成蜂巢块＋瓶装蜂蜜。
- 签名有随机池（设计 4.6）；随机签名开着时，镜面阵用火·律以外的含虚晶体才选到真视之眼，这是预期。
- 视界波伤害 40 是估算，没对过"本阶段 8 秒输出"。
- 没进游戏，没有自动测试；以上都只编译通过。
