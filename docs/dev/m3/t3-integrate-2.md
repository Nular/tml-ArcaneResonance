# M3 T3 第二段：合并 T2-D、T2-E、T2-C、T2-G

> 条目 it_21498f7a。基线 main `290b35f`。不推送，没进游戏。

## 1. 编译到底有没有真编

`tools\build_locked.ps1` 跑的是 `dotnet build --no-incremental`。核实：用 `-v:d` 看输出，`--no-incremental` 会先删掉 `bin\Debug\net8.0\ArcaneResonance.dll` 和 `obj` 里的所有产物，再跑 `CoreCompile`（Csc），所以每次都是完整重编，不是增量。2–4 秒是因为 Roslyn 编译服务器（VBCSCompiler）常驻，预热过的编译很快；脚本最后一行打的"编译结束：退出码 0"之前，`dotnet build` 自己的"0 个警告 0 个错误"也在输出里。我每次合并后都从脚本输出里取 `error CS`、`warning CS`、"个警告"、"个错误"四项，没有一项出现 CS 错误。

脚本的两个已知局限：峰值内存是 `dotnet`、`MSBuild`、`VBCSCompiler` 工作集的合计，会随常驻编译服务器越积越大（本段从 1.0 GB 涨到 2.2 GB，之后回落）；它不加 `-warnaserror`，警告只看数量。

## 2. 合并

| 顺序 | 分支 | 头 | 合并提交 | 合并后完整编译 |
|---|---|---|---|---|
| 1 | `m3/t2-d` 草药与二元论 | `7b3ca57` | `7806888` | 0 错误 0 警告（3.1 s） |
| 2 | `m3/t2-e` 晶体与注魔 | `af41d79` | `a16aee7` | 0 错误 0 警告（3.6 s） |
| 3 | `m3/t2-c` 不谐 | `7f740ce` | `fe84007` | 0 错误 0 警告（3.1 s） |
| 4 | `m3/t2-g` 字形 | `d655ba5` | `18ec986` | 0 错误 0 警告（2.6 s） |

四次都没有冲突。需集成提交 `185a79b`。补完后最终编译 0 错误 0 警告，打包时间戳 20:39:25 是本次编译所打，`check_mods_folder.ps1` 通过。t2c、t2d、t2e、t2g 四个 worktree 已移除，分支保留。

## 3. 补齐的"需集成"

### T2-D

| 项 | 做法 |
|---|---|
| 骸骨药剂换骨头 | `WitheringRite.cs` 的祭品改成 `枯荣花 ×3、叶绿锭 ×5、骸骨药剂 ×1`；`WitheringDebug.cs` 的全套改发 1 瓶骸骨药剂；图录 `arcana.plantera` 的"祭品"一行（中英）同步 |
| 主 hjson | 光之律、影之腐两条笔记，7 个研究名（`A_M3d_Note_LightLaw`、`A_M3d_Note_ShadowDecay`、`B_M3h_Light`、`B_M3h_Redvein`、`B_M3h_Elixir`、`A_M3d_GeoFuseLight`、`A_M3d_GeoFuseSpirit`），中英 |
| 图录 | `research.n_dawndusk` 加 `See("research.n_lightlaw")`（加在 `CodexData.M3Arcana.Withering.cs`，因为 `M3D()` 先于它运行，那时这页还没登记）；关键词别名：圣辉兰、光之律、影之腐、秘药 |
| 坩埚配方（4 种祭品药剂） | **没加。** 这四种药剂已经有"空瓶处配"的工坊配方；坩埚里再加"魔素点数直接出药"会绕开设计要的草药培育。D 自己也说没核过和旧配方的冲突、数量没平衡。如果之后想要，直接在 `CrucibleRecipes.All` 末尾追加即可 |
| 净心草（T5-b） | 用 `ItemID.PurificationPowder`，建议 ×20，写在第 6 节"留给 T5" |
| T2-E 的两个地利融晶研究 id | 已由 T2-D 登记，T2-E 报告里使用的是自己的 `B.M3x.*` id，没有重复登记 |

