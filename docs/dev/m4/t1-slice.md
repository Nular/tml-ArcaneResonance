# M4 T1 竖切报告：星核晶 → 四柱共振·星尘 → 天穹封印

> 条目 it_96e7c077，分支 `m4/t1-slice`，基线 main `8007527`（T0 底座），worktree `..\ArcaneResonance-wt\m4-t1\ArcaneResonance`。依据 `docs/dev/m4/plan.md` 2.1、2.3（步 1–8、验收 1–6）、3.3、第 8 节，`docs/dev/m4/t0-base.md`，`docs/design/m4-systems.md` 4.3、10.1、10.3，`docs/dev/worktree-rules.md`。
> 编译一律走 `tools\build_locked.ps1`，完整编译 **0 错误 0 警告**（最后一次见第 11 节）。**没进游戏、没推送。所有"行为"结论来自读反编译、读代码和游戏外跑的矩阵程序（`tools/rite_matrix`），不是实机**；第 0 节每条验收都写了是哪一种。

目录：0 验收对照 ｜ 1 反编译核实 ｜ 2 做了什么 ｜ 3 设计取舍（路 A/B、柱护盾、余烬、克制只一次）｜ 4 联机谁算数 ｜ 5 选配方矩阵 ｜ 6 手测步骤 ｜ 7 改了共用文件的哪里 ｜ 8 偏离 ｜ 9 需集成 ｜ 10 占位图清单 ｜ 11 shortcut、编译、没查的

---

## 0. 验收对照

标记：**✓ 游戏外跑过**＝在 `tools/rite_matrix` 里用 mod 自己的代码实际运行；**✓ 读代码**＝只对照了代码和反编译；**待游戏**＝要进游戏手点，调试器动作已备好（第 6 节）。

| # | 验收 | 结果 |
|---|---|---|
| 1 | 编译 0 错 0 警；集成者 `--no-ff` 合进 main | ✓ 0 错 0 警。合并由本任务收尾自己做，提交号见 work_report |
| 2 | 15 分钟内走完：教徒已败 → 星核仪式 → 月亮事件 → 四柱共振·星尘 → 柱护盾少 25%、背包出余烬 → 补另外三枚 → 留一根柱不打 → 新月夜太空层布天穹封印 → 打最后一根柱、等月总 → 放秘印 → 台词、下一束慢、再下一束恢复（路 A） | 待游戏。每一步的调试器动作都做了（第 6 节）。✓ 读代码：每一环的数据流见第 3 节。路 A 的前提（`ai[0]` 只是每刻转角）✓ 读反编译（第 1 节） |
| 2a | 单人连续对四根柱各放一枚，四次都生效，四根柱护盾各少 25%；再对月总放天穹封印，全队计数仍是 0 → 1 | ✓ 读代码：柱护盾由 `SigilSystem.PillarCounterApplied` 事件统一剪，T0 调试器的桩路径和我的真路径都走 `TryApplyPillar`，所以四根柱都会剪（见 7.1）；`TryApplyPillar` 不读不加 `teamCounters`（T0）。待游戏：用 T0 的“柱：对四根天界柱各放一枚桩共振秘印”看四个数，再用“柱：报告四根柱的护盾值” |
| 3 | 虚·律 双晶布天穹封印：被拒（`CoreOk`），预览写原因 | ✓ 游戏外跑过：矩阵检查“T1-3”（真签名匹配规则）星核晶 虚·律·乱 过，虚·律 双晶、星核晶 火·土·律、带复合替身都不过；矩阵第 73 格：虚·律 双晶＋天穹封印祭品，仍选天穹封印（再由 `Refusal` 挡下，不做残印）。待游戏：预览红字 |
| 4 | 星核仪式 熔晶＋律晶 → 火·土·律；虚晶＋虚晶 → 预览“星数不合” | ✓ 游戏外跑过：矩阵检查“T1-4”六项（`StarCoreRules` 是 mod 自己的代码）。待游戏：红字预览 |
| 5 | 联机：第二个客户端中途进服，看到的柱护盾值和服务器一致，克制台词可见 | ✓ 读反编译：服务器在客户端入服时发消息 101（`MessageBuffer.cs:1084 NetMessage.TrySendData(101, whoAmI)`），客户端读入 `MessageBuffer.cs:3765-3802`，所以进服者拿到服务器当前值；剪值后服务器自己发 101（`PillarShield.Reduce`）。**台词是一次性广播（`SigilCounter`），中途进服的人看不到那一句**（同 M3 全部克制）。待游戏 |
| 6 | 铃座、星核晶的悬停行在 240 Hz、帧跳过关时不闪；法阵特效 60/240 Hz 速度一样 | ✓ 读代码：铃座的悬停行就是 `PedestalTileBase.MouseOver`（里面已调 `HoverLine.Remember()`），没有另写；特效的计时只在 `AI`（游戏刻），`PreDraw` 只读 `timeLeft`；星核晶的悬停行是 T0 的 `ArcaneCrystal` 提示行，本任务没动。待游戏 |

---

## 1. 反编译核实（plan 3.3 的 T1 行，结论先行）

方法：`ilspycmd`（DOTNET_ROLL_FORWARD=Major）反编译 `C:\NGame\steam\steamapps\common\tModLoader\tModLoader.dll`（tML 1.4.4.9）。行号是反编译文件的行号：`scratch\ar_m4t0\Terraria.NPC.decompiled.cs`、`…\Terraria.WorldGen.decompiled.cs`（T0 留的）、`scratch\t5a\proj\Terraria.Projectile.decompiled.cs`（T5-a 留的）、`scratch\t1\Terraria.NetMessage` / `MessageBuffer`、本次新反编译的 `scratch\ar_m4t1\npcid`（`Terraria.ID.NPCID`）和 `scratch\ar_m4t1\player`（`Terraria.Player`）。这些文件不在仓库里。

