# M4 整体评审：只读报告

> 范围：main `12f0291`（T0-T5 全部合入）。依据：`docs/dev/m4/plan.md`、`docs/design/m4-systems.md`、`docs/dev/m4/t4-integrate.md`、`t5-integrate.md`、`t5-matrix.md` 等报告。
> 方法：只读代码、文本、反编译留档（`scratch\tmlsrc\NPCIDSets.cs`、`scratch\ar_m4t0\Terraria.NPC.decompiled.cs`）。没有改代码，没有建分支，没有编译，没有进游戏，没有运行 `tools/rite_matrix`。所以下面"没问题"都是读代码得出的，**联机、手感、特效观感一概没有实测**。
> **覆盖说明（先看这个）**：本次约 150 分钟预算内，我逐行读了这些文件：`SkySealRite.cs`、`SkySealProj.cs`、`SkySealSigil.cs`、`PillarResonanceRite.cs`、`PillarSigils.cs`、`SigilSystem.cs`（60-440 行）、`BindProj.cs`、`BindRite.cs`、`AnchorProj.cs`、`WetWoodRite.cs`、`CultistRite.cs`、`CultistRoundGlobal.cs`、`ForbiddenPlayer.cs`、`GlyphVoidProj.cs`、`PoolSwallow.cs`、`UltimateCaster.cs`、`NodeNet.cs`、`NodeTokens.cs`、`CauldronNet.cs`、`InsightSystem.cs`。其余文件（Duke、Empress、Golem、Frost、Martian 的细节，星核晶、以太、立枢、天穹仪式三条、洞见幻觉绘制、镶嵌 U11、药剂、图录页的逐页内容）只做了 grep 和报告对照，**没有逐行读**。这些部分的结论标"未细读"。
> 结果：**必改 0 条**（没有找到会坏档、坏多人、崩溃的确证问题），建议 12 条，手测重点 22 条（第 3 节，带 ★ 的先测）。

---

## 0. 机械检查结果（都跑过，有数）

| 项 | 做法 | 结果 |
|---|---|---|
| 文件规范 | 对 `2e57235..HEAD` 新增或修改的 297 个 `.cs/.hjson/.md/.json/.ps1/.py` 逐字节查裸 LF、BOM；对 64 个修改过的文件对照 `2e57235` 里的 BOM 状态 | `.cs/.hjson/.md/.json` **裸 LF 0、BOM 0、BOM 状态与旧版一致**。唯一例外是 `tools/art/m4_*.py` 六个文件全是 LF（185、158、319、216、292、450 行），不在规范范围（规范只管 .cs、hjson、md），列为建议 S11 |
| `.cs` 孤立 CR | 全仓 `.cs` 查单独的 `\r` | 0 |
| 中英文件配对 | `Localization` 下 `en-US_*` 与 `zh-Hans_*` 的文件名一一对照 | 无缺文件 |
| 图录键 | `python tools/codex_check.py` | 188 页、12 类、zh 1310 键、en 1310 键 |
| 阶段表长度 | `ArcaneZones.cs:36-41` 五个数组 | 都是 8 项；`Stage()` 最大返回 7，`bodyCaps` 一档缺失的问题（plan-review M2）已修 |
| 数值表 | `ArcaneZones.cs:36-41` 对 m4-systems 11.1 | 阶段上限 1.50/1.55、装备区 0.20/0.20、药剂区 0.10/0.10、池旁回魔 6/8，全部对上 |
| RiteKind 号位 | `RiteRecipes.cs` 枚举 | 90-96、98-101、104-119 无重复；`Rebind8 = 95` 避开 73；`GolemBrickWrit 104`、`StillWind 105`、`TwilightVeil 106`、`TrueNameSong 107`、`SkySeal 108`、`WetWoodCurse 109`、`FrostHearth 110`、`MagnetChaosWard 111`、四柱 112-115、通用四式 116-119 |

我自己的一个怀疑，查完证伪了，记在这里免得别人再查：月亮领主核心（398）、头（396）、手（397）、自由之眼（400）在 `NPCIDSets.cs:9087-9120` 只对"混乱（31）"免疫，不是"免疫所有减益"，所以 `SkySealDebuff` 能挂上，不需要标 `IsATagBuff`。教徒（439）才是 `ImmuneToAllBuffsThatAreNotWhips`，`TrueNameCarolDebuff` 已标 `IsATagBuff`（`CultistRite.cs:30-33`），对。

