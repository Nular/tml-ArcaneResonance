# M3 第三轮 T6：只读评审报告

> 范围：main `399d4ac`（T5 集成报告）对 `cd603f0`（第三轮计划提交，T0 之前）的全部差异：453 个文件、约 2.7 万行新增，其中 `.cs` 168 个。
> 依据：`docs/dev/m3/round3-plan.md` 2.1、2.7（T6 行）、第 3 节、第 6 节；`round3-plan-review.md`；t0、t1-slice、t2-a…g、t3-integrate(-2)、t4-a/b/integrate、t5-a/b/integrate 各报告；`docs/design/copy-style.md`。
> 方法：只读代码、文本和报告。没有改代码，没有建分支，没有编译、打包，没有进游戏，没有运行 `tools/rite_matrix`（它要先有编译好的 `ArcaneResonance.dll`，也会写 `tools/rite_matrix/bin`）。所以下面所有"没问题"都是读代码得出的，**联机、手感、特效观感一概没有实测**。
> 结果：**必改 4 条**，建议 14 条，手测重点 ★ 26 条（第 5 节）。

---

## 1. 必改

### M1 魔力池读旧档会丢存量魔力（存档版本升了，没写迁移）

- 文件：`Content/Mana/ManaPool.cs:35`（`SaveVersion = 2`）、`:304-310`（`LoadData`）。
- 现象：T2-A 把魔力池存档从 1 升到 2，`ArcaneSave.Read(tag, "data", SaveVersion, t => {...})` 没传 `migrate`。`ArcaneSave.Read`（`Common/Save/ArcaneSave.cs:49-54`）遇到旧版本又没有 `migrate`，就记一条警告、返回 false、**不读**。结果是 M2 及更早的世界里每一座魔力池读档后 `Stored` 变 0（`Level`、调谐槽本来是 v2 新字段，没影响）。不报错，不崩，但是存量魔力悄悄丢了；T2-A 报告注释写"v1 saves only hold stored: 它们读成 0 级、空槽"，意图是读旧档，行为却是丢弃。
- 建议改法：`ArcaneSave.Read(..., migrate: (t, from) => true)`（v1 的 `stored` 键没变，v2 新键读不到就走默认）。同类自查：本轮升版本的模块只有 `CrystalData`（有 `Migrate`）、`GlyphBook`（v5，有 `migrate`，已核）、`ManaPoolTE`（缺），其余新模块都是 v1 新增。

### M2 锈蚀雨：领域的护甲 −15 和克制的体节护甲 −15 叠加，超出克制的 15 点上限

- 文件：`Content/Ritual/Arcana/RustRain/RustRainFieldProj.cs:275-286`（`RustMetalGlobalNPC.ModifyIncomingHit`，`Covers` 为真就 `Defense.Flat -= 15`）；`RustRainRite.cs:103-104`（克制对每节体节 `CounterKit.Mark(type, buff, 0f, 15)`）；`t4-a.md` 第 2 节预算表第 2 行、shortcut #3 已写明要 T6 判。
- 现象：毁灭者体节防御 30，两条来源相加变成 0。T4-a 自己算的数：100 点一击在普通模式多 +18%、专家 +29%（只领域是 +9% / +14%）。这两条都不进四个乘区，也不受 `ArcanaBossCap`（那只管"弹幕造成的伤害"，削护甲不是伤害）。对照两条设计线：① `CounterKit.MaxDefenseLoss=15` 是"一次克制最多削 15"，领域是另一条来源，等于绕过它；② chosen-design 4.7"通用效果对 Boss ≤ 最大生命 6%"，领域不造成伤害，但它对打向 Boss 体节的**所有来源的伤害**（含非本 mod 武器）放大 +9%～+14%，20 秒内按 DPS 3k 的玩家折算已经接近 6%，还没算克制那一份。
- 建议改法（一行）：`RustMetalGlobalNPC.ModifyIncomingHit` 里，对 Boss 体节（`RustMetal` 里 134/135/136，或 `npc.realLife >= 0` / `BossFight.Counts`）：领域不生效，或者克制减益在身时领域不生效（`CounterKitNPC.Active(npc, …)`）。二选一，推荐前者：领域只对小怪、盔甲类（盔甲骷髅、被附身的盔甲、宝箱怪、火星机器）生效，Boss 的护甲只由克制管，数字和图录"护甲 −15"就一致了。图录两页（`Codex.M3ArcanaRustRain.hjson` 笔录）要同步改一句。

### M3 镶嵌 U2「棱镜」折射 70% 伤害，实际约 +11.7% 输出，却记为不占伤害区的 B 类

- 文件：`Content/Inlay/InlayPlayer.cs:38-39`（`PrismEvery = 6`、`PrismRatio = 0.70f`）、`:404-423`；`Content/Inlay/InlayEffects.cs:55`（`Set(InlayEffect.Prism, InlayClass.B, …)`）；`t2-f.md` 第 7 节偏差 3 点名要 T6 判。
- 现象：每第 6 次主弹幕命中折射一发 70%，平均每发弹幕多 0.7 / 6 ≈ **+11.7%** 输出。计划 6.2 把镶嵌 A 类（吃伤害）每件限在 ≤ 3%（U1 2.5%、U6 2%、U8 3%、U9 3%），B 类定义为"不直接加输出"。U2 是 B 类却加了约 4 倍于 A 类上限的输出，而且只吃弹幕武器，和装备区上限（H1～H2 12%、H3 16%）完全没有关系，等于一条没记账的乘区外来源。
- 建议改法：二选一。① `PrismRatio` 降到 `0.18f`（0.18 / 6 = 3%，和 A 类上限一致），类别仍写 B 也不再矛盾；② 改记为 A 类（`InlayClass.A`），份额 3%，`PrismRatio` 同样 0.18，让 `InlayGlobalItem.TotalBonus` 的区内核算能看到它。推荐 ①，改动最小；图录 `inlay.effects` 页里"70%"要同步成"18%"（`Codex.M3F.hjson`）。

### M4 图录写错原版物品名：「光之魂」应为「光明之魂」