| 事项 | 结论 | 依据 |
|---|---|---|
| NPC 编号 | 396 头、397 手、398 核心、**399 是火星探测器**（不是自由之眼）、**400 自由之眼**、401 吸血蛭团 | `NPCID`：`MoonLordHead = 396`、`MoonLordHand = 397`、`MoonLordCore = 398`、`MartianProbe = 399`、`MoonLordFreeEye = 400`、`MoonLordLeechBlob = 401`；`NPC.cs:9216-9299` 的 `SetDefaults` 里 399 是 `aiStyle 80`（探测器，`NPC.cs:38966` 它会 `StartInvasion(4)`），400 是 `aiStyle 81` |
| **死亡射线 455 的两处生成点各属于谁** | **`NPC.cs:38662` 在 `aiStyle 79`＝头（396），伤害 75；`:39412` 在 `aiStyle 81`＝自由之眼（400），伤害 50。手（397，`aiStyle 78`）不放射线；核心也不放。`:38833` 是死代码**（它在 `if (num1370 == 2)` 里，而 `num1370` 在 `:38800` 被设成常量 0） | `aiStyle` 分段：79 从 `:38451`，80 从 `:38884`，81 从 `:38981`。生成都是 `Projectile.NewProjectile(GetSpawnSource_ForProjectile(), center, dir, 455, damage, 0f, Main.myPlayer, 转角×2π/540, whoAmI)`，在攻击计时 `== 180f` 且 `Main.netMode != 1` 时放一次（`:38648`、`:39398`），所以**只在服务器 / 单人算**。**计划 3.3、m4-systems 10.3 写"头、手或自由之眼"，实际手不放** |
| 射线的转角与时长 | `ai[0]`＝每刻转角（±2π/540），`ai[1]`＝放射线的 NPC 下标；射线 AI 每刻 `角度 += ai[0]`，速度每刻重新归一化；`localAI[0]` 到 180 刻结束；`ai[1]` 指向自由之眼时射线粗细是 0.4 | `Projectile.cs:36116-36121`（`num710 += this.ai[0]`、`velocity = num710.ToRotationVector2()`）、`:36062-36079`（180 刻、0.4）、`:35932`、`:35943`（射线跟着头 / 自由之眼走）。`ai[0]` 在射线 AI 里**只用于这一处**（另一处 `Math.Sin(this.ai[0] …)` 在 `type == 461`，不是 455） |
| **自由之眼的生成时机** | 头或手的生命掉到 0 时，在 `HitEffect` 里：`ai[0] = -2`、血回满、不再受伤，并 `NewNPC(GetSpawnSourceForNPCFromNPCAI(), 自己的位置, 400)`，把 `ai[3]` 抄给它。所以自由之眼的生成来源是**头或手**，不是核心 | `NPC.cs:84007-84020` |
| **核心与部件的归属** | 核心（398，`aiStyle 77`）在第一次 AI 末尾 `NewNPC(GetSpawnSourceForNPCFromNPCAI(), …, 397 / 396, whoAmI)` 生成两只手和一个头，然后 **`array5[…].ai[3] = whoAmI`**（核心的下标）；自由之眼的 AI 每刻检查 `Main.npc[(int)ai[3]].type != 398` 就自杀。所以头、手、自由之眼都能用 **`part.ai[3] == core.whoAmI`** 判归属；只靠 K1 的 `SpawnedBy` 不行（自由之眼的来源是头或手） | `NPC.cs:37550-37560`、`:38989-38994` |
| `MoonLordCore` 是不是签名该登记的母体 | 是。核心 `boss = true`、`hide = true`、`dontTakeDamage = true`（`NPC.cs:9273-9293`），`BossFight.Counts` 为真；头、手、自由之眼不是 Boss（没有 `boss`），所以克制要靠 K1 把它们并到核心 | `NPC.cs:9273-9293` |
| `BossFight.Counts` 是否把天界柱算 Boss | **是**。`NPCID.Sets.ShouldBeCountedAsBoss = CreateBoolSet(false, 517, 422, 507, 493, 13, 664)`，前四个是日耀、星旋、星云、星尘柱 | `NPCID.cs:10860`。后果：① 月亮事件期间 `bossActive` 为真，一次普通施放会走 Boss 路径、把柱当 Boss 去试 `TryApplyCounter`（占全队名额）；所以柱的 handler 对**所有对得上这根柱签名的秘印都返回 true**（柱已被克制过也一样），不让它落进 Boss 路径（见 `PillarResonanceRite.Cast`）。② `RiteDiagram.BossOrEventNear` 会让 50 格内有柱时不能开仪式，做仪式要离柱远一点。无论哪种，四柱都走 `TryApplyPillar` |
| 柱护盾变量、上限、同步 | `NPC.ShieldStrengthTowerSolar / Vortex / Nebula / Stardust`（静态 int）；上限是属性 `ShieldStrengthTowerMax = LunarShieldPowerNormal(100)`，`downedMoonlord` 后减半；事件开始时设满并发 101；弹幕 629 命中柱怪时各减 1 并发 101；**柱的 `dontTakeDamage = 护盾值 != 0`**；客户端读 101 时夹到 `LunarShieldPowerMax` | `NPC.cs:975-985`、`:1583-1594`、`:42017-42026`，`WorldGen.cs:81295-81297`，`Projectile.cs:86079-86108`，`NetMessage.cs:1405-1409`，`MessageBuffer.cs:3765-3802` |
| 最后一根柱倒下之后 | `StartImpendingDoom(3600)`：60 秒后月总降临，同一刻 `LunarApocalypseIsUp = false` | `WorldGen.cs:81352-81364` |
| 太空层判定 | `ZoneSkyHeight = 玩家所在格 Y <= Main.worldSurface * 0.35`。仪式的"地利"拿阵心的格 Y 来比（`StarCoreRite.InSpace`），不看玩家 | `Terraria.Player` 反编译 `:15402` |
| 新月 | `Main.moonPhase == 4`。**基本已核**：原版把 0 当满月（`WorldGen.cs:60954 Main.bloodMoon \|\| Main.moonPhase == 0`），4 当"月相特殊"的另一端（`NPC.cs:89110`、`:90033`）；M2 的脉锁链已按 `moonPhase == 4` 做新月夜。`Main.cs` 没反编译（太大），没有直接读到月相表 | 同左 |
| `NewProjectile` 里 `OnSpawn` 的位置 | `ai[]` 在 `:10284-10286` 赋值（`Owner == Main.myPlayer` 时，服务器上 `Main.myPlayer` 就是 255，等于 Owner），`ProjectileLoader.OnSpawn` 在 `:10472`，`SendData(27)` 在 `:10475`。所以 `OnSpawn` 里改 `ai[0]` 能让**所有端**拿到改后的值 | `Projectile.cs:10217-10477` |
| `DelBuff` 会不会同步 | 会：服务器上 `NPC.DelBuff` 末尾自己发消息 54 | `NPC.cs:107166-107187` |

