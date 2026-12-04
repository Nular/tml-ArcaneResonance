# M5 T1-D 报告：字形、书与世界数值联机

> 分支 `m5/d`，基线 main `6b18577`，提交前缀 `M5-D：`，没推送，没进游戏，没合并。条目 it_83c235cc。
> **关键限定：本组所有"重算""核对"都是读已编译 dll 里的常量和读码，不是平衡实测。没有一个数字来自游戏里的战斗。**
> **T2 注：第 0 节里四个字形文件的守卫、第 4 节、第 9 节 D6/D7、第 10 节 shortcut 7 已在 T2 撤销（那四处回拨的是 NPC，恢复每端各算），见 `t2-integrate.md` 第 2 节；这些文字保留作记录，不再有效。**

## 0. 本组改的文件（只在 plan 2.4 归 D 的范围内）

| 文件 | 类别 | 内容 |
|---|---|---|
| `Content/Glyphs/GlyphChill.cs` | 改 | 位置回拨加联机客户端守卫（④） |
| `Content/Glyphs/GlyphHexes.cs` | 改 | 同上（`GlyphHexNPC` 的生根） |
| `Content/Glyphs/GlyphHexesM3.cs` | 改 | 同上（霜凝、晶刺定身、灵缚的拉回和绳圈） |
| `Content/Glyphs/GlyphReactions.cs` | 改 | 同上（冻结反应的 Boss 减速） |
| `Content/Inlay/InlayWorld.cs` | 改 | `ServerTake` 提前到改世界之前（⑤） |
| `Content/Glyphs/M5DDebug.cs` | 新 | 调试器动作"木人记录：10 秒 / 60 秒"（②） |
| `tools/balance_check/BalanceCheck.csproj`、`Program.cs` | 新 | 离线重算器（①） |
| `docs/dev/m5/d-balance-table.md` | 新（由重算器写） | 重算结果表 |
| `docs/dev/m5/c-balance.md` | 新 | 秘仪数值总表（③，S13 一行留给集成者） |
| `docs/dev/m5/d-estimates.md` | 新 | 估算数集中表（③） |
| `docs/dev/m5/d.md` | 新 | 本报告 |

没碰：`AbyssBand`（C）、`Content/Ritual/**`（C）、`Content/Debug/**`（集成者，动作用 `RegisterAction` 在 `Content/Glyphs/` 里登记）、主 hjson、`.csproj`、图录数据与 hjson（本组没改任何常量，所以没有要同改的文字）。

## 1. plan 2.3 D 行逐项

| # | 项 | 结果 |
|---|---|---|
| ① | 离线重算器 | `tools/balance_check`：引用 `..\..\bin\Debug\net8.0\ArcaneResonance.dll`（相对本 worktree，**必须先 `dotnet build --no-incremental` 再跑**）。读 `SpellBalance`、`ArcaneZones`、`ArcaneLimits`、`BookCore`、`CrystalTraits`、`InlayEffects`、`InlayGlobalItem`、`OrderRing`、`PoolHeartPendant`、`ArcanaBossCap`，重算 m3-systems 5.3.1 阶段上限与满投入终值、5.3.2 区内合计、5.4 三张表（含随手／认真）、5.2 槽数／链长／印位、m4-systems 2.4 耗魔相乘合成与 35% 上限、11.1 区合计、11.2 装备区 18.5%≤20%，以及 Boss 6%／10% 和折合份额。输出 `d-balance-table.md`：**260 格，没有解释的 ✗ 为 0，已知差异 ≠ 1（第 2 节）** |
| ② | DPS 记录动作 | `Content/Glyphs/M5DDebug.cs`：`木人记录：10 秒`、`木人记录：60 秒`。找 60 格内木人（没有就在身前 8 格造），打第一下开始计时，窗口结束回一行：下数、总伤害、DPS、阶段、锚点、÷锚点、落在哪一档。用法与限制见 `d-estimates.md` 第 3 节 |
| ③ | 数值变更 | **没有**（第 3 节）。`c-balance.md`（37 个秘仪每个一行）、`d-estimates.md`（21 项单点估算＋5 段 `[estimate]` 整段）已写 |
| ④ | 位置回拨守卫 | 第 4 节 |
| ⑤ | `InlayWorld.ServerTake` 顺序 | 第 5 节 |
| ⑥ | 联机一句话审计 | 第 6 节 |
| ⑦ | 终极冷却是否存档、虚步落点手测提示 | 第 7 节 |
| ⑧ | 常量改动同改图录与 hjson | 本组没有改常量，不需要 |

