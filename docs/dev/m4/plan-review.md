# M4 计划评审（只读）

> 评审对象：`docs/dev/m4/plan.md`、`docs/design/m4-systems.md`（main = `822456f`）。
> 对照：`docs/design/chosen-design.md`（4.7、4.8、5.x、11.1）、`docs/design/m3-systems.md`、`docs/design/m3-glyph-combo.md`、`docs/dev/m3/round3-plan-review.md`（格式和教训）、`docs/dev/worktree-rules.md` 和代码。
> 只读：没改代码、计划、分支，没编译，没推送。只写了这一份报告。
> 原版机制的依据：T5-b 留下的反编译（`C:\Users\yuanu\.kiro\crew\scratch\078eb1cd\ar_t5b_decomp\`，`Terraria.NPC` / `Projectile` / `Main` / `NPCID` / `ProjectileID` / `ItemID`），以及 `scratch\t1\` 下的 `WorldGen`、`NetMessage`、`MessageBuffer`。都不在仓库里。下文"NPC.cs:N"等指这些反编译文件的行号。
> 没能核实的写"未核实"，不当结论用。

## 0. 总评

骨架合理：T0 底座 → T1 竖切 → T2 两波 → T3 集成 → T4/T5 秘仪 → T6 评审 → T7 修复，文件归属表基本不撞，T0 的接口桩让第一波四组基本独立。设计补全（m4-systems）也站得住：最关键的前提"2 槽晶体凑不出虚·律·乱"我逐项对了合成树，成立（`AspectTree.cs:21-39`）。

抽查 25 处"已有/没有"，22 处与代码完全一致，3 处只是行号偏移（第 3 节）。原版机制我核了 9 项（柱护盾、月总射线、女皇狂暴、公爵龙卷、石巨人弹幕、哀木、冰雪女王、火星军官护盾、月相），多数候选名是真的，有 3 处计划写错或没猜到（柱护盾上限变量、龙卷是弹幕不是 NPC、军官护盾是独立 NPC）。

问题集中在五处：

1. 四柱共振被"全队克制上限"卡死：单人只能成功一根柱（M1）。
2. T0 里有两处会直接出运行时错误或丢数据：`bodyCaps` 少一档（M2），星核晶经淬晶、融晶、存档会丢第三槽（M3）。
3. 共用上限累加器漏了字形法阵和耗魔减免两处，"各夹各的"还在（M4）。
4. 同一轮里有两处互等（M5），一个新精粹阶号位会和融晶撞号（M6）。
5. 节点晶球的"掉落保护"服务器做不到（M7）。

必改 11 条，建议 14 条。21 个开放问题我同意 17 个，有条件同意或有保留 4 个，其中 2 个给了替代默认（第 4 节）。

## 1. 必改

| # | 位置与问题 | 证据 | 建议改法 |
|---|---|---|---|
| M1 | **四柱共振会被全队克制上限卡死。** plan 3.2 / m4-systems 10.1 假定四根柱各用一枚、各克制一次，并写"每场每人一枚不适用"。但 `SigilSystem` 的上限是**整场一个计数**：`teamCounters >= TeamCounterCap` 就拒绝（单人 `min(3, 1+1/2)=1`，2 人 2，4 人 3）。月亮事件期间 `EventMask` 位不变（`Main.ShouldNormalEventsBeAbleToStart` 在柱存在时为 false，普通事件起不来），所以 fightKey 不变，计数不重置。结果：单人只有第一根柱被克制，后三根被 `ServerCast` 直接丢掉；4 人最多 3 根。T1 验收只测一根柱，测不出来。 | `SigilSystem.cs:63`（`Math.Min(3, 1 + Math.Max(1, players) / 2)`）、`:125-129`（key 变才清零）、`:194`（ServerCast 拒绝）、`:263`、`:320`、`:276`、`:340`（计数自增）；原版 `Main.cs:82864`；plan 3.2 四柱行、m4-systems 10.1 末段 | 二选一并写进 T0 或 T1：① 柱不占全队计数：四柱共振走专用路径，只检查"该柱本次事件未被克制"（`Adapted` 已按 NPC 记），不读 `teamCounters`；② fightKey 加入"哪根柱"，每根柱各算一场。推荐①，改动在 `SigilSystem.cs`（集成者独占，T0 做）。T1 验收加"单人连续对四根柱各放一枚，四次都生效"，T5-b 验收同样。是否把柱算 Boss（`BossFight.Counts`）我没核，无论哪种都受这个上限限制。 |
| M2 | **T0 0-1 漏了 `bodyCaps` 第 8 档。** 计划列了 `stageCaps` 加 1.55、`gearCaps` 第 6/7 档、新 `potionCaps`、`poolRegens` 第 7 档，没有 `bodyCaps`。`Stage()` 加索引 7 后，月后每次伤害结算（`Compose` → `BodyCapNow()`）都会 `IndexOutOfRange`。 | `ArcaneZones.cs:33`（`bodyCaps` 7 项）、`:123`（`bodyCaps[Stage()]`）、`:95`（`Compose` 调用）、`:107-108`（现在 `Stage()` 最高返回 6） | 0-1 列全 5 个数组：`stageCaps`、`bodyCaps`（追加 0.33）、`gearCaps`、`poolRegens`、新 `potionCaps`。T0 验收加"调试器设月总已击败，伤害结算不抛"。其余读 `Stage()` 的地方都是 `>=` 比较（`OreRegrowth.cs:38-48`、`InlayEffects.cs:80`、`CraftRites.cs:196`），不受影响。 |
| M3 | **`CrystalData` v3 只列了 `Signatures.Match` 和 `Inlayable`，下游一堆只读 A/B 的地方没列，星核晶会悄悄丢第三槽。** 具体：`WithTier`、`WithTrait`（`new(AspectA, AspectB, …)`）；`Has`、`CountMatches`、`HasPart`、`Satisfies`、`Color`、`AspectText`；`CrystalCraft.IsPlain3` 对星核晶为真，所以融晶 C1、地利融晶、淬晶 C3 的工件过滤会收下它，`CraftRites.cs:198` 淬晶按 `core.AspectA, core.AspectB` 重建，C 丢了；`TryFuse` 的 `Aspects()` 也只读两槽；`TuningTowers.cs:64`、`InlayEffects.cs:206`、三个秘仪的 `CoreOk` 也只读两槽。m4-systems 4.2 还写了"可以淬晶到阶 4"，按现有代码做出来的是两魔素的晶体。 | `CrystalData.cs:23,45,48,59,62,76,99,112,123`；`CrystalCraft.cs:22,47-80,87-99`；`CraftRites.cs:198`；`TuningTowers.cs:64`；`InlayEffects.cs:206`；`SleepCloudRite.cs:117`、`TrueSightRite.cs:86`、`VeinChainRite.cs:28`、`DomainRite.cs:169`；`tools/rite_matrix/Program.cs:33`；plan T0 0-4 | 0-4 改成：① 列出所有读 `AspectA/AspectB` 的点（证据列里的各处）逐个写"星核晶怎么处理"；② `WithTier`/`WithTrait` 带上 C；③ 默认**星核晶不是 `IsPlain3`**（拒作融晶、地利融晶、淬晶、铸符、调律塔的输入），并在 m4-systems 4.2 删掉"可淬晶"一句；④ 验收加"星核晶经存读档、堆叠、网络往返、放进七曜台后仍是三魔素，且融晶/淬晶不会收它"。 |
| M4 | **共用上限累加器（T0 0-8）漏了两处，"各夹各的"还在。** 计划只迁镶嵌 G3/G4/G5/R5。但字形法阵的减伤和回血也各自夹：`CirclePlayer` 把 `ZoneDefense` 夹到减伤上限后直接加进 `endurance`，镶嵌坚壁也夹到同一上限再加，两者相加可到 2 倍上限。另外"耗魔减免"根本不是玩家字段，是每次施法时算的（`SpellCaster`、`BookCore.ManaCut`），累加器的 `AddManaCut`"`PostUpdateEquips` 末尾写回原版字段"没有可写的字段。 | `CirclePlayer.cs:42`（`endurance += ClampDamageReduction(ZoneDefense)`）、`:49`（回血）；`InlayPlayer.cs:107,110,159`；`SpellCaster.cs:40,94,107`；`BookCore.cs:55-63`；`DeepPool.cs:84`；plan T0 0-8、风险 7 | 0-8 的迁移清单加 `CirclePlayer.cs:42,49`；耗魔减免改成累加器提供只读属性（`ManaCutNow`），`SpellCaster.cs:107` 读它再夹 35%，吞池、池心坠、书芯、深池都往里加，不写回字段。T6 的"没有各夹各的"检查按减伤、移速、回血、耗魔四项逐个列出读写点。 |
| M5 | **同一轮里有两处 A 等 B 的产出。** (a) T2-A 写 5 张禁忌笔记（`A.M4i.`），笔记要解锁 T2-B 的字形（逆时、虚步、群盲、噬灵、星蚀、名之缄）和 T2-C 的清明剂配方；T0 0-13 只冻结了前缀，没有冻结具体笔记 id 和字形研究 id。两组同在第一波，谁定谁的字符串。M3 的先例是笔记登记和解锁在同一个组里（`M3GResearch.cs:29-49`）。(b) T5-c 要等 T5-b 先合并（plan 3.1 最后一行："通用封锁先合，同一个'排除已有签名阵核'规则"），T5-b、T5-c 同在 T5。 | plan 2.4 T2-A 行、0-13、3.1 T5-c 行；`Content/Glyphs/M3GResearch.cs:29-49` | (a) 把 5 张禁忌笔记的登记和 `RegisterUnlock` 归 T2-B（字形组），T2-A 只做洞见本体、幻觉、低语、HUD；清明剂配方的解锁由 T2-C 登记，笔记 id 写进 T0 的 `M4Ids.cs` 常量。(b) 把"排除已有签名阵核"做成 T0 的共用助手（放进已冻结的 `Content/Ritual/Arcana/Shared/`，一个 `GenericCoreOk(...)`），T5-b、T5-c 各自调用，不必等对方；或把两个 worker 合成一个。 |
| M6 | **精粹阶 Rebind8 会和融晶撞号。** `RebindRiteTiers.Build` 用公式 `(RiteKind)(68 + newTier - 3)` 算号：`newTier=8` 得 73，正是 `Fuse = 73`。plan 说 Rebind8 号位是 95，T2-F 要"登记精粹阶"，但没说要绕开这个公式。照抄 `Build(8, …)` 会注册出一个 Kind 73 的配方，和融晶 C1 同号。 | `RebindRiteTiers.cs:78`；`RiteRecipes.cs:66`（`Fuse = 73`）、`:63`；plan T0 0-2、T2-F 行 | T2-F 的说明写明："Rebind8 不走 `Build` 的号公式，`Kind` 显式取 T0 的 95"；给 `Build` 加一个可选 `kind` 参数最小。同时设计里每侧七曜台数第 8 档是 4（`RebindRiteTiers.cs:88` 注释写的 2–8 档 1/1/2/2/3/3/4），而 `Build` 默认 `_ => 3`、粉笔 `_ => 18`，也要为第 8 档单列。 |
| M7 | **节点晶球的"掉落保护"服务器做不到。** m4-systems 7.1 写"晶球不存在超过 10 分钟就放回"。服务器没法判断一个物品"存在与否"：它可以在别的玩家背包、箱子、离线玩家的存档里。强行判断会出现两种事故：误判而复制（节点放回了，晶球还在某个离线背包里，之后又被放下），或晶球丢了节点永远没了。 | m4-systems 7.1 "掉落保护"行；`AuraNodeSystem.cs:275-287`（现有只有 `AddNode`，没有移除/移动） | 改成令牌：移植时服务器发一个令牌 id，写进晶球物品数据，服务器在世界数据里存"待放回表"（令牌 → 原位置、强度、剩余时间）；放下时服务器校验令牌仍有效并作废它；超时服务器作废令牌并把节点放回原位，旧晶球再放下被拒。表随世界存档。T2-D 验收加"带着晶球退出、超时后重进，节点已回原位，旧晶球放不下"。 |
| M8 | **洞见的数值自相矛盾。** m4-systems 1.2 写"施放含禁忌字形的一发每发 +0.5，每分钟最多 +6"；2.2 表里每个字形写的是逐字形的值（逆时 +2、虚步 +3、群盲 +1、噬灵 +1、星蚀 +3、名之缄 +1/发）。T2-A 和 T2-B 会各按一个写。另外"溢档（≥ 90）"只靠禁忌字形够得着：笔记 5×12 = 60，扫描 6×4 = 24，合计 84 < 90。 | m4-systems 1.2（来源 2）、2.2 洞见列、1.3 | 以 2.2 的逐字形值为准，1.2 来源 2 改成"按 2.2 表，每分钟总计最多 +6"，并写明"溢档只能靠施放禁忌字形，笔记和扫描最多到 84"。 |
| M9 | **共用文件归属有两处没人管。** (a) T2-A 要"首次扫描月亮事件的东西 +4 洞见（走现有扫描登记口）"。现有登记口 `ResearchData.AddNpcPoints` 只给魔素点，没有"扫描时回调"，`ResearchData.cs` 又是集成者独占，T2-A 没法在自己目录里挂洞见。(b) plan 2.1 要每组把新魔素、物品、秘仪名"进 `CodexIndex` 别名表"，但别名表是 `CodexIndex.cs` 里的静态字典，不在任何组名下，也不在集成者清单里。 | `ResearchData.cs:281-297`；`CodexIndex.cs:35,115`（`AliasesZh`）；plan 2.1 图录一条、2.4 归属表末行 | (a) T0 给 `InsightApi` 或 `ResearchData` 加一个"首次扫描"回调口（`ResearchData.OnFirstScan(Action<Player,int> )`），T2-A 在自己目录订阅；(b) 要么 `CodexIndex` 加 `RegisterAlias(id, zh[])`，各组在自己的 `CodexData.M4x.cs` 里调；要么明写"`CodexIndex.cs` 集成者独占，各组把别名写进'需集成'"。推荐前者。 |
| M10 | **终极字形和"一发打一个 Boss ≤ 10%"账本的关系没定，会破坏既有规则。** m4-systems 3.2 说终极"在本发之外额外放出"，只走 `ArcanaBossCap` 的 6%；m3-glyph-combo 的 10% 账本是按"松手那一刻"的 key 记的。同一次松手既放本发又放终极，如果终极不进 10% 账本，一次松手最多打 Boss 10% + 6% = 16%，违反"一发 ≤ 10%"。plan 风险 4 只写了"回响、逆时重放算原发的账"，没提终极。 | m4-systems 3.1-3.2；plan 风险 4；`m3-glyph-combo.md:11,323,325`；`ArcanaBossCap.cs:17` | 写死一条：终极同时计入同一次松手的 10% 账本和自己的 6% 上限，取更小者；T6 单列核对"一次松手对 Boss 总和 ≤ 10%"。 |
| M11 | **plan 把用户已取消的规则写回去了。** plan 3.1 末段："适应、每场每人一枚、全队上限都走 `TryApplyCounter`"；m4-systems 10.1 也写"'每场 Boss 战最多 1 枚秘印'不适用"，等于承认这条规则还在。用户 2026-12-01 已决定秘印没有每场每人上限，代码里也只剩全队上限。chosen-design 4.7 第 210 行的旧表格也还没改。 | plan 3.1 末段；m4-systems 10.1 末段；`SigilSystem.cs:20`（"no limit on how many sigils one player releases"）；`chosen-design.md:210` | plan 3.1 删掉"每场每人一枚"；m4-systems 10.1 末段那句删掉；T7 顺手把 chosen-design 4.7 第 210 行标成"已取消（M3）"，与第 209 行一致。 |

## 2. 建议

| # | 位置与问题 | 证据 | 建议改法 |
|---|---|---|---|
| S1 | **柱护盾上限变量写错，且比计划想的更简单。** 3.3 清单候选 `NPC.LunarShieldPowerMax` 是网络读包的夹值常量（100），不是上限；真正的上限是属性 `NPC.ShieldStrengthTowerMax`（100，月总击败后 50）。计数每只柱怪死时由弹幕 629 命中柱时 `−1`，同步用 `NetMessage.SendData(101)`。所以"少 25% 击杀"= 少 25% 个计数，"改了会不会被重算回去"的答案是不会（只在开事件时一次性设成最大）。 | NPC.cs:975-985（变量）、:1583-1594（`ShieldStrengthTowerMax`）；Projectile.cs:86074-86108（`type==629` 才减 1，随后 `SendData(101)`）；WorldGen.cs:81296-81297（开场设满）；NetMessage.cs:1405-1409；MessageBuffer.cs:3788-3802 | 3.3 和 m4-systems 10.1 改成"读 `ShieldStrengthTowerMax`，写计数后 `NetMessage.SendData(MessageID.UpdateTowerShieldStrengths)`（101）"。把这几条从"未核实"改成"已核"。 |
| S2 | **月总的时序要写进文档。** 最后一根柱倒下后 `StartImpendingDoom(3600)`：60 秒后月总自然降临，天体符 720 刻（12 秒）；同一刻 `LunarApocalypseIsUp` 变 false。所以：① 120 秒的天穹封印必须在最后一根柱倒下**之前**做好（柱不会自己消失，可以等新月夜再杀最后一根）；② `EventMask` 的月亮事件位在最后一柱倒下时就清零，不会延续到月总战；③ 余烬只能在柱还在时由四柱共振得到。plan 5.2 #9 的结论对，但没写这个时序，手测和图录文案容易写错。 | WorldGen.cs:81352-81364；NPC.cs:465-471；`SigilSystem.cs:125` | T1 报告和图录 `arcana.skyseal` 页写明这条时序；T1 验收加"最后一根柱留着，布好封印后再杀"。 |
| S3 | **月总射线克制路 A 可行，但"只改第一束"没有现成机制。** 核实：射线弹幕 455 由 NPC AI 生成时 `ai[0]=±2π/540`（每刻转角）、`ai[1]=NPC 下标`，弹幕 AI 每刻 `num710 += ai[0]`。所以生成时 ×0.7 会让那一束整个变慢。生成者是月总的头/手/自由之眼，不是核心（核心只是母体），K1 要把它们连到核心。`TweakRule` 没有"只作用一次"，只要减益在，每一束都被改。 | Projectile.cs:36062-36121（旋转）；NPC.cs:38662、:39412（生成，`ai[0]=num*2π/540`，`ai[1]=whoAmI`；这两处属于哪个 NPC 我没核）；`CounterKit.cs:29,65`（`TweakRule` 无次数） | T1 实现时在 Tweak 里命中一次就 `DelBuff` 掉该部件上的克制减益，或在 `CounterGlobalNPC` 记次数；报告写依据。`38833` 那段是 `num1370 = 0` 的死代码，不用管。路 B 保留作后备。 |
| S4 | **猪龙鱼公爵的龙卷是弹幕，不是 NPC。** 公爵 AI 用 `NewProjectile` 生成 385（龙卷和龙卷箭），不是生成 NPC，所以 3.2 里"是 NPC 就拦召唤 0.5"那一支不会走到；用 K3 `ProjectileTweak`/`ProjectileBlock` 改寿命或丢弃。鲨鱼龙（Sharkron，NPC 372/373）是另一回事（冲刺怪），不是龙卷。 | NPC.cs:52285-52286、:52513（385）；ProjectileID.cs:1393,1395；NPCID.cs（Sharkron=372） | 3.2/3.3 公爵一行改成"龙卷是弹幕（ProjectileID 384/385），用 K3；`timeLeft` 在 `Tweak` 里减半"。"无风"的判断用 `Main.windSpeedTarget`（Main.cs:1577，真实存在），阈值自定。 |
| S5 | **火星军官的护盾是独立 NPC，"标记增伤"对它无效。** 军官在第一刻生成 NPC 384（力场球），存活期间军官 `dontTakeDamage = true`；球被打掉后 180 刻再生。给军官 +10% 受伤，在护盾期间一点用没有，而护盾期就是军官最难打的时候。飞碟的射线是弹幕 447（`ai[0]=whoAmI+1`），导弹 448，激光 449，可以拦。 | NPC.cs:60928-60950；NPC.cs:36751,36795,36818（447/448/449） | 磁乱结界克制改成二选一：① `SummonBlock(MartianOfficer, buff, 384, 0.5)`（再生的护盾 50% 不再生；注意第一次生成早于减益，只管再生）；② `Mark` 加在 384 上（打球更快）。plan 3.2 磁乱结界一行和 chosen-design 5.2 的"军官 +10%"一并改。 |
| S6 | **新阵"抢配方"我抽查了一遍，主要风险只有一处。** 选配方顺序现在是 工件 → 祭品 → 阵核 → 阵核不拒 → 天时 → 地利 → 注册顺序（`RiteDiagram.cs:220-236`），与任务书的顺序一致。同一基座上已有：封锁形 5 条（BrokenPath、CrystalGuard、GearLock、Requiem、VeinChain）、领域形 9 条（含 MountainSeal）、唤引形 0 条。新增：封锁形 +4（天穹封印、古砖密令、磁乱结界、通用封锁），领域形 +3（静风咒、暮帘、炉心）。**同签名撞车：静风咒 水·风 与 SeaVeil 水·风 同基座同阵核**，只靠祭品区分；两边祭品都不齐、天时地利也都满足或都不满足时，最后按注册顺序选，结果取决于两个 `ModSystem` 谁先 `OnModLoad`，不可预期。 | `SeaVeilRite.cs:102-107`（`StonePedestal`）；plan 3.2 静风咒行；`RiteDiagram.cs:220-236` | T0 的矩阵（0-15）必须包含"阵核 水·风、祭品都不带"这一格，并在预览里明确显示将构建哪条；静风咒可以把天时（无风）放进 `Time` 并设成必须满足，避免被 SeaVeil 吃掉，由 T4-a 在矩阵里验证。 |
| S7 | **阶段档放宽对满配玩家的单体伤害没有影响。** H3 的满额来源 1.33×1.16×1.08 = 1.67 已经高于阶段上限 1.45；H4 区放宽后 1.33×1.20×1.10 = 1.76，仍然是阶段上限 1.50 在封顶。第 3 孔、律环、天穹药剂对满配玩家等于 0，只让没满配的人更容易到顶。m3-systems 自己的表也写了 1.73 对 1.50。非魔法职业同理（1.32 对 1.20）。这是设计事实，不是错误，但 plan 6 写"区放宽，装下第 3 孔、律环、天穹药剂"，读的人会以为涨了伤害。 | `ArcaneZones.cs:97`（`min(..., StageCap())`）；`m3-systems.md:877-878`；`m4-systems.md` 11.1-11.2 | plan 6 的"变化"列改成"区放宽只改变到顶的难度，上限由阶段上限决定"；M5 调数时把"满投入为什么没涨"当预期。 |
| S8 | **洞见 60 点正好踩在"见"档线上。** 5 张笔记各 +12，全做完 = 60，进入"见"档（有轻幻觉），衰减每游戏小时 −1，一小时内就掉回 59。做完研究的人会反复在线上抖动，幻觉时有时无。 | m4-systems 1.2、1.3 | 阈值改成 70，或每张笔记 +10（共 50，永远到不了"见"，要靠施放字形）。我倾向后者：研究奖励不该直接带来幻觉。 |
| S9 | **`PoolDraw` 撞名。** 已有 `CrystalTrait.PoolDraw`（汲池，书芯 −5% 耗魔，`CrystalTrait.cs:18,83`），plan 又把吞池的网络消息叫 `PoolDraw`，字形叫 `PoolDrain`。中文也是"汲池"和"吞池"。另外 m4-systems 2.4 的 35% 算式"吞池 20% + 书芯同魔素 10% + 药剂 5%"里，药剂没有任何耗魔减免来源（`Content/Potions*` 搜不到），现有书芯最多 15%（共鸣特性）。 | `CrystalTrait.cs:18,79-83`；m4-systems 2.4 | 消息改名 `PoolPay`；字形中文名换一个和"汲池"不同的字；算式改成"吞池 20% + 书芯最多 15% = 35%"，并写明是乘法还是加法（玩家实付 = 原价 × (1 − 书芯减免) × (1 − 吞池份额)，两者都在 35% 内）。 |
| S10 | **T4、T5 没有验收清单。** T0、T1、T2 每组、T3 都写了验收；2.6 对 T4/T5 只写"交付"，没有 240 Hz、联机、选配方矩阵 0 ✗ 的逐条验收。2.1 的通用规则有，但每组验收里不重复，worker 容易漏。 | plan 2.6、3.1 | 2.6 加一张 T4/T5 通用验收：编译 0/0、`check_mods_folder.ps1` 通过、悬停行 240 Hz 不闪、特效 60/240 Hz 同速、矩阵 0 ✗、单人和第二客户端各看到一次克制生效、报告"联机一句话"。 |
| S11 | **真名点唱"亮满"可能永远凑不满。** 真名页靠"观察 Boss 招式"点亮（`TrueNames.Observe`），要先打过教徒才能亮；而点唱是用在教徒战上的。首次击败教徒时页还没亮满，只有再打一次才有用。原版能不能重打教徒我没核（未核实：`ItemID.LunaticCultistSummon`/密令石板是否消耗、`downedAncientCultist` 之后能否再召唤）；如果不能，这个秘仪永远用不上。代码里已有 `TrueNames.SetOnHalfLit`（亮一半的钩子）。 | `TrueNames.cs:26-60`；plan 3.2 真名点唱行；chosen-design 5.3 | 先核原版能否重打教徒。不能的话，阈值改成"亮一半"（用现成的钩子），或让学者传闻、研究笔记也能点亮这一页。 |
| S12 | **美术估算偏低且没依据。** 7 小时 / 68 张 ≈ 6 分钟一张；用户对像素图的要求是"精致，别粗糙"（反复返工过 M1、M2 的图）。plan 4.1 没写 M3 美术会话的实际耗时作参照；6 张预览 GIF、5 张特效贴图、4 张终极特效每张都比物品图费工。 | plan 4.1、第 7 节；用户 2026-11-28 对物品图的反馈 | 用 M3 美术会话的实际 张/小时 重算；或把预览 GIF 和特效贴图降级为"代码生成 + 1 张参考图"，小样（星核晶＋贤者之釜）先按 `docs/art/pixel-guide.md` 自检再铺开。 |
| S13 | **工期里 T1、T5-a 偏紧。** T4 是 4 个秘仪 12.5 worker-小时（约 3.1 小时/个）；T1 要做两个秘仪外加星核仪式、唤引铃座、改柱护盾、月总克制和反编译核实，只给 6 小时；T5-a 三个事件秘仪（含两个镇印、K4 范围施加）只给约 5–6 小时。T0 的 16 项（含 `CrystalData` v3 与 13 个读点、累加器、`codex_check.py`、传闻挪成登记）6 小时也紧。 | plan 2.2、2.3、2.8 | T1 改 9–10 小时，T5-a 改 8–9 小时，T0 改 8–9 小时；总墙钟约 52–55 小时。 |
| S14 | **几处小的行号和措辞偏差。** `ResearchPanel.cs:320` 实际是注释行，`GemFrames = 17` 在 `:321`；plan 1.2 S1 写"`CodexData.Rites.cs:73` 金阶页为 null"，实际 `(7, "Light", null)` 在 `:83`，`:73` 是注释。plan 里"霜月"和 chosen-design 的"霏月"不一致，原版中文是"霜月"，plan 对，chosen-design 5.2 和 11.1 要改。`CodexData.Rites.cs:71-75` 的"金阶是 M4，没有笔记"注释在 T2-F 做完要删。 | `ResearchPanel.cs:320-321`；`CodexData.Rites.cs:73,83`；`chosen-design.md:287,748` | T7 顺手改。 |

## 3. 抽查结果

### 3.1 前提核对（计划说"已有/没有"）

| 计划说的 | 代码 | 结果 |
|---|---|---|
| 金阶门槛 `BindingStage.cs:22`，精粹恒 false `:23` | `Common/Casting/BindingStage.cs:22-23` | ✓ |
| 开孔·叁已登记 `OpenSocketRite.cs:108`，门槛 `downedAncientCultist` | `:108`、`:129` | ✓ |
| `SpellBalance.SealSlots` 第 7 档 = 2 | `SpellBalance.cs:141`（`{0,0,0,1,1,1,2,2}`） | ✓ |
| `GlyphBookTier7/8.png` 都有 | `Content/Glyphs/GlyphBookTier1..8.png` | ✓ |
| 以太 id 17、配方预留 `AspectTree.cs:39` | `("Aether","Light","Spirit",4)` | ✓ |
| 石巨人残片 `BossShards.cs:75` | `GolemShard` | ✓ |
| 网络号段 214–254 空 | `ArcaneNet.cs:60-61` | ✓ |
| `RiteKind` 90–95、97–127 空 | `RiteRecipes.cs:84-85`（只占 96） | ✓；是 `byte` 枚举 |
| `GlyphId` 49–62 空 | `Glyph.cs:101-102`（48 后直接 63） | ✓ |
| 全仓库没有洞见、禁忌、终极 | `git grep` 无结果 | ✓ |
| `EventMask()` 不认月亮事件 `SigilSystem.cs:151-163` | 实际到 `:169`，多了不谐潮位 64；月亮事件位空 | ✓（行号小偏） |
| `AuraNodeSystem.AddNode` `:275`，没有移除或移动 | `:275`；`git grep MoveNode/RemoveNode` 无 | ✓ |
| `Aspects.png` 17 帧 | `ResearchPanel.cs:321` | ✓（计划写 :320） |
| 精粹阶故意没登记 `RiteRecipes.cs:52-53` | ✓ | ✓ |
| 金阶无笔记 `M3cResearchIds.cs:16` | ✓ | ✓ |
| `ArcaneZones.cs:31` shortcut；`PotionCap` 常量 | `:31`、`:26` | ✓ |
| `CounterKit` 的 Slow/ProjectileBlock 有 `when`，Tweak 没有 | `CounterKit.cs:57,61,65` | ✓ |
| `SigilSystem.RegisterEventCast`、`WardSystem.RegisterKind`、`CounterLinks.Register`、`ArcanaNet.RegisterEvent/RegisterRequest`、`ArcaneDebugger.RegisterAction`、`ResearchData.AddNpcPoints/AddBossClue/AddItemClue` | 全部存在 | ✓ |
| `FrameClock.UiTick/HoldMouse/RealDelta`、`HoverLine.Remember` | `Common/FrameClock.cs:30,39`、`Common/HoverLine.cs:25` | ✓ |
| `tools/build_locked.ps1`、`check_mods_folder.ps1` | 存在 | ✓ |
| `Common/Configs/ArcaneClientConfig.cs` | 存在 | ✓ |
| m4-systems 4.1：没有复合同时含虚·律·乱中的两个 | `AspectTree.cs:21-39`：腐=生+虚、晶构=土+律、暴=风+乱、光=火+律、灵=腐+雾、霜=晶构+水 | ✓；`Signatures.cs:161-187` 封顶 3 |
| 晶体 v2、网络 5 字节 | `CrystalData.cs:131`（`SaveVersion=2`） | ✓ |
| 石巨人用现有 2 槽可凑满（熔＋律；光＋风） | `AddBase` 展开 | ✓ |
| 同形配方数量：封锁 M2 3 + M3 2、领域 9 | 见 S6 | ✓ |

### 3.2 原版机制核对（计划标"未核实"的）

| 项 | 结果 | 依据 |
|---|---|---|
| 柱护盾计数、同步 | 真，变量名对，**上限变量错**（M1/S1） | NPC.cs:975-985,1583；Projectile.cs:86074-86108；NetMessage.cs:1405 |
| 月总射线转速是生成参数 | 真 | NPC.cs:38662,39412；Projectile.cs:36118 |
| `NPC.LunarApocalypseIsUp`、`downedTowerSolar` 等 | 真，`StartImpendingDoom` 清零 | NPC.cs:995,943-958；WorldGen.cs:81360 |
| 光之女皇狂暴判断 | 真：`AI_120_HallowBoss_IsGenuinelyEnraged()`（`ai[3]==2 或 3`） | NPC.cs:46948-46955；弹幕 873/872/919/923 在 :48055,:48248,:48169,:48289 |
| 猪龙鱼公爵龙卷 | 是弹幕，不是 NPC（S4） | NPC.cs:52285,52513 |
| 石巨人火球、激光 | 弹幕 258、259 由石巨人系 NPC 的 AI 生成（具体是头还是身体我没细分） | NPC.cs:31889,31973,32152,32221 |
| 哀木火焰 | 弹幕 325 | NPC.cs:33630,33721 |
| 冰雪女王冰弹 | 弹幕 348、349 | NPC.cs:34294,34407,34457 |
| 火星军官护盾 | 独立 NPC 384，军官 `dontTakeDamage`（S5） | NPC.cs:60928-60950 |
| 火星飞碟射线 | 弹幕 447/448/449 | NPC.cs:36751,36795,36818 |
| 新月 `moonPhase == 4`；满月 0 | 基本可信：满月刷狼人用 0，新月加成用 4；与 `RebindRiteTiers.cs:67` 的满月一致 | NPC.cs:90105,89110,90033 |
| `WorldGen.dropMeteor()` | 真 | WorldGen.cs:3069 |
| `Main.starfallBoost` | **不存在**，m4-systems 8.2 直接走后备（生成落星弹幕） | `Main.cs` 无此字段 |
| `Main.windSpeedTarget` | 真 | Main.cs:1577 |
| `ItemID.LunarBar`、`TruffleWorm`、`FragmentSolar` 等、`CelestialSigil` | 真 | ItemID.cs（LunarBar=3467，TruffleWorm=2673，CelestialSigil=3601） |
| `BuffID.ChaosState`、教徒分身次数、石巨人神庙墙 id、公爵"无风"阈值、`PreKill` 钩子、重打教徒 | **未核实** | — |

## 4. 开放问题表态（m4-systems 第 13 节的 21 条；plan 5.2 的 10 条见 4.2）

### 4.1 m4-systems 第 13 节

| # | 推荐默认 | 表态 |
|---|---|---|
| 1 | 洞见不加伤害 | 同意 |
| 2 | 幻觉 Boss 战默认不出现，配置可开 | 同意 |
| 3 | 禁忌字形 6 个，id 54–59 | 同意（6 位 id 还剩 60–62）。但逐字形洞见值要先统一，见 M8 |
| 4 | 吞池算耗魔减免，进 35% | 同意。算式改成"书芯最多 15% + 吞池 20%"，见 S9 |
| 5 | 终极字形蓄满松手时自动放，不加快捷键 | **有条件同意**：必须同时写明计入同次松手的 10% 账本（M10）。玩家无法选择"这一次不放"，这是接受的代价，要在图录里写清 |
| 6 | 星核晶加第三槽 `AspectC` | 同意（前提我核过）。但下游要改的点远多于计划写的，见 M3 |
| 7 | 星核仪式：展开后并集正好 3 个 | 同意。星核晶不进融晶、淬晶（M3） |
| 8 | 删去"潮" | 同意（合成树里确实没有，`AspectTree.cs:21-39`） |
| 9 | 池间灵脉补给不做 | 同意 |
| 10 | "符文片"显示名改"铭片" | 同意。T0 只改 zh hjson 显示文本，列出改动的键 |
| 11 | 四柱签名不随机 | 同意 |
| 12 | 柱护盾减 25%，下限 1，第 6 种手段 | 同意。变量名改 `ShieldStrengthTowerMax`（S1）；但先解决全队上限（M1），否则只有一根柱生效 |
| 13 | 月总射线先路 A，不行路 B | 同意。路 A 我核过可行（S3），"只改第一束"要自己做计数 |
| 14 | 真名页：起阵请求带"已满"位，服务器信它 | 同意这个信任模型；但"亮满"的阈值有可能永远凑不满，见 S11，替代默认：先核原版能否重打教徒，不能就改"亮一半" |
| 15 | 新增唤引铃座 | 同意 |
| 16 | 天穹仪式 3 条（唤陨、星雨、终月） | 同意。星雨直接走后备（没有 `starfallBoost`） |
| 17 | 节点移植每世界每游戏日 2 次，每次强度 −10% | 同意数值；"掉落保护"机制要换成令牌（M7） |
| 18 | 创造节点每世界 12 个 | 同意 |
| 19 | 点金 10 换 9，每次不谐 +20 | 同意。每步 0.9 倍、不谐 +20 自带约束 |
| 20 | 通用秘印一张笔记解锁四个，教徒后 | 同意 |
| 21 | 新东西不等美术小样审 | **有保留**：不等用户审可以，但小样要先按 `pixel-guide.md` 自检；工时按 S12 重估。替代默认：星核晶 + 贤者之釜两张先自检，过了再铺开 |

同意 17 条，有条件同意或有保留 4 条（5、12、14、21），其中 14 和 21 给了替代默认。

### 4.2 plan 5.2 的 10 条（执行层面）

| # | 表态 |
|---|---|
| 1 竖切选天穹封印＋四柱共振·星尘 | 同意；T1 工时见 S13 |
| 2 四柱共振是一个配方族、4 条 | 同意；但先改 M1 |
| 3 唤引铃座 T1 做、之后冻结 | 同意 |
| 4 各种"拓印"不做物品 | 同意 |
| 5 精粹阶门槛 `downedMoonlord`，T2-F 改 | 同意；号位公式见 M6 |
| 6 T2 第二波和 T4 默认不并行 | 同意 |
| 7 只顺手做 3 条 M3 shortcut | 同意；M4 的累加器范围见 M4 |
| 8 `ArcanaBossCap` 不计 K1 部件 | 同意（t7-fix 已判） |
| 9 天穹封印只要新月夜 + 教徒已击败 | 同意；时序写进文档（S2） |
| 10 其他 Boss 秘印能用星核晶，`Match=3` 时 +30% | 同意；星核晶的三魔素在 `Match` 里已取三个，不需另写 |

## 5. 设计缺口 D1–D21 的"不做就受罚"检查

我没找到"不做就受罚"式的设计。惩罚都挂在"做了"上：溢档反噬（做禁忌字形才有）、星蚀后 3 秒不回魔、节点移植强度 −10%、冷却。洞见衰减、低语每日上限属于"不用就浪费奖励"，不算惩罚。需要留意的只有 S8（做完研究 = 轻幻觉），它是"做就带来麻烦"，方向相反，但对做研究的人同样不友好，所以列了。

## 6. 没查或没核

- 没进游戏、没编译；所有"联机一句话"只对了代码结构，没有双客户端实测。
- 没核：`BossFight.Counts` 是否把天界柱算 Boss；月总射线 `38662` / `39412` 两处各属于哪个 NPC；`CultistBossClone` 的分身阶段计数；`MoonLordFreeEye` 的生成时机；石巨人头/拳谁射哪个弹幕；神庙墙 id；`BuffID.ChaosState`；教徒能否重打。
- 美术工时、各组工时我只按 M3 第三轮的口径类推，没有 M3 的实际耗时数据，S12、S13 的新数是估计。
- 反编译版本是 T5-b 留下的那份（`BossShards.cs:82` 注释写 tModLoader 1.4.4.9），没有重新反编译。
