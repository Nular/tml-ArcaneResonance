# M3 第三轮计划评审（只读）

> 评审对象：`docs/dev/m3/round3-plan.md`（未提交，工作区文件；main = `ad4039e`）。
> 对照：`docs/design/chosen-design.md`（第 5、7、10、11 节）、`docs/design/m3-systems.md`、`docs/design/m3-glyph-combo.md`、`docs/dev/worktree-rules.md`、`docs/dev/m3/r4-hover.md`、`docs/design/copy-style.md` 和代码。
> 只读：没有改代码、没有建分支、没有提交。只报告，不做决定。
> 原版机制的依据：用 `ilspycmd` 反编译 `tModLoader.dll`（2026.09.3.1）里的 `Terraria.NPC`，输出在 `C:\Users\yuanu\.kiro\crew\scratch\b6c8bf5c\r3rev\npc\Terraria.NPC.decompiled.cs`（不在仓库里）。下文"NPC.cs:N"指这个反编译文件的行号。
> 没能核实的写"未核实"，不当结论用。

## 0. 总评

计划的骨架合理：T0 底座 → T1 竖切 → T2 七组 → T3 集成，文件归属表基本不撞。抽查的 17 处"没做/已做"里 14 处与代码一致，2 处不准（`MaxManaRegen` 调用点、`PickRecipe`），1 处计划写"没核到"、实际答案是"没做"。

问题集中在四处：

1. 两个克制（世纪花触手、日食蛾魔蛋）按原版代码写不出来，现在写的做法对不上原版 AI。
2. T0 里有两处写错了现状：`PickRecipe` 已有"祭品齐全"一步，`MaxManaRegen` 是编译期常量。
3. 有几个共用物没人拥有：特性枚举、`AuraNodeSystem`、`ReadMainAspect` 里 T1 加的规则。
4. 用户明确提过的 240 Hz 悬停行和按刻推进，计划里一个字没有。

必改 10 条，建议 12 条。

## 1. 必改