- 文件：`Localization/zh-Hans_Mods.ArcaneResonance.Codex.M3E.hjson:43`、`:79`（地利融晶·光的祭品、共鸣特性的催化剂）。
- 现象：原版中文名是"光明之魂"（`ItemID.SoulofLight`）。主文件 `Codex.hjson:32、1822` 和 `Codex.M3ArcanaTwinPrism.hjson:5、24、28` 都写"光明之魂"，只有这两处写成"光之魂"，同物异名；照着"光之魂"找不到东西。
- 建议改法：两处改成"光明之魂"（英文侧 `Soul of Light` 不用动）。顺手查：`Codex.M3C.hjson:6、15、20` 把"世纪之花"缩成"世纪花"，其余页都写全名（原版是"世纪之花"），建议一并改成全名，见建议 S9。

---

## 2. 建议（不阻塞 M3 手测；按建议顺序）

| # | 位置 | 现象 | 建议 |
|---|---|---|---|
| S1 | `Content/Inlay/InlayWorld.cs:134-139` | `Apply` 先 `Ripen/Devour` 改了世界，再 `InlayTriggers.ServerTake(who)`，后者拒绝时直接 `return false`：世界已经变了，`lastAt`、每格每分钟计数都没记。服务器的保护链（2 次/秒、每秒 6 次触发）因此在 `ServerTake` 满时失效 | 把 `ServerTake` 提到 `Ripen/Devour` 之前（或先问"能不能改"再改）。篡改客户端才会碰到，不是手测项 |
| S2 | `Content/Ritual/Arcana/RustRain/RustRainRite.cs:64`、`t4-a.md` 第 2 节 | 探测器那笔（6.2 末行）的结论见第 3.2 节：**保持 0.5，不必降到 0.3** | 只需把 t4-a、计划 6.2 里"比设计强"改成"最多少放被挡掉那部分，上限是体节数"的准确说法；图录那句"探测器少放出一些"不变 |
| S3 | `Content/Glyphs/GlyphRayProj.cs`、`GlyphOrbitProj.cs`、`GlyphFamiliarProj.cs` | 三个新字形弹幕的绘制没有读 `FxQuality`（只有 `FxSafety.Intensity`）。FX 设置的低档/中档下它们的亮度、层数不变，射线是整条贴图条铺满长度 | 在 `PreDraw` 里按 `FxQuality` 减层数（射线只画最外层辉光和核心两层；环绕的符文数不变，逻辑不能动）。这是用户明确要过的"多档位" |
| S4 | `Content/Ritual/Arcana/TwinPrism/TwinPrismProj.cs:37`、`t5-a.md` shortcut 3 | 折射的 6% 预算是 `internal static ArcanaBossCap SharedCap`，每次新施法 `new` 一份。同一客户端两张秘印先后施放时，旧弹幕还在飞就共用较新的预算，旧那份的已用值被丢掉，读代码推断最坏可到 12%（未实测） | 把预算放进导演弹幕自己（静态表按 `Projectile.whoAmI` 取），弹幕死后释放 |
| S5 | `Content/Ritual/Arcana/TuneToll/TuneTollRite.cs:244-256`、`t5-b.md` shortcut 8 | 调律长鸣靠"读 `DiscordRift` 每刻 ai[0] 减 1 再加回 0.4"；T2-C 将来改计时方式就会静默失效，两边都没有对照注释 | 给 `DiscordRift` 暴露一个 `static float SpawnIntervalMult`，调律长鸣写它；至少在 `DiscordRift.AI` 的递减处加一行"TuneToll 依赖这里每刻 −1" |
| S6 | `Localization/*Codex.M3ArcanaSeaVeil.hjson:12`、`Codex.M3E.hjson:97`、`Codex.M3F.hjson:59` | 写了"玩家"（copy-style 第 8 节"谈游戏本身"禁用词），学者不知道玩家 | 改成"你们""同行的人""打过的人" |
| S7 | `Localization/*M3C.hjson:14`、`Codex.M3C.hjson:35、57`（失谐游魂） | "失谐"在词表里明令不写（定名是"不谐"） | 怪名改成"不谐游魂"；`DiscordGhost.DisplayName` 与图录两处同改，英文不动 |
| S8 | `Localization/*M3ArcanaGearLock.hjson:2、3`、`…CrystalGuard:2`、`…RustRain:2`、`…TuneToll:2`、`…Withering:2`、`…SeaVeil`、`M3C.hjson:26` | 感叹号：copy-style 第 8 节只给酒保口吻。克制台词是首次一条聊天栏广播 | 把"！"换成"。"（M2 已有的克制台词先对照一遍口吻再定，如果 M2 已经用了"！"就保持一致，这条降为不改） |
| S9 | 同物异名：`Codex.M3C.hjson:6、15、20` 的"世纪花" | 全仓其余处写"世纪之花" | 改全名 |
| S10 | `符文片` 全名（`M3F.hjson`、`Codex.M3E/M3F` 约 20 处） | copy-style 7.1 第 1 版就指出"符文"与"字形"打架，建议叫"铭片"，定名权在体系设计，至今没人定 | M3 手测前不改（要动物品名与研究名）；M4 开工前让体系设计定一次，别拖到 M5 |
| S11 | `Localization/zh-Hans/Mods.ArcaneResonance.hjson`（缺 `Items.ArcaneDebugger.Modes.PageTest`、`PageTestDone`） | 中文主文件里没有这两个调试器键，英文侧是 tML 自动生成的空值；中文客户端看到英文默认值或空 | 补两条中文（调试用，不急） |
| S12 | `tools/art/m3r3_tuning.py`（53 个 LF、135 个 CRLF 混用）；其余 `tools/art/m3r3_*.py` 纯 LF | 脚本不在"新 `.cs/.md/.hjson`"规则里，混用的那个会让 git 报行尾警告 | 统一成 LF（项目 `.py` 先例） |
| S13 | `ArcanaBossCap` 与 K1 部件 | 机械骷髅王手臂、世纪之花钩索不是 Boss NPC，基础效果不受 6% 上限，已知并写了图录（t0、t1、t4-a）。齿轮卡锁的符文弹幕对手臂本身有 24 点基础伤害 | 接受。M5 统一把 K1 部件算进母体预算时一起处理 |
| S14 | `Content/Ritual/Purify/PurifyRite.cs:110-115`、`Content/World/DiscordLand.cs`（`QueueRestore`） | 世纪之花后净化半径 80：`Complete` 的清不谐循环已经用 `reach`（80），`QueueRestore` 又对外圈（40～80 格的灵气格）再扣一次 `Calm`。外圈实际扣 2 × 500，图录 `Codex.M3C.hjson:15` 写的是 500。`AddDissonance` 负数夹到 0，所以只是多清，不出错 | 二选一：删 `QueueRestore` 里给外圈再扣一次的那段；或图录改成"外圈扣得更狠"。推荐删代码，数字就和图录一致 |