**对计划的更正（写进集成项）：** 射线只有头和自由之眼放；`NPCID.MoonLordFreeEye` 是 400；计划 3.3 表里"生成者是头、手、自由之眼"改成"头和自由之眼"。

---

## 2. 做了什么

### 2.1 文件

| 路径 | 内容 |
|---|---|
| `Content/Ritual/Craft/StarCore/StarCoreRite.cs` | `StarCoreRules`（并集规则，纯函数）、`StarCoreText`、`StarCoreRite`（笔记「三星同照」、配方 C7、本地化默认值） |
| `…/StarCore/StarCoreDebug.cs` | 调试器“星核仪式：全套” |
| `Content/Ritual/Arcana/Shared/SummonBell.cs` | `SummonBellTile`、`SummonBellItem`、`SummonBellResearch.DiagramSummon`、登记部件（竖切例外，T1 之后冻结） |
| `Content/Ritual/Arcana/PillarResonance/PillarResonanceRite.cs` | 一行一根柱的配方族（`Rows`）、`PillarShield`（K5）、柱的 handler、学者传闻两句、`PillarResonanceDebuff` |
| `…/PillarResonance/PillarSigils.cs` | 四枚秘印（共用基类）、四枚共振余烬 |
| `…/PillarResonance/PillarBurstProj.cs` | 秘印的法术：柱色方阵爆发 |
| `…/PillarResonance/PillarResonanceDebug.cs` | 调试器“四柱共振：全套”“柱：报告四根柱的护盾值”“柱：四根柱护盾清零 / 复原（开关）” |
| `Content/Ritual/Arcana/SkySeal/SkySealRite.cs` | 天穹封印配方、签名、K1 链接、K3 规则、K10（命中一次就撤克制）、`SkySealDebuff` |
| `…/SkySeal/SkySealSigil.cs`、`SkySealProj.cs` | 秘印、封印光柱（含 10 秒敌弹压慢，`SealSlowGlobal`） |
| `…/SkySeal/SkySealDebug.cs` | 调试器“天穹：全套”“天穹：传送到太空层（仅单人）”“天穹：补齐共振余烬” |
| `Content/Codex/CodexData.M4Arcana.SkySeal.cs`、`…PillarResonance.cs` | 图录三页（第 2.3 节） |
| `Localization/{zh-Hans,en-US}_Mods.ArcaneResonance.M4StarCore / M4ArcanaShared / M4ArcanaPillarResonance / M4ArcanaSkySeal.hjson`、`…Codex.M4ArcanaPillarResonance / M4ArcanaSkySeal.hjson` | 中英同键（codex_check：158 页、1095 个 zh 键＝1095 个 en 键，0 ERROR） |
| `Localization/{zh-Hans,en-US}/Mods.ArcaneResonance.hjson` | **共用文件，只加键**（第 7.5 节） |
| `tools/rite_matrix/Program.cs`、`tools/gen_m4_t1_placeholders.py`、`docs/dev/m4/t1-matrix.md` | 矩阵加星核仪式一行、7 格新情形、6 项新检查；占位图脚本（只写不存在的文件）；矩阵输出 |
| `Content/Ritual/RiteRecipes.cs`、`RiteDiagram.cs`、`RitualNet.cs`、`SigilSystem.cs` | **共用文件，各加几行**（第 7 节，逐处写明） |

### 2.2 星核仪式 C7（`RiteKind.StarCore` = 94，七曜台）

| 项 | 内容 |
|---|---|
| 阵型 | 七曜台每边 ≥ 3 座，粉笔 ≥ 16 枚（`Form = Qiyao`） |
| 阵核 / 工件 | 阵核一颗、工件格一颗，都要**阶 3、无特性、不是星核晶**（`CrystalCraft.IsPlain3`，T0 已让它拒收星核晶）。`CoreOk` 与 `WorkFilter` 都是它 |
| 规则 | 两颗晶体各拆成基础魔素（复合拆成两个父母，一直拆到火水土风生虚律乱，**不封顶**，以太也拆），取并集。正好 3 个才做得出：`StarCoreRules.TryMake`，产物 `new CrystalData(a, b, 品质, 3, None, c)`，品质＝两颗平均 −10，两颗都用掉（核心置空，`FinishCraft` 清工件）。不是 3 个：`Refusal` 写“星数不合：两颗晶体合起来是 N 种魔素（火·土·…），要正好 3 种。”，预览红字，`RiteBlock.Invalid`，不能开始 |
| 祭品 | 星尘碎片 ×5、星云碎片 ×5、魂印（`SoulSealCommon`）×1 |
| 天时 / 地利 | 夜晚 / 太空层；`ResidualAllowed = false`：不满足就不能开始，也不做残品 |
| 门槛 | 拜月教邪教徒已击败（`ExtraBlock → StageLocked`） |
| 时长 | 120 秒 |
| 研究 | 笔记「三星同照」（`M4Ids.NoteStarCore`，`B.M4x.Note.StarCore`），锚点 律、虚、乱，费用各 4，棋盘形状沿用 M3 注魔 / 淬晶笔记（已验证的形状，`ValidateNote` 过）；世界门＝教徒已击败。**一张笔记同时打开四样**：星核仪式（`B.M4x.StarCore`）、唤引阵图（`C.M4r.DiagramSummon`）、秘仪四柱共振（`C.M4r.Pillar`）、秘仪天穹封印（`C.M4r.SkySeal`）（计划没写拆法，默认如此，见第 8 节） |
| 与融晶的区分 | 融晶、星核仪式都在七曜台、都收阶 3 晶体。`PickRecipe` 先看祭品（背包里有谁的祭品选谁的），再看阵核、天时（夜晚）、地利（太空层）。矩阵第 68–72 格验证；**两套祭品都带、夜里、太空层且灵气 ≥ 500 时，两条都满足，谁先登记谁赢**（见第 5 节） |