## 2. 重算器结果与"不改的理由"

全部格都在允许量内一致，除下面 1 格（记为"已知差异 ≠"，写在重算器里，不算未解释的 ✗）：

| 格 | 代码 | 设计 | 偏差 | 原因 | 判断 |
|---|---|---|---|---|---|
| 第 6.2 节 H1 A 类份额（强度 1，2 孔） | 4.5%（U1 熔心 2.5＋R2 双瞳 2.0） | 4.0%（U1 2.5＋G6 1.5） | +12.5% | `InlayEffects` 里 R2、R3、R4（`TwinEye`、`Rust`、`Tenon`）的 `MinStage` 是 3（H1），设计 m3-systems 5.2 写 R2 R3 R4 在 H2；`GearShare` 的数是对的 | 偏差低于 15%，装备区合计 8.5% 仍 ≤ 区上限 12%；这不是设计表里写明的 DPS 锚点；**不改**。只在杀了双子魔眼或毁灭者、但没杀满三王的这段时间出现（符文片要先拿到） |

其余要点：

- 阶段上限、身体／装备／药剂区、池旁回魔、减伤上限、耗魔 35% 等固定上限全部与设计一致。
- 装订基础伤害、Bolt 基础 DPS、耗魔倍率与 5.4 第一张表一致；满投入终值（设计假想的装备程度，用 `ArcaneZones.Compose` 算）与设计 1.31…1.67 一致（设计印的是两位小数，允许量 0.006）。
- Bolt／Strike／Strike＋延迟 1.15 的 DPS 与 ÷锚点全部对上设计（Strike＋延迟 H5 差 0.16，是设计表自己用已舍入的中间数乘出来的，允许量放到 0.25）；代码值落在设计文字给的范围 1.0–1.2、1.3–1.7、到 1.9 之内（含设计自己 P0 Bolt 0.95 的宽容 0.06）。
- 随手／认真倍率**代码里没有**，重算器只核设计表自己的乘法（用代码的 Bolt 基础 DPS），已标明。
- 装备区：强度 1 的合计 3.5／3.5／3.5／8.5／8.5／14／18.5／18.5%，均 ≤ 该阶段区上限；强度 1.25（代码允许的上限）三孔四阶时 20.6%，`ClassAScale` 夹到 20.0%，对上 `t3-integrate-2.md` 写的数。
- 耗魔：共鸣 0.15＋吞池 0.20＝32%、＋池心坠 0.25＝36.25% 夹到 35%，与设计例子一致；最坏组合（共鸣＋汲池特性＋池心坠）40% 夹到 35%，夹得住。
- 重算器**读不到**的东西：条文里的"估算"数（`SpellBalance` 里标 `[estimate]` 的整段、各秘仪的半径与秒数）没有设计数可比，只进两张表，没动。

## 3. 数值变更表

| 位置 | 旧值→新值 | 依据 | 图录或 tooltip 是否同改 |
|---|---|---|---|
| （无） | — | 重算器没有发现设计表写明锚点且偏离超 ±15% 的格 | — |

`ArcaneZones` 五张表、`SpellBalance`、`ArcaneLimits`、`BookCore` 没有一个常量变动。

## 4. 位置回拨守卫（④）

