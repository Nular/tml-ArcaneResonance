# M3 第三轮 T1：枯荣轮转竖切报告

> 条目 it_fe6dad28，分支 `m3/t1-slice`，基线 main `73c3fb8`，worktree `..\ArcaneResonance-wt\t1\ArcaneResonance`。依据 `docs/dev/m3/round3-plan.md` 2.1、2.3，`round3-plan-review.md` M1，`t0-base.md`。
> 编译一律走 `tools\build_locked.ps1`，0 错误 0 警告。未进游戏、未推送、未合并。**所有行为结论都是读反编译代码和读代码得来的，没有实机验证**，见第 7 节。
> 注意：我的编译把分支版 `Mods\ArcaneResonance.tmod` 打进了公共 Mods 目录；请勿用它进游戏，等集成者在 main 重新打包。

## 0. 验收 6 条

| # | 条目 | 结论 |
|---|---|---|
| 1 | 编译 0 错 0 警告，提交 `m3/t1-slice` | 通过（提交号见最后一行的 work_report） |
| 2 | 三个原版 NPC 的反编译依据 | 通过，第 1 节 |
| 3 | 调试器 10 分钟路径 | 路径写在第 3 节；链条上每一环都有代码，**没有实机走过** |
| 4 | 别的阵核只出残印、没有克制 | 代码核对通过：`CoreOk` 不过 → `Residual`，`Signatures.Match` 对残印返回 0（第 3 节末） |
| 5 | 联机：中途进服能看到领域和克制台词 | 领域：做了 `netImportant` 和年龄同步（第 4 节）。台词：它是克制落下那一刻的一次性广播，中途进服的人看不到那一句，但看得到减益和效果。**未实测** |
| 6 | 悬停不闪、特效 60/240 Hz 速度一样 | 新方块（蚀心苔、枯荣花）走 `HerbTileBase`，两个悬停钩子都已调 `HoverLine.Remember()`；晶体方块 `MouseOver` 本来就调。领域的计时、粒子、灯光都在 `AI`（刻）里，`PreDraw` 只读 `timeLeft`。**未实测** |

## 1. 反编译依据（tML 1.4.4.9 `tModLoader.dll`，ilspycmd 8.2；`Terraria.NPC` 的行号是我自己反编译出的文件）

| 事实 | 位置 | 对克制的意义 |
|---|---|---|
| 世纪之花 = `NPCID.Plantera` 262，`aiStyle == 51` | `NPC.AI` 行 32428 | 签名和克制登记在 262 |
| 钩 = 263，`aiStyle == 52`；开战第一刻（`localAI[0]` 0→1，`netMode != 1`）连发 3 次 `NewNPC(GetSpawnSourceForNPCFromNPCAI(), …, 263, whoAmI)` | 行 32446–32452 | 来源是世纪之花；钩没有 `realLife`，所以 `isPart` 用 `CounterLinks.SpawnedBy` |
| 触手 = 264，`aiStyle == 53`；血量 ≤ 一半（`localAI[0]` 1→2）一次 `NewNPC(…, 264, whoAmI)` ×8（好世界 +6）；专家模式再对每只钩补 `8/2-1 = 3` 只（`ai[3] = 钩下标+1`，共 9 只，**评审只写了 8 只，漏了这 9 只**）；之后只有专家模式在"自由触手（`ai[3]==0`）少于 8 只"时每刻 1/60 再补 | 行 32700–32742 | 全部来源都是世纪之花，所以 `SummonBlock(Plantera, buff, 264, 0.5)` 对这三类都生效，不用 `When` |
| `GetSpawnSourceForNPCFromNPCAI()` = `GetSource_FromAI()` = `new EntitySource_Parent(this, context)` | `NPC` 行 107966、`Entity.GetSource_FromAI` | `CounterLinkOrigin.OnSpawn` 与 `CounterKitSummons.OnSpawn` 的 `source is EntitySource_Parent { Entity: NPC }` 成立 |
| `NPC.NewNPC` 最后才调 `NPCLoader.OnSpawn(npc, source)`，之后直接 `return` 槽号（不发包） | 行 91598–91645 | `OnSpawn` 里把触手 `active=false` 后，同一个槽立刻被下一次 `NewNPC` 复用；扩展：被挡掉的专家钩触手之后 `Main.npc[槽].ai[3] = …` 写到的是已失活的 NPC，无害 |
| 钩的移动：每刻把 `velocity` 直接设成"朝 `ai[0],ai[1]`（目标格）的 6 像素（专家 7，二阶段 8/9）"，`localAI[0]` 倒计时，到 0 重选目标 | 行 32830–32990 | 减速靠 `CounterKitNPC.PostAI` 把位置按 `(1-系数)×velocity` 拉回，AI 照常重设速度，不叠加 |
| 本体的移动：目标点 = 三只钩的质心 + 朝玩家的偏移（限长 500，专家 650），朝目标加速 | 行 32430–32580 | 钩慢 → 质心慢 → 本体有轻微拖累，见第 2 节 |
| 球茎（门槛的原版依据）：`WorldGen.UpdateWorld` 里 `Main.hardMode && NPC.downedMechBossAny && genRand.Next(30 或 40) == 0` 才长世纪花球茎（`PlaceJunglePlant(…, 236, …)`） | `WorldGen` 行 68771 | 笔记门槛用同一条件：`Main.hardMode && NPC.downedMechBossAny`（变量名核对无误） |
| 中途进服只补发宠物和 `netImportant` 的弹幕（`MessageBuffer` 行 1073）；弹幕包不含 `timeLeft` | `MessageBuffer`、`NetMessage` 行 1882 | 领域弹幕设 `netImportant`，并自己同步年龄（第 4 节） |

