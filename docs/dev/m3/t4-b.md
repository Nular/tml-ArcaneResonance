# M3 第三轮 T4-b：碎晶音叉（史莱姆皇后）、通用领域报告

> 条目 it_d257f3fc，分支 `m3/t4-b`，基线 main `ce07eee`，worktree `..\ArcaneResonance-wt\t4b\ArcaneResonance`。依据 `docs/dev/m3/round3-plan.md` 2.1、2.6、3，`round3-plan-review.md` S6，`t0-base.md`，`t1-slice.md`（目录和写法照它）。
> 编译一律走 `tools\build_locked.ps1`，0 错误 0 警告（首次编译开始 2026-12-04 20:58:29；提交前最后一次开始 21:11:23，0 错误 0 警告）。**未进游戏、未推送、未合并。所有行为结论都是读反编译代码、读代码和跑选配方矩阵得来的，没有实机验证**，见第 8 节。
> 注意：我的编译把分支版 `Mods\ArcaneResonance.tmod` 打进了公共 Mods 目录；请勿用它进游戏，等集成者在 main 重新打包。

## 0. 验收对照

| # | 条目 | 结论 |
|---|---|---|
| 1 | 先核实：`NewNPC` 之后又 `SetDefaults`，`OnSpawn` 里设的 `active=false` 会不会被重置 | **会被重置**，第 1 节。所以没用 `CounterKit.SummonBlock`，自写 `CrystalShatter`（在 `SetDefaults` 钩里再关一次，`PreAI` 兜底） |
| 2 | 调试器里挡 100% 召唤的入口；单人和联机各验一次的步骤 | 入口：“碎晶：挡 100% 水晶史莱姆”；步骤第 5 节（单人 5.2，联机 5.3） |
| 3 | 阵核要阶 3 乱·律；`SummonBlock`×3、K3 晶刺丢 50% | 阶 3 且签名对上 2 种（乱、律）；晶刺 K3 `ProjectileTweak(…, 926, 0.5)`；召唤拦截见第 1 节 |
| 4 | 通用领域没有签名，阵核排除已登记签名秘仪会接受的；最后注册；矩阵里验证只在没有别的配方可选时被选中；两个秘仪都进矩阵 | 第 2.3、3 节。18 条情形全过（含反注册顺序） |
| 5 | 网络走 `ArcanaMsg.Event/Request`，不占新号 | 只用 `Event`，`RiteKind.CrystalFork` 子类型 1（碎裂特效）、2（调试清点）；没有新网络号 |
| 6 | 每秘仪一个目录，图录页、两份 hjson，不碰 T4-a 目录和共用文件 | 见第 2.1 节；共用文件的活写进第 6 节 |
| 7 | `check_mods_folder.ps1` | 见文末提交时的运行结果（第 9 节） |

## 1. 先核实：`OnSpawn` 里设的 `active=false` 会不会被 `SetDefaults` 重置

**结论：会。** 史莱姆皇后放水晶史莱姆的那一段原版代码，在 `NewNPC`（里面跑 `NPCLoader.OnSpawn`）之后又对同一个槽调一次 `SetDefaults`，而 `NPC.SetDefaults` 的前半段就写 `active = Type != 0`。`CounterKitSummons` 那样"只在 `OnSpawn` 里设 `active=false`"的拦法，对她**无效**：水晶史莱姆照样活着，血量也被 `SetDefaults` 重置回满。

依据（`ilspycmd` 反编译 tML 1.4.4.9 的 `Terraria.NPC`，行号是我的反编译文件 `scratch\t1\Terraria.NPC.decompiled.cs`）：

