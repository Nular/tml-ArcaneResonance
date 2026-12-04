# M4 T2-B 字形组报告

> 分支 `m4/t2-b`，基线 main `f2773f6`，提交前缀 `M4-T2B：`。worktree：`ArcaneResonance-wt\m4-t2b\ArcaneResonance`。
> 范围：终极字形 ×4、吞池、禁忌字形 ×6、5 张禁忌研究笔记（外加吞池自己的一张）、符文图 11 帧、图录 4 页、调试器动作。
> 没进游戏，没合并，没推送。编译：`tools\build_locked.ps1`，0 错误 0 警告（`已成功生成`）。`check_mods_folder.ps1` 通过，`codex_check.py` 162 页 0 ERROR。

---

## 1. 反编译依据

只反编译了 `Terraria.Player`（`ilspycmd`，tML 1.4.4.9，临时文件已删），查虚步的瞬移：

| 查什么 | 结论 |
|---|---|
| 混沌传送杖怎么传 | `Teleport(pos, 1)`，再 `NetMessage.SendData(65, -1, -1, null, 0, whoAmI, x, y, 1)`；传前查 `Collision.SolidCollision` 和 `CombinedHooks.CanBeTeleportedTo(this, pos, tileX, tileY, "TeleportRod")`。虚步照做，上下文串换成 `"GlyphVoidStep"` |
| 混沌状态 | 减益 id 88（`BuffID.ChaosState`），玩家字段 `chaosState`；杖在 `chaosState` 时扣 `statLifeMax2 / 7` 并可致死。虚步改为扣 10% 最大生命、**不致死**（`statLife` 至少留 1），理由：禁忌字形的代价不该直接杀死施法者 |
| 困惑 | `BuffID.Confused`，M2 的干扰（`Disrupt`）已在用，群盲沿用 |

没查：弹幕 `OnHitNPC` 里 `target.life <= 0` 是否总在击杀那一击成立（噬灵靠它）。tML 的惯用法，代码里没有其他处这样用过，**待游戏验证**。

## 2. 改了哪些文件

只动了计划 2.4 归 T2-B 的文件（`Content/Glyphs/**`、`Common/Casting/**`、`CodexData.M4B.cs`、本组 hjson），外加一个新脚本 `tools/art/m4b_runes.py`（唯一名字，不与别组重叠）。冻结文件、集成者文件、`BindingStage.cs` 一个都没改。

| 文件 | 改动 |
|---|---|
| `Common/Casting/Glyph.cs` | 11 条定义行（`Forbidden`/`Ultimate` 用 T0 的 `init`）；`DisplayName` 对 `A.M4i.Glyph.*`、`A.M4u.Glyph.*` 读本组 hjson |
| `Common/Casting/M4BIds.cs`（新） | 吞池笔记 id、以太魔素 id 17、11 个字形 id 数组、6 张笔记数组、`M4BText`（`Mods.ArcaneResonance.M4B.*`） |
| `Common/Casting/SpellBalance.cs` | 本组全部数值常量；`FormDamage`：虚步 0.6、星蚀 3.6 |
| `Common/Casting/SpellChain.cs` | 虚步、星蚀不能带分裂、连锁 |
| `Common/Casting/GlyphPage.cs` | `Release.Rewind`（`PlanRelease` 按读过的令牌算）；末尾孤零零的逆时判 `CastEmpty`；同一发星蚀至多一根（`GroupBad`） |
| `Content/Glyphs/SpellCaster.cs` | 重放泛化（回响、逆时共用）；虚步、星蚀两个形；吞池分账；名之缄改付生命；溢档门槛与代价；洞见；终极触发；`CoreCut` 拆出 `RawCoreCut` |
| `Content/Glyphs/GlyphBook.cs` | 一本书一个终极（`SetSeal`、读档、收包都检查）；`ActiveUltimate()`；提示行；`CanUseItem` 改问 `Affordable` |
| `Content/Glyphs/GlyphSealPlayer.cs` | `EchoReplay` 加逆时（3 秒、原位置原方向、伤害 ×0.5） |
| `Content/Glyphs/GlyphSpellProj.cs` | 群盲、噬灵的命中处理 |
| `Content/Glyphs/GlyphChargeProj.cs` | 充能判断问 `Affordable`；蓄满且终极可用时手上浮出它的符文 |
| `Content/Glyphs/UI/GlyphAssemblyUI.cs` | 禁忌字形格框暗红；终极印位格上的冷却罩和秒数；第二枚终极的拒绝提示 |
| `Content/Glyphs/GlyphRunes.cs` / `.png` | 符文图 41 → 52 帧（`tools/art/m4b_runes.py`，占位图，美术可重画，帧序不变） |
| 新 `Content/Glyphs/` | `ForbiddenPlayer.cs`、`PoolSwallow.cs`、`UltimateCaster.cs`、`UltimateProjs.cs`、`UltimateItems.cs`、`GlyphVoidProj.cs`、`GlyphEclipseProj.cs`、`SoulWisps.cs`、`M4BResearch.cs`、`M4BDebug.cs` |
| `Content/Codex/CodexData.M4B.cs` | 4 页，别名，旧页的 `See` |
| `Localization/*M4B.hjson`、`*Codex.M4B.hjson` | 中英各 2 份，键集合一致（M4B 46 键，Codex 页键由 `codex_check.py` 核对） |