## 2. 钩索减速会不会拖慢世纪花本体（计划第 9 步）

没有进游戏，所以**用无头模拟代替**：`tools/hook_sim/Program.cs`（`dotnet run -c Release --project tools/hook_sim`）按上面反编译的 51/52 逻辑逐刻重写了本体与三只钩（钩的目标格用"约 35% 的格子是实心"近似，玩家在 3000×1200 像素里按 5 像素/刻跑动或站定，每组 12 个种子 × 36000 刻），钩的位移乘系数（等价于 `CounterKit.Slow` 的位置拉回）。结果（本体平均速度，像素/刻；括号是相对 1.00 的变化）：

| 条件 | 1.00 | 0.80 | 0.65 |
|---|---|---|---|
| 非专家，一阶段，玩家跑动 | 2.146 | 2.107（−1.8%） | 2.083（−2.9%） |
| 非专家，二阶段，玩家跑动 | 3.440 | 3.302（−4.0%） | 3.195（−7.1%） |
| 专家，一阶段，玩家跑动 | 3.034 | 2.978（−1.8%） | 2.929（−3.5%） |
| 专家，二阶段，玩家跑动 | 4.268 | 4.081（−4.4%） | 3.997（−6.3%） |
| 玩家站定（任何条件） | 与系数无关 | 同 | 同 |

本体到玩家的平均距离没有变差（各行差别在噪声内，±5%），钩到玩家的平均距离变大约 0.4%–10%。结论：**会拖慢**（0.65 时 3%–7%，因为本体追的是钩的质心），按计划的规则把系数调到 **0.8**（`WitheringRite.HookSpeed`，一个常量）；0.8 时本体仍有 2%–4% 的拖累，没有任何小于 1 的系数能做到零。文案按 0.8 写成"钩慢两成"。若集成者认为 3%–7% 可以忽略、想回到设计的 −35%，把常量改回 `0.65f` 并把图录和 Brief 里的"两成"改成"三成半"即可。

## 3. 调试器 10 分钟手测路径（单人档，`DebugTools` 开）

调试器模式按右键 +1 循环，T0 已登记 16 个，本组 2 个在**最后两个**（名字以"枯荣："开头）。