| 事实 | 位置 |
|---|---|
| 皇后 = `NPCID.QueenSlimeBoss` 657，`aiStyle 121`；`flag2 = life <= lifeMax / 2` 是二阶段 | `AI_121_QueenSlime` 行 46127、46274 |
| 每掉 2% 血（二阶段 1.5%）进循环，生 1～2 只：`int n = NewNPC(GetSpawnSourceForNPCFromNPCAI(), x, y, 658/659/660); Main.npc[n].SetDefaults(type); … if (netMode == 2 && n < 200) NetMessage.SendData(23, n);` | 行 46910–46932（`NewNPC` 46926，第二次 `SetDefaults` 紧接着） |
| `NewNPC`：`SetDefaults(Type)` → 设 `whoAmI`、位置 → `active = true` → … → **`NPCLoader.OnSpawn`** → `return` 槽号；`NewNPC` 自己不发包 | 行 91598–91645 |
| `NPC.SetDefaults(int, NPCSpawnParams)` 前半：`active = Type != 0;`（所以第二次调用把 `active` 又设回 true）；后半 `NPCLoader.SetDefaults(this)`（行 12870，`GlobalNPC.SetDefaults` 在这里跑），再往后只有 `life = lifeMax` 等，**没有再碰 `active`** | 行 3638、12870、12880 起 |
| 联机：消息 23 对 `!active` 的 NPC 写 `life = 0`；客户端读到 `life <= 0` 就 `active = false` | `NetMessage` 行 698 起、`MessageBuffer` 行 1755 起 |
| `UpdateNPC` 一开头 `if (!active) return;`（失活的槽不跑 AI） | 行 107463 |
| 晶刺：`Projectile.NewProjectile(GetSpawnSource_ForProjectile(), …, 926, …)`，`926` = `ProjectileID.QueenSlimeGelAttack`；一阶段 6 发（`num14 = 6`，间隔 2π/10，是一扇）、二阶段 10 发（一整圈）；`GetSpawnSource_ForProjectile()` = `GetSource_FromAI()` = `EntitySource_Parent(皇后)`，所以 `CounterKitProjectiles.OnSpawn` 认得到母体 | 行 46796–46822、107956 |

**做法**（`Content/Ritual/Arcana/CrystalFork/CrystalShatter.cs`）：

1. `OnSpawn`（服务器 / 单人）：来源是皇后、且皇后有 `ShardChimeDebuff`（或调试开关开着）→ 给这个槽记一个"标记"（槽号 → 类型、游戏刻），并先设 `active=false`（对不会再调 `SetDefaults` 的调用方已经够用）。
2. `GlobalNPC.SetDefaults`（在 `NPC.SetDefaults` 里、`active` 被设回 true 之后跑）：槽被标记（同类型、2 刻内）就再设 `active=false`。随后原版发的消息 23 带着 `life=0`，客户端也关掉，所以客户端不会留下它。
3. `PreAI` 兜底：万一槽在第一次 AI 时还活着（钩子顺序和预期不同），就关掉并发 `SyncNPC`。最坏结果是客户端看到一刻，不会有活着的。
4. 客户端的碎裂特效走 `ArcanaMsg.Event`（单人直接放）。

**影响面**（我扫了整个反编译的 `NPC.cs`，找"`NewNPC` 后 3 行内 `SetDefaults`"的写法）：和"`NewNPC` + 母体来源"有关的只有皇后（46926）和史莱姆王（24092，`aiStyle 15`，每掉 5% 血生史莱姆）；史莱姆王的克制是跳高和缩身，没用 `SummonBlock`，不受影响。其余都是自然刷怪、受击分裂（来源不是 `EntitySource_Parent` 的 AI 来源）。M2 / T1 已用的 `SummonBlock`（世纪花触手 264、蛾魔蛋等）的生成点没有第二次 `SetDefaults`，不受影响。**共用的 `CounterKitSummons` 本身没改**（冻结文件）；建议集成者给它也加一个 `SetDefaults` 钩，见第 6 节。

## 2. 做了什么

### 2.1 文件