规则同 M4 评审 S5：把"这一刻步长拿回一部分"的写法（`npc.position -= npc.velocity * k`）只在拥有 NPC 位置的一侧做，即 `Main.netMode != NetmodeID.MultiplayerClient`（单人、服务器）；联机客户端不再做，否则它和服务器同步下来的位置打架，怪会抖。粒子等纯表现仍每端各做。四个文件逐处：

| 文件 | 位置 | 改法 | 为什么对 |
|---|---|---|---|
| `GlyphChill.cs` | `GlyphChillNPC.PostAI` 的 `npc.position -= …` | 加 `Main.netMode != MultiplayerClient` | 寒冰减速是减益驱动的位置拉回，在 `PostAI` 里每端都跑；服务器做就够，减益本身由原版同步 |
| `GlyphHexes.cs` | `GlyphHexNPC.PostAI` 的生根 | 条件改成 `HasBuff<GlyphRooted>() && 非联机客户端` | 同上；浮空（Lofted）的速度写入本来就有这个守卫，没动 |
| `GlyphHexesM3.cs` | `GlyphM3NPC.PostAI`：霜凝、晶刺定身、灵缚（Boss 拉回与非 Boss 绳圈） | 一个局部 `owner`；位置和速度的写入只在 `owner` 时做；`thornAge`、`pinTicks`、`bound`、`anchor` 等计时器每端照常走 | 计时器不写 NPC，留着可以让客户端在成为"拥有者"之外的状态一致；绳圈对 `npc.Center`、`npc.velocity` 的写入必须只在拥有者一侧 |
| `GlyphReactions.cs` | `GlyphReactionNPC.PostAI` 的冻结反应 Boss 减速 | 同 `GlyphChill` | 同上 |

读过注释再决定的：这四处的注释都没有写"每端各算"（`MagnetChaosRite`、`RainbowSlowGlobal` 才写，归 C，本组没动），所以按 M4 评审 S5 的规矩统一加。

**权衡（要在联机段手测看）**：服务器减速、客户端不减速，客户端上的怪在两次服务器位置同步之间按完整速度外推，同步到时会被拉回一小段。M4 评审 S5（`BindDebuff`）选的就是这个取舍。若手测觉得"回弹"比"抖动"更难看，备选是让客户端也做（回到现状）并接受抖动，或服务器频繁 `netUpdate`；本组没有试。

`AbyssBand`（C）、`GearLockRuneProj`、`MagnetChaosRite`、`RequiemSigil`、`SleepCloudProj`、`CounterKitRuntime`、`RainbowSlowGlobal`、`BindRite`、`DomainRite`、`AnchorRite` 都在 `Content/Ritual/**`，归 C，**需集成**（C 的报告里应已有）。

## 5. `InlayWorld.ServerTake` 顺序（⑤）

之前：`Apply` 里先 `Ripen` 或 `Devour`（已经改了世界），然后才 `InlayTriggers.ServerTake(who)`（每秒 6 次的共用闸）；闸拒绝时世界已变，请求却返回 `false`，所以篡改的客户端能在闸外多改世界。
现在：先用新的私有 `CanChange(kind, x, y)`（与 `Ripen` 的 3×3 可熟植物、`Devour` 的格内不谐值 >0 同一个判定，不改世界）判断；通过后才 `ServerTake`；再 `Ripen`／`Devour`。一个本来什么都不会改的请求在 `CanChange` 就被挡下，**不占闸**，与类注释"没有不谐就什么也不发生（不计费）"一致；占了闸的请求一定改世界（`CanChange` 为真意味着 `Ripen`／`Devour` 为真），所以后面的 `if (!changed) return false;` 保留作保险。
没改：每人每秒 2 次、每格每分钟 6 次、冷却、距离 30 格这些检查的先后（都在 `CanChange` 之前）。

## 6. 联机一句话审计（⑥）

对照 `docs/design/m4-systems.md` 第 12 节。"一致"＝代码读到的和设计一句话相同。**没进游戏，没有联机测过。**

