# M3 第三轮 T2-B：奥术林地报告

> 条目 it_cfd8ab6a，分支 `m3/t2-b`，基线 main `17bc868`，worktree `..\ArcaneResonance-wt\t2b\ArcaneResonance`。依据 `docs/dev/m3/round3-plan.md` 2.1、2.4（T2-B 行）、4.2，`t0-base.md`，`t1-slice.md`。
> 编译一律走 `tools\build_locked.ps1`：0 错误 0 警告，已打进公共 Mods 目录（**这是分支版，请勿用它进游戏，等集成者在 main 重新打包**）。未进游戏、未推送、未合并。**所有行为结论都是读反编译代码和读代码得来的，没有实机验证**，见第 7 节。

## 0. 这一组做了什么

| 项 | 内容 | 文件 |
|---|---|---|
| 林地祭坛（仪式） | `RiteKind.GroveAltar`(96) 小仪式：净化基座每边 ≥ 1、粉笔 ≥ 4、阵核含生（不限阶，用掉）、祭品 10 橡实 + 10 草种子 + 3 太阳花 + 5 坠落之星、30 秒；成的是一件“林地祭坛”物品 | `Content/World/Grove/GroveRite.cs` |
| 祭坛（方块 + 实体） | 2×2 方块，放下即生长；`GroveAltarTE` 存半径；拆掉即停；悬停显示“林地：N / M 格” | `GroveAltar.cs` |
| 4 种方块 | 林地草（←草地、腐化草、猩红草）、林地石（←石块、黑檀石、猩红石）、林地叶块（←泥土）、林地墙（←天然墙）。神圣的草和珍珠石只在服务器设置 `PurifyHallow` 开着时转 | `GroveTiles.cs` |
| 生长与还原 | 每 15 刻一批、每批 ≤ 8 格；圈满了才扩 1 格，至多 `ArcaneGroveRadius`（20～80）；净化阵做成时自动还原 40 格 | `GroveWorld.cs` |
| 灵气 | 每个灵气格第一次出现林地方块时 `AuraSystem.AddBase(+200)`，记在世界键 `c.grove` v1，灵气格重播种时补回 | `GroveWorld.cs` |
| 抗蔓延 | 原版转化钩子：见第 1 节 | `GroveWorld.cs` |
| 群系 | `GroveBiome`（视野内林地方块 ≥ 50，音乐用原版森林：白天 `OverworldDay`、夜里 `Night`） | `GroveFx.cs` |
| 2 种生物 | 林地灵兔（原版兔子 AI、不伤人）、林地灵光（自写 AI，绕最近祭坛飘，不伤人、打不到） | `GroveCreatures.cs` |
| 特效 | 转化时的叶绿火花（服务器发 `GroveMsg.GrowFx = 200` 给 150 格内的玩家）、祭坛旁慢升的光点、祭坛的叶光 | `GroveFx.cs`、`GroveAltar.cs` |
| 研究 | 二级笔记“林地之种”（`C.M3g.Note.Grove`）：先做二级笔记“净化”、肉山倒下、书斋、灵气 400；解锁 `C.M3g.RiteGrove` | `GroveRite.cs` |
| `GroveQuery.InGrove` | 提供者模式（Common 不引用 Content）：是林地方块或林地墙，或在某座在长的祭坛已到半径内 | `Common/World/GroveQuery.cs`、`GroveWorld.cs` |
| 调试器 | 4 个动作：全套、快进 60 秒、召唤生物、状态 | `GroveDebug.cs` |
| 图录 | 3 页，见第 5 节 | `CodexData.M3B.cs`、两份 `Codex.M3B.hjson` |
| 文本 | `…M3B.hjson` 中英各 11 键，`…Codex.M3B.hjson` 中英各 19 键，两对键集一致（已用 hjson 库解析比对） | `Localization/` |
| 美术 | 8 张按清单复制，没改原图：尺寸与清单全部相符（草/石/叶 288×270，墙 468×180，祭坛物品 28×30、方块 36×36，兔 32×136，灵光 24×120） | `Content/World/Grove/*.png` |

