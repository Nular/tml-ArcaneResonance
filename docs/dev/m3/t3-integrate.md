# M3 T3 第一段：合并 T2-A、T2-B、T2-F

> 条目 it_1cccf204。基线 main `17bc868`。不推送，没进游戏。编译一律走 `tools\build_locked.ps1`。

## 1. 合并

| 顺序 | 分支 | 头 | 合并提交 | 合并后编译 |
|---|---|---|---|---|
| 1 | `m3/t2-a` 灵气经营 | `0c4fbbd` | `b4372c0` | 0 错误 0 警告 |
| 2 | `m3/t2-b` 奥术林地 | `d3e7350` | `9d041fe` | 0 错误 0 警告 |
| 3 | `m3/t2-f` 镶嵌效果 | `bdea947` | `a548776` | 0 错误 0 警告 |

三次合并都没有冲突。三份语言文件、图录文件都是各组自己的文件，没有碰撞。最后一次打包后 `Mods\ArcaneResonance.tmod` 的时间戳是本次集成者打的包（19:53:00，编译结束时间 19:53:01 的同一次）；`tools\check_mods_folder.ps1` 通过。三个 worktree（t2a、t2b、t2f）已移除，分支保留。

## 2. 补齐的"需集成"

| 来源 | 项 | 做法 |
|---|---|---|
| T2-A | **R7 调谐池 −10% 耗魔接进施法** | `SpellCaster.CoreCut`：先算书芯的减耗，再把各句字形的魔素收进一个 `Span<int>`，取 `max(书芯, ManaPoolTuning.LocalCutOf(...))`，再 `ClampManaCut`（35% 上限）；没有书芯时不再提前返回。两者取大不叠加（设计 5.3.3）。只本地玩家有值 |
| T2-A | 主 hjson 三个研究名 | 调律塔、调谐池、深池，中英都补了 |
| T2-B | 主 hjson 林地笔记、研究名、配方名 | `Research.Notes.Grove.*`、`C_M3g_Note_Grove`、`C_M3g_RiteGrove`、`Ritual.Recipes.Grove.*`，中英 |
| T2-B | 图录别名 | `CodexIndex.AliasesZh["research.n_grove"] = "林地之种"`（标题带冒号，不能直接当关键词） |
| T2-B | 林地祭坛与净化抢配方？ | **不抢。** 两者共用净化基座。矩阵（`tools/rite_matrix`，见第 4 节）：只带一套祭品，选到那一套对应的配方（两个方向都对）；两套祭品都带：阵核含"生"选林地祭坛，其余（含无阵核）选净化。没有任何一格选到玩家没带祭品的配方 |
| T2-B | 失衡污染 | `RiteCoreTE.Finish`：林地祭坛和净化一样不再给本格 +40 不谐（T2-B 建议豁免） |
| T2-B | 林地草、林地叶块能种草药和产能花 | `HerbTileBase` 的锚点和 `ManaBloom` 的锚点各加 `GroveGrassTile`、`GroveLeafTile`。T2-D 改 `HerbTileBase` 时要保留这一行 |
| T2-F | **符文片的获取** | 新文件 `Content/Inlay/Runes/RuneResearch.cs`：研究笔记"符文铸造"（`B.M3i.Note.Runes`，困难模式起，棋盘用已验证过的"晶体"笔记的形状）、解锁 id `B.M3i.Runes`（`RegisterNote` + `RegisterUnlock`）、6 条秘银砧（奥利哈刚砧同 tile）配方，每条一种魂或 Boss 材料，需要这个解锁。**这是临时来路**（见下） |
| T2-F | 图录连线 | `inlay.runes` 的解锁条件加上"符文铸造"研究（原来只有持有符文片）；"来路"一行中英都改成写现在的合成方式；其余 `See` 本来就从 `alchemy.inlay`、`alchemy.crystal_use` 引到 `inlay.effects`，没动 |
| T1 | 8 张占位图换成美术版 | 见第 5 节 |

符文片临时配方（秘银砧，条件：研究"符文铸造"）：

| 符文片 | 材料 |
|---|---|
| R1 晶泪 | 水晶碎块 ×10、粉凝胶 ×10 |
| R2 双瞳 | 视域之魂 ×8、晶状体 ×4 |
| R3 锈蚀 | 力量之魂 ×8、电线 ×20 |
| R4 卡榫 | 恐惧之魂 ×8、齿轮 ×6 |
| R5 荆刺 | 叶绿锭 ×12、丛林孢子 ×10 |
| R6 古砖 | 神庙砖 ×30、叶绿锭 ×5 |

材料是我按各 Boss 的主题选的，没有设计依据，也没有平衡过。设计里的来路是 T2-E 的铸符（Boss 残片 + 阵核 + 药剂，C6）；T2-E 做好后这 6 条配方应当删掉，或改成要残片。`CodexData.M3F` 与 hjson 的"来路"文案同时要改。

