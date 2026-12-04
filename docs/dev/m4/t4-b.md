# M4 T4-b：暮帘（光之女皇）、真名点唱（拜月教邪教徒）报告

> 条目 it_a5d4d00e，分支 `m4/t4-b`，基线 main `6faa646`，worktree `..\ArcaneResonance-wt\m4-t4b\ArcaneResonance`。依据 `docs/dev/m4/plan.md` 2.6、3.1–3.3，`docs/design/m4-systems.md` 10.4，`docs/dev/m3/t4-b.md`（目录和写法照它），`docs/dev/m4/t3-integrate-2.md`。
> 编译：`tools\build_locked.ps1` 被本机执行策略拦住，没有绕过，按指挥补充改用同一条命令 `dotnet build --no-incremental`（开编前看过没有别的 dotnet 编译在跑），**0 错误 0 警告**；编完跑了 `dotnet build-server shutdown`。`check_mods_folder.ps1` 同样被拦，改手查：`Mods\` 里本 mod 只有一个 `ArcaneResonance.tmod`，`enabled.json` 没有分支名条目。
> **未进游戏、未推送、未合并。所有行为结论来自反编译代码、读代码、编译、游戏外跑的选配方矩阵，没有实机验证**，见第 9 节。
> 注意：我的编译把分支版 `Mods\ArcaneResonance.tmod` 打进了公共 Mods 目录，请勿用它进游戏，等集成者在 main 重新打包。

## 0. 验收对照（plan 2.6 的 7 条）

| # | 条目 | 结论 |
|---|---|---|
| 1 | 编译 0/0；检查 Mods 目录 | 编译 0 错误 0 警告；Mods 目录手查通过（脚本被策略拦住，见上） |
| 2 | 悬停行与特效 240 Hz 不闪、60/240 Hz 同速、`Draw` 里不推进状态 | 本批没有新方块，没有悬停行。计时都在 `AI`/`PostAI`/`PostUpdateNPCs`（刻）；`PreDraw` 只读（暮帘用 `Age`＝`timeLeft`，真名点唱的标记用 `Main.GlobalTimeWrappedHourly` 只做转动） |
| 3 | 选配方矩阵 0 ✗，含本批新格；调试器“报告会选哪条配方”各对一次 | 矩阵 0 ✗，`[ ]` 0 个，新增 103–115 十三格，输出 `docs/dev/m4/t4b-matrix.md`；调试器“报告会选哪条配方”是 T0 的通用动作，**游戏里还没对**（第 5 节） |
| 4 | 单人看到一次生效；第二个客户端中途进服看到克制台词 | 台词由 `EmpressNpcFx` 和标准克制台词在每个客户端看到 buff 的第一刻出；中途进服的客户端第一次看到 buff 就出，见第 4 节。未实机 |
| 5 | 别的阵核只出残印、没有克制 | 靠 `Signatures.Match` 对阵核（暮帘要对上 2 种，真名点唱要对上虚和律）；矩阵 113（阵核对不上，仍选它，成残印）与游戏外检查覆盖了选配方和匹配数，未实机 |
| 6 | 四节：反编译依据、联机一句话、新页清单、shortcut 清单 | 第 1、4、6、8 节 |
| 7 | 原版中文名与 T6 名单一致 | 用了：光之女皇、拜月教邪教徒、七彩草蛉、光明之魂、月光草、恐惧之魂、力量之魂、视域之魂。**待 T6 对表：蓝砖、拜月教信徒、拜月教弓箭手**（我没找到可读的原版中文表，只凭通行叫法） |

## 1. 先核实（反编译依据）

反编译 tML 1.4.4.9 的 `tModLoader.dll`（`ilspycmd`，`DOTNET_ROLL_FORWARD=Major`）；评审留下的反编译目录 `ar_t5b_decomp` 已不在，我另放在 `C:\Users\yuanu\.kiro\crew\scratch\t4b\`（`Terraria.Projectile`、`NPCID`、`ItemID`、`ProjectileID`、`TileID`、`NetMessage`、`MessageBuffer`、`CultistRitual`），`NPC` 和 `Main` 用 `scratch\tmlsrc\` 里已有的。行号是这些反编译文件里的行号。**id 全部用常量名，没有写死数字。**

### 1.1 光之女皇（plan 3.3 “待核”：哪几种靠 velocity 移动；白天狂暴）

| 事实 | 位置 |
|---|---|
| 她是 `NPCID.HallowBoss` 636，AI 在 `NPC.AI_120_HallowBoss` | NPC 47115 |
| 狂暴有两层。**① 活的**：`NPC.ShouldEmpressBeEnraged()` 非重制世界就是 `Main.dayTime`；它一真，她所有攻击伤害写成 9999（`flag4`，47715、47723–47730）。**② 记下的**：开战时满血且 ①为真，或开场动画结束时 ①为真，`ai[3] += 2`；`AI_120_HallowBoss_IsGenuinelyEnraged()` ＝ `ai[3]` 是 2 或 3 | NPC 47086–47109、47715–47719、47812–47815、46948–46955 |
| 所以“白天狂暴”＝ ① 或 ②。**夜里开战、中途天亮，她也会立刻变成 9999 伤害**（①）。克制的判断两层都读（`EmpressRite.Enraged`） | — |
| 生成点（`GetSpawnSource_ForProjectile()`，来源是 `EntitySource_Parent(她)`）：棱镜类 `HallowBossRainbowStreak` 873（NPC 48055、48064、48604、48613，速度 `val15`/`val8`）；`HallowBossLastingRainbow` 872（48248，速度 `val40 * 8f`）；`FairyQueenLance` 919（48169、48200、48389、48529、48560，速度零）；`FairyQueenSunDance` 923（48289，零）；`HallowBossDeathAurora` 874（47773、48091，零）。`HallowBossSplitShotCore` 871 不在 NPC 里生成，它的 AI（aiStyle 172）每刻 `velocity = Vector2.Zero`，弹丸位置由函数算 | NPC 与 Projectile 反编译 |
| **靠 velocity 移动的只有两种：873（aiStyle 171）和 872（aiStyle 173）**，都 `tileCollide=false`、`hostile`。873 前段 `velocity *= 0.98` 并旋转，**后段每刻把 velocity 平滑拉向“指向玩家 ×30”**（AI_171，Projectile 48128 起）；872 每刻 `velocity = velocity.RotatedBy(ai[0])`，速度大小不变（AI_173，48093 起） | Projectile SetDefaults 8759–8812；AI 48093–48180 |
| 为什么克制不在生成时乘 0.8：873 后段 AI 会重写 velocity，生成时乘一次只慢它最前面的一秒。改成**每刻拉回位置**（见第 2.3 节） | `Projectile.Update`：`AI()` 在 16011，`HandleMovement` 在 16260，所以 `PostAI` 在移动之前 |
| 夜长 `Main.nightLength = 32400`，午夜 16200；夜里的 `Main.time` 从 0（19:30）数起，所以 10800–21600 是游戏时钟 22:30 到次日 1:30 | Main.cs 1466–1468 |

结论：“只对靠 velocity 移动的彩虹类弹幕 ×0.8”＝873 和 872；其余（919、923、874、871）不受影响。

### 1.2 拜月教邪教徒（plan 3.3 “待核”：分身计数、地牢入口、能否重打、信徒和弓手类型）

| 事实 | 位置 |
|---|---|
| 类型：`CultistBoss` 439、`CultistBossClone` 440、**`CultistTablet` 437（石碑，不是信徒）、`CultistDevote` 438（信徒）**、`CultistArcherBlue` 379、`CultistArcherWhite` 380。plan 里的候选名对，但信徒是 438 不是 437 | NPCID |
| 分身阶段就是 `ai[0] == 5`；攻击轮盘抽到 4 时进入（`case 4: ai[0] = 5`） | NPC 70047；AI 在 `AI_084_LunaticCultist`，NPC 69683 起 |
| **数轮用的变量**：阶段里 `ai[1] == 30` 那一刻，**服务器**把真身的 `localAI[1] += 1`，并生成或挪动最多 2 个分身（440，`ai[3]` ＝ 真身下标，`localAI[1]` 同值）。`localAI` 不同步，所以计数只能在服务器和单人读 | NPC 70308–70365 |
| 阶段怎么结束：`ai[1]` 在 120～420 之间真身被打中（`justHit`）→ `ai[0]=0`、`ai[3]++`，分身被清掉；打中分身（阶段内）→ 分身死、真身 `ai[0]=6`（停 120 刻）；`ai[1]` 数到 420 自然结束 | NPC 69726–69770、69697–69720、70410–70418 |
| **debuff 免疫**：439 `ImmuneToAllBuffsThatAreNotWhips`（只吃“标签”类 buff），440 再加免疫鞭子，438 只免疫混乱（31）。所以克制 buff 必须标 `BuffID.Sets.IsATagBuff`（海雾帷对海盗炮也是这样），否则 `AddBuff` 被 `buffImmune` 挡掉 | NPCIDSets 9265–9285；NPC 12805–12815 |
| **能不能重打：能。** 地牢门口的仪式（`CultistRitual.CheckRitual`）只要求 困难模式、石巨人已败、骷髅王已败，**不要求“教徒没倒过”**；石碑被毁（教徒出场）后 `delay = 43200` 刻（12 分钟），之后重新刷新信徒、弓手和石碑。教徒本身没有召唤物品 | CultistRitual 反编译；NPC 39586–39700（石碑 AI：信徒弓手全死后生成 439） |
| `Main.dungeonX/dungeonY` 存在（Main.cs 1396、1398），**但没有被同步给客户端**：`NetMessage` 消息 7（`WorldData`）写 spawn、地表、岩层等，`MessageBuffer` 读端也都没有 dungeonX/Y（两个文件搜 `dungeon` 无命中）。所以预览在客户端按 `Main.dungeonX` 判地利会错（M2 安魂钟 `RequiemRite.NearDungeon` 就有这个问题，不是我的范围，记一笔） | NetMessage 272–400 |

结论与对 m4-systems 10.4 的处理：
- **教徒可以重打** → “亮一半”够用：第一次开战前走“扫描信徒 2 枚、扫描弓手 1 枚、学者传闻 1 枚＝4＝8 的一半”，之后重打时带书也会按每 10 秒 1 枚（原有的兜底）点亮。不用改成别的门槛。
- 地利不能用 `Main.dungeonX`；改成“核周围 81×61 格内地牢砖（蓝、绿、粉及各自的裂砖）≥ 60 块”（客户端也读得到方块）。
- 分身计数用 `localAI[1]`（只读），见第 2.4 节。

### 1.3 其余用到的 id（常量名）

`ItemID.EmpressButterfly`（4961，七彩草蛉的物品，临街的活虫是 `NPCID.EmpressButterfly` 661）、`ItemID.SoulofLight`、`Moonglow`、`BlueBrick`（134，蓝砖）、`SoulofFright`、`SoulofMight`、`SoulofSight`；`TileID.BlueDungeonBrick`/`GreenDungeonBrick`/`PinkDungeonBrick` 及三个 `Cracked…DungeonBrick`；`ProjectileID.HallowBossRainbowStreak`、`HallowBossLastingRainbow`。

## 2. 做了什么

### 2.1 文件

| 路径 | 内容 |
|---|---|
| `Content/Ritual/Arcana/Empress/EmpressRite.cs` | 文本帮手 `EmpressText`、克制 buff `DuskVeilDebuff`、`EmpressRite`（配方、签名、扫描线索、学者传闻、研究解锁） |
| `…/Empress/DuskVeilSigil.cs`、`DuskVeilProj.cs` | 秘印；秘印的法术（暮色、变暗、`VeilSlowGlobal` 敌弹 ×0.9） |
| `…/Empress/RainbowSlowGlobal.cs` | 克制本体：`RainbowSlowGlobal`（873、872 每刻拉回位置）、`EmpressSystem`（每刻算“克制现在是否生效”）、`EmpressNpcFx`（台词、她身上的环） |
| `…/Empress/EmpressDebug.cs`、`DuskVeilSigil.png`、`DuskVeilDebuff.png` | 调试器四个动作；美术：`docs/art/m4/Arcana/DuskVeilSigil.png`（30×30）、`Debuffs/DuskVeilDebuff.png`（32×32）原样复制 |
| `Content/Ritual/Arcana/Cultist/CultistRite.cs` | `CultistText`、`TrueNameCarolDebuff`（标签 buff）、`CultistRules`（门槛与轮数，纯规则）、`TrueNameSongRite`（配方、签名、点亮真名书的三条来路） |
| `…/Cultist/CultistRoundGlobal.cs` | `CultistRoundGlobal`（K6 两轮分身计数、真身的符文环）、`TrueNameCarolPlayer`（把亮数告诉服务器）、`CultistScholarHearing`（听到学者那句点亮 1 枚） |
| `…/Cultist/TrueNameCarolSigil.cs`、`TrueNameCarolProj.cs`、`CultistDebug.cs`、两张 png | 秘印；秘印的法术（标记）；调试器三个动作；美术同上（`TrueNameCarolSigil.png`、`TrueNameCarolDebuff.png`） |
| `Content/Codex/CodexData.M4Arcana.Empress.cs`、`….Cultist.cs` | 图录页 `arcana.empress`、`arcana.cultist` 与别名、引出 |
| `Localization/{zh-Hans,en-US}_Mods.ArcaneResonance.M4ArcanaEmpress.hjson`、`…Codex.M4ArcanaEmpress.hjson`、`…M4ArcanaCultist.hjson`、`…Codex.M4ArcanaCultist.hjson` | 中英同键（脚本核对：4 对键集一致，Brief ≤ 24 字，Lore 每句 ≤ 16 字，无空值；`tools/codex_check.py` 182 页 0 ERROR） |
| `tools/rite_matrix/Program.cs`、`docs/dev/m4/t4b-matrix.md` | 矩阵：两个桩换成真参数；新增 103–115 十三格和 8 条游戏外检查（第 3 节） |

目录名用 `Empress`、`Cultist`（对上 T0 建好的 `CodexData.M4Arcana.Empress/Cultist.cs` 和 `M4ArcanaEmpress/M4ArcanaCultist` 文本前缀）；类名照暂存美术文件名（`DuskVeil*`、`TrueNameCarol*`）。没有新方块、新网络号、新 `RiteKind`（106、107 是 T0 留好的）。

### 2.2 暮帘（光之女皇）

| 项 | 内容 |
|---|---|
| 形、基座 | 领域形，M1 石座（只读不改），每边 ≥ 2 座，粉笔 ≥ 6 枚 |
| 阵核 | `CoreOk`：对上 `律·火·风` 中的 2 种以上（`Signatures.Match`）。光晶（火＋律）配风晶是 3 |
| 祭品 | 七彩草蛉 ×1、光明之魂 ×10、月光草 ×3 |
| 天时 / 地利 | 夜里中段（`Main.time` 10800–21600，22:30–1:30）/ 神圣之地（复用 `CrystalForkRite.OnHallow`，81×61 格内神圣方块 ≥ 100）；世纪之花已击败（否则 `StageLocked`）；时长 60 秒；天时地利不对成残印 |
| 签名 | `HallowBoss`：律·火·风固定（不带随机池），领域形，克制 15 秒（专家 12、大师 9.75 秒） |
| 研究 | 秘仪 id `C.M4r.TwilightVeil`，挂在笔记“光之律”（锚点正是火、律、风）上；`PostSetupContent` 里登记（那张笔记在别的组的 `OnModLoad` 登记，登记晚了会抛错）；要领域阵图 |
| 发现 | 扫描女皇读出律（`AddBossClue -1`，系统规则取签名第一魔素）；扫描七彩草蛉物品、虫子本体各有线索；学者传闻一句（女皇没倒、世纪之花已败时，权重 2）。plan 写“扫描得风”，但 `ScanTargets.ClueAspect` 对有签名的 Boss 一律读签名第一魔素（律），所以读出的是律，没改共用规则 |

**克制（`RainbowSlowGlobal`）**：每刻、每一端（服务器、单人、客户端）从同步状态算：场上有带 `DuskVeilDebuff` 的女皇，且她没有狂暴（白天或 `ai[3]`），则每个敌对的 873、872 在 `PostAI` 里 `position -= velocity × 0.2`，位移就是 80%（做法同 `CounterKitNPC.PostAI` 对 NPC 的减速；不写任何 ai[] 或 velocity）。**白天狂暴整条克制不生效**，包括中途天亮（活的那层）。台词：标准克制台词是中性的“暮帘垂落了。”（共用路径 `SigilSystem.TryApplyCounter` 没有“否决”口，克制照样挂上、占一个全队名额）；约 0.8 秒后 `EmpressNpcFx` 在每个客户端各出第二句：能用时“彩虹的步子沉了。”，狂暴时“日光太盛，暮帘无用。”，不取消狂暴。

**秘印的法术（`DuskVeilProj`）**：脚下半径 30 格、15 秒的暮色圈：圈里变暗（柔和的暗圈，最暗 30%，画在 NPC 之下，敌人和玩家不跟着变暗）、圈内敌人射出的敌弹慢 10%（服务器 `OnSpawn` 里决定，同天穹封印的做法，所以客户端拿到的就是慢的）；不造成伤害；粒子是三色（暮紫、金、天蓝）光点从圈上方缓缓落下。

### 2.3 真名点唱（拜月教邪教徒）

| 项 | 内容 |
|---|---|
| 形、基座 | 唤引形，T1 的唤引铃座，每边 ≥ 2 座，粉笔 ≥ 6 枚 |
| 阵核 | 同时对上虚和律（`Match ≥ 2`，签名只有两个魔素）。星核晶 虚·律·乱 也是 2，过 |
| 祭品 | 蓝砖 ×30、恐惧之魂、力量之魂、视域之魂各 ×1 |
| 天时 / 地利 | 无 / 核周围 81×61 格内地牢砖 ≥ 60 块（第 1.2 节）；时长 60 秒；地利不对成残印 |
| 起阵门槛 | **起阵人**真名书里拜月教邪教徒一页亮 ≥ 4 枚（`(RuneCount+1)/2`，和 `SetOnHalfLit` 同一个阈值）。**不到一半时预览用红字写“现在亮了 N 枚，要 4 枚”，不能开始**：客户端靠配方的 `Refusal`（读本机的书，和 T1 的“星数不合”同一个口），服务器靠 `ExtraBlock`（读起阵人的客户端报来的数）。`Refusal` 只在客户端返回文字（服务器读不到书） |
| `Preferred` | 设了 `Preferred = true`：同一个唤引铃座上星尘柱也用 律·虚 阵核和同样三种魂；两套祭品都带、人又站在地牢时，两条地利都满足，真名点唱（条件更窄）胜出，不看登记顺序。这就是 T3 留下的最后一个顺序相关格（星尘柱 vs 真名点唱），现在矩阵里两个方向都选真名点唱；不在地牢时地利把真名点唱筛掉，选星尘柱 |
| 签名 | `CultistBoss`：虚·律固定，唤引形，克制最长 60 秒（专家 48、大师 39） |
| 研究 | 秘仪 id `C.M4r.TrueNameSong`，挂在笔记“真名”（`A1ResearchIds.NoteTrueName`）上。**还把唤引阵图 `SummonBellResearch.DiagramSummon` 也加到“真名”笔记的解锁里**：T1 的唤引阵图原来只由笔记“三星同照”解锁，而那张笔记要教徒倒下之后才出现，真名点唱却要在第一次开战前做（m4-systems 10.4）。这是我做的一个**待确认的取舍**，见第 7 节 |

**真名书怎么亮一半（开战前也够）**：
- 首次扫描 `CultistDevote`（信徒）：亮 2 枚；首次扫描 `CultistArcherBlue`/`CultistArcherWhite`：亮 1 枚（走 T0 的 `ResearchData.OnFirstScan`，每个扫描池各一次）；
- 学者说出这个秘仪的传闻（`ScholarRumors.Register`，地牢已开、没到一半时出现）：亮 1 枚。`ScholarRumors` 没有“已说出”回调，所以用一个只作用于学者的 `GlobalNPC.GetChat` 钩，看他最终说出的那句话是不是这一句（没改 `ScholarNPC`）；
- 合计 2＋1＋1＝4＝一半；带着书打他每 10 秒亮 1 枚是原有的兜底。

用的是书自己的路径 `TrueNames.Observe(CultistBoss, moveId)`（move id 20001–20004，高过兜底的 10000 起、不和真招式冲突），所以第 4 枚亮时会照常触发“亮一半揭出第二魔素”。

**克制**：`CounterKit.Reveal(CultistBoss, buff)`——真身描金边（`CounterKitNPC` 画，本来就只在真身上，分身没有 buff）；`CultistRoundGlobal`（K6）在服务器 / 单人读真身的 `localAI[1]`：克制挂上那一刻记下基数，之后每进一次分身阶段 `localAI[1]` 加 1；加到 2、且正在进行的阶段结束（`ai[0]` 离开 5）时 `DelBuff`，`NPC.netUpdate` 并发 `NPCBuffs`（54）同步，随后共用的 `CounterGlobalNPC` 让它适应。挂上时正在进行的那一轮不算；60 秒是兜底。克制期间真身周围转四个符文（随 NPC 绘制，不放世界粒子）。

**秘印的法术（`TrueNameCarolProj`）**：15 秒，跟着施放者；每个客户端在自己的画面里，给左右 60 格、上下 34 格内“隐身（`NPC.alpha ≥ 100`）或是教徒分身”的敌人头上画一圈火花和一枚符文，真身金色、其余紫色。不造成伤害，不改任何数值或 AI。

### 2.4 数值预算

两个秘印都没有伤害。对 Boss 的效果只有克制，不进 6% 上限，也不进任何伤害区。暮帘的敌弹 ×0.9 和克制 ×0.8 在圈内同时对 872/873 起作用（0.9 在生成时、0.8 每刻），是叠加的，圈内的彩虹弹约 ×0.72。

## 3. 选配方矩阵

`tools/rite_matrix`：先编译，再 `dotnet run --project tools\rite_matrix`，输出 `docs/dev/m4/t4b-matrix.md`。我改了：① 加一个世界旗标 `midnight`，`Case2` 多一个可选参数 `mn`，格子表的 `Setup` 里暮帘要午夜；② `TwilightVeil` 桩换成真参数（律·火·风 ≥ 2、午夜、神圣地、七彩草蛉＋光明之魂＋月光草）；③ `TrueNameSong` 桩换成真参数，并 `Pref(...)`（同游戏里的 `Preferred`）；④ 情形 63 加 `mn: true`；⑤ 新增 103–115；⑥ 游戏外检查加 8 条（暮帘签名匹配数、午夜窗口、克制比例、真名点唱签名匹配数、起阵门槛＝4、开战前能凑 4 枚的四个 move id 互不相同、轮数 2、60 秒）。

结果：**全部表格 0 个 ✗，0 个 `[ ]`；游戏外检查“全部通过”**。仍有 2 个 ⚠（同属 T4-a 的静风咒 vs 海雾帷，海洋＋无风＋下雨那几格），不是我的；星尘柱 vs 真名点唱这一格已解决（情形 110、111 与“律·虚 阶3＋唤引铃座”那张表）。

| # | 情形 | 选中 |
|---|---|---|
| 103 | 星核晶 律·火·风＋午夜神圣地＋暮帘祭品 | TwilightVeil ✓ |
| 104–105 | 同上白天、夜晚但不是午夜（成残印，仍选它） | TwilightVeil ✓ |
| 106–107 | 光·风 阶 3（3 个）；火·律 阶 3（2 个）＋背包空 | TwilightVeil ✓ |
| 108 | 风·土 阶 2＋背包空（暮帘不收） | DomainBasic ✓ |
| 109 | 水·风 阶 3＋雨夜神圣地＋暮帘和海雾帷祭品都带 | SeaVeil ✓（暮帘拒绝只对上风 1 个的阵核） |
| 110 | 律·虚 阶 3＋地牢＋星尘柱和真名点唱祭品都带 | TrueNameSong ✓（两个顺序都是） |
| 111–112 | 同上在地表；地牢只带星尘柱祭品 | PillarStardust ✓ |
| 113–115 | 乱·虚（残印）；星核晶虚·律·乱；背包空 | TrueNameSong ✓ |

## 4. 联机：谁算数、谁同步（一句话一个系统）

| 系统 | 谁算数、谁同步 |
|---|---|
| 做秘仪、选配方 | 服务器（`RiteDiagram.Evaluate`）；起阵人的真名书亮数是客户端权威，服务器信起阵人客户端用 `ArcanaMsg.Request`（`RiteKind.TrueNameSong` 子类型 1，1 字节）报来的数，进服和每次变化时发，服务器夹到 0–8；这是和研究解锁同等的信任 |
| 暮帘的克制 | 判断在每一端各算一遍同一份同步状态（NPC 的 buff、白天、`ai[3]`）；buff 由服务器上（`TryApplyCounter`，K2 瞄准、全队名额、适应都在里面），原版同步 NPC buff；台词每个客户端看到 buff 的第一刻各出一句，所以中途进服的人也看到 |
| 暮帘的秘印法术 | 施放者的客户端生成（`netImportant`，中途进服的客户端也拿到），年龄每秒写进 `ai[0]` 让别的客户端追上；变暗是各客户端自己画；敌弹 ×0.9 在服务器 / 单人 `OnSpawn` 决定，客户端拿到的是已经慢的弹 |
| 真名点唱的克制 | buff 由服务器上；轮数计数和结束只在服务器 / 单人（`localAI[1]` 不同步），结束时 `DelBuff` 并发 `NPCBuffs` 同步；描金边每个客户端各画（`CounterKitNPC`） |
| 真名点唱的秘印法术 | 施放者的客户端生成（`netImportant`），每个客户端按自己的 NPC 列表画标记，没有数值，没有状态要同步 |
| 点亮真名书 | 本人客户端（书是个人数据）：扫描、学者对话、打教徒；调试器在联机里用 `ArcanaMsg.Event`（子类型 2）让那个客户端自己点亮 |

没有新网络号：只用 `ArcanaMsg.Request`（子类型 1）和 `ArcanaMsg.Event`（子类型 2，只给调试器）。

## 5. 手测路径（调试器全套，★ 先看）

调试器模式右键 +1 循环，T0 和各组登记的在内置模式之后；名字以“暮帘：”“点唱：”开头。要 `DebugTools` 开。

### 5.1 暮帘

1. ★ 暮帘：全套。设世纪之花已败、午夜，发阵核（星核晶 律·火·风）、石座 6、阵心、粉笔 10、三样祭品、2 枚现成秘印；单人时解锁领域阵图和秘仪。
2. 去神圣之地地表布阵（石座每边 2、粉笔 6，对称），阵核放进阵心。**“T0 报告会选哪条配方”应写会选 TwilightVeil**（对一次）。右键开始，60 秒，拿到秘印。想验残印：白天、不在午夜或不在神圣地做一次，提示行写“残印”。
3. ★ 夜里（午夜）“召唤：光之女皇”，在她 150 格内放秘印，鼠标朝向她：先出“暮帘垂落了。”，约 0.8 秒后“彩虹的步子沉了。”；她身上转一圈暮紫金蓝的光点和一枚符文；她的追人彩虹弹和长彩虹带明显慢一截（20%），光枪和日光舞不变。调试器“暮帘：报告克制现在有没有在起作用”应写“现在在起作用”。
4. ★ 白天重来（“暮帘：切换午夜／正午”切到正午，她狂暴）：放秘印，第二句变成“日光太盛，暮帘无用。”，彩虹弹不变慢，报告写“没有起作用”。夜里克制生效时把时间切到正午：效果立刻停（克制 buff 还挂着）。
5. 秘印的暮色圈：脚下 30 格的圈，15 秒，圈里略暗（敌人不变暗），圈内小怪射出的弹慢 10%；联机：别的客户端看得到圈。
6. 用别的阵核（例如 水·风）布阵：做得成，出的是残印（只有 1 种对上不会选暮帘；背包带暮帘祭品时仍选暮帘并成残印）；放了只有暮色圈，没有克制。
7. 联机：第二个客户端在克制期间进服，应看到她身上的光环，并出一次台词。

### 5.2 真名点唱

1. ★ 点唱：全套。设困难模式、石巨人和骷髅王已败，发 虚·律 晶、唤引铃座 6、阵心、粉笔 10、祭品（蓝砖 30、三种魂）、2 枚秘印，并点亮真名书到一半（4 枚；联机由你的客户端点亮）；单人时解锁唤引阵图和秘仪。
2. 到地牢入口（周围要有 60 块以上地牢砖）布阵：铃座每边 2、粉笔 6，对称。**“报告会选哪条配方”应写 TrueNameSong**；此时若再带着一套星尘碎片的祭品，仍是 TrueNameSong。右键开始，60 秒。
3. ★ 验“不到一半不能开始”：用一个新建的角色（真名书没点亮过）进同一个世界，阵核一放入就在聊天栏出红字“……现在亮了 0 枚，要 4 枚……”；右键开始不会开。联机：这时服务器也会拒绝（客户端发的亮数是 0）。
4. ★ 验开战前能凑够：新角色拿观测棱镜扫地牢门口的拜月教信徒（亮 2，聊天栏出“拜月教邪教徒的名字亮了一笔（2／4）”）、扫弓箭手（3）、和学者说话直到他说出“地牢门口那几个人……”（4）；然后开阵能开。
5. ★ 对教徒：“召唤：拜月邪教徒”，150 格内放秘印：头顶出台词，真身描金边（分身没有），身边转四个符文。等他进分身阶段再收招两次（打真身或打错分身），描金边在第二次收招时消失；调试器“点唱：报告”能看数到第几轮。用别的阵核做的残印放出去：只有标记，没有描金边。
6. 秘印的标记：放出后 15 秒，一屏内的教徒分身头上有紫色圈和符文，真身金色；对别的隐身怪（如幽灵）同样有圈。
7. 重打：教徒倒下后，地牢门口的信徒、弓手和石碑约 12 分钟后重新出现，再次召唤或再打一次，描金边仍然生效（适应只在一场战斗里）。

## 6. 新页清单（含由哪页 `See` 引出）

| 页 id | 类 | 名称 | 解锁 | 由哪页 `See` 引出（三态可见性） | 挂的东西 |
|---|---|---|---|---|---|
| `arcana.empress` | 秘仪 | 光之女皇 · 暮帘 | 研究秘仪或背包里有秘印 | `arcana.overview`、`arcana.domain`、`research.n_lightlaw`（旧页，由我的 `CodexData.M4Arcana.Empress.cs` 里 `CodexRegistry.Get(…)?.See(…)` 加上，没改旧页文件） | 秘印、光之女皇、七彩草蛉（虫子）；P 键 |
| `arcana.cultist` | 秘仪 | 拜月教邪教徒 · 真名点唱 | 研究秘仪或背包里有秘印 | `arcana.overview`、`research.truename`、`npc.scholar`（同上） | 秘印、教徒、分身、信徒、两种弓箭手；P 键 |

别名：暮帘、暮帘秘印；真名点唱、真名点唱秘印。`tools/codex_check.py`：182 页、12 类、1268 个 zh 键＝1268 个 en 键，0 ERROR。

## 7. 需集成（共用文件，我没动）

| 项 | 内容 |
|---|---|
| 主 hjson 中文 | `Localization/zh-Hans/Mods.ArcaneResonance.hjson`（英文默认值已在代码里注册）：`Research.Names.C_M4r_TwilightVeil` 秘仪：暮帘；`Research.Names.C_M4r_TrueNameSong` 秘仪：真名点唱；`Ritual.Recipes.TwilightVeil.Name` 暮帘，`.Success` 暮色落在阵里，一枚暮帘秘印落入你手中。；`Ritual.Recipes.TrueNameSong.Name` 真名点唱，`.Success` 名字念完了，一枚真名点唱秘印落入你手中。 |
| 研究门的取舍（请确认） | 我把唤引阵图 `SummonBellResearch.DiagramSummon` 也挂到笔记“真名”的解锁上（`TrueNameSongRite.PostSetupContent`），否则真名点唱在第一次打教徒前做不出来。若不同意，改成由“三星同照”之后才开，那就只能在教徒第一次倒下后（重打时）用；`CoreOk`、矩阵和文本不用动，改的是这一行和图录 Hint |
| 矩阵合并 | `tools/rite_matrix/Program.cs` 我和 T4-a 都会改。我改的地方：文件顶部 `using` 两行；世界旗标 `midnight`；`TwilightVeil`、`TrueNameSong` 两行桩；`Case2` 的参数和重置；`Setup` 之上格子表里一行 `midnight = …`；`Grid("净化基座…")` 后一行；新增 103–115 一段（在 S6 那段之前）；游戏外检查一段（在“signature stubs”之前）。冲突多半在 `Case2(…)` 段和 `using` |
| 打包 | 我的编译把分支版 `ArcaneResonance.tmod` 覆盖到了公共 `Mods\`，集成者要在 main 重新打包再进游戏 |
| 脚本被策略拦住 | `tools\build_locked.ps1`、`check_mods_folder.ps1` 在本机被执行策略拦住，没有绕过，见开头 |
| 图录 / 美术 | 没有要改的共用图录文件。美术只用了暂存的四张图；暮帘的幕布、真名点唱的标记都是代码画的，没有另外的贴图（plan 4.1 的“暮帘幕布”贴图没有，也没有占位） |
| `K7`（`ProjectileTweak` 的 `when`） | **不需要**：暮帘的克制没有走 K3，自己写了 `RainbowSlowGlobal`，白天判断在自己的状态里 |

## 8. shortcut 清单

1. 暮帘的克制是“每刻拉回位置”，不是真的改速度：弹幕的 `velocity` 字段不变，位移是 80%。对 872/873 之外的弹幕不起作用。女皇带着克制期间，场上所有 872/873（包括克制挂上之前已飞出的）都被减速，不只是之后射出的。升级：要精确到只对之后生成的，需要一个能同步到客户端的逐弹幕标记（生成包里没有这种位）。
2. 暮帘的克制没有“否决”口：共用路径 `SigilSystem.TryApplyCounter` 在白天也会把克制挂上并占一个全队名额，只是效果不生效，第二句台词说明。升级：给 `Signature` 加一个可选的 `Func<NPC,bool> Veto`。
3. 暮帘的“夜里中段”写成夜的中间三分之一（`Main.time` 10800–21600），plan 里的“午夜前后”没有数字，这是我定的。
4. 暮帘的“变暗”是一个柔和暗圈（alpha 混合，最暗 30%），不是真正压低光照；玩家和敌人不被它变暗。
5. 真名点唱的地利用“81×61 格内地牢砖 ≥ 60”近似“地牢入口 60 格内”（第 1.2 节：`Main.dungeonX/Y` 不同步）。在地牢深处也满足。
6. 真名书的亮数由客户端报给服务器，服务器信它；篡改的客户端能谎报（和研究解锁同等信任，m4-systems 10.4）。服务器侧没有别的办法读书。
7. 学者那一句是靠比对他说出的整句话来点亮的，`ScholarRumors` 没有回调；如果以后学者的台词在说出前被别的钩子改过，就不会亮。升级：给 `ScholarRumors` 加“已说出”回调。
8. “隐身”判断是 `NPC.alpha ≥ 100`，以及教徒分身；别的靠 AI 隐藏而 `alpha` 不变的怪（有没有这种怪没逐个查）不会被标记。
9. 标记范围写死 60×34 格，不随缩放变化。
10. 教徒克制的“两轮”按真身 `localAI[1]` 的变化数；打错分身（真身 `ai[0]=6` 停 120 刻后回 0）和打中真身都算这一轮收招。如果一个玩家让教徒战中途断开（目标死亡，教徒消失），克制 buff 随 NPC 消失，没有残留。
11. 信徒、弓箭手首次扫描用的是扫描池的“首次”（`RecordScan` 的 `before == 0`），同一个横幅的两种弓箭手会共用一个池，所以只亮一次；本规则里弓箭手 1 枚的 move id 相同，所以不会重复加。

## 9. 没核的

- **全部没进游戏**：仪式流程、克制台词、减速的体感、描金边的时长、联机路径（亮数请求、中途进服）、特效观感、图录页显示、预览红字。
- `Refusal`、`ExtraBlock` 的真函数读 `TrueNames`、`Main.player`，离开游戏跑不了；矩阵只核了选配方和规则常量，起阵门槛的行为要靠第 5.2 节第 3 步看。
- `GlobalNPC.GetChat` 对 `ScholarNPC` 的钩子有没有按预期被调用，只编译过，没跑。
- 蓝砖、拜月教信徒、拜月教弓箭手的原版中文名没核（第 0 节第 7 条）。
- 暮帘的 `RainbowSlowGlobal` 的“每刻位移 80%”是读 `Projectile.Update` 的顺序推出来的（AI 在 16011，移动在 16260），没有实测弹速。
- 联机里 `NPCBuffs`（54）消息在 DelBuff 后补发是否必要没测；多发一条无害。

## 10. 编译与检查

- 编译：`dotnet build --no-incremental`，0 错误 0 警告，编完 `dotnet build-server shutdown`；中途一次是编译错（`TileID` 的地牢砖常量名带 `Brick`），已改。
- 编码：新增和改动的 `.cs`、`.hjson`、`.md` 都是 UTF-8 无 BOM、CRLF、裸 LF 为 0（脚本核过）；`tools/rite_matrix/Program.cs` 原本无 BOM、CRLF，保持。
- `tools/codex_check.py`：182 页 0 ERROR；hjson 中英键集合一致。
- 矩阵：第 3 节。