1. 调试器切到"枯荣：全套…"，左键：设肉后 + 任一机械 Boss；给 3 颗藤心种子、3 颗蚀心苔种子、3 株枯荣花、花盆、泥土、生·虚晶（阶 3）、晶种 2 颗、重岩基座 6、阵心、粉笔 10、叶绿锭 5、骨头 30；单人时直接解锁笔记"晨昏二分"全套、领域阵图、晶种配方。
2. （想测草药）把藤心和蚀心苔种子并排种在花盆或地上，等成熟授粉，采收得枯荣花种子；全套里已给 3 株成品枯荣花，可跳过。
3. （想测晶体）把晶种种在**地下丛林草或泥上、6 格内有腐化或猩红方块**处，等 3 阶（灵气 600 时每阶约 100 秒）；否则用全套里给的晶体。
4. 到地下丛林（阵心 81×61 格内丛林方块 ≥ 200 且低于地表层）：放阵心，左右各放 2 座重岩基座、6 枚粉笔，把晶体放进阵心，右键开始，60 秒。拿到"枯荣轮转秘印"。（想测笔记棋盘：先用"枯荣：只给研究点"，去研究桌做"晨昏二分"：5 格土 + 2 格风，见笔记页的页边。）
5. 调试器"召唤：世纪之花"（T0 登记），把它打到略高于一半血。
6. 放秘印：脚下出 25 格枯荣领域（回血、敌人受伤）；世纪之花头顶浮出克制台词，钩移动变慢；血量过半那一刻放出的触手约少一半。
7. 对照（验收 4）：用 M1 的火·律晶当阵核再做一次：照样布得成阵，但成的是残印，放出后只有领域，没有台词和减速。

## 4. 联机一句话

谁算数：领域弹幕由放秘印的玩家的客户端生成并算伤害和 6% 上限，每个客户端各自给自己回血；克制由服务器在 `TryApplyCounter` 里判定并上减益，钩上的减益由 `CounterLinkSync` 每 10 刻补给，NPC 减益由原版同步，所以每一端都读得到。谁同步：弹幕包 + `netImportant`，另在 `ai[0]` 里每秒写一次年龄（`timeLeft` 不进弹幕包），中途进服的客户端把自己的 `timeLeft` 追到该年龄；没有新增网络号。

## 5. 需集成

| 项 | 内容 |
|---|---|
| 主 hjson 中文 | `Localization/zh-Hans/Mods.ArcaneResonance.hjson` 的 `Research.Notes.DawnDusk.Name` 晨昏二分；`.Body` 开的花与谢的花，原是一朵花。把生放在虚的对面，让律转动它。；`.Gate` 打败任一机械 Boss；`Research.Names.A_M3d_Note_DawnDusk` 笔记：晨昏二分；`…B_M3h_Witherbloom` 枯荣花杂交法；`…B_M3x_WitherCrystal` 生·虚晶；`…C_M3r_ArcanumWithering` 秘仪：枯荣轮转；`Ritual.Recipes.Withering.Name` 枯荣轮转；`.Success` 轮转一圈，一枚花谢与花开并存的秘印落入你手中。英文默认值已在代码里注册（`DualismResearch.SetStaticDefaults`、`WitheringRite.OnModLoad`），进游戏后 tML 会把键写进主 hjson，请集成者补中文。其余文本（物品、方块地图名、减益、弹幕、克制台词、图录）都在本组两份 hjson 里，不用动主文件 |
| 图录连线 | 本组在 `CodexData.M3ArcanaWithering` 里用 `CodexRegistry.Get(…)?.See(…)` 给 `arcana.overview`、`herbs.biome`、`research.notes` 各加了一条到新页的 See（那三页在共用文件里）。集成者可以把它们挪进 `CodexData.Rites.cs`、`Craft.cs`、`Research.cs` 的原 `See(...)` |
| 图录加句 | 计划要"`herbs.biome` 和晶体页各加一句"：这两页的文案在主 `Codex.hjson`，我没动。建议句子：`herbs.biome` 加"腐化草、猩红草上有蚀心苔，与藤心杂交得枯荣花。"；`alchemy.crystal_aspects` 加"地下丛林草或泥上，6 格内有腐化或猩红方块，长出生·虚晶。" |
| 扫描线索 | "扫描世纪花球茎得生"需要 `ScanTargets` 支持方块线索；现有只支持 NPC 和物品。本组只登记了 Boss 本体的线索（`ResearchData.AddBossClue(Plantera, 生)`） |
| 占位图 | 8 张新 png（蚀心苔、枯荣花各 3 张在 `Content/Alchemy/Garden/`，秘印和减益图标在 `Content/Ritual/Arcana/Withering/`）是 `gen_withering_placeholders.py` 出的占位图，只写不存在的文件。美术会话若在 main 提交同名 png，合并时取美术版 |
| 其余共用文件 | 没有要改的。`HerbSpecies` 加了 9、10；`BiomeHerbDef` 加了 `WildSoil2` 和 `LocCategory` |
| T2-E | `Crystals.cs` 里 `TryWithering` 的位置：`Update()` 的选主魔素链是 `TryMagma → TryFrost → TryWithering → ReadMainAspect`，即熔晶规则之后、液体规则之前（评审 M8）；T2-E 改 `ReadMainAspect` 顺序时请保留这个调用的位置，倾向、调律塔规则放它之后 |
| T3 | 祭品里"骨头 ×30"换成 T2-D 的骸骨药剂：改 `WitheringRite` 的 `Offerings` 一行 |