| # | 问题 | 证据 | 改法 |
|---|---|---|---|
| M1 | **世纪花"二阶段触手召唤 −50%"在原版里做不出来。** 触手（NPCID.PlanterasTentacle=264）在进入二阶段那一刻一次性生成 8 只，之后只有专家模式在少于 8 只时每刻 1/60 概率补；钩索（PlanterasHook=263）是开战第一刻生成 3 只。计划让触手规则带 `When`＝血量 < 50%（T1 第 6 步），拦召唤却要在生成那一刻已挂着减益，两者矛盾：转换前 `When` 不成立，转换那一刻减益还没上。另外触手的母体就是世纪花本体，现有 `SummonBlock` 直接能用，**不需要 K1**；只有钩索的减速要 K1。 | NPC.cs:32447-32452（3 个钩索，`localAI[0]==0`）；NPC.cs:32700-32742（8 个触手，`localAI[0]==1`；专家补刷 `Rand.Next(60)==0` 且 < 8 只）；两处来源都是 `GetSpawnSourceForNPCFromNPCAI()`＝`GetSource_FromAI()`（NPC.cs:107956-107965）；NPC.cs:32583（`life > lifeMax / 2` 走一阶段分支并 `return`，不满足才进入 32690 之后的二阶段段）；`CounterKitRuntime.cs:212-232`（`CounterKitSummons` 读 `EntitySource_Parent{Entity:NPC}`）；计划 `round3-plan.md:142`、`:78` | ① 触手：去掉 `When`，`SummonBlock(Plantera, buff, 264, 0.5f)` 直接挂在世纪花上，并在图录和克制台词里写明"只挡专家模式的补刷和转阶段前几秒放出的那一批"；或改成别的手段（例如 `ProjectileBlock` 挡触手射出的东西），由计划作者定。② 钩索：K1 补到 263 即可，钩索母体＝世纪花（NPC.cs:32447 的 `GetSpawnSourceForNPCFromNPCAI`），`isPart` 默认判法（`realLife`）对钩索不成立，要写成"来源是世纪花"。③ T1 报告要写明：世纪花本体的移动读的是钩索质心（NPC.cs:32446-32473 一带），减钩索速度会不会同时拖慢本体，实测确认。 |
| M2 | **日食"蛾魔蛋不孵化"不是拦召唤。** 蛋是 `Transform(479)` 变成幼蛾，不是 `NewNPC`，`CounterKitSummons.OnSpawn` 碰不到。蛋 AI 里 `ai[0]` 每刻 +1，到 900（专家 600）就变形，被打还会加速。现有 `Slow` 的 `ExtraPauseTicks` 最多 120 刻、每 180 刻一次，只能把孵化拉慢三分之一，不能冻住；要冻住只能改 `ai[0]`，而 `CounterKit.cs:9` 写明"克制不写原版 ai[]"。 | NPC.cs:41225-41254（`aiStyle==89` 蛋，`Transform(479)` 在 41254）；NPC.cs:41189-41196（Mothron 用 `NewNPC(...478...)` 生蛋）；`CounterKit.cs:9,48`（`extraPauseTicks` 钳到 0–120）；`CounterKitRuntime.cs:23,43-63`（`PauseEvery=180`） | 三选一，交计划作者定：① 把克制改成"蛾魔产蛋被拦"：`SummonBlock(Mothron 477, buff, 478, 0.5f)`，只在蛋生成时挡，图录文案对应改；② 在 `CounterKit` 加一个专用的"蛋期冻结"规则，并在 `CounterKit.cs` 的注释里写明这是对"不写 ai[]"的一次例外，T6 评审单列；③ 接受"拉慢 1/3"，文案写"孵化变慢"。K4 的范围施加里的"蛾魔蛋"类型据此改。 |
| M3 | **T0 0-3 把现状写错，而真问题在步骤顺序。** 计划说"默认加一步：祭品齐全的优先"。`PickRecipe` 已经有这一步（`HasOfferings`），但它是**最后一步**，前面的 `CoreOk` 收窄会先把配方筛掉。现有 M1 配方 `MountainSeal`、`MirrorVeil` 都没有 `CoreOk`；新增毁灭者"锈蚀雨"用同一块 土·水 阵核、同一种基座（`StonePedestal`），一旦它的 `CoreOk` 通过，第一步 `Narrow(hasCore && CoreOk!=null && CoreOk(core))` 就只留下它，**重山印再也布不出来**（晴天、祭品只带重山印的也一样）。镜像形同理：火·律 阶 3 阵核 + 玻璃紫水晶，会被选成双镜棱光或伪日轮。 | `RiteDiagram.cs:183-215`（`Narrow` 顺序：WorkFilter → `CoreOk` 通过 → 拒绝 `CoreOk` 的去掉 → Time → Site → `HasOfferings`）；`RiteRecipes.cs:272-287`（`MountainSeal` 无 `CoreOk`）、`:212-239`（`MirrorVeil` 无 `CoreOk`）；`Narrow` 里没有研究判断；计划 `round3-plan.md:118`、`:194`（风险 11） | T0 0-3 改成：① 把"祭品齐全"提到 `CoreOk` 之前，或给 `MountainSeal`、`MirrorVeil` 补一个"阶/品质较低"的 `CoreOk`，二选一并写进 T0 报告；② 验收加一张"基座 × 阵核 × 天时 × 背包"的矩阵：领域形（M1/M2 的 4 条＋本轮 5 条）和镜像形（3 条）逐格写出会选哪条，T0 用调试器或单元式脚本过一遍；③ 通用领域的 `CoreOk`（任意阶 2 以上）会命中所有 2 阶以上的阵核，要让它排在特定秘仪之后注册，或排除已有签名的阵核。 |
| M4 | **T0 0-4 的回魔调用点漏了，且 `const` 不能改成函数。** `ManaPool.RegenPerSecond` 是 `public const float = ArcaneLimits.MaxManaRegen`；`ManaPool.cs:206`、`:389` 用 `ClampManaRegen(RegenPerSecond)`；`GlyphPlayer.cs:30` 用 `MaxManaRegen/60` 当客户端预算。计划只列了 `ManaPool.cs:39` 和 `GlyphPlayer.cs:30`。把 `MaxManaRegen` 改成"按阶段"的函数后，`:39` 编译不过，`:206`、`:389`（付池魔和给玩家回魔，必须同值）和 `ClampManaRegen` 也要同步。另外 `GlyphPlayer.cs:30` 管的是施法耗魔预算，不是"池旁回魔"，设计（m3-systems 5.3.3）只说池旁回魔分阶段，这一处要不要跟着变，计划没说。 | `ManaPool.cs:39,206,389`；`GlyphPlayer.cs:30`；`ArcaneLimits.cs:18,40`；计划 `round3-plan.md:119` | T0 列全 4 处加 `ClampManaRegen` 共 5 处；`RegenPerSecond` 改成 `static float` 属性；明确 `GlyphPlayer.cs:30` 保持常量 2（不跟阶段走）还是跟着走，写进 T0 报告。 |
| M5 | **漏了 240 Hz 和"按刻推进"。** 用户机器 240 Hz、帧跳过关，悬停行在"没有游戏刻的绘制帧"里会被原版清掉，所以每个方块的 `MouseOver` 要调 `HoverLine.Remember()`，已接入 9 类方块。本轮新增方块（调律塔、林地祭坛、深池升级件，以及林地方块、裂隙等）和新的特效，计划的通用规则（第 2.1 节）和 T6 清单都没提。特效同理：一帧 4 次绘制，凡在 `Draw`/`PreDraw` 里推进状态、生成粒子的写法会 4 倍速。 | `docs/dev/m3/r4-hover.md:7-19`（原因）、`:26-47`（修法与接入名单）；`Common/HoverLine.cs`；计划 `round3-plan.md:98-110`（通用规则）、`:182-190` 一带（T6）里没有 240 / `HoverLine` / `GameUpdateCount` | 第 2.1 节加两条：① 新方块的 `MouseOver` 调 `HoverLine.Remember()`，T6 逐类核对；② 特效和计时只在游戏刻（`PostUpdate`、`AI`、`UpdateUI`）里推进，`Draw` 里只读状态，用 `Main.GameUpdateCount` 或插值，不用绘制帧计数。T6 列表加"240 Hz 下悬停不闪、特效速度不变"。 |
| M6 | **特性（Trait）没有定义归属，G5 与 G6 互等。** T0 0-5 只给 `CrystalData` 加一个 `Trait` 字节。6 种特性的枚举、图标键、"书芯列、阵核列、镶嵌列"的数值表，G5（书芯、阵核列）和 G6（镶嵌列）都要用；`CrystalData.cs` 归 G5，G6 只能读。两组各自发明一份就会不一致，等对方的就是同轮互相等产出。 | 计划 `round3-plan.md:120`（0-5）、`:165-166`（G5/G6 范围）；`Common/Data/CrystalData.cs:14-24`；特性图标已画好 `docs/art/m3/Traits/` | T0 0-5 加一个冻结的 `CrystalTrait` 枚举（6 个值＋内部名＋本地化键＋图标路径），把 m3-systems 5.6.7 特性表里"各列的数值常量"也一并放进去；G5 只实现书芯、阵核列，G6 只实现镶嵌列。 |
| M7 | **T1 的验收依赖集成者独占的文件，T1 自己过不了。** T1 验收第 3 条要"用调试器 10 分钟内走完"，而调试器"枯荣全套"是 T1 报告写清单、"集成者加"（第 8 步、0-9）；解锁表（`M2Unlocks.cs`）、`ResearchData.cs`、hjson 也在集成者名下，而 T1 的笔记解锁、配方研究门、杂交说明都要它们。T1 worker 无法在自己的分支上完成验收，要等集成者插一手再回来，这就是来回交接。 | 计划 `round3-plan.md:124`（0-9）、`:144`（T1 第 8 步）、`:151`（验收 3）、第 2.4 节归属表末行；`Content/Debug/ArcaneDebugger.cs:444-452`（调试动作是代码里直接写的） | 二选一：① T0 给调试器和解锁表加**登记口**（`ArcaneDebugger.RegisterAction(name, Action<Player>)`、`ResearchData.RegisterUnlock(...)`），每组在自己目录登记，不改中心文件；② 把 T1 验收第 3 条改成"报告里写手测路径＋T3 集成后用调试器走一遍"，T1 只验收编译、反编译依据和联机检查点。同一规则要套到 T2 七组。 |
| M8 | **G5 的 `ReadMainAspect` 顺序漏了 T1 的"生·虚晶"规则。** T1 第 3 步把生·虚规则放在液体规则之前（例外改 `Crystals.cs`）；G5 要重写这个顺序（"熔晶规则 → 节点或塔 → 液体 → 格倾向 → 土壤"），清单里没有生·虚，G5 从 T1 之后的 main 开分支，也可能把它当旧规则改掉。 | 计划 `round3-plan.md:139`（T1 第 3 步）、`:165`（G5 顺序）；`Crystals.cs:19-32`（现在的规则注释） | G5 的顺序里把"生·虚（丛林土 + 6 格内腐化/猩红）"列为第二位，验收加"调试器种一颗：丛林交界处出生·虚晶"。T1 报告写清这条规则的位置，G5 照搬。 |
| M9 | **七组同时编译，全部写同一个 `Mods\ArcaneResonance.tmod`，计划没有互斥。** worktree 文件夹必须叫 `ArcaneResonance`（否则 `Mods\` 里出现错名的 tmod），所以七个 worktree 的产物同名同路径。同时 `dotnet build` 会撞文件占用，或一个组的半成品被另一个组的游戏实例读到；计划只说"组内编译会覆盖，真正的包由集成者在 main 打"。另外本机 31.8 GB 内存，七个 tML 编译并行未测过占用。 | `docs/dev/worktree-rules.md:5-13,17-24`；`ArcaneResonance.csproj`（没有自定义输出路径）；计划 `round3-plan.md:97-98`（2.1 的编译规则） | 加一条：编译前先取同一把锁（命名互斥量或 `tools\build_locked.ps1` 里的锁文件），一次只有一个组在编译；T0 报告记一次单组编译的耗时和内存，据此定"最多几个组同时开"（建议先试 4 个）。T3 打包后核对 `Mods\ArcaneResonance.tmod` 的时间戳是集成者的包。 |
| M10 | **S15 的答案是"没做"，而要改的文件没有人拥有。** `AuraNodeSystem.cs` 存档时把魔素 id 钳到 `BaseCount-1`（复合会被存成基础），生成时 `tendency >= BaseCount` 当随机基础处理。调律塔把一片区域倾向换成复合魔素（G1，H3）和塔旁取魔素（G5）都依赖它。归属表里 G1 只拥有 `Content/World/Tuning/**`，`Content/World/AuraNodeSystem.cs` 不在任何一组名下；`Common/Aura/**` 同样没有人拥有（G1 的"光线经过的格灵气 +150"、G2 的"林地 +200"都要写灵气格）。 | `AuraNodeSystem.cs:125`（`Math.Min(n.Aspect, BaseCount-1)`）、`:185`（`tendency < BaseCount`）；`Common/Aura/AuraSystem.cs:78`（`RaiseBase`，已是公开接口）；`AuraGrid.cs:34`（自然灵气 0–1000）；计划 `round3-plan.md:68`（S15）、`:161-162` | 归属表加两行：`Content/World/AuraNodeSystem.cs`＝G1（T0 或 G1 第一步改成支持复合，并加存档读旧档不崩的核对）；`Common/Aura/**` 只读，G1、G2 一律走 `AuraSystem.RaiseBase`、`SetTendency` 等公开接口，不改文件。同时在 1.2 表把 S15 的"没核到"改成"没做"。 |

## 2. 建议

| # | 问题 | 证据 | 改法 |
|---|---|---|---|
| S1 | 毁灭者探测器是**体节 135 在被打中时**生成的（`HitEffect` 里，概率 1/25，机械女王在场 1/50），来源是 `EntitySource_Parent(体节)`，且生成前先把该体节 `ai[2]=1`。所以克制规则的 `NpcType` 要写 135，减益要挂在体节上（K1 已写到，对）。副作用：`OnSpawn` 里把探测器清掉后，那个体节**以后不会再生**，"概率 −50%"会变成"这次克制期间被挡的探测器永久少掉"，比设计强。 | NPC.cs:106295-106313（`GetSpawnSource_NPCHurt()`＝`EntitySource_Parent(this)`，NPC.cs:107950-107953） | 图录和克制文案写成"探测器少放出一些"；平衡评审时把这个"永久"效果算进 6% 之外的收益；或在 `OnSpawn` 里被挡时把该体节 `ai[2]` 还原成 0（算一次对 ai[] 的例外，同 M2）。 |
| S2 | 双子可行。激光眼（125）一阶段射 `83`（EyeLaser），二阶段射 `100`（DeathLaser）；魔焰眼（126）射 `96`。都是 `GetSource_FromAI`，现有 `ProjectileBlock` 就能挡。折射的难点只在"改成友方"：`MirrorVeilProj.cs:18-19` 的注释已说明改敌弹的 owner/team 不同步，建议"服务器生成友方副本"；计划 5.1 #2 改成"使用者的客户端生成"。后者对玩家弹幕的客户端权威更合理，但和代码注释不一致。 | NPC.cs:27134,27417,27521（83、100）；NPC.cs:27760（96）；`MirrorVeilProj.cs:18-19`；计划 `round3-plan.md:5.1 #2` | 采用计划的做法，同时把 `MirrorVeilProj.cs` 那条 shortcut 注释改成指向它，避免两处说法冲突。伤害计入 `ArcanaBossCap`（双子是两个独立 Boss，各自 6%）。 |
| S3 | 机械骷髅王四只手臂（128-131）是独立 NPC，来源 `GetSpawnSourceForNPCFromNPCAI`。克制的签名按 `npc.type` 查（`Signatures.Get(npc.type)`），K2 写了"有签名的部件类型"，但没说签名登记在手臂类型上、还是在 127 上再映射；"同一 Boss 同时 1 个克制、适应"要按整组算。 | NPC.cs:28196-28212；`SigilSystem.cs:156-162,190-196`；`CounterGlobalNPC.Adapted`（按单个 NPC） | K2/K1 写清：签名登记在 127，K1 把"整组"定义成"同一个母体的部件"，`TryApplyCounter` 用母体做签名、适应表。T4-a 的报告列出这一点。 |
| S4 | 海盗：炮弹是**炮 NPC（492，`PirateShipCannon`）**自己射的 `240`（CannonballHostile），来源是炮，不是飞翔荷兰人（491）。K3/K4 的规则要写 492，减益要挂在炮上。荷兰人在事件后段才出现，镇印 120 秒窗口从事件开始算，可能错过（未核实荷兰人出现的时间点）。 | NPC.cs:36655-36685（492 射 240）、NPC.cs:41749（荷兰人用 `NewNPC(...492...)` 生炮）；`WardSystem.cs:31,116`（`EffectTicks`、触发时设 `ActiveTicks`） | T5-b 先实测荷兰人出现的时间；K4 的范围施加改成"窗口内每 10 刻重扫"，不要只在触发那一刻施加一次；镇印窗口改成"从荷兰人出现起算"，或加长。 |
| S5 | 旧日军团的"对水晶伤害 −50%"：埃特尼亚水晶（548）是 `friendly=true`、`lifeMax` 1000/3000/5000，计划用 `GlobalNPC.ModifyIncomingHit`。**没能核实**敌人打水晶是走 `StrikeNPC`（会进 `ModifyIncomingHit`）还是别的路径。 | NPC.cs:11151-11172；NPC.cs:67795（`dontTakeDamageFromHostiles`）；`DD2Event` 的伤害路径未读 | T5-b 动手前先反编译 `DD2Event` 和敌方 AI 里对 548 的伤害调用，写进报告；不行就改成"事件期间水晶 `lifeRegen`／护盾弹幕"这类可挂钩的手段。 |
| S6 | 史莱姆皇后可行：水晶史莱姆（658/659/660）在本体失血 2% 时一次生 1–2 只，来源 `GetSource_FromAI`；晶刺弹幕 `926` 是二阶段（`ai[2]==1`）一圈 6–10 发。`SummonBlock` 和 K3 都能直接用。注意 NPC.cs:46928 在 `NewNPC` 之后又调用了 `SetDefaults(num30)`，`OnSpawn` 里设的 `active=false` 会不会被重置，没读 `SetDefaults` 全文，**未核实**，T4-b 要实测。 | NPC.cs:46895-46930、NPC.cs:46790-46818；`CounterKitRuntime.cs:228-231` | T4-b 第一步在调试器里验证"挡 100% 召唤"确实没有蛋/幼体残留（单人和联机各一次）。 |
| S7 | 通信号段只剩 7 个给 M4/M5。0-7 把 192–247 全分给 M3（秘仪 228–247 共 20 个，10 个秘仪每个一条），`ArcaneNet.cs:19-21` 注释写"192-254 later"，M4 还有 13 个秘仪、终极字形、天穹仪式。 | `ArcaneNet.cs:19-21,28-32`；计划 `round3-plan.md:122` | 秘仪一类改成**一条消息 + 子类型字节**（例如 `ArcanaMsg.Cast` 后跟秘仪号），整段只占 1–2 个 id；或先把 M4 的号段预占写进 0-7。 |
| S8 | 文案抄写是 T3 的串行瓶颈，也是冲突来源。`Localization` 已经有多文件（`…Codex.hjson`、`…F1.hjson`、`…Keybinds.hjson`，根键一样），每组完全可以拥有自己的 `…M3G1.hjson`，不碰任何别人的文件，T3 不再逐条抄。 | `Localization/zh-Hans_Mods.ArcaneResonance.F1.hjson`（根键 `Crucible:`，与主文件同层）；计划 `round3-plan.md:101` | 2.1 的文本规则改成：每组新建 `Localization/<culture>_Mods.ArcaneResonance.M3<组>.hjson`，中英同键，T3 只做键集合比对。tML 会改写这些文件（见 `8bf48a8`），所以集成者合并后要再打一次包看有没有被改写的差异。仍遵守 `copy-style.md` 和 UTF-8 无 BOM、CRLF。 |
| S9 | **图录三态**（隐藏 / 待解锁 / 已解锁，`r4-codex` 已合）要求：新页要被"已解锁页的 `See(...)`"或"同类下一步"提到才会出现，否则永远看不见。计划 4.2 只写了 `Locked(...)`、`.Live()`，没写可见性。每组的新页清单要写"由哪页的 `See` 引出"。 | `CodexData.Rites.cs:33-40`（`.See(...)` 用法）；`docs/dev/m3/r4-codex.md`（三态规则）；计划 `round3-plan.md:306-322`（4.2） | 4.2 表加一行：每页至少被一个已存在的页 `See` 到，T6 评审检查"孤儿页"。 |
| S10 | 命名撞车：6.2 表里"G3 坚壁、G4 轻足、G5 汲命"是**镶嵌效果代号**（m3-systems 4.4），和 T2 的组名 G3、G4、G5 同名，同一张表里还有"组"列写 G6。读的人会把 G3 坚壁当成 G3 组的东西。 | 计划 `round3-plan.md:6.2 非伤害类表`（"G3 坚壁 −3% / G4 轻足 / G5 汲命、R5 荆刺"） | 镶嵌效果在本计划里统一写"镶嵌 G3"并加前缀，或把组名改成 `T2-A…T2-G`。 |
| S11 | 经过环境区移出截断后，满投入的终值上限＝阶段上限 ×（1+环境）。P0 最高可到 1.25×1.12＝1.40（原来 1.25），相当于现在 P1 之后的上限，只靠灵气 1000 的格。这是设计已定（m3-systems 5.3.1，用户 Q3 同意），不是计划的错，但 6.1 只写"阶段上限只升不降"，没写这个绝对最大值。 | `ArcaneZones.cs:71-77`（现在环境在截断内）；m3-systems 5.3.1（`:857-866`、`:876`）；计划 6.1、风险 9 | 6.1 加一列"终值最大（环境 +12%）"：P0 1.40、P1 1.46、P2 1.51、H1 1.57、H2 1.59、H3 1.62；T0 验收里的数值对照表也用这一列，让 T6 评审能对上。 |
| S12 | 秘仪材料里的几处约束落地难度没写：机械骷髅王"两侧基座之间有电线相连"要扫线路（`Site(te)` 里自己写，且电线被拆时要中途失败）；"调律塔 20 格内""埃特尼亚水晶座 30 格内"依赖 G1 / 原版 NPC 在场；不谐潮的"净化草药 ×3 没有就由 G4 补"没列进 G4 范围（G4 的列表里只有圣辉兰、赤脉藤、晨星花、4 种药）。 | 计划 `round3-plan.md:253-262`（3.1 材料表）、`:164`（G4 范围） | 在 3.1 的表里给这三条各标一个"谁写、怎么验"；G4 范围补一项"净化类草药"或把祭品改成 M2 已有的净化物。 |

## 3. 抽查结果（任务书第 1、4、5 项）

### 3.1 前提核对（抽 17 处）

| 计划说的 | 代码 | 结果 |
|---|---|---|
| 杂交表只有烟露草一条（`Garden.cs:23-29`） | `Garden.cs:26-31` 只有 Emberbloom×Rainlily→Smokedew | 对 |
| `CrystalData.MaxTier=3`、没有 `Trait`（`:17`） | `CrystalData.cs:17` | 对 |
| `Crystals.cs:24` 液体优先 | `Crystals.cs:24` | 对 |
| 不谐地标准档＝温和，跨格扩散留到 M3（`DiscordLand.cs:26-37`） | `DiscordLand.cs:37` 有同样的 shortcut | 对 |
| `DiscordTide`、`OreRegrowth`、`ArcaneGroveRadius` 配置没人读（`ArcaneServerConfig.cs:61,64,76`） | 行号对；`Content`、`Common` 里没有读取 | 对 |
| `InlayGlobalItem.cs:30` 注释"只加装备区" | 同 | 对 |
| `MaxManaRegen=2f`（`ArcaneLimits.cs:18`） | 对，但 **调用点不止 2 处**（见 M4） | 部分对 |
| `ServerCast` 无 Boss 即返回、按数组顺序取第一个（`SigilSystem.cs:152-162`） | 对 | 对 |
| `ProjectileRule` 只有清除或乘 `Keep`（`CounterKit.cs:21`） | 对 | 对 |
| `OnSpawn` 认母体（`CounterKitRuntime.cs:190-232`） | 对（`EntitySource_Parent{Entity:NPC}`） | 对 |
| 阵核"阶 4 / 特性"没有（`CrystalData`） | 没有 | 对 |
| 字形 35 个、id 28–31、39–48 空着 | `Glyph.cs` 有 0–27、32–38 | 对 |
| 书存档要升到 v5 | 当前 `GlyphBook.SaveVersion=4`，没有 `seals` 字段（glyph-combo 7.x 说预留了，代码里没有） | 对（v5 合理） |
| 复合魔素已登记 id 8–16 | `AspectRegistry.cs:104-115` | 对 |
| `RiteKind` 73–96 空着 | 现有到 72 | 对 |
| `PickRecipe` 需要加"祭品齐全"一步 | 已有，且在最后一步（见 M3） | **错** |
| S15 复合倾向"没核到" | `AuraNodeSystem.cs:125,185` 明确不支持 | 答案是"没做"（见 M10） |

### 3.2 四个秘仪对照原版（任务书第 5 项）

| 秘仪 | 原版事实 | 计划做法能否成立 | 联机谁结算 |
|---|---|---|---|
| 双子魔眼 | 激光眼射 83/100，魔焰眼射 96；来源 `GetSource_FromAI` | 拦、减可行；折射靠"使用者客户端生成友方副本"可行，未实测（S2） | 敌弹由服务器清掉（现有 `CounterKitProjectiles`）；友方副本是玩家弹幕，客户端权威，伤害过 `ArcanaBossCap` |
| 毁灭者 | 探测器 139 由**体节 135**在 `HitEffect` 里生成，来源是体节；`Mark` 要加在所有体节上 | K1 的母体判断对；"概率 −50%"实际是永久少放（S1） | 服务器（`Main.netMode != 1` 内生成）；体节减益由服务器每 10 刻补，`AddBuff` 同步 |
| 世纪之花 | 钩索 263 ×3 开战生成；触手 264 ×8 二阶段一次性生成 | 钩索减速可行（K1）；**触手"−50%"不成立**（M1） | 服务器；减益同步 |
| 旧日军团 | 水晶 548 `friendly=true`，HP 1000/3000/5000；伤害路径未读 | **未核实**（S5） | 服务器（事件状态，`EventMask` 已含 `DD2Event.Ongoing`） |

补充：日食蛋是 `Transform`（M2）；海盗炮弹由炮 492 射（S4）；史莱姆皇后可行（S6）；机械骷髅王手臂是独立 NPC（S3）。

## 4. 其余任务书项的结论

| 项 | 结论 |
|---|---|
| 2 文件撞车 | T2 七组的目录归属表没有两组写同一文件。共用物都归集成者：hjson、调试器、`ResearchData.cs`、`M2Unlocks.cs`、`RiteRecipes.cs`（登记式）、`Common/Players/**`、`Common/Net/**`（0-7 分号段）、存档（各自 `ver`）。缺口：特性枚举（M6）、`AuraNodeSystem.cs` 与 `Common/Aura/**`（M10）、`Content/World/DiscordProtection.cs` 要不要保护塔和林地祭坛周围（G3 范围内，计划没写，建议并入 G3 第一步）。T0 与 G 组改同一文件的地方（`ManaPool.cs`、`GlyphPlayer.cs`、`SpellCaster.cs`、`InlayGlobalItem.cs`、`CircleAmpGlobal.cs`）顺序是 T0 在前，不撞，但要保证 T0 先合进 main 再开分支，计划已写。 |
| 3 同轮互等 | G5⇄G6（特性，M6；符文片物品名走 `RuneNames` 查找，编译不互等，但 G5 的铸符在 T2 内无法测）；T1⇄集成者（调试器，M7）；G2⇄G3（林地内不谐地不扩散：G3 读 `GroveQuery`，计划写成 G2 用 `GlobalTile` "拦截转化"。原版蔓延有没有可拦的钩子，**未核实**；G3 自己的转化可以直接读 `GroveQuery`，G2 不必碰。建议把"拦截"一条从 G2 删掉，只留 G3 读）。 |
| 4 竖切能否走通 | 依赖的东西 T0/T1 里基本都有：`RegisterNote`、`RiteKind 80`、K1、`CodexData.M3Arcana`、`PickRecipe` 修正（要按 M3 改）。走不通的点：M1（触手）、M7（调试器）、M8（G5 覆盖晶体规则）。另外世界地形：丛林与腐化/猩红"交界"并非每个种子都有，调试器"在脚下种晶体"是必需项（0-9 已列）。门槛写"三个机械 Boss 都打过"，而原版世纪花球茎在**任一**机械 Boss 后就出现；这会让只打过一个机械 Boss 的玩家布不了阵，是设计取舍，计划 5.2 没列，建议加一条默认值。 |
| 6 数值 | 6.1 的阶段表和 m3-systems 5.3.1 一致；6.2 的区内合计和设计一致（身体 H1 26、H2 30、H3 33；装备 H3 10 ≤ 16）。**没有发现把阶段上限击穿的来源**：新来源都落在身体/装备/药剂，秘印不计入。唯一的"超过"是环境区移出截断（S11），属于设计已定。 |
| 7 工期与并发 | 见 M9。时间表 T2 墙钟 6 小时对七组偏乐观（G3、G5 各预计 6 小时、含新 NPC/事件，计划风险 8 也承认）；建议 T2 拆成两波（G1/G2/G6 一波，G3/G4/G5/G7 一波）或加到 8 小时。这是估算，不是证据。 |
| 8 漏了的用户要求 | 图录同步（4.2）写得完整，缺三态可见性（S9）；美术跟画（4.1）有清单，缺"占位图由谁在何时替换"的收口（美术会话在 main 只提交 png，T3 要确认文件名与代码引用一致，建议在 T3 加一步"缺图清单"）；炫酷但不挡视线（2.1 特效条）有；**240 Hz 按刻推进缺**（M5）。 |

---

skipped / 没核的：`DD2Event` 的水晶伤害路径、荷兰人出现时间、原版蔓延有没有可拦的钩子（S5、S4、第 4 节第 3 项）；没有跑任何构建或进游戏；`SetDefaults` 对 `active` 的影响没读全（S6）；`ArcaneDebugger` 内部是否已有登记口只看了注册入口附近几行（M7）。风险：M1、M2 如果按计划原样实现，克制会无声失效（没报错，只是没效果）。