| 系统（第 12 节行） | 设计一句话 | 代码读到的（文件） | 差异 |
|---|---|---|---|
| 洞见、幻觉、低语 | 个人进度，客户端算、存本人，不同步；幻觉纯本机绘制 | `Content/Research/Insight/InsightPlayer.cs`：`Local`（`whoAmI == myPlayer`）才算，`SaveData` 键 `a.insight`；`ServerAdd` 只有调试器走；`InsightHallucinations.cs` 没有 `netMode` 或包 | 一致 |
| 禁忌字形 | 弹幕客户端权威；虚步走原版位置同步；群盲走原版 NPC 减益同步 | `GlyphVoidProj.OnLand` 只 `owner == myPlayer` 做，先本地 `Teleport` 再发 `MessageID.TeleportEntity`；`ForbiddenPlayer.cs` 注释"nothing is saved or synced"；`SoulWisps.cs` 只在拥有者客户端 | 一致。虚步找不到落点时**没有任何提示**（第 7 节） |
| 吞池 | 客户端先按本地池存量少扣，每秒合并上报；服务器扣池、不追讨，回"池空" | `PoolSwallow.cs`：`Flush` 每 60 刻一包（`PoolPay`），单人直接 `TryDraw`；服务器 `HandlePay` 校验距离 12 格、`tooFast`（<30 刻）截成 0、回 `PoolEmpty` | **小差异**：设计写"每秒申报量 ≤ 最大魔力×2"，代码是"每包 ≤ 最大魔力×2、两个被接受的包至少隔 30 刻"，最坏每秒 2 包＝4 倍。池是共享资源，且非 SSC 本来就信客户端扣魔，风险低；**不改**，改成按秒累计要在服务器加一个窗口账 |
| 终极字形 | 冷却在客户端，弹幕客户端权威；Boss 6% 走 `ArcanaBossCap` | `UltimateCaster.cs`：冷却只在 `Player.whoAmI == myPlayer` 递减；`UltimateProjs.cs`：`ModifyHitNPC`／`OnHitNPC` 只 `owner == myPlayer`，`UltimateLedger` 每次施放一个 `ArcanaBossCap`，不同步；星云坠的吸拉只在 `Main.netMode != MultiplayerClient` 做 | 一致。**观感差异**：碎星的追踪 `Home()` 由拥有者和服务器各算一次，其他客户端不算也不收 `netUpdate`，所以第三方客户端看到碎片直线飞、拥有者看到它拐弯（注释写"每个客户端都算"，调用条件却排除了非拥有者）。伤害由拥有者判，不影响玩法；**不改**（改法：非拥有者客户端也跑 `Home()`，或拥有者拐弯时 `netUpdate`），E 组会动这个文件的绘制方法，不要同时改 |
| 星核晶 | 物品数据，`NetSend／NetReceive` 6 字节；星核仪式在服务器跑 | `ArcaneCrystal.NetSend` → `CrystalData.Write`：6 个字节（A、B、品质、阶、特性、C），`Read` 逐字节校验，第三槽不合法就丢；`StarCoreRite.cs` 注释"服务器跑仪式，客户端只画" | 一致 |
| 以太、第 4 层 | 解禁读世界旗标；以太晶照融晶 | `AetherWard.cs`：谁算数＝拥有者客户端（玩家在自己客户端受伤、死亡，原版告诉别人）；`MinStage` 7 | 一致 |
| 贤者之釜 | TE 服务器权威；融合与点金走请求—确认 | `CauldronNet.cs`：客户端先自付、记 `ClientRefunds` 再发请求；服务器重查釜（水、点数、距离），扣点、给产物、告诉所有人；拒绝时退款；研究（点金、配方）只在客户端查；点金还要核服务器那份背包有 10 根同种锭（M4 评审 S3） | **差异（已知，非 SSC 固有）**：釜里的点数是服务器权威，但"付的东西"和"研究"是客户端自己说的；改过的客户端可以什么都不付。已写在类注释，不改 |
| 节点移植、立枢 | 服务器改节点表、`Version++`，现有世界数据同步与灵脉重建 | `NodeNet.cs`：`Request` 客户端→服务器，`Notice` 服务器→客户端；"服务器（或单人）核对每个请求，每个字段不可信"；`NodeTokens` 记 `Owner`（M4 评审 S2） | 一致 |
| 天穹仪式 | 服务器执行，发世界数据 | `SkyRiteSystem.cs`：服务器（或单人）跑仪式、数冷却和流星雨，冷却跟世界数据 `NetSend` | 一致 |
| 饰品 | 客户端本人生效，上限由共用累加器夹 | `AccessoryPlayer.cs`：经 `ArcaneZones`、`ArcaneLimits`、`LimitAccumulator`；池心坠回魔 `whoAmI == myPlayer` | 一致 |
| 四柱共振 | 服务器改护盾计数并用原版方式同步；余烬在本人背包 | `PillarResonanceRite.cs`：服务器改计数，`SendData(101)`，客户端什么也不做；**但余烬现在由使用者客户端在 `PillarSigilBase.Shoot` 里发**（`PillarSigils.cs:66-71`），只看 `LunarApocalypseIsUp` | **差异**：余烬发放不经服务器判定。这是 S4，归 C，C 的计划里要改成服务器判 |
| 月总、教徒等秘仪 | 服务器判定匹配和施加克制，广播特效 | 各 `*Rite.cs` 类注释写"Put on by the server (`SigilSystem.TryApplyCounter`); vanilla syncs NPC buffs" | 一致（位置回拨守卫归 C） |