---

## 1. 必改

没有。

我没有找到会坏档、坏多人、崩溃或明显违背设计的确证问题。这不等于没有：第 0 节开头的覆盖说明列了没细读的部分，T6 的手测（第 3 节）才是排雷的主力。

---

## 2. 建议（不阻塞手测；按我认为的重要程度排）

| # | 位置 | 现象 | 建议 |
|---|---|---|---|
| S1 | `Content/Glyphs/PoolSwallow.cs:166-168`（`HandlePay` 的限速）对照 `:102-105`（`Pay` 里换池时 `Flush`）和 `:118-121` | 客户端 `Flush` 已把账清零，服务器若因 `now - lastPay < 30` 丢包，既不扣池也不回"池空"。换池瞬间客户端可能 1 秒内发两包，第二包被丢，那一份耗魔减免白拿。设计 2.4 写的是"超出就截断"，不是"整包丢" | 限速时改成"本包截到 0 但仍回 `PoolEmpty`"，或把第二包的量并进 `lastPay` 窗口。发生概率低，只在两座池之间来回走时 |
| S2 | `Content/World/Nodes/NodeNet.cs:129-136`（`ServerPlace`） | 服务器只查令牌在表里，不查发包人是谁、手里有没有对应的球。令牌是 `Main.rand.Next(1, int.MaxValue)`（`NodeTokens.cs:62-64`），猜不中，所以只有"拿到球的人"能放，实际没有越权口子；但另一个客户端若抄到令牌号（球的 tooltip 显示？）就能替别人放 | 确认球的 tooltip 不显示令牌号。要更严就在令牌里记 `owner`，只让取球的人放（联机里别人拿球代放的需求几乎没有） |
| S3 | `Content/Alchemy/Cauldron/CauldronNet.cs:271-292`（`ServerTransmute`） | `type` 来自客户端，服务器只查它在点金阶梯上，不查客户端真付的是哪种锭。改过的客户端可付 1 根铜锭、报"铅"，换出 9 根锡（记入 `ClientRefunds` 的是它自己说的）。`CauldronNet.cs:36` 的 shortcut 只写了"研究只在客户端查"，没写这一条。这和 M1 评审里"坩埚拒收退款用客户端报的物品"是同一类 | 与 M1 同一决定：合作联机接受就在 shortcut 里补一句；要防作弊就改成服务器先 `ConsumeItem` 再给产物 |
| S4 | `Content/Ritual/Arcana/PillarResonance/PillarSigils.cs:63-71`（`Shoot` 发余烬） | 余烬在**使用者客户端**发，条件只是 `NPC.LunarApocalypseIsUp`，不看这一发有没有打到柱、也不看是否残印。设计 10.1 写的就是"不管有没有克制"，所以与设计一致；但副作用是：月亮事件期间，做 4 个任意的四柱秘印（甚至全是残印）就能凑齐四枚余烬去换天穹封印。余烬原意是"柱还在时你确实来过" | 若想收紧：余烬改成由 `SigilSystem.PillarCounterApplied`（服务器）按真正克制到的那根柱发。要不要改是设计问题，我只报告 |
| S5 | `Content/Ritual/Arcana/BasicBind/BindRite.cs:41`（`BindDebuff.Update`） | `npc.position -= npc.velocity` 在每个端都跑（客户端和服务器）。NPC 位置本来由服务器同步，客户端再自己回拨一次，会和同步位置打架，表现可能是被封锁的怪在客户端上抖动。注释说"和通用领域的 press 一样"，所以若 press 在 M3 手测里没抖就可忽略 | 手测 M4-T5b 时看一眼联机里被封锁怪的抖动；抖就只在 `Main.netMode != NetmodeID.MultiplayerClient` 时回拨 |
| S6 | `Content/Glyphs/UltimateProjs.cs:374`（星云坠 `Pull`） | 直接改 `n.velocity` 并隔 4 刻 `netUpdate`。弹幕在服务器也会跑（`:336` 守了 `!= MultiplayerClient`），所以权威在服务器，没问题；注意 `:368` 排除了 `realLife >= 0`、Boss、`knockBackResist <= 0`，没排除"友好 NPC / 城镇 NPC"，但 `CanBeChasedBy()` 已排除，这点我核过，没问题 | 无。记一笔让手测确认怪被吸向中心时不卡墙里 |
| S7 | `Content/Ritual/Arcana/SkySeal/SkySealRite.cs:64`（`CounterTicks = 40 * 60`）和 `SkySealProj.cs`（封印光柱） | 克制窗口 40 秒是估算（`t1-slice.md` 第 218 行自己写了没实测）。头一轮攻击约 600 刻放一次射线，自由之眼自己有循环。若窗口内头在"别的攻击"、两只自由之眼都还没出，40 秒可能等不到射线，克制白白过期且进入适应 | 手测 ★ 里专门测。若等不到，把窗口放到 60 秒，或让克制在"射线还没出"时不倒计时 |
| S8 | `Content/Ritual/Arcana/Cultist/CultistRoundGlobal.cs:50` | 用 `npc.localAI[1]` 数分身阶段，依据是反编译（报告 `t4-b.md`）。`localAI` 在联机里不同步，但这里只在服务器和单机读，`PostAI` 开头守了 `MultiplayerClient`，所以对。只是 60 秒保底到期后克制自然结束，"2 轮"没数到时玩家看不到差别 | 无改动；手测时看 60 秒内是否真的数到 2 轮 |
| S9 | `Content/Ritual/Arcana/Pumpkin/WetWoodRite.cs:55-56`（注释）与 `:107` | 注释写"projectile 325 (FlamingWood)"，325 是哀木的 **NPC** 号。代码用的是 `ProjectileID.FlamingWood` 常量，所以行为对；只是注释会误导下一个读的人 | 注释改成"projectile `ProjectileID.FlamingWood`" |
| S10 | `Content/Ritual/Arcana/BasicBind/BindDebuff.png`、`BasicAnchor/AnchorDebuff.png` | 已知：两张都是 359 字节的通用图标副本（`t5-integrate.md` 第 4 节 #10）。`PillarSpreadPage.png` 只在 `docs/art/m4/Codex/`，`Content` 下没有任何引用（我 grep 过）。三项都是 M5 美术 | 按已定安排留给 M5；图鉴里四柱页缺合页图属于计划里的"做了一半" |
| S11 | `tools/art/m4_build.py`、`m4_items.py`、`m4_items2.py`、`m4_lib.py`、`m4_sigils.py`、`m4_ui.py` | 全是 LF，没有 CRLF。规范只管 `.cs/.hjson/.md`，所以不算违规 | 要统一就转 CRLF；不转也不影响运行 |
| S12 | 范围外但顺手：`SigilSystem.cs:69-76`（`TeamCounterCap`） | 非必改。四柱走专用路径后，全队上限只剩 Boss 和普通事件用，`1 + 人数/2` 在 5 人以上封到 3，没问题。这条只为说明我核过它与四柱互不影响 | 无 |

