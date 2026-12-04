# M3 第三轮 T2-D：草药与二元论报告

> 条目 it_e46526cb，分支 `m3/t2-d`，基线 main `3f04f94`，worktree `..\ArcaneResonance-wt\t2d\ArcaneResonance`。依据 `docs/dev/m3/round3-plan.md` 2.1、2.4，`docs/dev/m3/t3-integrate.md` 第 5 节，`docs/dev/worktree-rules.md`。
> 编译一律走 `tools\build_locked.ps1`：最后一次（2026-12-04 约 20:12 开始）0 错误 0 警告，耗时 3.1 秒；`tools\check_mods_folder.ps1` 通过。未进游戏、未推送、未合并。**所有行为结论都是读代码和读反编译得来的，没有实机验证**。
> 注意：我的编译把分支版 `Mods\ArcaneResonance.tmod` 打进了公共 Mods 目录；请勿用它进游戏，等集成者在 main 重新打包。

## 1. 做了什么

| 项 | 内容 | 文件 |
|---|---|---|
| 圣辉兰 `Haloorchid`（物种 11） | 神圣草上野生（地面和地下，随机更新 1/4000，同其他亲本）；火 1 律 2；白天长速 ×1.5；成熟发光；只认神圣草（花盆、花箱照常） | `Content/Alchemy/BiomeHerbs.cs`、`Garden.cs` |
| 赤脉藤 `Redvein`（物种 12） | 猩红草和猩红丛林草上野生；虚 2 生 1；夜里 ×1.25，血月 ×2；只认猩红草。额外：与藤心杂交也得枯荣花（见第 9 节"默认选择"） | 同上 |
| 晨星花 `Dawnstar`（物种 13） | 只能杂交：圣辉兰 × 风铃草；火 2 律 2；日出后、日落前各 2 小时长速 ×2；成熟发光 | 同上 |
| 净心草 | **没有新做，复用 M2 的净化物**，见第 3 节 | — |
| 4 种祭品药剂 | 锈药、雾气药剂、护卫药剂、骸骨药剂；不能喝；在放好的空瓶处配（同 B2 药剂：瓶装水、研究"酿造"开的 `B2ResearchIds.Potions`） | `Content/Potions2/M3Potions.cs` |
| 秘药 | 喝下 8 分钟；药剂区取最高，H2（三个机械 Boss 倒下）起 +8%，之前回落 +5%；配方要 `DualismResearch.Elixir`（第二张笔记开）和 `Condition.DownedMechBossAll` | 同上 |
| 二元论笔记 ×2 | "光之律""影之腐"，接在 T1 的"晨昏二分"后：晨昏二分 → 光之律 → 影之腐；无自己的世界门槛 | `Content/Research/Dualism/DualismResearch.cs` |
| 研究 id | `A.M3d.Note.LightLaw`、`A.M3d.Note.ShadowDecay`、`B.M3h.Light`、`B.M3h.Redvein`、`B.M3h.Elixir`、`A.M3d.GeoFuseLight`、`A.M3d.GeoFuseSpirit`（后两个只登记，等 T2-E 的两条地利融晶用） | 同上 |
| 调试器 | `二元论：全套`、`二元论：只给研究点`（`ArcaneDebugger.RegisterAction`） | `Content/Research/Dualism/LightShadowDebug.cs` |
| 图录 | 6 页，见第 6 节 | `Content/Codex/CodexData.M3D.cs`、`Localization/*_M3D.hjson`、`*Codex.M3D.hjson` |
| 美术 | 14 张从 `docs/art/m3r3/Herbs/` 按 manifest 的目标路径复制：草药 9 张进 `Content/Alchemy/Garden/`，药剂 5 张进 `Content/Potions2/`，尺寸与清单一致、与美术版逐字节相同 | — |

`HerbTileBase.cs`、`Herbs.cs` 没改（T3 加的林地草、林地叶块锚点那一行原样保留）。

### 新草药的数值表

| 草药 | 魔素 | 生长偏好 | 野生土 | 种植土（花盆、花箱都认） | 光 |
|---|---|---|---|---|---|
| 圣辉兰 | 火 1 律 2 | 白天 ×1.5 | 神圣草 | 神圣草 | 成熟 (0.35, 0.30, 0.15) |
| 赤脉藤 | 虚 2 生 1 | 夜 ×1.25；血月 ×2 | 猩红草、猩红丛林草 | 同左 | 无 |
| 晨星花 | 火 2 律 2 | 日出后和日落前各 2 小时（`Main.time` < 7200 或 > 46800）×2 | 无（只杂交） | 神圣草、草、土、泥、丛林草、黏土块 | 成熟 (0.40, 0.34, 0.18) |