---

## 3. 逐项核对

### 3.1 联机：每个新系统的权威与同步（要求 1）

| 系统 | 谁算数、谁同步 | 单机才成立的地方 |
|---|---|---|
| 调律塔、调谐池、深池（`TuningNet.cs`） | 服务器校验：发送者存在且没死、14 格内、实体在该坐标、晶体由 `CrystalData.Read` 过滤、阶段门再查一遍；拒绝时 `ClientRefunds` 退货。改完 `Sync()` | 无。弱点：付费物品与所发晶体是否一致服务器无从核对（先付后发，M2 起的模型），只有改包的人会用 |
| 塔网、矿石再生（`TuningNetwork.cs`、`OreRegrowth.cs`） | 服务器算；改方块后 `SendTileSquare`；`MultiplayerClient` 直接返回 | 无 |
| 奥术林地（`GroveWorld.cs`、`GroveAltar.cs`） | 服务器分批转方块，每批一次 `SendTileSquare` + 一个特效包；祭坛走 `TileEntitySharing` | 还原任务不存档（t2-b shortcut），重启丢；单机同样 |
| 不谐扩散、不谐潮（`DiscordTideSystem*.cs`） | 服务器算状态，`TideMsg.State` 下发，进服由 `NetSend` 带；裂隙 NPC 走 `SyncNPC` | 走调者闪现特效只在主机可见（t2-c 已写） |
| 镶嵌世界效果（`InlayWorld.cs`） | 客户端发请求，服务器核速率、持有物、距离 30 格、冷却、每格每分钟 6 次 | 校验顺序见 S1 |
| 镶嵌命中类效果（`InlayPlayer.cs`） | 命中者客户端算，与 M2 弹幕一致 | U9 标记、R3、G6 只对发起者自己的命中生效，队友不吃（t2-f 偏差 7），联机时和设计"同一 Boss 一个标记"自然一致 |
| 字形新形（射线/环绕/召唤/相位）和印位 | 拥有者客户端施法、弹幕客户端权威；书存档 v5，`NetSend` 带印位字节 | 契约扣血用 `netLife` 同步；回响重放在本地排队，不发包（与"重放不递归"一致）|
| 秘仪 10 个（T1、T4、T5） | 签名、克制上减益、K1 补部件、K2 选目标、K4 范围：服务器 / 单人（`SigilSystem.ServerCast`）；弹幕伤害与 6% 预算：放印玩家的客户端；`ArcanaMsg.Event` 只用 212，`Request` 213 没人用 | 折射包只发给使用者（`PrismLaserGlobal.cs:84-96`），接收端自检 `owner == myPlayer`、数值有限、速度钳 32、伤害钳 500，写得对 |
| 晶体/融晶等工艺（`CraftRites.cs`） | 服务器 / 单人在 `RiteCoreTE.Update` 里 `Finish`，`Produce` 只在服务器跑；工件走 TE 同步（`ItemIO.Send`） | 无 |
| 乘区阶段表 | `NPC.downed*` 与 `Main.hardMode` 在联机时已同步到客户端；池旁回魔：服务器扣 `ceil(regen)/秒`，客户端按 `regen/60` 每刻加，两端读同一个 `Stage()`（`ManaPool.cs:284`、`:529`） | 无 |

网络号核对：`RiteKind` 45 个值无重复（73–77 制作、80–89 M3 秘仪、96 林地祭坛）；`TuningMsg` 196–198、`GroveMsg` 200、`TideMsg` 202/203、`InlayMsg` 208、`ArcanaMsg` 212/213 都在 T0 号段内，没有越界，K1–K4 的 192–195 没用（t0 已记）。

### 3.2 乘区、阶段上限与锈蚀雨探测器（要求 2）

**第 6.1 节逐行对 `Common/Players/ArcaneZones.cs:30-36`：**

| 阶段 | 计划 | 代码 | 结果 |
|---|---|---|---|
| P0 / P1 / P2 阶段上限 | 1.25 / 1.30 / 1.35 | `stageCaps[0..2]` 同 | 对 |
| H1 | 1.40，身体 26%，装备 12% | `1.40`、`0.26`、`0.12` | 对 |
| H2（三机械 Boss） | 1.42，身体 30% | `1.42`、`0.30`，`Stage()` 判 `downedMechBoss1 && 2 && 3`（`:111`） | 对 |
| H3（世纪之花） | 1.45，身体 33%，装备 16% | `1.45`、`0.33`、`0.16` | 对 |
| 肉山后到月亮领主后 | 表里没有 | 第 7 档 `1.50`（M2 旧值）配 H3 区上限，`:31` 有 shortcut 注释 | 计划表没写这一行；代码保持 M2 值，不降，接受（建议把它补进 6.1 表，免得 T7 误以为多出一档） |
| 药剂区 | 8% | `PotionCap = 0.08f`，同时最多 3 个来源取最高 | 对 |
| 环境区 | [−10%, +12%]，在截断之外 | `EnvFloor = −0.10f`、`EnvCap = 0.12f`，`Compose` 里 `× (1 + env)` | 对 |
| 非魔法 | `min((1+装备)(1+药剂), 1.20)` | `NonMagicCap = 1.20f`，`Compose(…, false)` | 对 |
| 回魔（池旁） | P0–P2 2、H1 4、H3 6 | `poolRegens = {2,2,2,4,4,6,6}`（H2 保持 4）；`ArcaneLimits.MaxManaRegen` 读它；施法耗魔预算 `CastBudgetRegen = 2f` 常量 | 对（H2 档计划没单列，取 H1 值，合理） |

调用点：`SpellCaster.DamageZone`（`SpellCaster.cs:65`）、`InlayGlobalItem`/`InlayPlayer.ModifyWeaponDamage`（`:144`，魔法武器 `Compose(0, 装备, 药剂, 0, true)`，其余 `Final(false)`）、`CircleAmpGlobal` 都走 `Compose`，没有绕过的地方。`Compose` 自己对身体、装备、药剂、环境各夹一次，所以调用方传原始和是安全的。

**第 6.2 节新来源：**