### T2-E

| 项 | 做法 |
|---|---|
| 坩埚表加 `EnchantedMercury.Brew` | `CrucibleRecipes.All` 最后一项；`CrucibleRecipe.Describe` 遇到第二魔素需求为 0 时只写第一项（原来会显示"雾 3 + 水 0"） |
| 主 hjson | 注魔、淬晶两条笔记，5 个研究名，5 条仪式名与成功语，中英。**`T2-E` 的文字和键没有改一个字** |
| 书芯列 · 共鸣、汲池 | `SpellCaster.CoreCut`：同魔素字形的减耗改读 `BookCore.ManaCut(core, 同魔素?, 池旁?)`（无特性的晶体仍是 −10%，共鸣 −15% 取代，汲池池旁再 −5%），仍夹在 35% 上限里；`池旁` 只在特性为汲池时才去查 `ManaPoolSystem.Serving` |
| 书芯列 · 固灵 | `SpellCaster.CastGroup` 的 `Dissonance.Pollute` 乘 `BookCore.DissonanceMult`（至少 1） |
| 书芯列 · 回环 | `CastGroup`：满段（阶段 ≥ 3）、非回放时按 `BookCore.FreeCastChance` 掷一次，中了本发耗魔 0 |
| 书芯列 · 明辉 | `GlyphChargeProj`：每刻蓄力计数加 `1 / StageTimeMult`，每段所需时间 −10%。**没有做伤害补偿**（见"风险"） |
| 书芯列 · 厚重 | 没接：代码里没有"蓄力减速"这件事，没有载体（T2-E 已指出）。`BookCore.ChargeSlow` 留着 |
| 阵核列 · 固灵 | `RiteDiagram.Evaluate`：不稳定度再过 `CoreTraits.InstabilityAfter` |
| 阵核列 · 回环 | `RiteCore.Finish` 失败分支：退还比例读 `CoreTraits.FailRefundFraction(Core)` |
| 阵核列 · 共鸣 | `SigilSystem.TryApply` 和 `TryApplyArea` 的克制时长乘 `CoreTraits.CounterDurationMult` |
| 阵核列 · 汲池 | 没接（T2-E 自己的结论：要服务器代付，涉及池消息，建议放 M4） |
| 图录 | `inlay.runes` 的 `See` 加 `alchemy.runecast` |
| T2-F 的临时符文片配方 | **删了。** `RuneResearch.cs`（笔记"符文铸造"、解锁 id、6 条秘银砧配方）整个删除，主 hjson 里对应的研究名和笔记块、`inlay.runes` 的解锁条件和"来路"文字（中英）都改回"铸符"。符文片现在只能从铸符仪式拿（调试器"镶嵌全套"和"注魔：全套"也能发） |
| 融晶成品预览 | 没做（T2-E 建议加在 `ShowPreview`；不影响功能） |

### T2-C

| 项 | 做法 |
|---|---|
| `PurifyRite.Complete` | 清不谐的格循环和波纹读 `DiscordLand.PurifyRadius(Radius)`（世纪花后 80）；`QueueRestore` 那一行没改（它内部已经乘了）；`PurifyFx` 的接收端半径上限 `60*16` → `80*16` |
| 调试器"事件：不谐潮"（我在 T0 写的，只翻状态） | 删了，用 T2-C 自己的 7 个动作（全套、开始、满进度、结束、状态、扩散、切世纪花） |
| 图录主文件 | `world.discord_land` 的"标准档眼下和温和一样"改成"肉后标准档会向邻格扩散"，设置说明改成"关、温和或标准"；`rite.purify` 页的"40 格"补"世纪花后 80 格"（中英） |
| 没改的 | `world.dissonance` 页"走调的潮怪死时 −10"那句（可选）没加 |

### T2-G