杂交（`HerbSpecies.Cross`）：圣辉兰 × 风铃草 → 晨星花；藤心 × 赤脉藤 → 枯荣花（T1 的 藤心 × 蚀心苔 不变）。

## 2. 反编译依据

tML 1.4.4.9 `tModLoader.dll`（`C:\NGame\steam\steamapps\common\tModLoader`），ilspycmd 8.2（要设 `DOTNET_ROLL_FORWARD=Major`，本机没有 .NET 6 运行时），`Terraria.WorldGen` 反编译到 `%TEMP%\t2d_decomp`：

| 事实 | 位置（反编译文件行号） | 对本组的意义 |
|---|---|---|
| 地面方块的随机更新 `UpdateWorld_OvergroundTile` 第一句就是 `TileLoader.RandomUpdate(i, j, type)`；地下 `UpdateWorld_UndergroundTile` 也一样 | 66394–66396、67602–67604 | `WildHerbGlobalTile.RandomUpdate` 对神圣草、猩红草在地面和地下都会被调用，所以野生规则不用改，`WildDepth = j => true` 就是"任何深度" |
| 神圣草 `TileID.HallowedGrass`、猩红草 `CrimsonGrass`、猩红丛林草 `CrimsonJungleGrass` 都有（编译通过）；地下草地生长 `UpdateWorld_GrassGrowth` 的 switch 里有 23、199、661、662、60，**没有 109** | 68603–68660 | 猩红丛林草（662）是肉后新出现的土，所以赤脉藤的野生土和种植土都带上它；神圣草地下没有原版植物生长，圣辉兰不会和原版植物抢位置 |
| 邪恶草（23、199、661、662）在地下每次更新会以 1/2 的概率在上面一格放原版植物（24 / 201），条件是那一格没有方块 | 68603 起、`PlaceTile(i, minJ, num3)` | 赤脉藤的野生生成（1/4000）会和原版猩红植物抢同一格上方空位（`minJ` 我按名字当作上一格，没有逐行核）；我们的检查是"上方没方块"，所以不会覆盖原版植物，结果是赤脉藤略少于面板概率，不是 bug |
| 世纪花球茎条件 `Main.hardMode && NPC.downedMechBossAny` | `WorldGen` 同文件 | 二元论笔记接在 T1 的笔记后面，沿用这一条，不再加自己的门槛 |
| `Condition.DownedMechBossAll` 存在（tML `Condition`） | 编译通过 | 秘药配方的 H2 门槛 |

## 3. 净心草：复用，不新做

先查了 M2：没有名叫净心草或同类的"净化草药"。M2 的净化物是**原版净化粉**（`ItemID.PurificationPowder`）：`PurifyRite.cs` 的净化仪式祭品是 净化粉 ×20、太阳花 ×3、瓶装水 ×3，净化基座的配方也要它。不谐潮是净化的同一条线（清除不谐），所以**不谐潮镇印的"净心草 ×3"直接用净化粉**，我没有新做一种草药。

- 建议 T5-b 把祭品写成 `(ItemID.PurificationPowder, 20)`（与净化仪式同量）；数量由 T5-b 定。
- 净化粉是树妖出售的原版商品，肉后也买得到，所以不卡进度。
- 如果指挥认为一定要一种有名字的草药：代价是 `BiomeHerbs.cs` 加一行、`Garden.cs` 加一个物种号、3 张美术（清单里没有这 3 张）、一页图录。我没有做，因为计划写明"有就复用"，而 M3 美术清单也没有它的图。

## 4. 药剂与秘药

| 药剂 | 配方（放好的空瓶处，瓶装水＋） | 用在 | 说明 |
|---|---|---|---|
| 锈药 | 铁锭或铅锭 2、苔铃 1、雨百合 1 | 毁灭者 锈蚀雨（T4-a） | 土草加水草加铁，对应"铁遇水与土会锈" |
| 雾气药剂 | 风铃草 2、雨百合 1 | 海盗 海雾帷（T5-b） | 水加风 = 雾 |
| 护卫药剂 | 苔铃 2、律药剂 1 | 旧日军团 守晶叠阵（T5-b） | 土加律 |
| 骸骨药剂 | 骨头 10、蚀心苔 1 | 世纪花 枯荣轮转（T1，T3 换掉骨头） | 蚀心苔腐化或猩红之地才有 |
| 秘药 | 晨星花 1、赤脉藤 1、护心药剂 1 | 喝：8 分钟 | 要研究 `B.M3h.Elixir`（第二张二元论笔记）和三个机械 Boss |