没做、留给后面的：
- T2-A 的 `TuningTowers.EffectiveTendency`、`TryNearest` 进晶体生长：T2-E 的 `ReadMainAspect` 第 ③⑤ 步（T2-A 报告已写，T1 的 `TryWithering` 位置要保留）。
- 塔周围进不谐保护范围：T2-C 第一步，读 `TuningTowers.All`；林地内不转化：T2-C 读 `GroveQuery.InGrove`。
- "调律塔 20 格内"：T5-b 用 `TuningTowers.TryNearest(阵心, 20, out _)`，已是真实实现。
- 净化阵完成时让 `GroveWorld` 还原圈：现在靠监视函数每秒看一次，能用，没改。
- 三处旧页 `See`（`world.ley`、`world.node`、`alchemy.mana_pool`、`rite.purify`、`research.n_purity`、`world.discord_land`、`alchemy.inlay`、`alchemy.crystal_use`）在各组的 `CodexData.M3x` 里用 `CodexRegistry.Get(...)?.See(...)` 补，没有挪进共用文件（效果相同，挪动只是整洁，不做）。
- 图录"晶体页加一句"之类的主文件文案：T1 已补。

## 3. 语言文件键集合比对（中英）

用 `%TEMP%\t0\keycmp.ps1`（逐文件读 hjson 的键路径，含 `'''` 多行块）比对 13 对文件：

| 文件对 | 中 / 英键数 | 结果 |
|---|---|---|
| `Mods.ArcaneResonance.hjson`（主） | 914 / 973 | **不一致，但是 T3 之前就这样**：英文比中文多 59 个键，全部是 tML 自动写进英文主文件的键（物品提示、调试器提示等，如 `Items.WindbellSeeds.Tooltip`、`Items.ArcaneDebugger.Modes.PageTest`）。我对 `17bc868` 的主文件跑过同样的比对，差异键完全相同（59 个）。本轮新增的键中英各加了 20 条，没有扩大差异 |
| `Codex.hjson` | 810 / 810 | 一致 |
| `Codex.M3A` / `Codex.M3B` / `Codex.M3F` / `Codex.M3ArcanaWithering` | 26/26、19/19、21/21、20/20 | 一致 |
| `M3A` / `M3B` / `M3F` / `M3ArcanaWithering` | 26/26、11/11、76/76、14/14 | 一致 |
| `Traits` / `F1` / `Keybinds` | 24/24、4/4、1/1 | 一致 |

那 59 个键要不要补中文，需要决定（中文玩家会看到英文回落）：建议单列一个小任务，不放在 T3。

## 4. 选配方矩阵：净化基座

`tools/rite_matrix` 新加了第三组（净化基座：净化、林地祭坛）。每行是"带着这条配方自己的祭品"，列是阵核：

| 打算做 | 土·水 | 火·生 | 生 | 水·风 | 乱·虚 | 生·虚 | 火·律 | 风·土 | 风 T1 | 无 |
|---|---|---|---|---|---|---|---|---|---|---|
| Purify | Purify | Purify | Purify | Purify | Purify | Purify | Purify | Purify | Purify | Purify |
| GroveAltar | GroveAltar | GroveAltar | GroveAltar | GroveAltar | GroveAltar | GroveAltar | GroveAltar | GroveAltar | GroveAltar | GroveAltar |

（旧顺序在 Purify 行的"火·生""生""生·虚"三格会选成林地祭坛，新顺序纠正了。）两套祭品都带着时：含"生"的阵核（火·生、生、生·虚）选林地祭坛，其余全选净化。

## 5. 缺图清单

方法：脚本把 `docs/art/m3r3/` 的 80 张逐张和 `Content/` 里同名（或清单里写的目标名）的图比对，比对像素哈希和尺寸（`%TEMP%\t0\artcmp.ps1`）。

**T2-A、T2-B、T2-F 的图：全部已是美术版，尺寸与清单一致。**

| 组 | 文件 | 状态 |
|---|---|---|
| T2-A | `World/Tuning/TuningTowerItem.png`（32×48）、`TuningTowerTile.png`（36×288，4 帧）、`TuningBeam.png`（32×10）、`Mana/DeepPoolTile.png`（54×36）、`Mana/DeepPoolUpgrade.png`（32×16，清单里叫 DeepPoolUpgradeItem） | 与美术版逐字节相同 |
| T2-B | `World/Grove/` 的 GroveStone/Leaf/GrassTile（288×270）、GroveWall（468×180）、GroveAltarItem（28×30）、GroveAltarTile（36×36）、GroveHare（32×136）、GroveWisp（24×120） | 逐字节相同 |
| T2-F | `Inlay/Effects/` 的 MarkDebuff、MoltenPoolDebuff、ThunderLureDebuff、SoulFireDebuff（32×32）、MoltenPoolGround（64×16） | 逐字节相同。符文片 6 张（20×16）来自 `docs/art/m3/Runes/`，不在 m3r3 清单里 |
| T1 | 蚀心苔（代码名 Gloommoss）种子、草药、方块；枯荣花（Witherbloom）种子、草药、方块；`WitheringSigil.png`（清单：PlanteraSigil）；`WitheringDebuff.png`（清单：WitherBloomDebuff） | **原来是占位图（共 8 张），本次已换成美术版**（尺寸本来就一致：20×20、24×26、54×18、30×30、32×32） |