## 3. 做了什么、数值

### 3.1 禁忌字形（m4-systems 2.2，数值逐字照表）

| 字形 | 类 | 耗魔 / 延迟 | 洞见 | 实现 |
|---|---|---|---|---|
| 逆时 | 诵 | 4 / 4 | +2 | 这一发读完 3 秒后，从原位置（手心）、原方向、原鼠标点再放一次，伤害 ×0.5；重放不带子句、不再回响、不再逆时，沿用原发的 10% 账本；重放那一刻移速 −20% 持续 1 秒 |
| 虚步 | 形 | 8 / 10 | +3 | 虚点（0.6）飞满 30 格、撞墙或命中，施法者瞬移到落点（落点撞方块就沿来路退，至多 8 步，找不到就不移）；3 秒混沌状态内再用扣 10% 最大生命（不致死） |
| 群盲 | 效 | 3 / 0 | +1 | 非 Boss 困惑 2 秒；`boss` 和 `realLife` 指向 Boss 的部件不受影响 |
| 噬灵 | 效 | 3 / 0 | +1 | 本句击杀留下一缕灵（`SoulWisps`，只在自己客户端，8 秒，上限 24 缕）；碰到走 `GlyphPlayer.BudgetMana(5)`（受回魔预算，不超回魔上限）；每秒至多收 2 缕 |
| 星蚀 | 形 | 10 / 12 | +3 | 地面立柱，升起 24 刻，站 180 刻，每 20 刻打半径 4 格，共 9 次；形系数 3.6（设计文字“形系数 1.2，按 3.6 个 22 刻计进 M”，这里取 3.6 同时作伤害和编排系数，见 6 节）；放出后 3 秒没有自然回魔；同一发至多一根 |
| 名之缄 | 印 | — | +1/发 | 这一页耗魔改耗生命，1 点魔力折 0.5 点生命（向上取整，至少 1）；生命低于 30% 放不出；不致死；吞池在这页上不起作用 |

洞见：`ForbiddenRules.InsightOf` 把一发里每个禁忌字形（含子句、页首并入的）各算一份，`ForbiddenPlayer.AddInsight` 按“每分钟总计 +6”裁剪后调 `InsightApi.Add(…, InsightSource.Glyph)`。溢档（`InsightApi.Tier ≥ 3`）：含禁忌字形的一发放出后扣 3% 最大生命（至少留 1），生命低于 30% 时这一发放不出（提示一句）。`InsightApi` 现在是 T0 的桩（返回 0），T2-A 合并后这两条才真正生效，逻辑已经按接口写好。