| 来源 | 计划份额 | 代码核对 | 结论 |
|---|---|---|---|
| 印位·回响 | 身体 +3%（6% 概率重放 50%） | `SpellBalance.cs:149-151` 同；重放不进身体区，是期望值 3% 的额外伤害，注释写"计入而非累加" | 与 H1 区内合计 23（研究 15 + 书芯 8）+ 3 = 26 对得上 |
| 印位·契约 | 身体 +3%，扣 3% 最大生命，<50% 不能放 | `SpellBalance.cs:159-161`、`SpellCaster.cs:153、336-349`；`PayPact` 至少留 1 点，不会致死；`DamageZone` 用 `sealBody` 单加，没有和 `GlyphPlayer.PostUpdateEquips`（`:24`）重复入账 | 对 |
| 超载 | 0（DPS 中性） | `StageFactor(4)` = `min((D+120)/D, 6)`，魔耗 ×5，只在页带该印时 `:157` 放开到 4 | 对 |
| 阶 4 书芯 | +12%，取代不叠 | `BookCore.BodyBonus`：阶 4 取 `BookCoreTier4Bonus`（12%）按品质折，不与阶 3 的 8% 叠 | 对。H1 前拿到阶 4 也会被 `BodyCapNow()` 夹住 |
| 秘药 | 药剂 +8%（H2 起，前为 5%） | `M3Potions.cs:122-137`，`Stage() >= 4` 才 8%，否则 `EarlyBonus` | 对 |
| 镶嵌数值每孔 +2%、A 类每件 ≤ 3% | 见计划 | 区内由 `Compose` 夹到装备区上限 | **U2 棱镜是例外，见 M3** |
| 调谐池同魔素 −10%、特性共鸣 −15%、汲池 −5% | 耗魔减免 35%，较大者不叠 | `SpellCaster.CoreCut`（`:80-108`）：书芯一侧 `BookCore.ManaCut`（共鸣替代 −10%→−15%，汲池 +5%），池一侧 `LocalCutOf`，两侧取 `Max`，最后 `ClampManaCut` | 对 |
| 秘印、镇印 ≤ 6% | `ArcanaBossCap` | 本轮新弹幕全部走 `ArcanaBossCap`（`ForkChimeProj`、`DomainFieldProj`、`WitheringFieldProj`、`GearLockRuneProj`、`TwinPrismProj` 用 `SharedCap`、`FalseSunProj`）；只有 `RustRainFieldProj` 没有，因为它不造成伤害，但它削护甲，见 M2 | 其余对 |

**探测器少放（6.2 末行，单独核）。** 结论：**接受，`ProbeDrop` 保持 0.5，不降 0.3。** 依据：

1. 原版（`NPC.HitEffect`，`t4-a.md` 第 1 节行号）在 `ai[2] == 0` 且命中 1/25（机械女王在场 1/50）时，**先置 `ai[2] = 1` 再 `NewNPC` 探测器**。即不论有没有克制，一节体节一生最多放一只探测器（`ai[2]` 没有别处重置）。
2. 克制拦的是"这一只"，被拦的那节因此不再放。与不克制相比，少的不是"整场的探测器"，只是**克制期间本来会放的那几只**。上限是 20 秒（专家 16、大师 13）窗口内被命中且抽中的体节数。毁灭者约 80 节，窗口内每节被打中的次数有限（一般个位），每次 1/25，所以窗口内抽中的约是个位到十几，拦一半，少放几只。
3. 同一个 Boss 同一时间只有一个克制，有"适应"和全队上限，一场打下来通常只有 1～2 个窗口。
4. 探测器一只 ~50 血，打得很快，不入 6% 预算也不影响数值平衡。所以 T4-a "比设计的概率 −50% 强" 说得过头：窗口之外的体节不受影响，总数仍由 `ai[2]` 的一次性规则封顶。
5. 规则本身的联机细节：`CounterKitSummons.OnSpawn`（`CounterKitRuntime.cs:223-242`）在服务器 `NewNPC` 里、发包之前把它关掉并 `SyncNPC`，来源判 `EntitySource_Parent`，K1 每 10 刻补体节减益。读代码没发现问题，T4-a 也没有实测，列入 ★。

### 3.3 特效判读（要求 3）

- 新弹幕和 NPC 绘制都走 `FxSafety.Intensity` 或 `FxColor.Glow`；大法阵画在 NPC 后面只画线；世界粒子不挂在移动的 Boss 上（锈蚀雨、棱镜、海雾帷、调律长鸣的克制外观画在 `GlobalNPC.PreDraw` 里，符合"Boss 身上不生世界粒子"）。
- 未读 `FxQuality` 的新绘制：`GlyphRayProj`、`GlyphOrbitProj`、`GlyphFamiliarProj`（建议 S3）。其余用粒子的新文件都读了 `FxQuality`。
- 不挡怪和敌弹：只能靠观感判，读代码看不出。射线贴图条 `GlyphRayProj.cs:137-153` 以 `tint = look.Core(k * 0.8f)` 铺满整条光束，射线穿过的怪会被它盖住；`HalfWidth` 的值要手测看看。★ 列入手测。
- 原始 `Dust.NewDust` 只在 `InlayEffectProjs.cs` 有 3 处，且该文件读了 `FxQuality` 和 `FxSafety`。

### 3.4 240 Hz（要求 4）

**新方块的悬停行（`HoverLine.Remember()`）逐类：**

| 类 | 文件 | `MouseOver` 里 `Remember()` | 说明 |
|---|---|---|---|
| `ManaPoolTile`、`DeepPoolTile`（基类 `PoolTileBase`） | `Content/Mana/ManaPool.cs:380-389` | 有（`:385`） | 深池继承，同一个函数；悬停行追加 `ManaPoolTuning.HoverLines(te)` |
| `TuningTowerTile` | `Content/World/Tuning/TuningTower.cs:186-200` | 有（`:191`，在 `te == null` 提前返回之前） | |
| `GroveAltarTile` | `Content/World/Grove/GroveAltar.cs:195-203` | 有（`:200`） | |
| `MithrilCrucibleTile` | `Content/Alchemy/MithrilCrucible.cs:85-96` | 调 `base.MouseOver`（`CrucibleTileBase`，`Crucible.cs:255`），再追加一行 | 对 |
| `CrystalClusterTile`（改动） | `Content/Alchemy/Crystals.cs:394-407` | 有（`:400`） | 对 |
| `GroveGrassTile`/`GroveStoneTile`/`GroveLeafTile`（`GroveTileBase`）、`Discord*Tile`（`DiscordTileBase`） | — | 没有 `MouseOver` | 不设悬停行，不需要 |