### 2.3 唤引铃座

`SummonBellTile`（1×2，`PedestalTileBase`，`RitePartKind.SummonBell`，只数顶格）、`SummonBellItem`（石块 10、暗影之魂 2、丝绸 3，秘银砧；要研究 `C.M4r.DiagramSummon`）。失衡事件的"基座闪红"、右键稳住、悬停行都继承基类。`RiteParts.RegisterPart` 在 `SummonBellSystem.OnModLoad`。

### 2.4 四柱共振·星尘（`RiteKind.PillarStardust` = 115，配方族）

| 项 | 内容 |
|---|---|
| 结构 | `PillarResonanceRite.Rows` 四行（日耀、星旋、星云、星尘），每行：`RiteKind`、塔 NPC、两种魔素（m4-systems 10.1 的表）、碎片、秘印、余烬、`Enabled`。**T1 只启用星尘行**（登记签名和配方）；四枚秘印、四枚余烬的物品类四个都做了（T5-b 不用再写物品类），**T5-b 要做的是：把另外三行的 `Enabled` 改 true（`Rows` 里三个 `Enabled: false`），跑矩阵，补图录页文案** |
| 阵型 | 唤引铃座每边 ≥ 2 座，粉笔 ≥ 6 枚；阵核 `CoreOk`＝对上那根柱的签名 ≥ 2 种；对不上成残印 |
| 祭品 | 该柱碎片 ×10、恐惧之魂 ×1、力量之魂 ×1、视域之魂 ×1；任何时间任何地点；30 秒 |
| 签名 | 星尘柱 NPC 493：律·虚，唤引形，克制减益 `PillarResonanceDebuff`（四柱共用一个，只是标记，效果是护盾值），15 秒 |
| 克制 | 服务器（单人同）：秘印的施放走 `SigilSystem.RegisterPillarCast(Cast)`（月亮事件期间、全队名额之前）：鼠标最近的柱 → 对得上就 `TryApplyPillar`（T0，不占全队计数）→ 成功后 `SigilSystem.PillarCounterApplied` 事件 → `PillarShield.Reduce`：护盾值减去 `ShieldStrengthTowerMax × 25%`（向下取整，下限 1，只降不升），服务器发 101。上限 100 时减 25，月后（上限 50）减 12 |
| 余烬 | 秘印**使用时**（`Shoot`，本人客户端）若 `NPC.LunarApocalypseIsUp` 就在背包里留一枚本柱的余烬，不管克制与否、残印也一样；月亮事件之外使用只出一行灰字、不留余烬（"余烬只能在柱还立着时得到"） |
| 秘印的法术 | `PillarBurstProj`：柱色方阵，鼠标处 36 格内，蓄势 0.5 秒炸一次，半径 12 格，基础伤害 70，对 Boss 至多 6%（`ArcanaBossCap`） |
| 学者传闻 | 两句：击破第一根柱后、四柱全破后（`ScholarRumors.Register`，T0 的登记口） |

### 2.5 天穹封印（`RiteKind.SkySeal` = 108）

| 项 | 内容 |
|---|---|
| 阵型 | 锁链桩每边 ≥ 2 座，粉笔 ≥ 8 枚（双环），左右对称（封锁形） |
| 阵核 | `CoreOk`＝星核晶且对月总签名（虚·律·乱）`Match == 3`。**不是星核晶、或只对上 2 个：`Refusal` 写原因，不能开始**（plan 验收 3 写"被拒"，所以不做残印）；天时、地利不对仍做残印 |
| 祭品 | 日耀、星旋、星云、星尘碎片各 ×10，四种共振余烬各 ×1，光明之魂 ×10（天穹药剂做出来之前的占位，T3 换，见第 9 节） |
| 天时 / 地利 | 新月夜（`!dayTime && moonPhase == 4`）/ 太空层；教徒已击败；120 秒 |
| 签名 | 月亮领主核心 398：虚·律·乱，封锁形，克制减益 `SkySealDebuff`，40 秒【估算，未测】（专家 32、大师 26，三魔素全对 ×1.3） |
| 克制（路 A） | K1：`CounterLinks.Register(核心, {头 396, 手 397, 自由之眼 400}, 判归属＝part.ai[3] == core.whoAmI)`（核心的减益每 10 刻由 `CounterLinkSync` 传给部件，晚生成的自由之眼也会）。K3：`CounterKit.ProjectileTweak(头, buff, 455, 0, SlowOneRay)`、同样一条给自由之眼。`SlowOneRay`（服务器 / 单人，射线 `OnSpawn`）：`ai[0] ×= 0.7`；再 **K10**：找到射线的 `ai[1]` 那个部件的核心，把核心和所有部件上的 `SkySealDebuff` 都 `DelBuff` 掉。所以**只改一束**；整组减益都没了，`CounterLinkSync` 记下"适应"，同场战斗里不会再中 |
| 秘印的法术 | `SkySealProj`：鼠标处 40 格内立六边形封印，蓄势 0.67 秒落一道光柱，半径 14 格，基础伤害 90，对 Boss 至多 6%；其后 10 秒，光柱 40 格内敌人射出的弹幕（不含死亡射线、速度 ≥ 2 px/刻）速度 ×0.85（`SealSlowGlobal`，服务器 / 单人的 `OnSpawn`，同克制规则的做法） |
| 图录 | 第 2.6 节 |
| 发现线索 | 扫描月亮领主、天界符（`CelestialSigil`）读出固定魔素 虚 |