四种祭品药剂都要研究"酿造"开的 `B2ResearchIds.Potions`（与 B2 的明眸、律药剂同级，`M2Unlocks` 里挂在 `NoteBrewing` 上）。配方材料我按主题选，没有设计依据，没有平衡过。

秘药的 8%：`ArcaneZones.PotionCap` 一直是 8%（T0 表里所有阶段都是 8%），所以"H2 起"靠两道门：配方要三个机械 Boss，Buff 里也读 `ArcaneZones.Stage() >= 4`，不足回落 +5%（护心的值）。药剂区取最高、不叠，和护心同时喝只算 8%。

**坩埚配方：写进"需集成"。** `CrucibleRecipes.All` 是只读数组，没有登记口（T0 没做）。

## 5. 二元论笔记与棋盘验证

| 笔记 | 基础花费 | 锚点（q,r） | 禁用格 | 前置 | 开的东西 |
|---|---|---|---|---|---|
| 光之律 | 火 4 律 3 风 2 | 火 (-3,1)、律 (3,-2)、风 (0,3) | (0,0)(1,0)(-1,1) | 晨昏二分 | 圣辉兰与晨星花（`B.M3h.Light`）、光晶地利融晶（`A.M3d.GeoFuseLight`） |
| 影之腐 | 生 4 虚 4 土 2 | 生 (-3,0)、虚 (3,0)、风 (0,3) | (0,-1)(0,0)(1,-1) | 光之律 | 赤脉藤（`B.M3h.Redvein`）、秘药（`B.M3h.Elixir`）、灵晶地利融晶（`A.M3d.GeoFuseSpirit`） |

为什么晨昏二分 → 光之律 → 影之腐连成一条链：计划写"3 张笔记解锁光暗杂交全部、秘药"，秘药要光暗两边的草药，挂在最后一张上就等于两张都做完。

棋盘可解性：我用一个离线 Python 脚本照 `HexBoard.Related`（相同或直接树父母）做搜索，三张笔记（含 T1 的）都能连通，各需 7 个放置格：

| 笔记 | 一个解 |
|---|---|
| 晨昏二分（对照 T1） | 土、生、水×3、风、虚（和 T1 写的"5 土 2 风"不同形，但可解） |
| 光之律 | 火 ×6，律 ×1，风 ×0（火一路铺过去，(0,2) 放律，接风锚点）|
| 影之腐 | 土 ×3，生 ×1，水 ×2，虚 ×1 |

（脚本只在临时目录，没提交。`ResearchData.RegisterNote` 自带的 `ValidateNote` 在游戏加载时再查"锚点没有被禁用格切断"。）

## 6. 新页清单（图录）

文案在 `Localization/*_Mods.ArcaneResonance.Codex.M3D.hjson`（中英键集一致，各 40 键，用 `hjson` 逐键比过）。键前缀 `TextPrefix("M3D")`。

| 页 id | 分类 | 挂的物品、方块 | 解锁条件 | 由哪页的 `See` 引出 |
|---|---|---|---|---|
| `herbs.light` 圣辉兰与晨星花 | herbs | 圣辉兰、晨星花及种子，两种方块 | `B.M3h.Light`（光之律） | `herbs.biome`（旧页，M3D 里补）、`research.n_lightlaw`、`herbs.redvein` |
| `herbs.redvein` 赤脉藤 | herbs | 赤脉藤、种子、方块 | `B.M3h.Redvein`（影之腐） | `herbs.biome`、`herbs.light`、`research.n_shadowdecay` |
| `research.n_lightlaw` 笔记：光之律 | research | — | 研究桌＋任一机械 Boss（同 T1 页） | `research.notes`（旧页，M3D 里补）、`herbs.light` |
| `research.n_shadowdecay` 笔记：影之腐 | research | — | 研究桌＋光之律已完成 | `research.n_lightlaw`、`herbs.redvein` |
| `alchemy.m3_draughts` 四份祭品药剂 | alchemy | 四种药剂 | `B2ResearchIds.Potions` | `alchemy.potions`（旧页，M3D 里补）、`herbs.light` |
| `alchemy.elixir` 秘药 | alchemy | 秘药 | `B.M3h.Elixir`（影之腐） | `aspects.zones`（旧页，M3D 里补）、`alchemy.m3_draughts`、`research.n_shadowdecay`、`herbs.redvein` |

`research.n_dawndusk`（T1 的页）要加一条 `.See("research.n_lightlaw")` 才算完整引出：T1 页在 `CodexData.M3ArcanaWithering` 里、注册在 M3D 之后，我从 M3D 里 `CodexRegistry.Get` 取不到，列在"需集成"。