没有找到漏掉的：全仓所有设 `cursorItemIconText` 的 `MouseOver` 都先调 `Remember()`（包括老类）。`MouseOverFar` 只在需要的几个类里写（RiteCore、Crucible、Herb、Bloom），池、塔、祭坛没有，与它们之前的行为一致。

**刻与帧：**

- 在全部新增/修改的 `.cs` 中扫了 `PreDraw`、`PostDraw`、`DrawEffects`、`DrawSelf`、`Draw*` 方法体内的状态推进（`++`、`+=`、`-=`、对 `ai[]`/`rotation`/`frame`/`position`/`velocity`/`timeLeft` 赋值、读 `Main.*` 时间后赋给字段）：命中仅 3 处且都是局部变量计数（`GlyphAssemblyUI.cs:782` 的 `summaryLine++`、`SeaVeilFx.cs:183`、`TuneTollFx.cs:173` 的 `marks++`）。**没有在 Draw 里推进状态的地方。**
- 计时来源：新代码用 `Main.timeForVisualEffects`（60/秒，按刻）、`GlobalTimeWrappedHourly`（真实时间，只用于画面）、`Age`（由 `timeLeft` 算，按刻）；`DiscordRift.AI`、`DiscordTideMonsters.cs`、`OffKeyOne.cs`、`GroveCreatures.cs` 里的 `NPC.frameCounter++` 都在 `FindFrame`/`AI`（游戏刻）里，不是绘制帧；`TuningTower.cs:152-160` 的 `AnimateTile` 用 `frameCounter` 是原版接口，按刻。没有用 `FrameClock` 的地方不需要它（`UiTick`、`HoldMouse`、`RealDelta` 只给界面和随速度变化的转动用，本轮新界面 `DiscordTideUi`、`GlyphAssemblyUI` 的新部分没有越界）。
- 边界：`CodexPlayer.PostUpdate`（`:102`）用 `Main.GameUpdateCount % 20`，暂停时不跑，无害。T4、T5 的几份报告都写"没有新方块、240 Hz 未实测"，与上面一致。

### 3.5 选配方矩阵（要求 5）

读了 `tools/rite_matrix/Program.cs`（320 行）、`RiteDiagram.PickRecipe/PickAmong`（`RiteDiagram.cs:199-248`）和 `t0-base`、`t4-a`、`t4-b`、`t5-a`、`t5-b` 的矩阵文档：

- 新顺序是 工件 → 祭品齐全 → 阵核通过 → 去掉拒绝阵核的 → 天时 → 地利 → 注册序，`Fallback`（通用领域）只在剩下的都是 `Fallback` 时才赢。读代码与 t0-base 的描述一致；35 条必测情形没有 ✗。
- 漏格（矩阵不覆盖，或者覆盖得靠桩）：
  1. **桩与真配方没有机器对照。** 矩阵里每个配方的阵核、祭品、天时、地利是手抄的条件（`Program.cs:45、100-129`），例如 `FusePair() => true`（`:111`）把融晶的真实判据 `CrystalCraft.TryFuse` 当成永远成立，`Site` 用字符串（`site.Contains("hallow")`）代替真的 `HallowedGround(te)`。改了真配方，矩阵不会红。建议 M5 前加一个游戏内调试器动作"报告会选哪条配方"（通用领域已有，t4-b 第 5.4 节），其余秘仪也能用，比再加桩有用。
  2. **"两套祭品都带"的格子只有几条。** 已知限制写在 t4-a 第 12 号、t5-a 第 12 号：同带两套祭品、阵核两边都接受时，注册序在前的赢（锈蚀雨先于重山印，伪日轮先于镜光帷幕，矩阵 #23、#28）。玩家的补救是别带另一套祭品，图录里已经有"要布镜光帷幕，别带金锭和火焰花"一类句子（t5-a）。接受，列入 ★。
  3. **七曜台（`QiyaoAltar`）上的 6 条制作配方 + 8 档重装订**：矩阵只对 `Rebind2`、`GeoFuseLight`、`GeoFuseSpirit`、`Quench`、`ForgeRune`、`Fuse` 做了一行"打算做 × 工件"，没有"工件为空时选谁"的格（玩家刚摆阵、没放工件、没有祭品）：这时 `workOk` 对有 `WorkFilter` 的配方全不通过，`Narrow` 跳过，落到注册序第一个。结果只影响预览显示的配方名，不影响开阵（开阵要工件），但值得一眼：★ 里写了。
  4. 林地祭坛与净化共用基座：t3-integrate 第 2 节有矩阵，只带一套祭品时选对；两套都带按阵核含"生"判，已核。
- 没发现会让玩家带齐祭品却被选到别的配方的格；没发现 `PickRecipe` 对 `starter == null`（客户端预览）的路径漏判，该路径跳过祭品一步，靠阵核和时地区分，与旧行为一致。

### 3.6 图录孤儿页与三态可见性（要求 6）

- 方法：解析 `Content/Codex/CodexData*.cs` 里的 `E("id", "分类")`（155 页）和所有 `.See(…)`（含 `CodexRegistry.Get("x")?.See(…)`），算每页的入边。
- **新页（`CodexData.M3*.cs`、`M3Arcana.*.cs`，共 39 页）都被至少一个旧页或同簇页的 `See` 引出**，没有悬空的 `See` 目标。没有"只有同簇新页互相指"的闭环：所有簇都至少有一条来自 M2 旧页（如 `alchemy.crystal`、`alchemy.mana_pool`、`world.discord_land`、`arcana.overview`、`glyph.binding`、`herbs.biome`）的入边。
- 没有任何 `See` 引出的页共 7 个，都是 M2 以前写的（提交 `1dff11f`）：`arcana.brain`、`guide.home`、`guide.route_alchemy`、`herbs.lingering`、`research.n_glyph3`、`settings.client`、`settings.debug`。`guide` 类永远可见；其余靠自己的解锁条件打开（`CodexPlayer.IsVisible = open || seen || guide`），不会因为没人指它而出不来，只是"待解锁"态永远不会出现。不是 M3 引入，建议项 S 不单列；M5 整理图录时给 `arcana.brain` 等补一条 `See` 即可。
- 三态实现：`CodexPlayer.IsVisible`（`:47-48`）：打开的、`seen`（被已开页提到）或 `guide` 类可见，其余隐藏；`seen` 存档（`:75`），旧档没有时 `Reveal` 重建。`CodexPanel` 的目录（`:303`）、搜索（`:295`）、悬停键、链接都过 `IsVisible`，与三态默认规则一致。
- 文本：M3 新页按 `TextPrefix` 读组文件；`tools/codex_check.py` 不读 `TextPrefix`（t1、t2-c、t2-d 都写了），本次没用它，改用 `hjson` 逐文件比键（见 3.8）。该脚本是否已在 T3 更新**没有核**（建议 M5 前修好，否则它会对每个 M3 页报"不属于任何页"）。