**还没有进 Content 的美术（对应的代码还没写，等各组合并）**，共 54 张（m3r3 共 80 张，已接入 26 张：T2-A 5、T2-B 8、T2-F 5、T1 8）。按组：

| 组 | 张数 | 文件 |
|---|---|---|
| T2-C 不谐 | 9 | DiscordGhost、DiscordGolem、DiscordBat、DiscordShard、OffKeyOne、OffKeyOne_Head、DiscordRift、OffKeyShard、DiscordTideIcon（清单 9 项，OffKeyOne_Head 的目标名是 `OffKeyOne_Head_Boss.png`） |
| T2-D 草药 | 14 | 圣辉兰、赤脉藤、晨星花各 3 张（种子、草药、方块），锈药、雾气药剂、护卫药剂、骸骨药剂、秘药 |
| T2-E 晶体 | 7 | 6 种 Boss 残片、`CrystalClusterTile_LightSpirit.png`（36×18，已上色，代码不要再染色）；另有 `docs/art/m3/Tier4/` 两张阶 4 图和 `Traits` 图标（图标已在 T0 接入） |
| T2-G 字形 | 4 | `GlyphRunes_M3.png`（224×16，14 帧要并进 `GlyphRunes.png` 对应 id 的格）、GlyphRayStrip、GlyphOrbitRune、GlyphFamiliar |
| 秘仪（T4/T5） | 20 | 秘印 6 张（毁灭者、机械骷髅王、史莱姆皇后、领域、双子、日食），镇印图标 3 张，克制减益图标 9 张（枯荣轮转的已接入，其余 9 张），双子棱镜弹幕、伪日轮弹幕 |

（以上数字是按清单项逐项数的，不含 T1 已接入的两张秘仪图。如果后面合并时发现数字对不上，以 `docs/art/m3r3/manifest.md` 为准。）

### 三处美术的看法

我看了 Content 里的实际图（不是游戏里）：

| 项 | 看法 |
|---|---|
| 林地叶块（像鱼鳞） | **要返修。** 整张表里每个 16×16 帧都是同一个小方块图案横竖整齐地重复，平铺后就是鱼鳞纹，叶子的朝向没有变化，也没有大叶片的轮廓。建议改成 3–4 片大叶交叠、方向有变化的图案，边缘帧保持连续。优先级中（它是林地的主体方块，面积大） |
| 调律塔物品（偏矮） | **小修，可后做。** 物品图 32×48，画面里是一只球顶在石座上的酒杯形，占不满高度，看起来比方块（2×4 格，32×64 画面）矮胖。建议把塔身拉高 6–8 像素，球和石座比例不变，让物品图和放下去的塔更像一个东西。不影响功能 |
| 林地墙接缝 | **建议在游戏里放一片再定。** 从图上看，墙的斜藤纹在帧边缘被直接切断，没有跨帧延续，放成大片时多半能看到网格接缝；内部（四周都有墙）的那几帧最明显。如果游戏里确实有接缝，要返修：让藤纹在左右、上下边缘对齐（可以用同一条藤跨边缘重复） |

## 6. 号段占用表（合并后）

| 号 | 用途 | 现状 |
|---|---|---|
| 0–191 | 核心 / 研究 / 炼金 / 仪式（M1、M2、M3 R1–R3 旧号，不变）；秘银坩埚 90、91 | 已用 |
| 192–195 | 工具包 K1–K4 | 未用（留着） |
| 196 `TuningMsg.SlotSet` | 客户端 → 服务器：给池或塔放入晶体 | T2-A，已用 |
| 197 `TuningMsg.SlotTake` | 客户端 → 服务器：取回最后一颗 | T2-A，已用 |
| 198 `TuningMsg.DeepUpgrade` | 客户端 → 服务器：池升级成深池 | T2-A，已用 |
| 199 | T2-A | 留空 |
| 200 `GroveMsg.GrowFx` | 服务器 → 附近客户端：祭坛刚转化的格，叶片特效 | T2-B，已用 |
| 201 | T2-B | 留空 |
| 202–205 | T2-C 不谐潮 | 未用 |
| 206–207 | T2-E 注魔 | 未用 |
| 208 `InlayMsg.WorldRequest` | 客户端 → 服务器：镶嵌的世界类效果（U3 盛放、U7 吞谐） | T2-F，已用 |
| 209 | T2-F | 留空 |
| 210–211 | T2-G 字形 | 未用 |
| 212 `ArcanaMsg.Event` | 服务器 → 客户端：秘仪事件（kind u8 + 子类型 u8 + 载荷） | T0，已注册；T1 的子类型见 `WitheringRite` |
| 213 `ArcanaMsg.Request` | 客户端 → 服务器：秘仪请求 | T0，已注册 |
| 214–254 | M4 / M5 | 预留 |

`RiteKind`：T0 的表不变；合并后林地祭坛 96 已有配方（T2-B），枯荣轮转 80 已有配方（T1）。研究 id 前缀：T0 的表不变；本次新增使用 `B.M3i.Note.Runes`、`B.M3i.Runes`。