### 2.6 图录（三态）

| 新页 id（计划里的名字） | 分类 | 由哪页 `See` 引出 | 解锁条件 |
|---|---|---|---|
| `arcana.pillar`（同） | arcana | `arcana.overview`（本组方法里加） | 研究了秘仪，或扫描过任一柱，或身上有星尘柱秘印 |
| `arcana.skyseal`（同） | arcana | `arcana.overview`、`arcana.pillar` | 研究了秘仪，或有天穹封印秘印，或四种余烬都在背包里待过（`Owned`） |
| `alchemy.starcore`（计划写 `craft.starcore`；没有 craft 分类，照 `alchemy.fuse` 放在 alchemy） | alchemy | `alchemy.fuse`（本组方法里加） | 笔记「三星同照」已做，或教徒已击败 |

`arcana.skyseal` 页写清了时序（最后一根柱倒下 60 秒后月总降临、余烬只能柱在时得、封印要在最后一根倒下之前做好、留一根柱）。别名（`CodexIndex.RegisterAlias`）：天穹封印、星核仪式 / 星核晶 / 星核 / 三星同照、四柱共振 / 共振余烬 / 共振秘印 / 唤引铃座。**三页的文本都在 `M4ArcanaSkySeal` / `M4ArcanaPillarResonance` 两个组文件里**（`alchemy.starcore` 也放进 `M4ArcanaSkySeal` 组，因为 `CodexData.M4F` 归 T2-F；计划 2.3 步 6 本来就只许改这两个 cs 文件）。

---

## 3. 设计取舍

### 3.1 路 A / 路 B

**选了路 A**，没做路 B。依据：第 1 节——射线的转角只来自 `ai[0]`，`ai[0]` 是 `NewProjectile` 的参数，`OnSpawn` 在赋值之后、发 27 号包之前，改了所有端都拿到。所以"只在生成那一刻改一次"，不碰任何 NPC 的 `ai[]`，也不在 AI 里写。

**路 B 的位置**：若实机发现射线没变慢（例如某个版本的原版把转角存在别处），把 `SkySealRite.SlowOneRay` 里的 `ray.ai[0] *= RaySlow` 换成：在该射线上记一个标记，用 `GlobalProjectile.ModifyHitPlayer` 把伤害 ×0.5，文案改成“封印替你挡下一束射线的一半”。K10（撤克制）那一段不用改。路 B **没写、没测**。

### 3.2 `TryApplyPillar` 与柱护盾：为什么用事件

T0 报告写"handler 里成功后调自己的 `PillarShield.Reduce`"。但 T0 的调试器桩 handler（验收 2a 用）也会成功 `TryApplyPillar`，而它不知道要剪护盾，于是验收 2a 的"四根柱护盾各少 25%"在桩路径上不成立；以后 T5-b 的三行也要各自记得。所以改成：`TryApplyPillar` 成功后触发 `SigilSystem.PillarCounterApplied`，族里订阅一次、统一剪。这是对冻结文件 `SigilSystem.cs` 的一处加法（见 7.4），不改任何现有行为。

### 3.3 柱的 handler 为什么"匹配就返回 true"

天界柱算 Boss（第 1 节）。柱已被克制过这次事件，`TryApplyPillar` 返回 false；若 handler 也返回 false，这次施放会落到 Boss 路径，`TryApplyCounter` 对这根柱再试一次，花一个全队名额。所以 `Cast` 对"对得上这根柱的签名、不是残印、形对"的秘印一律返回 true，不管柱是不是已经被克制过。

### 3.4 余烬

"柱在时才留下"用 `NPC.LunarApocalypseIsUp`（客户端能读，世界旗标同步）。最后一根倒下那一刻事件结束，之后再用秘印不留余烬。残印也留，所以不会因为做了残印而卡死（plan 2.1）。

### 3.5 路 A 的"只一束"为什么撤整组减益

`CounterKitProjectiles.OnSpawn` 里 `TweakRule` 只看"这个部件有没有减益"。如果只撤放射线的那个部件的减益，别的部件（比如另一只自由之眼）还有，它的下一束也会变慢。所以 K10 撤核心和所有部件的减益；撤完 `CounterLinkSync` 看到整组都没有了，就把这个减益记进核心的 `Adapted`（同 M3 的"克制结束＝适应"）。

---

## 4. 联机：谁算数、谁同步

| 系统 | 谁算数 | 谁同步 |
|---|---|---|
| 星核仪式 | 服务器（`RiteCoreTE`，照所有制作类仪式）；预览在客户端也算一遍（`Refusal`，同一个纯函数）；星核晶是物品数据 | `RiteCoreTE` 的核心、工件走 TileEntitySharing（T0 已含第三槽）；星核晶 `NetSend/Receive` 6 字节（T0） |
| 四柱共振的克制 | 服务器：`ServerCast` → 柱 handler → `TryApplyPillar`；每柱每次事件 1 次，**不占全队名额**（T0） | 护盾值：服务器改静态字段后 `SendData(101)`，**和原版自己减 1 用的是同一条消息**；中途进服由原版在握手时发 101。克制减益是普通 NPC 减益，原版同步 |
| 余烬 | 本人客户端（`Shoot`），`QuickSpawnItem` 在本人背包 | 物品原版同步 |
| 柱秘印的法术 | 放秘印的玩家的客户端（弹幕客户端权威），6% 上限在本机 | 弹幕包；别人只画 |
| 天穹封印的克制 | 服务器 / 单人：`TryApplyCounter` 上减益到核心，`CounterLinkSync` 传给部件，`SlowOneRay` 在射线 `OnSpawn` 里改 `ai[0]` 并撤减益 | 射线由服务器生成并发包，带着改后的 `ai[0]`，所有端一致；减益撤销时服务器自己发 54 |
| 封印光柱的敌弹压慢 | 服务器 / 单人：`SkySealProj.AI` 第一刻登记区域，`SealSlowGlobal.OnSpawn` 对每个新敌弹判断并改速度 | 敌弹由服务器生成并发包，速度已改；客户端不算 |
| 唤引铃座 | 放置、拆除是原版方块同步；仪式扫描在服务器 | 同其他基座 |