## 1. 反编译依据（tML 1.4.4.9 `tModLoader.dll`，ilspycmd 8.2，`DOTNET_ROLL_FORWARD=Major`）

问题：原版腐化 / 猩红 / 神圣的蔓延，有没有可拦的钩子？

| 事实 | 位置 | 结论 |
|---|---|---|
| 硬模式蔓延的主路：`WorldGen.hardUpdateWorld` 里腐化 / 猩红 / 神圣方块调 `SpreadInfectionToNearbyTile(i, j, 1 / 4 / 2)`，它挑附近一格后调 `WorldGen.Convert(x, y, conversionType, 0, tiles: true, walls: false)` | `WorldGen` 行 64473–64481、81617 | 进入 `Convert` |
| `WorldGen.Convert` 对每格先问 `TileLoader.Convert(k, l, conversionType)`，返回 false 就不做瓦片转化；墙同理问 `WallLoader.Convert` | `WorldGen` 行 50143–50145 | 可拦 |
| `TileLoader.Convert`：对该瓦片类型已登记的每个委托调用，**任何一个返回 false 就整体返回 false**（“自定义转化已完成，原版不要再跑”） | `TileLoader` 行 944–960 | 登记一个“在林地圈里返回 false”的委托就能拦 |
| 登记口：`TileLoader.RegisterConversion(tileType, conversionType, ConvertTile)`、`WallLoader.RegisterConversion(...)`；数组 `tileConversionDelegates` 在 `TileLoader.ResizeArrays` 里建，`ModContent.Load` 的顺序是 `ResizeArrays` → `SetupContent` → `ModSystem.PostSetupContent`，所以 `PostSetupContent` 里登记可行（文档也建议在 `ModBiomeConversion.PostSetupContent` 里登记） | `TileLoader` 行 273、342、793；`ModContent` 行 503–521 | 我在 `GroveWorld.PostSetupContent` 里给每个原版瓦片类型和墙类型，对转化类型 1（腐化）、2（神圣）、4（猩红）各登记一个委托，委托只回答 `!GroveAltarTE.Covers(i, j)` |
| 同一入口还有：肉山后的腐化 / 神圣条带 `GERunner`（行 70578–70579）、环境改造枪（弹幕 AI 31，文档写明走 `WorldGen.Convert`）、`ChlorophyteDefense` 的净化 | `WorldGen` | 都会被同一个委托挡下 |
| **拦不到的一条**：草的蔓延 `UpdateWorld_GrassGrowth` / `UpdateWorld_OvergroundTile` 直接 `SpreadGrass(...)`，它改 `Main.tile[i, j].type` 而不走 `TileLoader.Convert` | `WorldGen` 行 68603–68730、69371 | 没有钩子。只会发生在“裸露的原版泥土（类型 0）”上；祭坛圈里的泥土本来就会被换成林地叶块，所以窗口很小。记 shortcut |
| 转化类型 0（还原）不登记，所以环境改造枪的净化溶液在林地里照常用 | — | 环境改造枪的腐化 / 神圣溶液在林地圈里也被挡（没法区分蔓延和枪），记 shortcut |
| 林地方块是 mod 方块，不在任何原版 `TileID.Sets.Conversion` / `Infectable` 表里，`TileLoader.Convert` 对它没有登记也没有后备 | `TileLoader.InitializeConversionFallbacks` | 林地方块自己不会被转化，不用另拦 |

其余核对：`ModBiome` 的 `Music`（默认 0）和 `Priority`（`BiomeLow`）；`ModBiomeBestiaryInfoElement` 用 `RequestIfExists` 取图标，缺图不抛错；`NPCAIStyleID.Passive = 7`（兔子用它）；原版自然墙 id 表（`WallID` 里的 `…Unsafe`、`Conversion.Stone / Dirt / Grass` 集合）。