## 7. 谁算数、谁同步

- 草药生长、授粉、野生生成：服务器或单人算（`RandomUpdate` 只在服务器跑）；植物数据（性状、授粉）是已有的 `HerbGardenSystem`，服务器权威，靠已有的 `AlchemyMsg.PlantData` 同步。没有新网络号。
- 药剂：合成在本地客户端检查条件，喝下去的 Buff 由原版同步。秘药 +8% 在喝的玩家自己的客户端，`ArcaneZones.AddPotion` 每刻计入，伤害在客户端结算（弹幕客户端权威）。`ArcaneZones.Stage()` 读的是世界旗标，原版同步，所以两端一致。
- 研究：在玩家自己的客户端；笔记表和解锁登记在两端同一份代码里，笔记网络号＝登记顺序（DualismResearch.OnModLoad 里 T1 笔记之后连登记两张，所以号稳定）。

## 8. 手测路径（单人档，`DebugTools` 开，调试器模式按右键循环到最后几个）

1. 调试器切到"二元论：只给研究点"，左键：给火/土/风/生/虚/律各 25 研究点，设肉后加三个机械 Boss。去研究桌依次做：晨昏二分 → 光之律 → 影之腐（每张 7 个放置格，棋盘见第 5 节）。做完，图录出现两张笔记页，光之律的页提到圣辉兰。
2. 切到"二元论：全套"，左键：给种子（圣辉兰、风铃草、赤脉藤、藤心各 3）、草药、花盆、空瓶、工作台、瓶装水、铁锭、骨头等配药材料，每种药各一瓶，并解锁三张笔记和药剂配方。
3. 杂交：花盆里并排种圣辉兰和风铃草（或种在神圣草上），等两株都开花、授粉（悬停显示"已授粉"），采收，得晨星花种子。赤脉藤同理（和藤心）出枯荣花。
4. 野生：神圣之地的草地上（地面或地下）、猩红草上等一阵子，会长出野生的圣辉兰、赤脉藤；晨星花不会野生。
5. 配药：放好空瓶站在旁边，开合成：锈药、雾气药剂、护卫药剂、骸骨药剂、秘药各一条；秘药要晨星花、赤脉藤、护心药剂，缺任一样、没做影之腐、没打完三个机械 Boss 都不出现。
6. 喝秘药：Buff"秘药"出现，悬停和图录写 8%；同时喝护心药剂，伤害只按 8% 算。
7. 悬停：新方块悬停不闪（沿用 `HerbTileBase` 已调 `HoverLine.Remember()` 的两个悬停钩子）。

## 9. 需集成

| 项 | 内容 |
|---|---|
| **主 hjson 中文**（`zh-Hans/Mods.ArcaneResonance.hjson`；英文默认值已在 `DualismResearch.SetStaticDefaults` 注册，进游戏后 tML 会写进英文主文件） | `Research.Notes.LightLaw.Name` 光之律；`.Body` 光是守了规矩的火。把火交给律，晨花便开。`Research.Notes.ShadowDecay.Name` 影之腐；`.Body` 腐是有了空洞的生。顺着空洞往下，暗便有了门。`Research.Names.A_M3d_Note_LightLaw` 笔记：光之律；`…A_M3d_Note_ShadowDecay` 笔记：影之腐；`…B_M3h_Light` 圣辉兰与晨星花；`…B_M3h_Redvein` 赤脉藤；`…B_M3h_Elixir` 秘药；`…A_M3d_GeoFuseLight` 地利融晶：光；`…A_M3d_GeoFuseSpirit` 地利融晶：灵 |
| **T3：骸骨药剂换骨头** | `Content/Ritual/Arcana/Withering/WitheringRite.cs:93` 的 `Offerings`：`(ItemID.Bone, 30)` 改成 `(ModContent.ItemType<Potions2.BoneDraught>(), 1)`。同时改：`WitheringDebug.cs` 的全套里"骨头 30"换成 1 瓶骸骨药剂；`Localization/*_Mods.ArcaneResonance.Codex.M3ArcanaWithering.hjson` 里 `arcana.plantera` 的 How"祭品：3 株枯荣花、5 块叶绿锭、30 块骨头"（中英）改成"…、1 瓶骸骨药剂" |
| **坩埚配方** | 没有登记口。建议在 `CrucibleRecipes.All` **末尾追加**（顺序即网络号，只追加）：锈药 土 4＋水 4；雾气药剂 水 4＋风 4；护卫药剂 土 4＋律 4；骸骨药剂 生 3＋虚 4（`Find` 取数组里第一条匹配的，追加在末尾所以旧配方优先；一份内容同时满足新旧两条时旧的先出，我没有逐条核过冲突，数量也没平衡过，由集成者核）。各条的 `Result` 用 `ModContent.ItemType<RustTonic>()` 等。图录 `alchemy.m3_draughts` 的"配方"一段现在只写空瓶配法，加了坩埚后要补 |
| **图录引出** | `research.n_dawndusk`（`CodexData.M3Arcana.Withering.cs`）加 `.See("research.n_lightlaw")`；关键词别名（`CodexIndex.AliasesZh`）可加：`herbs.light` "圣辉兰"（标题带"与"，不能直接当关键词）、`research.n_lightlaw` "光之律"、`research.n_shadowdecay` "影之腐"、`alchemy.elixir` "秘药" |
| **T5-b（不谐潮）** | 祭品里的"净心草"用 `ItemID.PurificationPowder`（见第 3 节，建议 ×20，与净化仪式同量），不是新物品 |
| **T2-E（地利融晶）** | 光晶地利融晶的研究门槛用 `DualismResearch.GeoFuseLight`（`A.M3d.GeoFuseLight`），灵晶用 `DualismResearch.GeoFuseSpirit`。这两个 id 已由本组登记并挂在光之律、影之腐上；T2-E 不要再 `RegisterM2` 同名 id（重复登记会抛异常），自己的 id 另取 |
| **秘药的 8% 来源** | 无需改 `ArcaneZones`（`PotionCap` 一直是 8%）。若 T6 觉得"H2 前 5%"的回落多余，可删 `ArcaneElixirBuff` 里的 `EarlyBonus` |
| **扫描线索** | 圣辉兰、赤脉藤的草药没登记"扫描得魔素"的物品点（`AspectSystem.SetItemAspects` 已经给了草药魔素，扫描走原有逻辑）；三种药剂没有魔素（不能进坩埚当材料，设计上它们是祭品） |