---

## 5. 选配方矩阵

完整输出：`docs/dev/m4/t1-matrix.md`（`dotnet run --project tools\rite_matrix`，先用 `build_locked.ps1` 打 mod）。

- **0 ✗**。必测情形 1–75 全是 ✓（新顺序和"反注册顺序"两种加载顺序都对）；新增格 68–75，游戏外检查全过（T1-3、T1-4 共 8 项）。
- 新增格：68 星核仪式（只带它的祭品）、69 同上但只带融晶祭品（融晶）、70 两套祭品都带、夜晚太空层、灵气不到 500（星核仪式）、71 同上白天（融晶）、72 星核晶放进阵核（星核仪式仍是唯一有祭品的）、73 虚·律 双晶＋天穹封印祭品、74 星核晶＋唤引铃座＋星尘柱祭品（星尘柱）、75 星核晶＋白天地表＋天穹封印祭品（天时地利不对仍选它，成残印）。
- 星核仪式在七曜台"打算做的仪式 × 阵核"整张表里，每一列都选自己，没有加粗（没有串号）；其余各行和 T0 的结果相同。
- **⚠ 仍是 3 个（都是 T0 报告里写过的，不是 T1 引入的）**：静风咒 vs 海雾帷（两格）、真名点唱 vs 星尘柱（地牢里两套祭品都带）。
- **T1 新发现的一格顺序相关**：七曜台上，融晶与星核仪式在"两套祭品都带、夜里、太空层、灵气 ≥ 500、两颗阶 3 普通晶体"时两条都满足，**谁先登记谁赢**（`CraftRites` 与 `StarCoreRite` 的 `OnModLoad` 先后）。正常玩法两套祭品不会同时带着，不是 ✗。矩阵里星核仪式登记在融晶前面；真代码里谁先看 tML 对 ModSystem 的加载顺序，没核。想让结果确定：给融晶加一条"不在太空层"的地利（T2-F 做以太晶时本来就要改融晶的地利），不是 T1 的事。

---

## 6. 手测步骤（单人，打开 DebugTools；调试器模式右键循环，动作名以下面为准）

1. “M4 进度：拜月教徒（开/关）”设为开；“星核仪式：全套”：给七曜台 8、粉笔 20、阵心、三对晶体、祭品，并（单人）解锁笔记和仪式。**先看图录**：能点开 `alchemy.starcore`（由融晶页引出）。
2. “天穹：传送到太空层（仅单人）”，脚下放平台；七曜台每边 3 座、粉笔 16 枚，阵核放 虚晶、工件格放 律·乱 晶，右键：预览写出，开始 120 秒。拿到星核晶（提示行显示三魔素 虚·律·乱）。再试：阵核 虚晶＋工件 虚晶 → 预览红字“星数不合”，不能开始。（验收 4、星核晶存取：放进阵心再取出，关档重开看还是三魔素。）
3. 回地面。“事件：月亮事件（四根天界柱，开始/停止）”，“四柱共振：全套”。唤引铃座每边 2 座、粉笔 6 枚，阵核 律·虚 晶，30 秒做出星尘柱秘印。（验收：预览显示“四柱共振·星尘”，不是通用唤引。）
4. “柱：报告四根柱的护盾值”：都是 100。鼠标指向星尘柱，用星尘柱秘印：**星尘柱 75**，背包多一枚“共振余烬·星尘”，头顶出台词。再用一次：不变（每柱每次事件 1 次）。其余三根用“四柱共振：全套”给的另三枚秘印（T0 桩签名）依次指向各自的柱：**各 75**。（验收 2a。）
5. “天穹：补齐共振余烬（背包里没有的才给）”：补另外三枚。
6. **留一根柱不打**：“柱：四根柱护盾清零 / 复原（开关）”清零后，打掉其中三根（星尘柱留着）；“M4 设新月夜”；“天穹：全套”，到太空层布阵：锁链桩每边 2 座、粉笔 8 枚，阵核放星核晶。**先试 虚·律 双晶**：预览红字拒绝（验收 3）。换星核晶，120 秒做出封印秘印。
7. 打掉最后一根柱，60 秒后月亮领主降临（或“召唤：月亮领主”，同一场可以直接试）。鼠标指向它的头，放秘印：头顶台词；**下一束死亡射线转得慢（约 70% 的角速度）**；再下一束恢复（路 A）。用封印光柱的 10 秒内看敌弹是否变慢。
8. 联机（一台主机＋一个客户端，主机开 DebugTools）：第二个客户端在第 4 步剪护盾之后才进服，用“柱：报告四根柱的护盾值”（客户端按键，动作在服务器跑，回复发给按键的人）对比两边。
9. 240 Hz：把显示器刷新率提高、关帧跳过，悬停唤引铃座和星核晶，看悬停行不闪；看方阵和光柱的转速与 60 Hz 一样。

---

## 7. 改了共用文件的哪里（逐处，全是加法，不改现有行为）