| 路径 | 内容 |
|---|---|
| `Content/Ritual/Arcana/CrystalFork/CrystalForkRite.cs` | 文本帮手 `ForkText`、克制减益 `ShardChimeDebuff`、`CrystalForkRite`（配方、签名、扫描线索、K3 晶刺规则、研究解锁）、秘印 `QueenSlimeSigil` |
| `…/CrystalFork/CrystalShatter.cs` | `CrystalShatter`（拦召唤，见第 1 节）、`CrystalForkNet`（两个 `ArcanaMsg.Event` 子类型）、`QueenSlimeChimeFx`（克制期间皇后身上的贴图特效） |
| `…/CrystalFork/ForkChimeProj.cs` | 秘印的法术弹幕 `ForkChimeProj`、晶体类名单 `CrystalKind` |
| `…/CrystalFork/CrystalForkDebug.cs` | 调试器三个动作 |
| `…/CrystalFork/QueenSlimeSigil.png`、`ShardChimeDebuff.png` | 美术：`docs/art/m3r3/Arcana/` 里的 `QueenSlimeSigil.png`（30×30）、`ShardChimeDebuff.png`（32×32）原样复制，类名照 manifest 取，所以不用改名 |
| `Content/Ritual/Arcana/DomainBasic/DomainRite.cs` | 文本帮手 `DomainText`、`DomainDebuff`（压域）、`DomainRite`（研究、配方、阵核规则）、秘印 `DomainSigil` |
| `…/DomainBasic/DomainFieldProj.cs` | 秘印的法术弹幕 `DomainFieldProj` |
| `…/DomainBasic/DomainDebug.cs` | 调试器两个动作 |
| `…/DomainBasic/DomainSigil.png`、`DomainDebuff.png` | 美术：同上，`DomainSigil.png`（30×30）、`DomainDebuff.png`（32×32） |
| `Content/Codex/CodexData.M3Arcana.CrystalFork.cs`、`….DomainBasic.cs` | 图录页 `arcana.queenslime`、`arcana.domain` 及从老页引出的 `See` |
| `Localization/{zh-Hans,en-US}_Mods.ArcaneResonance.M3ArcanaCrystalFork.hjson`、`…Codex.M3ArcanaCrystalFork.hjson`、`…M3ArcanaDomainBasic.hjson`、`…Codex.M3ArcanaDomainBasic.hjson` | 中英同键（脚本核对：4 对键集一致，中文 Brief ≤ 24 字，英文 ≤ 60 字符） |
| `tools/rite_matrix/Program.cs` | 矩阵加了爆发形一组、情形 6–18、反注册顺序一列（第 3 节） |

没有新方块，所以没有 `HoverLine` 要接；计时、年龄都在 `AI`（刻）里，`PreDraw` 只读 `timeLeft`，特效数走 `FxQuality.Particles`、亮度走 `FxSafety`。

### 2.2 碎晶音叉

| 项 | 内容 |
|---|---|
| 形、基座 | 爆发形，M2 的三角基座（只读不改），每边 ≥ 2 座，粉笔 ≥ 4 枚 |
| 阵核 | `CoreOk`：阶 ≥ 3 且和皇后的签名对上 2 种（乱、律）。**阶 3 的乱·律晶**在神圣之地的珍珠石上、灵气 ≥ 400 就能长（`Crystals.cs`：珍珠石＝乱，灵气 400＝律），不用新规则 |
| 祭品 | 粉凝胶 ×20、水晶碎块 ×10 |
| 天时 / 地利 | 白天 / 神圣之地：阵心 81×61 格内神圣草、珍珠石、珍珠沙、神圣硬化沙、神圣砂岩、神圣冰 ≥ 100 块 |
| 时长 | 仪式 45 秒 |
| 签名 | 乱（固定）、律；爆发形；克制 15 秒（专家 ×0.8、大师 ×0.65，`SigilSystem` 统一算）；**固定签名，不带随机池**（第 7 节第 1 条） |
| 克制 | ① 皇后放出的水晶史莱姆（蓝 658、粉 659、紫 660）出生即碎，概率 1（设计"立即碎裂"）；② 晶刺 926 约一半不出手（K3，`SpikeDrop = 0.5`） |
| 秘印的法术 | 脚下蓄势 0.5 秒（30 刻），一声共振，半径 30 格，伤害 150、击退 5；晶体类敌人（皇后、三种水晶史莱姆、花岗岩魔像和飞怪）翻倍；对 Boss 合计 ≤ 最大生命 6%（`ArcanaBossCap`） |
| 发现线索 | 扫描明胶晶（`ItemID.QueenSlimeCrystal`）和皇后本体都读出乱（`AddItemClue`、`AddBossClue`）；图录页引子和页边各带一句。**学者传闻和研究笔记暗示是共用文件的事**，第 6 节 |
| 研究 | 秘仪 id `C.M3r.ArcanumCrystalFork`，挂在 M2 二级笔记“阵学二层”（和通用爆发同一张，爆发阵图在那里）；配方要爆发阵图＋这个秘仪 |
| 克制外观 | 皇后身上六片碎晶（乱粉、律金）绕行，头顶一枚符文，都用 `PreDraw` 画，不在移动的 Boss 身上生成世界粒子 |

### 2.3 通用领域