## 6. shortcut 清单

- 钩索系数 0.8 是模拟得出的，不是实机量的；一个常量可改回 0.65（`WitheringRite.HookSpeed`）。
- 地点判定用"丛林方块计数 ≥ 200"代替原版 `ZoneJungle`（配方的 `Site` 只有阵心坐标，没有玩家）。
- 植物名单只含原版 11 种（`WitherPlants`），没做其他 mod 的植物。
- 领域弹幕 `ArcanaBossCap` 只管世纪之花本体（它是 `boss`）；钩和触手不是 Boss NPC，不受 6% 上限，与 M2 骷髅王的手一样。伤害对钩、触手是正常结算，已写入图录。
- 调试器的研究解锁和研究点只在单人档生效（研究在玩家自己的客户端）；多人里会回复一句说明。
- 克制台词是一次性广播，中途进服的人看不到那一句。
- 中途进服的年龄同步最多晚 1 秒；`ai[0]` 是整数刻，不是亚刻精度。
- 随机签名：第二魔素从 {虚, 混} 里抽一个。`TryWithering` 的第二魔素跟着世界的签名走（默认虚，抽到混就是生·混晶），这样阵核在任何世界都长得出来；计划原文写死"虚"，这是偏差，T2-E 需知。
- 笔记棋盘锚点用 生、虚、律（计划写"光"，光是复合魔素，锚点必须是基础魔素；律是光的另一半）。我用 `AspectTree` 的父母关系手验了棋盘可解（5 格土 + 2 格风），没有写自动验证。
- "枯荣花旁边的藤蔓长不快"这条发现线索没做（需要改其他草药的生长函数）。
- `tools/codex_check.py` 不读 `TextPrefix` 的组文件，对主文件已有的 `Brief` 键本来就报错；我另外用 `hjson` 逐键比过本组中英键一致（14 对、20 对）。

## 7. 没核的

- 全部没有进游戏：晶体规则、草药杂交、笔记棋盘、仪式、克制、悬停、联机路径都只做了代码对照。
- `tML` 对 `LocalizationCategory` 带点前缀（`M3ArcanaWithering.Items`）的键解析，我是读 `ModType` 文档和 `ModBlockType.CreateMapEntryName` 的说明推的，没有实际加载过两份 hjson。
- `CounterKitSummons` 在 `OnSpawn` 里把触手关掉的做法与 M2 一致，史莱姆皇后的"`SetDefaults` 重置"问题与此无关（`NewNPC` 先 `SetDefaults` 后 `OnSpawn`，见第 1 节）。
- 晶体生长、钩的 `Slow` 在多人下的实际表现（钩的位置拉回在客户端和服务器各算一次）。