### 3.2 吞池

| 项 | 做法 |
|---|---|
| 价格 | `PoolSwallowPlayer.PostUpdateEquips`：手里的书当前页有吞池印、没有名之缄、8 格内有存量 ≥ 30 且没被标空的魔力池，就 `Limits().AddManaCut(0.20 + BonusShare)`。它是每刻来源，和书芯减免相乘，总数夹 35%（走 T0 累加器，没有别的读写点） |
| 池付多少 | `SpellCaster.PoolShareOf`＝原价 × (1 − 书芯减免) × 份额。例：书芯 15% + 吞池 20%：玩家付 68%，池付 17%，合计 85%；35% 封顶时玩家多省的那点不让池补 |
| 账 | 每发把池该付的数记进本地账；每 60 刻合成一个 `PoolPay`（216：池图格坐标 short×2 + ushort 数量）发服务器；换池就先结清旧池 |
| 服务器 | 信不过一个字段：发包者要在线、没死；池要存在；离池 ≤ 12 格；两次包间隔 ≥ 30 刻；数量夹到 2 × 最大魔力；再 `Min(数量, 池存量)` 调 `ManaPoolTE.TryDraw`。扣不够就回 `PoolEmpty`（217），客户端把这座池标空 5 秒。不追讨差额 |
| 单人 | 直接扣池 |
| 给 T2-E | 池心坠把份额从 20% 提到 25%：在 `UpdateAccessory` 里 `player.GetModPlayer<PoolSwallowPlayer>().BonusShare += 0.05f`（每刻自动清零），不要自己再 `AddManaCut` |

### 3.3 终极字形

| 项 | 做法 |
|---|---|
| 触发 | `CastGroup` 里，正常一发放完后，若 `rawStage ≥ 3`（超载的第 4 段也算）、当前页有终极印、冷却好了，就放终极。不耗魔，不加快捷键 |
| 冷却 | `UltimatePlayer`，1800 刻，只在本人客户端计，不存档（进世界从“好了”开始）。印位格上画冷却罩和秒数，书的提示行、图录页都显示 |
| 一本一个 | `SetSeal`、读档（`LoadSeals`）、收包都检查；全书所有印位格（含没开的）都算 |
| 伤害 | 总量 = `W × (3 秒 × 60 / 22) × 1.61 × 区`（`UltimateCaster.Total`），按形状分到每次命中：焚日 ÷6，碎星 ÷16，星云坠 ×1（一次炸满），星陨 ÷5 |
| Boss 双上限 | 终极弹幕都登记**同一发的释放标签**（`GlyphPayloads.RegisterReleaseTag`），所以和这一发的 10% 账本是同一本；自己另有一本 6%（`UltimateLedger` 按标签给一个 `ArcanaBossCap`）。`UltimateProj.ModifyHitNPC` 取两者较小，并关暴击（暴击是唯一能一击越过估算值的东西）；`OnHitNPC` 两本账都记实际伤害 |
| 形状 | 焚日：鼠标上方 30 格一轮小日，24 刻后落一道 6 格宽、44 格长的光柱，每 10 刻一击共 6 击。碎星：鼠标处 16 枚星屑（超过“每发 12”是设计明写的 16，按“终极的形”处理，只受每人 60 活弹幕限制），约 12 刻后追踪最近敌人，每枚可中两次。星云坠：120 刻把 20 格内 `knockBackResist > 0`、非 Boss、非分节的敌人吸向中心（由服务器或单人执行，联机客户端不动 NPC），然后半径 8 格炸一次。星陨：5 颗星从斜上方 44 格 / 14 格外错开 7 刻依次落到鼠标 12 格内的 5 个点，各炸半径 4 格 |
| 物品 | `SunfallGlyphItem` 等 4 个（`UltimateItems.ItemTypeOf(GlyphId)` 给 T2-F 的铸终用）；右键学会研究 id 并用掉；贴图就是符文帧（计划 4.1“无新图”） |
| 特效 | 多粒子 + 几何（柱、法阵圈、轨迹）；粒子数走 `FxQuality.Particles`、亮度走 `FxSafety`；画在敌弹后面（`hide` + `DrawBehind`）；预览 GIF **没做**（计划里是代码录帧，留给集成） |