### 对照项：m4-systems 的关键规则是否落地（读代码确认）

| 设计条目 | 位置 | 结果 |
|---|---|---|
| 四柱不占全队计数、每柱每次事件 1 次 | `SigilSystem.cs:58,141-142,235-247,275-283` | 落地。`pillarDone` 按塔 `whoAmI` 记，事件结束（`!LunarApocalypseIsUp`）清空 |
| 柱护盾减 25%、下限 1、`SendData(101)` | `PillarResonanceRite.cs:67-92`（`Reduce`） | 落地，客户端不改；`Main.netMode == Server` 才发 101 |
| 星核晶仪式只收满 3 魔素匹配（月总） | `SkySealRite.cs:130-131`（`CoreOk`） | 落地，`Match == sig.Aspects.Length` |
| 天穹封印时序（新月夜、教徒已倒、太空层、120 秒、残印） | `SkySealRite.cs:93-109` | 落地 |
| 路 A：只改一束射线转速、之后克制结束 | `SkySealRite.cs:144-160`（`SlowOneRay`） | 落地，只写新弹幕自己的 `ai[0]`，不写 NPC `ai[]` |
| 射线来源 | `SkySealRite.cs:75`（`Parts`）、`:112-115` | 与 `t1-slice.md` 反编译结论一致：头（396）和自由之眼（400），手不放射线；`Parts` 里仍含手（397），无害 |
| 真名点唱"亮一半"、服务器信客户端的位 | `CultistRite.cs:56-63,153-159`、`CultistRoundGlobal.cs:84-118` | 落地。客户端每 20 刻查一次、变了才发 |
| 吞池：服务器校验距离、量、限速 | `PoolSwallow.cs:150-179` | 落地（见 S1） |
| 月总 6% 与秘印基础效果的 Boss 上限 | `SkySealProj.cs:118-127` | 用了 `ArcanaBossCap`，一击 |
| 终极字形 30 秒冷却、同次松手取 10% 账本与 6% 的小者 | `UltimateCaster.cs`、`UltimateProjs.cs:17-101` | 落地，账本不同步（弹幕客户端权威） |
| 虚步瞬移走原版 `TeleportEntity`、混沌状态 | `GlyphVoidProj.cs:97-105` | 落地；落点查 `Collision.SolidCollision` 和 `CanBeTeleportedTo` |
| 点金：10→9、需 5 点律、不谐 +20 | `CauldronRecipes.cs:21`、`CauldronNet.cs:271-292` | 落地（见 S3） |
| 节点移植：令牌表、超时回位、存档、每日 2 次、水下不动 | `NodeTokens.cs`、`NodeNet.cs:78-130` | 落地；令牌随世界保存，读档时扣掉关机时间 |