## 2. 调试器“全套”手测路径（单人档，`DebugTools` 开）

调试器模式按右键 +1 循环，本组 4 个在**最后 4 个**（名字以“林地：”开头）。

1. “林地：全套”：设肉后；给 3 阶生晶、净化基座 4、阵心、粉笔 10、4 样祭品、2 座现成祭坛；单人时自动完成“林地之种”和“净化”笔记与 `RiteGrove`。（想走笔记：用“研究点”不另给，去书斋做；单人解锁已够。）
2. **走仪式**：在地面放阵心，左右各 1 座净化基座、粉笔 4 枚，生晶放进阵心，右键开始，30 秒；拿到“林地祭坛”。（仪式开不了时，开始前聊天栏会写原因：没生晶 = 没阵核，核不含生 / 条件不对 = 不对的条件。）
3. **直接试生长**：把现成的祭坛立在草地与石头交界处（2×2，下面要有实地）。悬停祭坛，光标旁显示“林地：6 / 80 格”。
4. “林地：快进 60 秒”：祭坛每刻转一批、一批 48 格，半径先到 20，叶绿火花出现，地面变色；“林地：状态”报告各祭坛半径、被抬高的灵气格数、待还原项。
5. 灵气：握粉笔 / 占卜叉看灵气格，转到的格数值 +200（上限 1000）；“林地：状态”里的“灵气格已抬高”会增加。
6. 群系：站进去，视野里林地方块 ≥ 50，音乐变成原版森林曲；“林地：召唤生物”放一只灵兔、两只灵光，灵光绕祭坛飘。
7. 抗腐化：在圈边外放一块黑檀石等腐化方块，用环境改造枪的腐化溶液喷向圈内的普通石头，不会转；喷圈外的转。
8. 拆祭坛：已转方块留着，不再扩张，悬停消失。再做一次净化仪式（净化基座），40 格内林地方块逐行转回泥土、石块，墙转回泥土墙 / 洞穴墙。
9. 关掉服务器设置“允许改造世界”：仪式开不了阵；已有祭坛不再长。

## 3. 联机：谁算数、谁同步

- **世界与方块**：服务器（单人时本机）算数。祭坛实体的 `Update`、转化、半径、灵气抬高、还原任务、净化阵检测都只在服务器 / 单人运行（客户端不跑实体更新，`GroveWorld.Step` 里另有 `netMode` 判断）。
- **同步**：方块变化走 `NetMessage.SendTileSquare`（每批一次，合并外包一圈）；祭坛半径走原版 `TileEntitySharing`（`NetSend` 一个字节）；叶绿火花走 `GroveMsg.GrowFx`（号 200，服务器→150 格内的客户端，最多 12 个点，发多少写多少）。号 201 没用。
- **客户端只读**：悬停行、`GroveQuery.InGrove`（读 TE 与瓦片）、群系（读瓦片计数）、特效。灵兔、灵光是 NPC，由服务器生成、原版同步；灵光的位置公式只用自己的刻计数和槽号，所以各端看起来一致。
- **世界存档**：键 `c.grove` v1，只存被抬高的灵气格索引（`int[]`）；祭坛半径存在 TE 的 `data` 键（v1）。**还原任务不存**（shortcut）。
- **中途进服**：祭坛实体随原版 TE 同步带来半径；已转方块是瓦片，随世界数据来；火花是一次性的，不补。**未实测。**

## 4. 需集成（共用文件，本组没改）