| 项 | 内容 |
|---|---|
| 形、基座 | 领域形，M1 重岩基座（只读不改），每边 ≥ 2 座，粉笔 ≥ 6 枚 |
| 阵核 | `DomainRite.CoreOk`：阶 ≥ 2，并且**不被任何别的秘仪想要**：① 任何已登记的领域形签名，用和秘印一样的 `Signatures.Match` 对上 ≥ 2 种就拒绝（包括重山印这种没写 `CoreOk` 的）；② 同在重岩基座上、别的非兜底配方的 `CoreOk` 接受就拒绝。读的是运行时登记表，所以 T4-a / T5 以后加的秘仪自动算进来 |
| 祭品 | 石块 ×50、苔铃 ×2（计划写"任一魔法草药"，配方格式一格一种物品，所以固定为苔铃，第 7 节） |
| 天时 / 地利 | 无 / 无 |
| 登记 | `Fallback = true`，并且在 **`PostSetupContent`** 里登记，晚于所有 `OnModLoad`，所以排在列表最后；`RiteDiagram.PickAmong` 只在别的配方都被筛光时才选它，和登记顺序无关（矩阵第 3 节用反序验证） |
| 产出 | 秘印永远标成残印（`Residual = true`，`Signatures.Match` 对残印返回 0），所以带什么阵核都不会克制任何 Boss；阵核只给领域上色。阵核被别的秘仪占着时（`CoreOk` 不过）：成的是残印，**阵核不消耗**、秘印里不带它 |
| 秘印的法术 | 脚下一片领域，半径 22 格，20 秒；里面敌人每 0.75 秒（45 刻）受一次伤，伤害 30；非 Boss 敌人中 `DomainDebuff`（移动慢 25%，每次受击续 90 刻）；对 Boss 合计 ≤ 6%，且不会让 Boss 变慢。阵核的两个魔素给领域两道光上色（`ai[1]`、`ai[2]`），没有阵核是金色和灰白 |
| 研究 | 秘仪 id `C.M3r.ArcanumDomain`，挂在“阵学二层”；配方要领域阵图（笔记“山”）＋这个秘仪 |

数值预算（估算，未实测）：碎晶音叉一次 150（晶体类 300），对中后期单体约一次 8 秒输出的量级但是一次性；领域最多 26 次×30＝780，持续、打不同敌人，对 Boss 都被 6% 封顶。两者都不进 7.4 的持续输出上限（秘印是一次性的）。

## 3. 选配方矩阵

工具 `tools/rite_matrix`（T0 的）：先 `build_locked.ps1` 打 mod，再 `dotnet run --project tools\rite_matrix`，输出在 `tools\rite_matrix\bin\Debug\net8.0\matrix.md`。矩阵跑的是 mod 里**真的** `RiteDiagram.PickAmong`，配方是桩；我把两个秘仪的桩改成它们的真参数：碎晶音叉的 `CoreOk`、天时、地利、祭品；通用领域的祭品改成石块＋苔铃，`CoreOk` 的桩是 T0 写的"阶 ≥ 2 且别的领域配方的 `CoreOk` 或重山印的签名不接受"，和真 `CoreOk` 的①②两条一致（真函数要读 `Signatures`、`RiteRecipes`，离开游戏跑不了，所以真函数的行为要靠第 5 节的调试器动作在游戏里核）。新增爆发形一组（通用爆发＋碎晶音叉）、阵核列加了"乱·律 T3"，"必测五条"改成"必测情形 18 条"并多一列"反注册顺序选中"（把列表倒过来再选一遍：Fallback 不该受登记顺序影响）。