| # | 文件 | 加了什么 | 为什么 |
|---|---|---|---|
| 7.1 | `Content/Ritual/RiteRecipes.cs` | `RiteRecipe.Refusal`（`Func<RiteCoreTE, string>`，默认 null） | 星核仪式要写"星数不合"，天穹封印要写"只认星核晶"；`ExtraBlock` 拿不到阵核，`Site` 只能返回布尔，原来只能显示"天时地利不对" |
| 7.2 | `Content/Ritual/RiteDiagram.cs` | `RiteCheck.Refusal`；`Evaluate` 里阵核（和工件）都在时算 `recipe.Refusal`，非 null 就 `Block = RiteBlock.Invalid`（排在 `NoWork` 之后、`NeedPedestals` 之前） | 同上。没有 `Refusal` 的配方行为不变 |
| 7.3 | `Content/Ritual/RitualNet.cs` | `ShowPreview` 在预览下面多打一行红字；`ShowBlock` 对"有 `Refusal` 的 `Invalid`"不再重复打（预览已写） | 同上 |
| 7.4 | `Content/Ritual/SigilSystem.cs` | `public static event Action<NPC> PillarCounterApplied`（`TryApplyPillar` 成功后触发，`Unload` 里清）、`public static Vector2 CastAim`（`ServerCast` 进柱 handler 前设，因为 handler 签名没有鼠标位置，四根柱相隔 100 多格要靠鼠标选） | 第 3.2 节 |
| 7.5 | `Localization/zh-Hans/Mods.ArcaneResonance.hjson`、`en-US/…` | `Research.Names` 5 条、`Research.Notes.StarCore`、`Ritual.Recipes` 3 条（StarCore、PillarStardust、SkySeal） | 这些键的根在主 hjson（`RitualNet.RecipeName`、`ResearchText` 读它），组文件放不进去；英文默认值在代码里，主 hjson 里补中英同键 |
| 7.6 | `Content/Debug/M4DebugActions.cs`（T0） | **没改** | T0 的桩 handler 经事件路径也能剪护盾，不用改它 |

**没碰**：`CrystalData.cs`、`Signatures.cs`、`CrystalCraft.cs`（星核晶仍被 `IsPlain3` 拒绝）、`CodexData.cs`（各页的登记在 T0 已接好）、`ResearchData.cs`、`M4Ids.cs`、`PedestalTileBase`（铃座只继承）。

---

## 8. 偏离

1. **射线生成者**：头和自由之眼，不是"头、手、自由之眼"（第 1 节）。
2. **一张笔记开四样**（星核仪式、唤引阵图、两个秘仪）：计划没写拆法。理由：门槛都是"教徒已击败"，四样都是这一条线的东西，拆开只会多一次研究棋盘；以后想拆，在 `StarCoreRite.OnModLoad` 的 `RegisterUnlock` 里分开，不影响别处。
3. **天穹封印的阵核不对时不做残印**，直接拒（`Refusal`），照验收 3 的"被拒"；天时地利不对仍做残印。
4. **柱的克制效果走事件**，不是 handler 里调（第 3.2 节）。
5. **handler 对匹配的秘印一律返回 true**（第 3.3 节）。
6. **秘印的"余烬"在使用时给**（`Shoot`），不在 `OnConsumeItem`：`Shoot` 是现有秘印唯一的使用入口，确定在本人客户端、每次使用一次。
7. **天穹封印的克制时间 40 秒**是我估的：头的一轮攻击约 600 刻、放射线一次（`MoonLordAttacksArray` 的 `[0,0,*]` 一行总和 600），自由之眼按自己的表放；40 秒够等到下一束，但**没实测**。
8. **图录页 id** `alchemy.starcore`（计划写 `craft.starcore`）。
9. **四柱只启用星尘一行**，但物品类四个都做了。
10. **没做预览 GIF**（plan 4.1 写由 worker 用代码录帧导出）：2.3 的步 1–8 没列，也没进游戏，没法录。

---

## 9. 需集成 / 后面的组注意

| 给谁 | 事 |
|---|---|
| T5-b | ① `PillarResonanceRite.Rows` 三个 `Enabled: false` 改成 true（日耀、星旋、星云），**同时**去掉 T0 `M4DebugActions` 里对应的桩签名（桩会被真签名替换，不去也行）。② 补 `arcana.pillar` 页文案里三柱的行（现在写的是四柱通用说法，星尘是例子）。③ 矩阵里三个柱的桩改真参数再跑。④ 三根柱的克制减益共用 `PillarResonanceDebuff`，不用新做。⑤ 三枚秘印、三枚余烬、占位图已有 |
| T4-b、T5-c | 唤引铃座（`SummonBellItem`、`SummonBellTile`）直接用；真名点唱的配方要避开星尘柱的 律·虚＋地牢（矩阵 ⚠，见 T0 报告） |
| T2-C / T3 | 天穹药剂做好后：`SkySealRite.Offerings()` 里把 `(ItemID.SoulofLight, 10)` 换成 `M4Ids.RecipeCelestial` 对应的药剂 ×1；图录 `arcana.skyseal` 的 How 里"光明之魂 10 个（天穹药剂做出来之前…）"改一句；`tools/rite_matrix` 的 SkySeal 桩祭品名里 `SoulOfLight` 换掉 |
| T2-F | ① 融晶与星核仪式的顺序相关格（第 5 节），融晶加"不在太空层"地利最干净。② `CodexData.Craft` 等没有 `craft` 分类，星核页放 `alchemy` |
| T3（语言文件比对） | 本次动了主 hjson 两个（只加键）和 4 对新 hjson；tML 载入时可能重写 |
| T7 / 文档 | ① `chosen-design 4.9` 的"第 6 种手段：改柱护盾计数"：实现在 `PillarShield.Reduce`，同步靠原版 101。② `plan.md` 3.3 表：射线生成者"头、手、自由之眼"→"头和自由之眼"，`MoonLordFreeEye` 是 400。③ 星核晶仍无专用贴图（T0 的偏离 11，美术清单里"星核晶物品图"） |
| 美术 | 第 10 节 13 张占位图；星核晶物品图、天穹光柱参考图、四柱合页底图（后面的组） |

---

## 10. 占位图清单（`tools/gen_m4_t1_placeholders.py` 生成，只写不存在的文件；真图由美术会话覆盖）