### 3.4 研究

`M4BResearch` 登记 6 张笔记（`ResearchData.RegisterNote` + `RegisterUnlock`），id 用 `M4Ids`：

| 笔记 | 门槛 | 解锁 |
|---|---|---|
| 禁·一「破幕」 | 教徒已击败 | 逆时、虚步 |
| 禁·二「群盲」 | 禁·一，并扫描过一根天界柱 | 群盲 |
| 禁·三「噬灵」 | 月总已击败 | 噬灵 |
| 禁·四「星蚀」 | 禁·三 | 星蚀 |
| 禁·五「以命代魔」 | 禁·四 | 名之缄 |
| 「第二座池」（`A.M4u.Note.Swallow`，本组自定） | 教徒已击败 | 吞池 |

- 终极字形没有笔记：门槛是铸终仪式（T2-F）的“该柱已击破”；物品右键学会。
- 棋盘锚点必须是基础魔素（`ValidateNote`），所以设计表里的复合魔素用父魔素代：暴→风+乱，灵→生+虚+风，以太→律+火+虚。
- “扫描过天界柱”读本机玩家的扫描记录；服务器没有这份数据，专用服务器上这个门槛直接放行，由玩家客户端的研究桌界面把关（同研究解锁的信任模型）。shortcut，见第 6 节。
- 洞见本体、清明剂配方不在本组：T2-A 订阅 `OnNoteComplete`（`M4Ids.ForbiddenNotes`）；T2-C 用 `M4Ids.NoteVeil` 登记 `RegisterUnlock`。

### 3.5 第 2 印位与身体区（计划 S3，m4-systems 11.2）

`SealSlots = {0,0,0,1,1,1,2,2}`，第 7 档（金阶）起每页 2 格，`GlyphBook` 存 `MaxSealSlots = 2` 个、拼装界面按 `SealSlotsFor` 画格，读代码全部对得上。回响加契约同装的身体区：`GlyphPlayer` 实际加进身体区的是 研究 ≤15% + 书芯（阶 4 满品质 12%）+ 契约 3% ＝ **最多 30%**；回响的期望 3% 在预算里只“计入”、没有加进字段；`BodyCapNow()` 在 H4/H5 是 0.33，所以合计 ≤ 33% 且字段上有硬上限。吞池、禁忌字形、终极都不加身体区（`GlyphPlayer.BodyBonus` 只数前 25 个字形，新字形不进）。**游戏里没实测**，调试器第 1 页就是这套（回响 + 契约，装订 8 阶）。

## 4. 手测路径（调试器动作“字形全套（T2-B）”）

1. 开 DebugTools，运行动作：设月总后进度，给装订 8 阶字形书（6 页）、4 个终极字形物品、魔力池、木人桩，附近 30 格内的池灌满；单人还会把全部字形和笔记标为已研究。
2. 页 1（逆时）：蓄满或点按放一发，3 秒后原位置原方向再来一发（半伤害），那一刻移速变慢 1 秒。页 1 同时装回响、契约：看书提示行和身体区。
3. 页 2（虚步 + 霜凝，带吞池）：向远处放，落点瞬移；3 秒内再放扣 10% 生命。放在池旁，看自己魔力少扣 20%，池存量下降（联机：第二个客户端看池存量也降）。
4. 页 3（星蚀 + 群盲，带焚日）：按住蓄满（第 3 段）松手：柱子和焚日同时出；30 秒内再蓄满不放；第 1 段松手不放。对木人桩 Boss（若有）这一发总伤 ≤ 最大生命 10%。
5. 页 4（噬灵 + 群盲，带超载 + 吞池）：杀怪留灵，走过去回魔，看每秒最多 2 缕。
6. 页 5（名之缄，带打击·雷殛）：魔力不降、生命降；低于 30% 放不出。
7. 右键拼装界面：把别的终极字形物品右键学会，拖进另一页的印位：应被拒并提示“一本书只带一个”。
8. 溢档：先用 T0 的“洞见：设为…”设 ≥ 90（T2-A 合并后才有效），放禁忌字形：扣 3% 生命；生命压到 30% 以下：放不出。