默认选择（我定的，要改很容易）：
1. 赤脉藤和藤心也能杂交出枯荣花：`Garden.cs` 里 `Cross` 一条（删它就回到"只有蚀心苔这条路"）。理由：T1 让蚀心苔在腐化草和猩红草上都能野生，所以猩红世界本来就能走蚀心苔这条路；这一条让赤脉藤有用处，而不是只有魔素。
2. 二元论笔记接成一条链，无世界门槛。
3. 光之律的棋盘解法偏单调（一路火）；要更有谜题味，把锚点挪到不在一条直线上或加禁用格即可。

## 10. shortcut 清单

- 药剂配方是"空瓶配"，不是坩埚：`CrucibleRecipes.All` 没有登记口，坩埚版留给集成者（第 9 节）。药剂的材料没平衡过。
- 秘药 Buff 没有专用图标（美术清单没有），借用护心药剂的图标；要换图时改 `ArcaneElixirBuff.Texture`。
- 秘药在 H2 之前只给 5%：靠 Buff 里读 `ArcaneZones.Stage()`，不是配方门槛的重复检查；`Stage()` 读世界旗标。
- 野生生成沿用 `WildHerbGlobalTile` 的 1/4000 与 6 格间距，没有为神圣之地或猩红之地单独调密度；神圣草被净化成普通草后，圣辉兰会因为土不对而掉成种子（和其它草药一样）。
- 研究 id `A.M3d.GeoFuseLight/Spirit` 现在没有人读，要等 T2-E。
- 晨星花的"晨星时段"用前 2 小时和后 2 小时（`Main.time`），没有按月相、没有按世界时间做别的变化。
- 三种药剂没有 `SetItemAspects`（祭品，不当材料）。
- `tools/codex_check.py` 不读 `TextPrefix` 的组文件，没有用它验；我另外用 `hjson` 逐键比了 `M3D` 与 `Codex.M3D` 的中英键集。

## 11. 没核的

- 全部没有进游戏：草药生长、授粉、杂交出的物种号、野生生成、笔记棋盘、配方出现与否、Buff 数值、图录三态都只做了代码对照。
- tML 对带点号前缀 `M3D.Items` 的本地化键解析：沿用 T1 的 `M3ArcanaWithering.Items` 做法，读文档推的，没实际加载过。
- `ArcaneZones.Stage()` 在 `ModBuff.Update` 里每刻调用一次：没有量过成本，函数本身是几个布尔读取。
- 联机路径没有两端实测。
- 其余三个同时进行的 T2 组（T2-C、T2-E、T2-G）尚未合并，我没有读它们的分支，所以 id 冲突只按计划里的前缀表保证。