### 3.7 存档版本与旧档（要求 7）

| 模块 | 版本 | 旧档读入 |
|---|---|---|
| `CrystalData`（物品、TE、书芯里嵌套） | 1 → 2，新增 `tr` | `Load` 有 `Migrate`，缺 `tr` 读成无特性；`Sanitize` 过滤未知特性。对 |
| `GlyphBook` | 4 → 5，新增 `seals` | `migrate` 补 `tier`；缺 `seals` 读成无印位；印位字节过 `LoadSeals`（只认印位字形，同页不重复）。`NetReceive` 先读 `tier` 再校验页，顺序对 |
| `ManaPoolTE` | 1 → 2，新增 `level`、`tune*` | **缺 `migrate`，旧档池存量被丢弃（M1）** |
| `InlayData`（新增 `rune`、`rt`） | 同模块 | 缺键读 0 和阶 3，旧镶嵌物不受影响 |
| `CrystalTE`（`Crystals.cs`） | 不变 | `Tier` 读入夹到 `MaxGrowTier = 3`，阶 4 晶体不会长在地里 |
| 新增模块：`TuningTowerTE`、`GroveAltarTE`、`GroveWorld`（`c.grove`）、`DiscordTideSystem`（`c.tide`）、`TuningNetwork`、秘仪各系统 | 1 | 没有旧数据；`DiscordTideSystem.LoadWorldData` 对 `n` 夹到 2^20、对 `seen` 越界判断 |
| `WardSystem`、`Signatures`、`ResearchPlayer`、`CodexPlayer` | 不变 | 新秘仪是新增 `RiteKind` 数值和新字符串 id，旧档无影响 |

- `RiteCoreTE`：v3 的 `work` 在旧档缺失读成空（`RiteCore.cs:451`）；读档时 `pendingRefund` 把进行到一半的仪式的祭品和工件退回（`:174-178`）。
- 其它自查：`ArcaneSave.Read` 遇到比自己新的版本只记警告，不抛。`TuningNet`、`InlayWorld`、`ArcanaNet.Dispatch` 对未知子类型只记日志（`ArcanaNet.cs:60-64`）。没有发现读取时抛异常的路径。

### 3.8 文案规范、中英键一致、原版物品叫法（要求 8）

- **键一致**：用 `hjson` 逐对解析 `Localization/` 下全部 `zh-Hans_…` 与 `en-US_…` 同名文件：38 对文件键集合**全部一致**，占位符 `{0}…` 逐键相同，没有一边为空。主文件 `Mods.ArcaneResonance.hjson` 英文多 59 个键，都是 tML 自动生成的空值（`Configs.*.Tooltip`、`Items.*.Tooltip`、`NPCs.*.TownNPCMood.*` 等），中文没有（与 M2 一致，非本轮问题）；唯一和本轮有关的是 S11。
- 代码里 `GetLocalization("…")` 的字面量键：对照中文键集合，只有 `Items.ArcaneDebugger.Modes.PageTest`、`PageTestDone` 缺（S11），其余前缀拼接形式（`M3ArcanaXxx.`、`M3A.` 等）都存在。拼接出来的动态键没法静态核。
- 文案规范抽查（对全部 `*M3*.hjson` 中文文件做了禁用词扫描：元素、能量、以太、法力、客户端、tick、帧、DPS、CD、刷怪、"不是…而是"、文言虚词、"强大的/神秘的/古老的/不可思议/无尽"等）：命中的只有 S6、S7、S8、S9、S10 和下面一条。"服务器设置"出现在图录里（`Codex.M3A:35`、`M3B:12、13、24`、`M3C:10、14、33`、`M3F:23、59`）：规范只在"设置页"例外，这些是在引用设置页的选项名，不改。
- 原版物品叫法：对 M3 中文文件抽取物品名（锭、魂、凝胶、碎块、孢子、药剂、电线、齿轮、神庙砖等）逐个核：除 M4 的"光之魂"和 S9 的"世纪花"，其余（力量之魂、恐惧之魂、视域之魂、飞翔之魂、神圣锭、叶绿锭、神庙砖、丛林孢子、粉凝胶、晶状体、水晶碎块、火焰花、铁锭/铅锭、金锭/铂金锭）与原版中文一致。

### 3.9 各报告 shortcut 清单：现在必改 / M5 再做（要求 9）

判法：会让数值越界、丢数据、刷物品或让图录说谎的，现在改（已在第 1 节）；其余是体验或工具问题，M5 再做，判语里写触发条件。