| 文件 | 尺寸 | 帧布局 |
|---|---|---|
| `Content/Ritual/Arcana/Shared/SummonBellItem.png` | 16×30 | 单帧 |
| `Content/Ritual/Arcana/Shared/SummonBellTile.png` | 18×36 | 一种样式，1×2 格；16×16 一格、格间 2 px；上格第 0–15 行，下格第 18–33 行 |
| `Content/Ritual/Arcana/PillarResonance/PillarSolarSigil.png`、`PillarVortexSigil.png`、`PillarNebulaSigil.png`、`PillarStardustSigil.png` | 30×30 ×4 | 单帧；柱色：日耀橙、星旋青、星云粉、星尘蓝 |
| `…/EmberSolar.png`、`EmberVortex.png`、`EmberNebula.png`、`EmberStardust.png` | 20×24 ×4 | 单帧；同柱色 |
| `…/PillarResonanceDebuff.png` | 32×32 | 单帧（四柱共用） |
| `Content/Ritual/Arcana/SkySeal/SkySealSigil.png` | 30×30 | 单帧；紫 |
| `…/SkySealDebuff.png` | 32×32 | 单帧 |

共 13 张。其余图（弹幕用原版魔法飞弹贴图占位、光柱与方阵全部代码画）不需要文件。

---

## 11. shortcut、编译、没查的

shortcut 清单：
1. 路 B 没写（第 3.1 节）。
2. 天穹封印克制 40 秒是估的。
3. 封印的敌弹压慢是"出生时改一次速度"，对出生后自己加速、或本来就靠 `ai[]` 控速的弹幕不准；不含死亡射线。区域是个 `List`，逐个敌弹扫，一次最多几块，不做空间索引。
4. 柱的 handler 靠 `SigilSystem.CastAim`（一个静态属性，只在 handler 运行期间有效）；以后 `RegisterPillarCast` 的签名要是改了（带上鼠标位置）就删它。
5. 星核仪式的"太空层"按阵心的格 Y 判，不按玩家。
6. 研究笔记一张开四样（第 8 节第 2 条）。
7. 星核晶没有专用贴图（T0 同）。

编译：`powershell -ExecutionPolicy Bypass -File tools\build_locked.ps1`：**0 错误 0 警告**，耗时约 6 秒，dotnet 进程峰值内存合计约 1.5 GB（脚本口径）。矩阵：`dotnet run --project tools\rite_matrix`：0 ✗。`python tools\codex_check.py`：158 页，0 ERROR。编码：新增和改动的 `.cs`、`.hjson`、`.md`、`.py` 都是 UTF-8 无 BOM、CRLF、裸 LF 0（逐个脚本核过；原文件无 BOM，保持）。

没查：
- **全部没进游戏**：仪式流程、预览红字、克制是否真的让射线变慢、柱护盾、余烬、悬停行、240 Hz、联机路径，都只做了代码对照、反编译和矩阵。
- 主 hjson 的新键 tML 载入时是否被重写，没看。
- ModSystem 的 `OnModLoad` 先后顺序（影响第 5 节那一格顺序相关）没核。
- 自由之眼那一路（头先死、自由之眼放射线时，克制是否仍能把减益传给它）：读 `CounterLinkSync` 的代码看会传（每 10 刻传给没有减益的部件），没实测；若克制期间头刚好死了，自由之眼出生后最多 10 刻才拿到减益。
- 月亮事件之外使用柱秘印时，灰字提示的文案没和用户对过。

---

## 12. 收尾记录（合并之后补的）

- 分支提交 `eeebb2f`（`M4-T1：竖切（星核仪式、唤引铃座、四柱共振·星尘、天穹封印）`），在 `8007527` 之上。合并时 main 已前进到 `d885512`（美术会话的 `M4-美术：59 个暂存文件`，只加 `docs/art/m4/**` 和 `tools/art/m4_*.py`），`--no-ff` 合并无冲突：合并提交 **`9b7de80`**。
- main 上完整编译：**0 错误 0 警告**，已打包（`Mods\ArcaneResonance.tmod` 2026-12-05 00:54:56，2090028 字节）；`powershell -ExecutionPolicy Bypass -File tools\check_mods_folder.ps1`：“OK：Mods 目录没有发现疑似误打包的 tmod”。worktree `..\ArcaneResonance-wt\m4-t1\ArcaneResonance` 已 `git worktree remove`，分支 `m4/t1-slice` 保留，没推送。
- **美术暂存图对照**（`docs/art/m4/`，美术会话已先出了同名图，集成者复制进 `Content/` 即可覆盖占位）：

| 暂存图 | 覆盖哪张占位 | 尺寸对照 |
|---|---|---|
| `Arcana/PillarSolarSigil.png`、`PillarVortexSigil.png`、`PillarNebulaSigil.png`、`PillarStardustSigil.png` | `Content/Ritual/Arcana/PillarResonance/` 同名 | 30×30，一致（星尘柱已核） |
| `Arcana/SkySealSigil.png` | `Content/Ritual/Arcana/SkySeal/SkySealSigil.png` | 30×30，一致 |
| `Debuffs/PillarDebuff.png` | **要改名**为 `Content/Ritual/Arcana/PillarResonance/PillarResonanceDebuff.png`（类名是 `PillarResonanceDebuff`） | 32×32，一致 |
| `Debuffs/SkySealDebuff.png` | `Content/Ritual/Arcana/SkySeal/SkySealDebuff.png` | 32×32，一致 |
| `Embers/EmberSolar.png` 等四张 | `Content/Ritual/Arcana/PillarResonance/` 同名 | 暂存图 26×26，占位是 20×24；物品图尺寸不要求一致，但**换图时核一下手感与提示栏**（星尘已核尺寸，其余三张未逐张核） |
| `Pedestals/SummonBellItem.png`、`SummonBellTile.png` | `Content/Ritual/Arcana/Shared/` 同名 | 16×30 与 18×36，一致 |

占位脚本只写不存在的文件，覆盖后重跑不会改回占位。