另在读码中顺带看到、与 M4 第 12 节无关的：`InlayWorld`（M3）的先后顺序，已在第 5 节修；`OffKeyOne.Blink` 在 `netMode == MultiplayerClient` 之后才瞬移，对。

## 7. 终极冷却不存档、虚步落点（⑦）

- **终极冷却不存档**：`UltimatePlayer.Cooldown` 不进存档，`OnEnterWorld` 清零。这是设计（`m4-systems` 3.2）：冷却只限制 3 秒爆发，进世界就能放一次无害。没改。手测只看一次（进世界后第一发终极直接可用，30 秒后才能再放）。用户若介意，加一个存档字段即可。
- **虚步落点**：弹点结束的位置在方块里时，沿来路每步半格回退，最多 8 步（4 格），找不到就**不移动、也没有提示**；超出 30 格（＋64 像素）也不移。手测：①对实心墙放，应不动或后退 ≤4 格；②对洞口、悬崖放，落点在空中会摔（不查危险）；③岩浆里照样落（不查危险）；④3 秒混沌状态内再放一次扣 10% 最大生命，生命只剩 1 点时不再扣。玩家抱怨"没动"时加提示或加步数（`d-estimates.md` 第 16 行）。

## 8. 需集成

| 项 | 内容 |
|---|---|
| `c-balance.md` S13 一行 | 由集成者从 `docs/dev/m5/c.md` 抄入（第 6 节占位） |
| 调试器动作 | 本组用 `ArcaneDebugger.RegisterAction` 在 `Content/Glyphs/M5DDebug.cs` 登记了两项；合并后动作顺序＝各组 `OnModLoad` 的登记顺序，模式号会因合并而变，`handtest.md` 请按名字写 |
| 重算器 | 合并后编译完跑：`dotnet run --project tools\balance_check -- docs\dev\m5\d-balance-table.md`；预期"没有解释的 ✗：0，已知差异 ≠：1"，退出码 0。HintPath 是相对的，每个 worktree 都跟着自己的 `bin\Debug\net8.0` |
| 别组的联机守卫 | 第 4 节末尾列的 10 个文件归 C |
| 碎星追踪的第三方观感 | 第 6 节，E 组动 `UltimateProjs.cs` 绘制方法时可顺带看，不要同时改 |
| 余烬服务器判定 | 第 6 节，S4（C） |