| 报告 | shortcut（缩写） | 判 |
|---|---|---|
| t0-base | 编译内存含本机其它进程；区域适应集合在"战斗键"变化时清空；`TryGetParent` 无缓存；`ArcanaBossCap` 不管部件（S13）；调试器名称未本地化 | M5。无影响 |
| t1-slice | 钩索系数 0.8 是模拟值；"丛林方块 ≥ 200"代替丛林区；植物名单只含原版；调试器研究只在单人；台词广播中途进服看不到；"枯荣花旁藤蔓长不快"线索没做；`codex_check.py` 不读组文件 | M5：手测后调系数（★）；`codex_check.py` 建议 M5 前修 |
| t2-a | 立塔条件与计划不同；`bonus` 表重播种丢；塔表 30 刻重建；"天然石块"近似；每塔每日矿石额度共用；倾向覆盖层不写进格子（晶体生长是否已由 T2-E 的 `ReadMainAspect` 读，没核）；槽使用无研究门槛；深池环配方是估的；`LocalCut` 只本地 | M5。手测看配方可得性（★） |
| t2-b | 蔓延可能让腐化草爬上圈内裸露泥土；环境改造枪在圈内被挡；`InGrove` 对已拆祭坛只认方块；祭坛上限 8；还原任务不存档；叶块"来自泥土"是自选；墙转化白名单；生物权重估的 | M5。还原任务不存档是丢进度，不是丢物品，接受 |
| t2-c | "到过的格"5×5 近似；扩散只转 4 种；扩散速度用原版随机更新；走调者闪现特效联机看不到；净化仪式自己的"扣不谐"圈仍 40 格（需集成）；潮怪数值没平衡；没有研究门槛 | M5。"净化圈仍 40 格"T3 已改成 `reach`（`PurifyRite.cs:110-114`），但改完后外圈被 `QueueRestore` 再扣一次，见 S14 |
| t2-d | 药剂是空瓶配不是坩埚；秘药借护心图标；H2 前 5%；野生生成沿用旧密度；研究 id `A.M3d.GeoFuseLight/Spirit` 当时没人读（现在 `CraftRites.cs:18-19、42-43` 的配方在引用融晶研究，两个 id 本身是否被读没逐个核）；晨星时段不看月相；三种药剂无 `SetItemAspects` | M5 |
| t2-e | 注魔没有残品；祭品固定；催化剂做成工件；地利融晶·光的工件占位；没做月相；铸符阵核魔素自定；阶 4 只给物品图；光/灵色帧偏大；工件槽拒收无提示；调试器催熟；地牢和神圣地判断是估算 | M5。"没有残品"让注魔失败时更严，不涉及丢物品（失败退祭品按 `FailRefundFraction`，上限 1，已核 `CoreTraits.cs:23-24`） |
| t2-f | G3/G4/G5/R5 各自夹上限、不与别的来源累加；服务器不核验减益和额外一击；非 `ItemUse` 来源弹幕不被标记；U3 客户端预扫；效果清单缓存 48 条；熔池贴地 8 格；U7 不发 `DissonanceSource` | M5。第一条在 M4 饰品进来之前必须做共用累加器（半天），否则 12% 减伤等上限会被"各夹各的"绕过一点；M3 阶段不会碰到（只有镶嵌一个来源） |
| t2-f | **偏差 3：U2 棱镜 70%** | **现在改（M3）** |
| t2-g | 射线/环绕/召唤不能带触发；新效世用只有霜凝；转魔每页补一个；回响重放按当时准星、k 系数略宽；超载预览按第 1 段；使灵一次一只；钉住办法手感未验；buff 图标占位；无专用声音；研究笔记键取自组文件 | M5。回响重放"略宽"在第 6.2 节 3% 内，已核 |
| t3-integrate(-2) | 符文片临时配方已删（`Content/Inlay/Runes/` 下无配方，已核）；汞液配方 `雾 3 + 水 0`：`Crucible.cs:34` 对 `NeedB <= 0` 单独处理，不再恒真 | 已清 |
| t4-a | #1 铁锭只认本世界的矿；#2 `RustMetal` 名单；**#3 领域与克制护甲叠加**；#4 探测器；#5 电线判法；#6 断线判法无存档；#7 手臂减速未按攻击节奏；#8 手臂掉光后本体克制无效；#9 定身对特殊 AI；#10 随机池；#11 研究门槛；#12 同带两套祭品 | **#3 现在改（M2）**；#4 判接受（3.2）；其余 M5，#8 要写进图录（已写，t4-integrate） |
| t4-b | 签名不带随机池；通用领域祭品固定；神圣地判定近似；碎裂概率 1；压域是拉回位置；`CoreOk` 只认领域形；晶体名单窄；无世界进度门；伤害数值估的 | M5。"签名不带随机池"偏离设计 4.5，原因成立（只有乱·律能在珍珠石上长），写进 T7 的设计同步清单 |
| t5-a | 魔焰眼无克制；随机池自定；预算共用静态对象（S4）；折射点判断不看朝向；折回方向不预判；蛾魔卵拦截只减一半成功率；范围克制圆心固定；3 秒窗口认圆心；无研究门槛；金锭只认本世界矿；同带两套祭品时伪日轮先 | M5；S4 建议 M3 手测前改；蛾魔卵"几乎没少"要手测（★） |
| t5-b | 炮弹偏转只算平射；通用效果不改炮弹；荷兰人出现时机用原版概率；晶壁 300 秒上限；晶壁百分比中途进服看不到；`ModifyHitInfo` 吸收；无"缺水晶座"提示；**长鸣依赖 T2-C 的 `ai[0]` 写法（S5）**；60 格按格中心；随机池自定；拓印门槛只做线索；学者传闻无登记口 | M5；S5 建议同批改 |
| t4/t5-integrate | 学者传闻在肉后比例升高（`NextBool(3)`）；手臂掉光后本体不可克制；蛾魔传闻位置靠"永远没击败" | M5。传闻比例手测看一次（★） |

### 3.10 编码（要求 10）

- 范围：`cd603f0..399d4ac` 差异里所有 A/M 文件的字节检查（277 个文本文件，png 等二进制跳过）。
- 新增 `.cs`、`.hjson`、`.md`：**全部 UTF-8、无 BOM、CRLF、裸 LF 为 0**，逐文件 UTF-8 严格解码无错。
- 修改过的已有文件：BOM 状态与 `cd603f0` 一致（比较了每一个）；没有新引入裸 LF。
- 例外（合理）：`tools/build_locked.ps1` 带 BOM（含中文的 `.ps1` 规则）；`tools/art/m3r3_*.py` 为 LF（`m3r3_tuning.py` 混用，见 S12）。
- 本报告：UTF-8 无 BOM、CRLF。

### 3.11 刷物品、多扣物品、坏档风险（要求 11）

读的路径与结论：

- `RiteCoreTE.Finish`（`RiteCore.cs:327-365`）与 `FinishCraft`（`:368-381`）：成功时 `Produce` 返回的物品 `NewItem` 后 `Work = new Item()`；失败时按 `FailRefundFraction`（回环特性 +25%，`Math.Min(1f, 0.5f + 0.25f)`）退祭品，上限 1，不会多退；取消时全额掉在阵心；`Produce` 的异常分支（`Fuse`、`Quench`、`ForgeRune`）返回 `te.Work` 即把工件还给玩家，核留在阵心，祭品已耗掉（极小概率，t2-e 已记）。没有路径让同一物品既被返回又保留。
- 阵核、工件在 `Produce` 里按 `te.Core = default` 清掉，`ReturnCore` 默认 false 的配方不会二次返还。
- `TuningNet`：`Pay` 先扣一件再发包，拒绝时 `ClientRefunds.SendRefund`；`ServerTake` 先清塔/池再 `GiveCrystal`，不会两边都有。断线时凭据丢失（M2 起的模型）接受。
- `Boss` 残片：`DropPerPlayerOnThePlayer`，双子用 `MissingTwin` 条件只在后死的一只掉，不会两只各掉一次。
- 存档：只有 M1 一处会丢数据（魔力池存量）。`GlyphBook` 不丢页、不丢核；`CrystalData` 缺字段有默认值；`InlayData` 同。读档时 `CodexPlayer` 的 `seen` 为空会重建。
- 其它：`InlayWorld` 的顺序问题见 S1。