## 5. 联机一句话

| 系统 | 谁算数、谁同步 |
|---|---|
| 禁忌字形 | 弹幕客户端权威，同其他字形；虚步瞬移走原版传送消息；群盲减益走原版 NPC 减益同步；洞见、噬灵的灵、名之缄的生命是本人客户端的事；噬灵的灵只在本机，不发包 |
| 吞池 | 客户端先少扣、记账、每秒一个 `PoolPay`；服务器验证距离和数量后扣池，不追讨，回 `PoolEmpty` |
| 终极字形 | 冷却在本人客户端；弹幕客户端权威，6% 和 10% 的两本账都在本人客户端；星云坠的吸引由服务器（或单人）执行 |

## 6. shortcut 清单

| 项 | 限度 | 什么时候升级 |
|---|---|---|
| 星蚀形系数 | 设计写“形系数 1.2，整根柱按 3.6 个 22 刻计进 M”，这里伤害和编排都取 3.6（单个 `FormDamage` 值） | M5 实测觉得过强再拆成两个数 |
| 禁·二的“扫描过天界柱” | 读本机玩家的扫描记录，专用服务器上放行 | 要服务器拒绝时，改成每人的门槛或把“扫描过柱”做成研究 id |
| 终极冷却不存档 | 进世界重置为“好了” | 发现有人靠进出世界刷终极时存进 `ModPlayer` |
| 吞池按客户端看到的池存量先扣 | 联机最多多占约 1 秒的池魔，设计已接受 | 不升级 |
| 噬灵的灵 | 客户端本地列表，上限 24 缕 | 要给别人看见时改成同步实体 |
| 终极弹幕 6% 的账 | 每次释放一个 `ArcanaBossCap`，16 枚碎星共用一个；同一 Boss 的 EoW 分节按 `ArcanaBossCap` 现成规则 | — |
| 虚步落点 | 沿来路最多退 8 步（每步半格），找不到就不移 | 玩家抱怨“没动”时增加步数 |
| 逆时占一个读取项 | 页末的逆时判 `CastEmpty` 不能存；放在句子前，会占该发 `S` 个读取项里的一个 | 觉得占位太凶时改成“不占项”需要动 `TakeOne` |
| 终极字形物品图 | 无专用贴图，用符文帧 + 光晕画 | 美术出图后换 |
| 4 个终极的预览 GIF | 没做 | T3 或美术会话 |

## 7. 需集成 / 给别的组