| # | 情形 | 新顺序 | 旧顺序（T0 前） | 反注册顺序 | 期望 |
|---|---|---|---|---|---|
| 1 | 土·水阵核＋重岩基座＋晴天＋只带重山印祭品 | MountainSeal | RustRain | MountainSeal | ✓ |
| 2 | 同阵核＋雨夜地下＋带锈药 | RustRain | RustRain | RustRain | ✓ |
| 3 | 火·律阶3＋镜面基座＋夜晚地表＋只带镜光帷幕祭品 | MirrorVeil | TwinPrism | MirrorVeil | ✓ |
| 4 | 同上＋带光明之魂 | TwinPrism | TwinPrism | TwinPrism | ✓ |
| 5 | 风·土阶2＋重岩基座＋只带石块和苔铃 | DomainBasic | DomainBasic | DomainBasic | ✓ |
| 6 | 乱·律阶3＋三角基座＋白天神圣地＋只带碎晶音叉祭品 | CrystalFork | CrystalFork | CrystalFork | ✓ |
| 7 | 同上，夜晚（残印，仍选碎晶音叉） | CrystalFork | CrystalFork | CrystalFork | ✓ |
| 8 | 乱·律阶3＋白天神圣地＋通用爆发和碎晶音叉两套祭品 | CrystalFork | CrystalFork | CrystalFork | ✓ |
| 9 | 无阵核＋只带通用爆发祭品 | BurstBasic | BurstBasic | BurstBasic | ✓ |
| 10 | 乱·律阶3＋只带通用爆发祭品（祭品先于阵核） | BurstBasic | CrystalFork | BurstBasic | ✓ |
| 11 | 乱·律阶3＋重岩基座＋只带石块和苔铃 | DomainBasic | DomainBasic | DomainBasic | ✓ |
| 12 | 土·水阶3＋只带石块和苔铃（阵核被重山印占着：成残印，阵核不耗） | DomainBasic | RustRain | DomainBasic | ✓ |
| 13 | 土·水阶3＋雨天＋重山印和通用领域的祭品都带 | MountainSeal | RustRain | MountainSeal | ✓ |
| 14 | 土·水阶3＋雨夜地下＋锈蚀雨和通用领域的祭品都带 | RustRain | RustRain | RustRain | ✓ |
| 15 | 生·虚阶3＋枯荣轮转和通用领域的祭品都带，地下丛林 | Withering | Withering | Withering | ✓ |
| 16 | 风阶1＋只带石块和苔铃（阶 1 不够，残印） | DomainBasic | MountainSeal | DomainBasic | ✓ |
| 17 | 乱·律阶3＋背包空（没有别的秘仪要这颗阵核） | DomainBasic | DomainBasic | DomainBasic | ✓ |
| 18 | 生·虚阶3＋背包空＋夜晚地下丛林（枯荣轮转接受，通用领域拒绝） | Withering | Withering | Withering | ✓ |

读法：
- **通用领域只在没有别的配方可选时被选中**：情形 13、14、15 里它的祭品和别的秘仪的祭品同时带着，选的永远是别的秘仪；情形 5、11、12、16、17 是它唯一可选，选它。
- 整张"领域形"表里，每个秘仪行（MountainSeal、Hearth……Withering、RustRain、SeaVeil、TuneToll）在所有阵核列下都选自己，`DomainBasic` 行在所有阵核列下选 `DomainBasic`（旧顺序里它在 土·水、火·生 等列会被 RustRain、Hearth 等抢走）。
- 爆发形一组：`BurstBasic` 行在所有阵核下选自己（乱·律列旧顺序会被碎晶音叉抢走），`CrystalFork` 行在所有阵核下选自己。
- 和通用领域无关的发现（不属于我的范围，记一笔）：**M2 安眠香云（阵核 `Has(生)`）和 T1 枯荣轮转（生·虚）在背包空、阵核含生时都接受**，靠时辰（安眠香云要白天）和地点分开；背包里有各自的祭品时由"祭品齐全"分开。不影响本批。

## 4. 联机：谁算数、谁同步

| 系统 | 谁算数 | 谁同步 |
|---|---|---|
| 碎晶音叉的法术（`ForkChimeProj`） | 放秘印的玩家的客户端生成弹幕、结算伤害和 6% 上限（弹幕客户端权威，chosen-design 10.2） | 弹幕生成包（原版）；别的客户端只画。无 `netImportant`：整个效果 1.4 秒，中途进服的人不会错过 |
| 克制的判定和上减益 | 服务器 / 单人（`SigilSystem.TryApplyCounter`，K2 瞄准、队伍上限、适应、难度缩放都在里面） | NPC 减益由原版同步；克制台词一次性广播（`SigilCounter`） |
| 水晶史莱姆碎裂 | 服务器 / 单人（`OnSpawn`、`SetDefaults`、`PreAI` 只在 `netMode != 1` 做；标记是那一端的静态表） | 失活的槽由原版消息 23（`life=0`）带给客户端；碎裂特效走 `ArcanaMsg.Event`（`RiteKind.CrystalFork`，子类型 1：类型 short + 位置 2 float） |
| 晶刺减量 | 服务器 / 单人（K3，`CounterKitProjectiles.OnSpawn`；丢掉的弹幕下一刻被服务器杀掉并发 `KillProjectile`） | 原版弹幕包和 `KillProjectile` |
| 通用领域的法术（`DomainFieldProj`） | 放秘印的玩家的客户端结算伤害和 6% 上限 | 弹幕包 + `netImportant`；年龄每秒由放秘印者写进 `ai[0]`，别的客户端追到它（中途进服不会重播入场）；`ai[1]`、`ai[2]` 的阵核颜色随弹幕包走 |
| 压域减速 | 每一端从同步的 NPC 减益各自读（`ModBuff.Update(NPC)`），和 `CounterKitNPC.PostAI` 同一个"位置拉回"做法；Boss 不吃 | NPC 减益由原版同步（受击的客户端 `AddBuff`） |
| 做秘仪、选配方 | 服务器（`RiteDiagram.Evaluate` / `PickRecipe`，`CoreOk` 读的签名表是同步的） | 现有 `RiteCoreTE` 同步，没改 |
| 调试器动作 | 服务器 / 单人（`DebugAction` 消息，服务器核 `DebugTools`）；"清点"再发一条 `Event`（子类型 2）让按键的客户端报自己看到的数 | — |