---

## 4. 没核的

- 全部内容没有进游戏，也没有编译或运行 `rite_matrix`；联机路径、特效观感、数值手感一概未实测。
- `tools/codex_check.py` 是否已支持 `TextPrefix`、`tools/rite_matrix` 当前能否编译：没核。
- `ManaPoolTuning.HoverLines`、`DiscordTideUi` 的 `FxQuality` 用法只读了命中行，没有逐行读完。
- 动态拼接的本地化键：没法静态核。
- 3.3 里"世界粒子不挂在移动的 Boss 上"只抽查了锈蚀雨、棱镜的绘制，没有逐个文件读完。
- 原版 NPC 行为（探测器 `ai[2]` 一次性、蛾魔产蛋）依赖 t4-a、t5-a 的反编译记录，T6 没有重新反编译。

---

## 5. 手测重点（带 ★；先用调试器捷径，留到 M5 结束统一测）

联机项需要一台主机加一个客户端，服务器开 `DebugTools`。

1. ★ **（M1 修后）旧档魔力池**：用 M2 存档，读档后魔力池的存量应保留；改前预期是归零。
2. ★ **锈蚀雨领域 + 克制（M2 修后）**：在领域里对毁灭者体节打同一武器，克制前后每击伤害应只相差克制的 15 点护甲；对盔甲骷髅类仍吃领域。
3. ★ **U2 棱镜（M3 修后）**：同一把弹幕武器镶棱镜前后，对木桩 60 秒总伤害差应在 3% 左右，不是 12%。
4. ★ **探测器**：调试器放锈蚀雨，克制期间打体节，数一数少放了几只、窗口外是否照旧放；联机时客户端不应看到被关掉的探测器闪现一刻。
5. ★ **史莱姆皇后碎晶音叉**：挡 100% 召唤，单人和联机各一次，确认没有残留的水晶史莱姆（t4-b 第 5.2 节，`SetDefaults` 二次调用是推出来的）。
6. ★ **双镜棱光折射**：联机下激光折回后只在使用者客户端生成友方弹幕、伤害不超过 6%；两张秘印前后施放，看 6% 预算有没有重置（S4）。
7. ★ **日食蛾魔卵**：克制期间卵数是否明显少于不克制；几乎没少就把 `EggBlock` 提到 0.75（t5-a shortcut 7）。
8. ★ **机械骷髅王手臂**：K2 瞄准选中的那只手臂停摆，其它手臂照常；手臂离本体太远会不会触发 AI 的"超过 800 距离回位"。
9. ★ **齿轮卡锁拆线**：构建中途拆一段电线，仪式失败、祭品退一半，核留在阵心。
10. ★ **海盗炮弹偏转**：荷兰人出现后 4 门炮几乎同一刻出现，首次施加加每 10 刻重扫是否都盖住；`IsATagBuff` 标成"标签 buff"后炮是否真的收下（t5-b 没核）。
11. ★ **守晶叠阵**：第一波水晶受伤 ×0.5，晶壁吸收后水晶不被"打死"的流程；进服的客户端看到满壁直到下一击是否可接受。
12. ★ **调律长鸣**：裂隙放怪间隔 ×1/0.6 是否生效，依赖 `DiscordRift` 的 `ai[0]` 写法（S5）。
13. ★ **新方块悬停 240 Hz**：在 240 Hz 屏上（帧跳过关）逐个看魔力池、深池、调律塔、林地祭坛、秘银坩埚、晶簇的悬停文字：每帧都有，不闪。
14. ★ **选配方预览**：七曜台工件槽为空、有祭品、无祭品三种状态下预览显示的配方名；同带两套祭品（锈蚀雨 / 重山印、伪日轮 / 镜光帷幕）时按已知限制选。
15. ★ **通用领域**：背包空、阵核任意阶 2 以上、没有别的秘仪接受它时才被选中；换成别的阵核应选对应秘仪。
16. ★ **FX 观感**：射线、环绕、使灵在低、中档位下的亮度和层数（S3），射线是否盖住射线后面的怪和敌弹。
17. ★ **晶体工艺**：融晶、地利融晶·光/灵、淬晶（H2 前阶 3、H2 后阶 4）、铸符，各做一次；失败时祭品退回数和工件退回；`回环` 特性退 75% 不超过 100%。
18. ★ **奥术林地**：圈内腐化草/猩红草蔓延（t2-b 第 1 节已知的小口子）、环境改造枪被挡、净化阵完成后圈还原。
19. ★ **不谐潮**：触发条件（5 个游戏日、不谐 300 以上占 8%）、裂隙刷怪、关裂隙进度、联机时进度条与裂隙特效同步。
20. ★ **净化半径（S14）**：世纪之花后净化阵清 80 格，用调试器给外圈（40～80 格）灵气格放 1000 不谐，做一次净化，看外圈剩多少（设计 500，当前读代码是 0）。
21. ★ **图录三态**：新档从零开始，只有入门和指引页可见；每解锁一页，被它 `See` 的新页以"待解锁"态出现；`arcana.brain` 等老孤儿页在解锁时才出现。
22. ★ **中文文案**：改完 M4、S6～S9 后，在游戏里翻一遍 M3 的 39 个新页和 10 个秘仪的 Tooltip，看有没有同物异名和英文默认值漏出（S11）。
23. ★ **学者传闻比例**：肉后学者对话里"传闻"一句出现得太多就调 `Main.rand.NextBool(3)`（t4、t5 集成报告）。
24. ★ **R7 调谐池耗魔**：池旁施法耗魔下降 10%，与书芯同魔素取较大不叠，35% 封顶。
25. ★ **阶段回魔**：P2、H1、H3 三个阶段下池旁回魔 2 / 4 / 6 每秒，施法回魔预算仍是 2。
26. ★ **多人 `TuningNet`**：客户端放晶体进池/塔，服务器拒绝（距离、阶段、已满）时晶体退回手里；Shift 右键取出。