| 项 | 做法 |
|---|---|
| 研究文字 | 报告写"可选"，没复制进主 hjson（默认值取自本组 hjson，能用） |
| 图录三页的 `See` | 在 `CodexData.M3G.cs` 里，没挪 |
| 对外契约 | `SpellBalance.SealSlotsFor`、`GlyphBook.HasSeal/SealsOf/SetSeal`、`GlyphId` 28–31、39–48，T2-E 的书芯特性没有要"印位 +1"的，没用 |
| tML 改写 hjson | 没进游戏，没法看；打包进游戏后要看一次差异 |

## 4. 语言文件键集合比对（中英）

用 `%TEMP%\t0\keycmp.ps1`，21 对：

- **20 对一致**：`Codex.hjson`（810/810）、`Codex.M3A`（26）、`M3B`（19）、`M3C`（19）、`M3D`（40）、`M3E`（35）、`M3F`（21）、`M3G`（21）、`M3ArcanaWithering`（20）、`M3A`（26）、`M3B`（11）、`M3C`（15）、`M3D`（21）、`M3E`（32）、`M3F`（76）、`M3G`（49）、`M3ArcanaWithering`（14）、`Traits`（24）、`F1`、`Keybinds`。
- **1 对不一致，与 T3 第一段相同**：主 `Mods.ArcaneResonance.hjson` 中 941 / 英 1000，英文多 59 个键，全是 tML 自动写进英文主文件的键（城镇 NPC 心情、物品提示、配置选项提示等）。第一段时是 914/973，差同样是 59；这一段两边各加了 27 条，没有扩大差异。中文没有多出的键。

## 5. 选配方矩阵（含 T2-E 新仪式）

`tools/rite_matrix` 现在有 6 组：领域形、镜像形、净化基座（净化与林地祭坛）、七曜台（T2-E 加的，8 条仪式：重装订·锡阶、开孔·壹、开孔·贰、融晶、地利融晶·光、地利融晶·灵、淬晶、铸符）、两个专项。结果：

- 必测五条全部符合期望（和 T0 一样）。
- 七曜台：8 行 × 10 个阵核全部选中打算做的那一条。工件先窄，所以重装订、开孔、注魔互不抢。
- 腐晶阵核＋雾晶工件，带融晶和地利融晶·灵两套祭品：在地牢选地利融晶·灵，在灵气 500 的普通地选融晶（地牢条件不满足时落到另一条）。
- 净化基座两套祭品都带：阵核含"生"（火·生、生、生·虚）选林地祭坛，其余选净化。

## 6. 缺图清单（m3r3 共 80 张）

方法同第一段：逐张比像素哈希和尺寸（`artcmp.ps1`），再人工核对清单里改了名的几张。

**已接入：80 张里 60 张。** 52 张是 Content 里同名且与美术版逐字节相同；另外 7 张在 Content 里叫别的名字，也与美术版相同（蚀心苔三张 = GloommossSeeds/Gloommoss/GloommossTile、DeepPoolUpgradeItem = Mana/DeepPoolUpgrade、OffKeyOne_Head = OffKeyOne_Head_Boss、PlanteraSigil = WitheringSigil、WitherBloomDebuff = WitheringDebuff）；GlyphRunes_M3.png 的 14 帧并进了 GlyphRunes.png（656×16，41 帧，id 48 对应第 41 帧）。尺寸与清单一致。

**第二波四组的图：全部接上了，没有占位图。** T2-D 的 15 张（圣辉兰、赤脉藤、晨星花各 3、5 种药剂）、T2-E 的 7 张（6 种残片、光晶灵晶晶簇帧）、T2-C 的 9 张、T2-G 的 4 张都是美术版。

**还没有接的 20 张（对应代码还没写，T4/T5 的秘仪）**：

| 类别 | 张数 | 文件 |
|---|---|---|
| 秘印物品 | 6 | DestroyerSigil、SkeletronPrimeSigil、QueenSlimeSigil、DomainSigil、TwinsSigil、EclipseSigil |
| 镇印图标 | 3 | PirateWard、DefenseWard、TideWard |
| 克制减益图标 | 9 | RustRainDebuff、GearLockDebuff、ShardChimeDebuff、DomainDebuff、PrismBeamDebuff、FalseSunDebuff、SeaFogDebuff、CrystalGuardDebuff、HarmonyDebuff |
| 弹幕 | 2 | TwinsPrismProj（20×22）、FalseSunProj（42×42） |
| **合计** | **20** | 另外 2 张（PlanteraSigil、WitherBloomDebuff）已接入 |