## 9. 手测怎么看

> 最早可测的游戏进度写在括号里。★＝建议先测。联机条目都需要两个客户端（一个中途进服）。

| # | 看什么 | 入口 | 预期 | 最早可测 | ★ |
|---|---|---|---|---|---|
| D1 | DPS 记录（单人） | 调试器切到"木人记录：10 秒"，左键；手持字形书（装订 n），打木人 | 回一行：下数、总伤害、DPS、阶段、锚点、÷锚点、档位。随手 Bolt 约 0.8、认真约 0.9、Bolt 满投入 1.0–1.2；档位文字与你打的方式对得上就是对 | 开局 | ★ |
| D2 | 60 秒窗口、蓄力段 | "木人记录：60 秒"，蓄满再放 | 包含蓄力的连续输出，比 10 秒窗口更接近设计里的"满投入" | 开局 | |
| D3 | 换阶段后重测 | 调试器设世界进度（`RebindStagesAll`、"月后进度"类动作）后再测一次 | 阶段名与锚点跟着变（P0…H5），÷锚点仍落在设计档位 | H1 起 | |
| D4 | 木人没了 | 记录中途打死或移走木人 | 回"木人没了，这次记录作废" | 开局 | |
| D5 | 联机 DPS 记录 | 客户端 B 切到动作，左键；B 打木人 | 结果出现在 B 的聊天；木人由服务器生成；两人同时用动作互相覆盖（已知，shortcut 1） | 开局，联机 | |
| D6 | 寒冰／生根／霜凝／晶刺／灵缚／冻结反应在联机里 | 两个客户端，B 对一只普通怪放对应效果的字形（或用带这些效果的链），A 在旁边看 | A 看到的怪被减速且**不抖**（对照：以前会抖）；若觉得减速时怪会"回弹"（见第 4 节权衡），记下来 | 开局，联机 | ★ |
| D7 | 灵缚绳圈联机 | 同上，灵缚（需 M3 效果，肉后） | 非 Boss 被限制在 5 格绳圈内，不抖；Boss 只慢 10% | 肉后，联机 | |
| D8 | 镶嵌盛放、吞谐 | 单人：武器上镶盛放晶（肉后），击杀后；吞谐同理 | 植物熟一阶、不谐值 −4；一个什么都改不了的请求（周围没有可熟植物、格里没有不谐）不占每秒 6 次的闸 | 肉后 | |
| D9 | 盛放／吞谐的闸（只能联机构造） | 联机，B 在一秒内连续触发多次盛放 | 每秒最多 6 次触发；被闸拒绝的那次植物**不会熟**（以前会熟）。一般玩家不会碰到，篡改客户端才会 | 肉后，联机 | |
| D10 | 虚步落点 | 第 7 节四条 | 对实心墙不动，后退 ≤4 格；空中落点会摔 | H4（教徒后）| |
| D11 | 终极冷却进世界清零 | 放一发终极，30 秒内退出再进 | 进世界后立刻又能放；介意就开项加存档 | H4 | |
| D12 | 吞池联机的"池空"回包 | 联机，B 装吞池印，站在存量少的池旁连放 | 池空后 5 秒内不再代付，价格回到全价；服务器没有负数 | H4，联机 | |
| D13 | 碎星追踪的第三方观感 | 联机，B 放碎星，A 看 | A 可能看到碎片直线飞（第 6 节已知差异）；B 看到追踪；伤害正常 | H4，联机 | |
| D14 | 重算器 | `dotnet run --project tools\balance_check -- docs\dev\m5\d-balance-table.md` | 没有解释的 ✗：0 | 任何时候 | |

## 10. shortcut 清单