### 计划项落地清单（第 1 条要求）

| 类别 | 计划 | 落地情况 |
|---|---|---|
| 秘仪 | 13 个：古砖密令、静风咒、暮光帷幕、真名点唱、天穹封印、湿木咒、炉心、磁乱结界、四柱共振×4（算 1 套）、通用四式（算 4）| `RiteKind` 104-119 全有；`Content/Ritual/Arcana/` 下各有目录 |
| 事件封印 | 湿木、炉心、磁乱 | 有；T5-a 按报告齐全 |
| 四柱共振 | 四行 | 有，四种余烬也有 |
| 通用秘印 | 封锁、镜像、锚定、唤引 | 有；通用封锁和锚定我细读过 |
| 半成品（已知） | 四柱合页图、`BindDebuff.png`、`AnchorDebuff.png` | 确认：见 S10 |
| 其余 M4 物品系统（星核晶、以太、贤者之釜、立枢、天穹仪式三条、饰品、药剂、洞见、禁忌字形、终极字形、吞池） | 计划 T0-T3 | 文件都在（见 `git diff --diff-filter=A` 的清单），**未细读**；`t5-matrix.md` 称 0 ✗ 0 ⚠ |

### 三态解锁、hjson 键

- 图录键数 `codex_check.py` 通过（1310 对 1310）。**三态（隐藏、可见未解锁、已解锁）的实际行为我没有验证**：那要读 `CodexIndex`/`CodexRegistry` 的可见性计算和每页的 `See` 链，本次没做。这一项请 T6 手测时从"教徒前打开图录，应看不见月总、四柱、星核晶三页"开始查。
- 我自己写的"键对键"脚本对 hjson 嵌套/数组的解析不完整，数字不可信（报 332 缺项，多数是我的解析器没处理数组键），所以以 `codex_check.py` 为准，没有引用我的脚本结果。

---

## 3. 手测要点（★ 的先测）

联机项需要两个客户端，其中一个中途进服。