| 项 | 内容 |
|---|---|
| 主 hjson 中文 | `Localization/zh-Hans/Mods.ArcaneResonance.hjson` 加：`Research.Notes.Grove.Name` 林地之种；`.Body` 地被要求一直绿，便肯一直绿。把生放在水与土之间，再给它一个立足处。；`.Gate` 打败肉山；`Research.Names.C_M3g_Note_Grove` 笔记：林地之种；`Research.Names.C_M3g_RiteGrove` 仪式：奥术林地；`Ritual.Recipes.Grove.Name` 林地祭坛；`.Success` 仪式成了。一座边缘泛绿的小祭坛落在你手里。英文默认值已在代码里注册（`GroveResearch.SetStaticDefaults`、`GroveRite.OnModLoad`），进游戏后 tML 会把键写进主 hjson |
| 图录连线 | 本组在 `CodexData.M3B` 里用 `CodexRegistry.Get(…)?.See(…)` 给 `rite.purify`、`research.n_purity`、`world.discord_land` 各加了一条到新页的 See（那三页在共用文件里）。集成者可以挪进 `CodexData.Rites.cs`、`Research.cs`、`World.cs` 的原 `See(...)` |
| 图录关键词 | `CodexIndex.AliasesZh`：`["research.n_grove"] = { "林地之种" }`（标题带冒号，不能直接当关键词）；可选 `["world.grove"] = { "林地" }`、`["rite.grove"] = { "林地祭坛" }`（标题本身已是关键词，别名只为补短名） |
| 仪式基座 | `RitePartKind` 没有林地值，`RiteDiagram.cs` 是集成者的，所以林地仪式**复用净化基座**（`RitePartKind.PurifyCore`）。选配方时靠祭品（先）和阵核（后：本仪式要含生，净化不要阵核）分开；两套祭品都带着、阵心又是空的，会选先注册的那条。想要独立基座：`RitePartKind` 末尾加 `GrovePedestal`，再把本仪式的 `Part`、`PedestalTile`、`PedestalItem` 换掉（三行） |
| 失衡污染 | `RiteCoreTE.Finish`：除净化外，每个做成的仪式给本格 +40 不谐（`CompleteDissonance`）。林地仪式也会，是否豁免由集成者定（建议豁免：它是净化类） |
| 净化阵还原 | 目前靠 `GroveWorld.WatchPurification` 每秒看 `PurifyWorld.Points` 有没有新阵，自动 `QueueRevert`（半径取 `PurifyRite.Radius`）。更干净的做法：`PurifyRite.Complete` 里加一行 `GroveWorld.QueueRevert(mid, Radius);`，然后删掉监视函数 |
| 草药土壤 | `HerbTileBase.Soil`（T2-D）和 `ManaBloom` 的 `AnchorValidTiles`（T2-A）里没有林地草 / 林地叶块，所以林地里种不了药草和产能花。**建议**两处加 `GroveGrassTile`、`GroveLeafTile`（本组不碰这些文件） |
| T2-C | 不谐地的白名单只有原版瓦片，林地方块不会被它转；但圈里的原版瓦片（神圣之外未转的那些）可能被不谐转化，T2-C 读 `GroveQuery.InGrove` 判断即可（本组不碰） |
| 缺图 | `GroveBiome_Icon.png`（30×30）、`GroveBiome_Background.png`（115×65）是图鉴用，可选，缺了 tML 用默认图标 |

## 5. 新页清单（图录）

| 页 id | 分类 | 挂的东西 | 解锁条件 | 由哪页的 `See` 引出 |
|---|---|---|---|---|
| `rite.grove` 林地祭坛 | rite | `GroveAltarItem`、`GroveAltarTile` | 研究 `C.M3g.RiteGrove` | `rite.purify`（同基座）、`research.n_purity`（经 `research.n_grove`）、`research.n_grove`；它自己引向 `world.grove`、`research.n_grove`、`rite.purify`、`alchemy.crystal_aspects` |
| `world.grove` 奥术林地 | world | 林地草 / 石 / 叶块、`GroveHare`、`GroveWisp`（P 键可跳） | `RiteGrove` 研究，或拿到过祭坛 | `rite.grove`、`world.discord_land` |
| `research.n_grove` 二级笔记：林地之种 | research | — | 完成“净化”笔记 + 肉后 | `research.n_purity`、`rite.grove` |