## 5. 手测路径（调试器全套）

调试器模式右键 +1 循环，T0 和各组登记的在内置模式之后；本批 5 个，名字以“碎晶：”“领域：”开头。要 `DebugTools` 开。

### 5.1 碎晶音叉（整条链）

1. 调试器切到“碎晶：全套…”，左键：发乱·律晶（阶 3）、三角基座 6、阵心、粉笔 10、粉凝胶 20、水晶碎块 10、明胶晶 1、完美秘印 2；单人时直接解锁爆发阵图和秘仪。
2. （要走仪式）去神圣之地、白天，布阵：三角基座每边 2 座、粉笔 4 枚，晶体放进阵心，右键开始，45 秒，拿到秘印。想验“残印”：夜晚或不在神圣之地做一次，秘印提示里写“残印”。
3. 调试器“召唤：史莱姆皇后”（T0 登记）。皇后在 150 格内时，放秘印（给的 2 枚也行）：头顶浮出“音叉一响，晶体碎在出生那一刻。”；克制期间（15 秒）打掉她 2% 血，应该没有水晶史莱姆，只有碎裂的光；晶刺扇或圈里约一半发不出。
4. 换一颗别的阵核（例如 M1 的火·律晶）做一次：布得成阵，但出的是残印，放出后只有共振，没有克制。
5. 对照：克制结束后再放一枚，应不起克制（皇后适应了）。

### 5.2 验证 `SetDefaults` 结论（单人，最关键的一步）

1. 切到“碎晶：挡 100% 水晶史莱姆”，左键：回复“已开”。这个开关不看克制，皇后放出的每只水晶史莱姆都按第 1 节的路径处理。
2. “召唤：史莱姆皇后”，打到她掉 2% 血以上（几下就够，二阶段 1.5%）。**期望：看不到任何水晶史莱姆，只有粉、蓝、紫的碎裂光**。
3. 切到“碎晶：清点水晶史莱姆”，左键：回复“本机上有 0 只水晶史莱姆（挡 100% 开着，应为 0）”。
4. 关掉开关（再点一次“挡 100%”，回复“已关”），再打掉她 2% 血：这次水晶史莱姆会正常出来，清点应大于 0。这一步证明刚才的 0 是拦出来的，不是没触发。
5. 想看"若只设 `active=false` 会怎样"：把 `CrystalShatter.SetDefaults` 里 `npc.active = false;` 注释掉再编译一次，清点会大于 0；`PreAI` 兜底会在下一刻把它们关掉并发同步，所以实际看到的是闪一下。本步只用于理解，不是必做。

### 5.3 联机（一台主机加一个客户端；服务器 `DebugTools` 开）

1. 两端进同一个世界，客户端拿调试器（动作在服务器执行）。
2. 重复 5.2 的 1～3。“清点”在聊天栏回两条：服务器报“服务器上有 N 只”，客户端报“这个客户端看到 N 只水晶史莱姆（服务器 N 只）”。**期望两个数都是 0，且相等**；开关关着时两个数相等且大于 0。
3. 第二个客户端中途进服（在皇后战中途）：它看到的水晶史莱姆数应等于服务器的，不会多出残留的。
4. 用真克制重复一遍（不开挡 100%，放秘印）：台词、碎裂光两端都看得到；晶刺丢弃只有服务器决定，两端的晶刺数一致。

### 5.4 通用领域