1. ★ **天穹封印整条线**（`t1-slice.md` 第 6 节有调试器动作）：星核仪式 → 月亮事件 → 四柱共振四根 → 四枚余烬 → 新月夜太空层布阵 → 打最后一根柱 → 月总降临 → 鼠标指头放秘印 → 看台词、下一束射线是否明显转慢、再下一束是否恢复。若 40 秒内等不到射线（S7），记下是哪种攻击在占时间。
2. ★ 四柱：单人连续对四根柱各放一枚，每根都应只少 25%（100 → 75 → 50 …，下限 1）；同一根柱放第二枚应无效且不占全队计数；事件结束后下一次月亮事件应重新可用。
3. ★ 联机：第二个客户端在柱被削后才进服，柱护盾值应与服务器一致（消息 101，`t1-slice.md` 已读码确认，但没实测）。
4. ★ 余烬（S4）：做一个残印的四柱秘印并在月亮事件里用掉，确认会掉余烬；事件外用掉，应提示"柱不在"且不掉。
5. ★ 真名点唱：扫地牢口的信徒、弓手（各一次）、听学者传闻，数到 4 枚；用调试器"点亮"对照；联机时服务器要信客户端的位，用另一个客户端的号做阵看是否被拒。
6. ★ 吞池：站在魔力池 8 格内放字形，池存量应按 20% 减；两座池来回走（S1）；服务器端池空后 5 秒内不再代付。
7. ★ 终极字形：蓄满松手时冷却好了会自动放；对 Boss 一次松手总伤害不超过 10% 最大生命，终极本身不超过 6%。
8. ★ 点金：10 铅锭 + 5 点律 → 9 锡锭；背包满时产物掉在脚边，锭不被吞；联机再做一次。
9. ★ 节点移植：取一个节点，30 分钟内放回别处；关世界再进，球仍可放，超时则回原位；每游戏日 2 次。
10. ★ 湿木咒：南瓜月里对哀木放，火焰应少 29%、剩下的伤害 ×0.7；非南瓜月放应只有基础效果。
11. 炉心（霜月）：回血、保暖、冰冻免疫只对自己的玩家生效；联机里别的玩家不受影响。
12. 磁乱结界：军官护盾被打掉后再生的那个一半不出；飞碟核心减速 20%。
13. 通用封锁：普通怪定身 1.5 秒；联机看被封的怪是否抖动（S5）；Boss 只慢 10%。
14. 通用锚定：20 秒、半径 20 格、怪慢 20%、本方玩家不被击退；非 Boss 才慢。
15. 通用镜像、通用唤引：效果与设计表对照（本次未细读）。
16. 静风咒（猪龙鱼公爵）：龙卷箭与龙卷寿命减半；无风天时才能做。
17. 暮光帷幕、古砖密令（皇后、石巨人）：设计里的丢弃率与免疫时长。
18. 洞见：满档时幻觉不应出现在怪 8 格内；"溢"档每次禁忌字形扣 3% 生命、低于 30% 不能放；静谧护符把它减到 1.5%。
19. 禁忌字形六个：逆时（第二次 ×0.5）、虚步（混沌状态内再用扣 10%）、群盲（Boss 无效）、噬灵（每秒最多吸 2 缕）、星蚀（柱 3 秒）、名之缄（耗魔改耗生命）。
20. 星核晶：做出月总、石巨人、光之女皇三种；放进融晶、淬晶、铸符、调律塔应被拒收；存档读档后第三个魔素还在；联机堆叠不合并不同星核。
21. 图录：教徒前应看不到月总、四柱、星核晶；教徒后逐步出现；点关键词跳转；悬停卡片不被屏幕边缘裁掉。
22. 240 Hz 显示器下，弹幕的转速、衰减、特效时间应与 60 Hz 一致（`t5-integrate.md` 第 6 节 #8 已列）。

---

## 4. 没做、没查

- 没有编译、没有进游戏、没有运行 `tools/rite_matrix`；下游报告里的矩阵结果（`t5-matrix.md`：90 格全 ✓）我没有复跑，只引用。
- 第 0 节的覆盖说明列了没细读的部分，其中包括 Duke、Empress、Golem、Frost、Martian 的 `*Rite.cs`/`*Proj.cs`，星核晶、以太、立枢、天穹仪式、洞见幻觉、禁忌字形的其余五个、终极字形的四个弹幕的绘制与判定、镶嵌 U11。
- 三态解锁、研究笔记门槛、图录 `See` 链没有读代码，只信 `codex_check.py` 的键数。
- 原版事实只核对了月总（头/手/自由之眼的 debuff 免疫、射线来源）、教徒（免疫、`localAI[1]` 计数）和 `LunarApocalypseIsUp` 的置位处；`t4-a`、`t5-a` 报告里的其余反编译结论我没有复核。
- 数值只对了 `ArcaneZones` 的五张表、吞池 20%/25%、点金 10→9、终极 30 秒 / 6%、虚步 0.6 系数；4.4 终极字形每个的单发数值、U11 以太、镶嵌新效果、药剂 +10% 没有对。