（60 + 20 = 80。）

**美术清单以外、还在用占位或没接的：**

| 项 | 状态 |
|---|---|
| 淬晶剂 6 个（T2-E） | 用特性标记图（`Content/UI/TraitMarks/T1..T6.png`）做物品图，不是专门的物品图。需要美术出 6 张 |
| 阶 4 晶簇帧（`docs/art/m3/Tier4/CrystalClusterTile_Tier4Frame.png`） | 没接：晶簇方块只长到阶 3，阶 4 只从淬晶仪式来、以物品形式存在，用不到这个帧。要是以后允许放置阶 4 晶体才要接 |
| 阶 4 晶体物品图 `ArcaneCrystal_Tier4.png` | 已接（`Content/Alchemy/`） |
| 林地图鉴图标 `GroveBiome_Icon.png`（30×30）、`GroveBiome_Background.png`（115×65） | 可选，缺了 tML 用默认图标 |
| 林地叶块、调律塔物品 | 美术聊天已返修（`290b35f`），本段不动；林地墙接缝仍要游戏里看 |

## 7. 号段占用表（合并后）

| 号 | 用途 | 现状 |
|---|---|---|
| 0–191 | 核心 / 研究 / 炼金 / 仪式（M1、M2、M3 R1–R3，不变）；秘银坩埚 90、91 | 已用 |
| 192–195 | 工具包 K1–K4 | 未用（留着） |
| 196 `TuningMsg.SlotSet`、197 `SlotTake`、198 `DeepUpgrade` | T2-A：塔和池的晶体槽、深池升级 | 已用；199 留空 |
| 200 `GroveMsg.GrowFx` | T2-B：林地转化特效 | 已用；201 留空 |
| 202 `TideMsg.State`、203 `RiftFx` | T2-C：不谐潮状态、裂隙特效 | 已用；204–205 留空 |
| 206–207 | T2-E | **一个都没用**（全走现成的工件槽消息和 `TileEntitySharing`） |
| 208 `InlayMsg.WorldRequest` | T2-F：镶嵌世界类效果 | 已用；209 留空 |
| 210–211 | T2-G | **一个都没用**（印位随书的 NetSend/NetReceive 走） |
| 212 `ArcanaMsg.Event`、213 `ArcanaMsg.Request` | 秘仪共用，第一字节 `RiteKind`、第二字节子类型 | 已注册；T1 已用子类型，T4/T5 继续往里登记 |
| 214–254 | M4 / M5 | 预留 |

`RiteKind` 已用：M1 0–2、净化 8、天气 16–22、镇渊钉 32、M2 秘仪 40–47、装订与开孔 64–72；T2-E 73–77（融晶、地利融晶光/灵、淬晶、铸符）已注册配方；T1 枯荣轮转 80；T2-B 林地祭坛 96。81–89（T4/T5 秘仪）还没有配方。

## 8. 合并后的手测路径入口（调试器，单人，`DebugTools` 开）

右键切模式，左键执行。模式顺序按 `ArcaneDebugger.RegisterAction` 的登记顺序（同一份代码两端一致），下面按组列名字：