1. “领域：全套…”：发一颗没有任何签名秘仪接受的阶 2 晶体（回复里写出它的魔素；候选里挑的）、重岩基座 6、阵心、粉笔 10、石块 50、苔铃 2、完美秘印 1；单人解锁领域阵图和秘仪。
2. 布阵：重岩基座每边 2 座，粉笔 6 枚，晶体放进阵心；切到“领域：报告阵心会选哪条配方”，左键。**期望“会选 DomainBasic”，阻止原因 None，阵核合，做出来是正印**（"正印"这里是 `Residual=false`，秘印本身永远标残印、不克制，这是设计）。
3. 验证"只在没有别的可选时被选中"：往背包里放别的领域秘仪的整套祭品（例如重山印：30 凝胶、20 泥块、1 瓶苔铃滋补剂），再按“报告”，应改成 MountainSeal（或该秘仪）；拿掉再报，回到 DomainBasic。再换一颗别的秘仪接受的阵核（例如生·虚 T3，枯荣轮转的），背包空：应选那个秘仪，不选 DomainBasic。
4. 右键开始（30 秒）。拿到秘印，物品提示有“阵核：…”和“残印：没有克制效果”；阵心里的晶体被用掉。再用被别的秘仪占着的阵核重做（只带石块和苔铃）：成的是残印，**阵核还在阵心里**。
5. 放秘印：脚下 22 格领域 20 秒，颜色是阵核的两个魔素色；领域里的小怪每 0.75 秒掉血、移动明显变慢；召唤 Boss（比如皇后）放进领域：伤害合计 ≤ 6% 最大生命，Boss 的速度不变。联机：另一个客户端能看到领域，中途进服的人看到的圈不重播入场动画。

## 6. 需集成（共用文件，我没动）