| 给谁 | 事 |
|---|---|
| T3 集成 | ① T2-A 的 `research.forbidden` 页要 `.See("glyph.forbidden")`；T1 的 `arcana.pillar` 页要 `.See("glyph.ultimate")`（计划 4.2 的“由哪页引出”）。我在本分支里另让 `glyph.seal`、`glyph.effects3`、`alchemy.mana_pool` 去引本组页，所以页不会成孤儿。② 本组的研究名、笔记文本放在 `M4B.Research.*`，主键由 `M4BResearch.SetStaticDefaults` 取默认；集成者可以搬进主 hjson。③ 合并顺序已定：第一波 T2-C → T2-A → T2-B → T2-D。本分支的构建覆盖了公共 `Mods\ArcaneResonance.tmod`，**必须在 main 上重新打包**才能进游戏。 |
| T2-A | 洞见由本组调用：`InsightApi.Add(player, amount, InsightSource.Glyph)`，每分钟 +6 的上限我已经在 `ForbiddenPlayer` 里裁过，T2-A 不用再裁；溢档读 `InsightApi.Tier`（≥ `TierOverflow`）。禁忌笔记 id 见 `M4Ids.ForbiddenNotes` |
| T2-E | 池心坠：`PoolSwallowPlayer.BonusShare += 0.05f`（见 3.2）；吞池读写点只有 `LimitAccumulator.AddManaCut`，不要另起 |
| T2-F | 铸终的产出：`Content.Glyphs.UltimateItems.ItemTypeOf(GlyphId.Sunfall/Starshatter/NebulaFall/Starfall)`；物品右键学会，不需要笔记 |
| 美术 | `GlyphRunes.png` 第 41–51 帧是脚本占位，帧序对应 id 49–59；终极特效和 11 帧的正式图 |

## 8. 新页清单（三态可见性）

| 新页 id | 分类 | 由哪页 `See` 引出 | 解锁条件 |
|---|---|---|---|
| `glyph.forbidden` | 字形 | `glyph.effects3`（本组加）；`research.forbidden`（T2-A，待集成） | 禁·一完成，或已研究任一禁忌字形 |
| `glyph.ultimate` | 字形 | `glyph.seal`（本组加）；`arcana.pillar`（T1，待集成） | 击破任一天界柱，或已研究任一终极字形 |
| `glyph.poolswallow` | 字形 | `glyph.seal`、`alchemy.mana_pool`（本组加） | 教徒已击败，或笔记「第二座池」 |
| `glyph.seal2` | 字形 | `glyph.seal`（本组加） | 背包里有装订 7 阶以上的字形书 |

计划写的页 id 是 `glyphs.*`，仓库里同类页都是 `glyph.*`（单数），按“以 `CodexIndex` 里已有命名为准”用了 `glyph.*`。`glyph.ultimate` 页有 `.Live()` 的冷却行；4 页都登记了中文别名（`CodexIndex.RegisterAlias`）。

## 9. 验收对照

| 验收 | 状态 |
|---|---|
| 编译 0 错 0 警 | 通过（`build_locked.ps1`，编译后已 `dotnet build-server shutdown`） |
| 终极在第 1 段松手不放、蓄满放；30 秒内第二次蓄满不放 | 读代码对得上（`rawStage ≥ 3`、`UltimatePlayer.Ready`）；**待游戏** |
| 吞池联机下池存量下降，玩家自己只扣 80%（有书芯时按相乘） | 读代码对得上；**待游戏**、联机 |
| 一次蓄满松手（本发＋终极）对木人 Boss 总伤 ≤ 最大生命 10% | 两本账共用同一标签，读代码对得上；本发暴击仍可能让单击略超估算（M3 既有的限度）；**待游戏** |
| 第 2 印位在第 7 档，回响＋契约同装身体区合计 ≤ 33% | 读代码核过（见 3.5）；**待游戏** |
| 禁忌洞见代价 | 接口已调；T2-A 合并前 `InsightApi` 是桩，没有可看的数 |
| 符文图 11 帧 | 做了（脚本占位图），已放大看过 |

## 10. 没做、没查

- 没进游戏，所以：虚步的瞬移与传送消息、`CanBeTeleportedTo` 的返回、噬灵的 `target.life <= 0`、终极四种形状的手感与特效、池付费联机往返、hjson 是否被 tML 无错读入、240 Hz 下的冷却罩和特效速度，全都没看。
- 没跑 `rite_matrix`（本组不加配方）。
- 没做预览 GIF；终极特效是代码特效，没有贴图。
- 没和 T2-A 的真 `InsightApi` 联调。
- 洞见按每分钟 +6 裁剪的窗口是 `GameUpdateCount` 的 3600 刻，暂停游戏不走（单人暂停时不计）。