三页全部在 `world` / `rite` / `research` 里有已开放的前页引向它们（`rite.purify` 的解锁是 `RitePurify` 研究，`research.n_purity` 是书斋笔记；两者都在本仪式的前置链上），所以不是孤儿页。林地方块的墙没有物品也没有页上的物品挂载（墙不在 `.Tile` 的 P 键范围）。

## 6. shortcut 清单

- 蔓延：`SpreadGrass` 直写瓦片，没有钩子；圈内裸露的原版泥土可能被相邻的腐化草 / 猩红草直接爬上（第 1 节）。圈内泥土会被转成林地叶块，窗口很小。要彻底堵：在祭坛的转化批里顺手清理圈内的原版腐化草。
- 环境改造枪的腐化 / 神圣溶液在林地圈内也被挡（和蔓延同一个入口，分不开）。
- 圈的“生长半径”以 `GroveAltarTE.Radius` 为准；`InGrove` 对“祭坛已拆但方块还在”的地，只认方块本身和墙，不认半径。
- 同时生长的祭坛上限 8（实体 id 最小的 8 座）。
- 还原任务不存档（退出游戏即丢，再做一次净化阵即可）；还原后的墙只回到泥土墙或洞穴墙（按深度），不是原来的那一种；灵气抬高不撤销。
- 林地叶块“来自泥土”是我的选择（计划只写了 4 种方块）；叶块图是纯绿，旁边的林地草是“泥土身”图，接缝处颜色不连（见 4.1）。
- 墙的转化只认自然（非房屋）墙的一张固定表（泥土墙、洞穴墙、草墙、腐化 / 猩红自然墙）；`Main.wallHouse` 为真的一律不动，所以放置的石墙不转。
- 灵兔的朝向按原版“图朝左”的惯例，没核对原图。
- 生物生成权重是估的（灵兔 0.5；灵光白天 0.12、夜里 0.3），没有实测。

### 4.1 美术问题（交美术）

- 林地叶块：看着有点像鱼鳞（用户已指出）。进代码后它是**整块纯绿**，和“泥土身”的林地草、带泥边的林地石放在一起，色块接缝是硬边；我没有改原图。
- 林地墙：13×5 标准墙表尺寸对；接缝没验证（要进游戏看）。
- 灵兔、灵光的帧高按“帧 + 2 px 间隔”取（34、30），和清单一致；灵光是 24 宽，碰撞盒 18×18。

## 7. 没核的

- 全部没进游戏：生长速度、转化规则、群系音乐、委托是否真的拦住了条带和蔓延、灵光 / 灵兔的外观与 AI、悬停不闪（240 Hz）、联机路径都只做了代码对照。
- 悬停：祭坛的 `MouseOver` 调了 `HoverLine.Remember()`；林地方块本身没有交互，没有悬停行。祭坛的叶光在 `PostDraw` 里只读 `Main.GlobalTimeWrappedHourly` 做呼吸，不推进状态；光点生成在 `PostUpdateEverything`（刻）里，所以 60 / 240 Hz 速度一样。
- hjson：两对文件的键集一致，已解析；`Codex` 的 Brief 都 ≤ 24 字（中）/ ≤ 60 字符（英）；tML 对带点前缀（`M3B.Tiles`）的键解析和 T1 一样是读文档推的，没有实际加载。
- 选配方：没跑 `tools/rite_matrix`。林地仪式和净化仪式同基座，靠祭品、阵核分开，推理见第 4 节“仪式基座”；T4/T5 跑矩阵时应把林地也列进去。
- 性能：每批最多 8 格、全世界每刻最多一批；`GroveAltarTE.Covers` 在蔓延委托里被每次转化调用，遍历 ≤ 8 座祭坛，没有实测大世界耗时。