| 组 | 入口（调试器模式名） | 走什么 |
|---|---|---|
| 通用（T0） | M3 进度：任一机械 Boss／三机械 Boss／世纪之花之后；召唤：史莱姆皇后／双子魔眼／毁灭者／机械骷髅王／世纪之花；事件：海盗入侵／日食／旧日军团；晶体：主魔素／第二魔素／阶 +1／在脚下种一颗 | 设世界进度、召 Boss、开事件、种指定魔素与阶的晶体 |
| T1 枯荣轮转 | 枯荣：全套；枯荣：只给研究点 | 两亲本→枯荣花→生·虚晶→地下丛林布阵（祭品现在是 1 瓶骸骨药剂）→召世纪之花→秘印克制 |
| T2-D 二元论 | 二元论：全套；二元论：只给研究点 | 光之律、影之腐笔记，圣辉兰、赤脉藤、晨星花，5 种药剂 |
| T2-A 灵气经营 | 调律：全套；调律：立即跑一步；调律：节点存读档自检 | 塔、塔光线、矿石再生、调谐池（耗魔 −10% 现在接进施法）、深池 |
| T2-B 林地 | 林地：全套；快进 60 秒；召唤生物；状态 | 祭坛、扩张、林地方块和生物 |
| T2-F 镶嵌 | 镶嵌全套（T2-F） | 效果 G/U 系列、符文片 |
| T2-E 注魔 | 注魔：全套；脚下灵气 800；晶体：在脚下种晶种／催熟／搭试验台 | 融晶、地利融晶、淬晶（特性）、铸符；现在淬出的特性在书芯、阵核上有效果（见第 3 节） |
| T2-C 不谐 | 不谐潮：全套／开始／满进度／结束／状态；不谐地：标准档扩散／切世纪花已击败 | 不谐潮事件、跨格扩散、高阶净化（世纪花后 80 格） |
| T2-G 字形 | 字形全套（T2-G） | 印位与四印、射线／环绕／召唤／相位、六个新效 |

跨组的几条值得先走的链：
1. 淬晶：`注魔：全套` → 在七曜台淬出带"共鸣"的阶 4 晶体放进书芯，对同魔素字形看耗魔是否 −15%；"回环"看满段是否偶尔免耗。
2. 净化：`不谐潮：不谐地：切世纪花已击败` 后做一次净化，圈和波纹是否到 80 格。
3. 枯荣轮转：祭品要 1 瓶骸骨药剂（`二元论：全套` 会发，或在空瓶旁配）。
4. 池旁耗魔：`调律：全套`，把调谐池调到与某字形同魔素，站在池旁看耗魔 −10%。

## 9. 留给后面的

- **T5-b（调律长鸣）**：祭品"净心草"用 `ItemID.PurificationPowder`（建议 ×20）；读 `DiscordTideState.Active`、裂隙类型 `ModContent.NPCType<DiscordRift>()`、四种怪（`DiscordGhost/Bat/Golem/Shard`）用 `CounterKit.SummonBlock(riftType, buff, childType, 0.4f)` 各登记一条；"第一次潮后塔指出乱·虚晶"读 `DiscordTideSystem.EverStarted`；祭品"走调碎片"是 `OffKeyShard`；镇印要施到裂隙上，`TryApplyCounter` 能不能点到它要 T5-b 自己核。
- **T4/T5**：每个秘仪把配方加进 `tools/rite_matrix` 再跑一遍；骨头/药剂的祭品照 T2-D 已有物品。
- **汲池的阵核列**、**厚重**：见第 3 节，M4。
- **T6 评审要看的**：明辉没有伤害补偿——缩短蓄力时间会让蓄力主导的施法 DPS 上升，设计写"DPS 中性"，要么 T6 判断可以接受，要么把阶段伤害按 0.9 缩回去；`BookCore.StageTimeMult` 文档里说的"按倒数放大"与"中性"互相矛盾，需要作者确认。

## 10. 没核的

- 全部没有进游戏：特性调用点、净化半径、坩埚汞液配方、`TextPrefix` 文本、各组图录文本、调试器入口都只编译过。
- 汞液配方 `雾 3 + 水 0`：坩埚的匹配用 `contents[AspectB] >= 0`，恒真；一个装了雾 ≥ 3 的锅（含别的东西）会匹配它，因为它排在数组最后，其它配方优先。
- `SpellCaster.CoreCut` 在 `ManaCost` 里每次都读 `Main.LocalPlayer`；服务器上不会走到（已加 `!Main.dedServ` 保护），但在客户端预览别人的书（如果有）会用本地玩家的池。