| 项 | 内容 |
|---|---|
| 主 hjson 中文 | `Localization/zh-Hans/Mods.ArcaneResonance.hjson`：`Research.Names.C_M3r_ArcanumCrystalFork` 秘仪：碎晶音叉；`Research.Names.C_M3r_ArcanumDomain` 秘仪：通用领域；`Ritual.Recipes.CrystalFork.Name` 碎晶音叉；`.Success` 三角响了一声，一枚敲过的晶体落入你手中。；`Ritual.Recipes.DomainBasic.Name` 通用领域；`.Success` 圈合上了，一枚压地的秘印落入你手中。英文默认值已在代码里注册，进游戏后 tML 会把键写进主 hjson，请集成者补中文 |
| 学者传闻 | `Content/Npcs/ScholarNPC.cs` 的 `Order` 表（下一个未知签名的 Boss）：在合适位置加（皇后，`Main.hardMode` 后的某个进度，固定魔素乱）。提示词表 `Scholar.AspectHint.Chaos` 已有。传闻的"登记口"T0 没做，所以只能改共用文件 |
| 研究笔记暗示 | 设计要"研究笔记里一句暗示"，T0 没给"给老笔记加一句"的口。建议加在“阵学二层”页边或晶体页：“珍珠石上，晶体长得太满就会碎。” |
| `CounterKitSummons` | 建议给它加一个 `SetDefaults` 钩（同第 1 节的做法：`OnSpawn` 拦掉时记槽，`GlobalNPC.SetDefaults` 里再关一次）。加上之后任何 `SummonBlock` 对"`NewNPC` 后又 `SetDefaults`"的调用方都有效，皇后这边的 `CrystalShatter` 里拦召唤的那部分也就可以删，只留特效和调试开关。我没动，因为 `CounterKitRuntime.cs` 是冻结文件、M2 已验收 |
| 图录连线 | `CodexData.M3Arcana.CrystalFork.cs` 里用 `CodexRegistry.Get(…)?.See(…)` 给 `arcana.overview`、`arcana.burst` 各加一条到 `arcana.queenslime` 的 See；`DomainBasic.cs` 里给 `arcana.overview`、`arcana.burst`、`arcana.slime` 各加一条到 `arcana.domain` 的 See（和 T1 一样，可以挪进 `CodexData.Rites.cs`）。新页的 `Locked` 条件：拥有秘印或研究过对应秘仪 |
| 矩阵合并 | `tools/rite_matrix/Program.cs` 我和 T4-a 都会改（各自加自己的配方和情形）。我改的是：`Rec` 里 `"Burst"` 一行、`DomainBasic` 祭品名一行、爆发形一组、`Case` 里加一列、情形 6–18、阵核列加"乱·律 T3"、`Grid` 里两个条件。合并时冲突会在 `Case(…)` 段和 `cores` 一行 |
| 打包 | 我的编译把分支版 `ArcaneResonance.tmod` 覆盖到了公共 `Mods\`，集成者要在 main 重新打包再进游戏 |
| 美术 | 没有占位图：4 张都是 `docs/art/m3r3/Arcana/` 里美术会话画好的原图 |
| 其他共用文件 | 没有要改的 |

## 7. shortcut 清单

1. **签名不带随机池。** 计划写"第 1 个魔素固定、随机池 2 个"，但计划自己的阵核是阶 3 乱·律，而珍珠石上现有规则只长得出乱·律（珍珠石＝乱，灵气 400＝律）。池里若有第三种，该世界就没有养得出的阵核。要加池，先让 T2-E 的 `ReadMainAspect` 给珍珠石加第二条路。一行 `Signatures.Register` 的参数。
2. 通用领域的祭品固定为"苔铃 ×2"，不是"任一魔法草药"：`RiteRecipe.Offerings` 一格一种物品，"任一"要改共用的选配方代码。
3. 神圣之地用"阵心 81×61 格内 ≥ 100 块神圣方块"代替原版 `ZoneHallow`（配方的 `Site` 只有阵心坐标，没有玩家）。方块种类：神圣草、珍珠石、珍珠沙、神圣硬化沙、神圣砂岩、神圣冰；神圣之地的墙、其他 mod 的神圣方块不算。
4. 水晶史莱姆碎裂概率写死 1（设计"立即碎裂"）。想改成几成，改 `CrystalShatter.OnSpawn` 里的判断。
5. 通用领域的"压域"减速是"位置拉回"（`npc.position -= velocity × 0.25`），不是改速度；对每刻重设速度的 AI 是准确的 −25%，对靠惯性滑行的敌人比 25% 略弱。Boss（`boss` 或 `BossFight.Counts`）一律不吃。
6. 通用领域的 `CoreOk` 只认"领域形签名"和"同在重岩基座上的别的配方的 `CoreOk`"。别的基座（镜、爆发）的秘仪不影响它——它们走别的基座，本来就不竞争。
7. 晶体类名单（`CrystalKind`）只含皇后一家和两种花岗岩怪；别的 mod 的晶体怪、原版的水晶（如旧日军团的水晶座）不算。
8. 研究门：两个秘仪都挂在“阵学二层”，没有世界进度门；"打过哪些 Boss"由材料（水晶碎块、神圣之地）自然挡住。以后要加门，在 `PostSetupContent` 里把 `RegisterUnlock` 换成带世界门的笔记。
9. 克制台词是一次性广播，中途进服的人看不到那一句（同 T1）。
10. 伤害和范围（150、30 格、30、22 格、20 秒）是按设计表估的，没有对着"本阶段顺配魔法武器 8 秒输出"实测。
11. 调试器的研究解锁只在单人档生效（研究在玩家自己的客户端），多人里会回复一句说明。
12. 皇后被秘印克制期间，她身上画的碎晶用屏幕坐标偏移，不随她的缩放变化（皇后大小固定，影响不大）。

## 8. 没核的

- 全部没有进游戏：仪式流程、克制、碎裂、悬停、联机路径、特效观感、领域颜色、压域减速都只做了代码对照和矩阵。
- `CrystalShatter` 的两层（`SetDefaults` 钩、`PreAI` 兜底）是读反编译代码推出来的；`GlobalNPC.SetDefaults` 对"`NPC.SetDefaults` 内部第二次调用"确实会触发、且在 `active = Type != 0` 之后，来自反编译的行号（3638 在前、12870 在后）。**这是第 5.2、5.3 要实机验证的核心**。
- 通用领域真的 `CoreOk`（读 `Signatures`、`RiteRecipes`）没有在游戏外跑过，矩阵里是桩。游戏里用“领域：报告会选哪条配方”核。
- `tML` 对 `LocalizationCategory` 带点前缀（`M3ArcanaCrystalFork.Items` 等）的键解析，沿用 T1 的写法，没有实际加载过。
- `DomainDebuff` 的 `ModBuff.Update(NPC)` 在客户端和服务器各跑一次，位置拉回可能让远端看到的移动略抖（`netOffset` 平滑会吃掉大部分）。
- 多人里"一只碎晶史莱姆在客户端存在一刻"的可能（若钩子顺序和预期不同，由 `PreAI` 兜底）：没有测。

## 9. 编译与检查

- `tools\build_locked.ps1`：0 错误 0 警告。编译用时 2～3 秒（`dotnet` 监控进程峰值内存合计约 1.1～1.4 GB，脚本口径）。
- `tools\check_mods_folder.ps1`：见提交时的输出，写在 work_report 里。
- 编码：新增和改动的 `.cs`、`.hjson`、`.md` 都是 UTF-8 无 BOM、CRLF、裸 LF 为 0（脚本核过）；`tools/rite_matrix/Program.cs` 原本就是无 BOM、CRLF，保持。