| # | 限 | 何时升级 |
|---|---|---|
| 1 | `DummyDpsRecorder` 全世界一个记录器，两个玩家同时武装会互相取消（`M5DDebug.cs` 类注释） | 联机测试里两人同测时 |
| 2 | 木人记录是单体读数，不含多目标加成，不是 Boss（没有 10%／6% 账本） | 要测 Boss 账本时用真实 Boss 战 |
| 3 | `balance_check` 的"设计值"是手抄进 `Program.cs` 的（每个 `Series` 的右手边），设计文档改了要手改 | 设计表变动时 |
| 4 | 重算器的"满投入终值"输入（身体×装备×药剂＝设计表"满额来源"列）是设计假想的装备程度，不是代码常量 | — |
| 5 | 重算器按 `Main.hardMode` 等原版静态旗标设阶段，要给 `Terraria.Program.SavePath` 一个临时目录并引用 Newtonsoft.Json 才能让 `Main` 静态构造函数通过；`AspectRegistry` 用反射灌 18 个魔素，同 `tools/rite_matrix` | tML 升级后 `Main` 静态构造变动时 |
| 6 | `balance_check` 的 H1 A 类份额 ≠ 是写死在 `knownReasons` 里的已知差异（原因文字） | 改 R2–R4 的 `MinStage` 或设计后删掉这一项 |
| 7 | 位置回拨守卫：客户端不再做拉回，怪在两次服务器同步之间按全速外推，同步时被拉回（第 4 节） | 联机手测觉得回弹难看时 |
| 8 | `InlayWorld.CanChange` 与 `Ripen`／`Devour` 各写一份判定，要保持同步 | 改了其中一个的条件时同时改 |
| 9 | `c-balance.md` 的"设计对照"是读常量对着 chosen-design 5.3、5.4 对出来的，没有逐个确认常量真被弹幕读到 | C 组或用户手测后 |
| 10 | 池吞的服务器上限是每包而不是每秒（第 6 节） | 想严格时加窗口账 |

## 11. 没做、没查

- **没进游戏，没联机，没跑 `tools/rite_matrix`**（本组不改配方，也没改 C 的文件）。
- **没有做任何平衡实测**；`d-balance-table.md` 只证明"常量与设计表抄写一致"。
- 没读：`SigilSystem` 里全队名额／适应／难度缩放的实现、`CounterKit*` 内部、`m3-glyph-combo.md`（只用到 `ArrangeCap`、`BossBurstShare` 的数）、各 `*Fx.cs`。
- 位置回拨守卫只改了四个 D 的文件；是否有第五个我没 grep 到的（`GlobalNPC` 里用别的写法移动 NPC，例如 `npc.Center +=`）：对 `Content/**`、`Common/**` 搜了 `position -=`、`Center =`、`velocity *=`、`velocity -=`，D 的范围内没有别的 NPC 位置写入（`OffKeyOne.Blink` 已在服务器侧）。
- `UltimateProjs.UltimateNebulaProj` 的吸拉是否会被联机客户端重复做：读到有 `Main.netMode != MultiplayerClient` 守卫，没验证。
- 重算器没覆盖 M3 `m3-glyph-combo` 的页容量表、延迟表，只核了 `SpellBalance` 里读得到的槽数、链长、印位。
- 编码：新文件 UTF-8 无 BOM、CRLF；改的 5 个 `.cs` 编辑后各有裸 LF（编辑工具写入），已统一回 CRLF，见第 12 节检查。

## 12. 检查

| 项 | 结果 |
|---|---|
| `dotnet build --no-incremental` | 见提交时的最后一次结果（0 error CS、0 warning CS） |
| 编译前 | `Get-CimInstance Win32_Process` 查过没有别的 dotnet |
| 编译后 | `dotnet build-server shutdown`；`Mods\` 里本 mod 只有 `ArcaneResonance.tmod`，`enabled.json` 无新条目 |
| `tools/balance_check` | 0 个没解释的 ✗，1 个已知差异 ≠ |
| 编码 | 新增 `.cs`、`.md`、`.csproj` UTF-8 无 BOM、CRLF；5 个改动的 `.cs` 保持原 BOM 状态（无）、裸 LF 0 |
