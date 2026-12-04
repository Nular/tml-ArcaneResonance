# M3 第三轮 T2-A：灵气经营报告（调律塔、塔网、调谐池、深池）

> 条目 it_10e4bfa1，分支 `m3/t2-a`，基线 main `17bc868`，worktree `..\ArcaneResonance-wt\t2a\ArcaneResonance`。依据 `docs/dev/m3/round3-plan.md` 2.1、2.4（T2-A 行）、4.2、6，`t0-base.md`，`t1-slice.md`，`docs/design/m3-systems.md`（R5、R7、R8、5.5）。
> 编译一律走 `tools\build_locked.ps1`，最后一次 0 错误 0 警告。未进游戏、未推送、未合并。**所有行为结论来自读反编译代码和读代码，没有实机验证**，见第 8 节。
> 注意：我的编译把分支版 `Mods\ArcaneResonance.tmod` 打进了公共 Mods 目录，请勿用它进游戏，等集成者在 main 重新打包。

## 0. 验收

| # | 条目 | 结论 |
|---|---|---|
| 1 | 编译 0 错 0 警告，提交 `m3/t2-a`（前缀 `M3-T2A：`） | 通过（提交号见最后一行的 work_report） |
| 2 | 节点与格倾向可以是复合魔素（S15），**复合倾向的节点存读档后不变** | 代码做完：存档写魔素**名**，读档按名找，不再钳成基础魔素；旧档（只有基础名）照读。自检做成调试器动作（第 3 节），读回逐字段比对。**自检没在游戏里跑过**（见第 8 节） |
| 3 | 调律塔（2×4 方块＋TE）、塔间光线、光线下灵气上升、矿石再生 | 代码做完（第 2 节），没有实机走过 |
| 4 | H3 起塔可放一颗晶体，把半径 3 个灵气格的倾向换成晶体魔素 | 做成**覆盖层**（`TuningTowers.TendencyAt`），不改写格子的倾向；拆塔或取晶体立刻还原 |
| 5 | 调谐池 R7、R8、深池、池存档 v2 | 池的槽、R8 产出 ×1.2、深池、v2 存读档做完。**R7 的耗魔 −10% 只做到接口**，接进施法要改 `SpellCaster`（T2-G 的文件），见第 5 节 |
| 6 | 本分支的调试器"全套"能走完手测路径 | 通过（路径第 3 节）；没有实机走过 |
| 7 | 新方块悬停行在 240 Hz 不闪；计时按刻 | 塔和池（含深池）的 `MouseOver` 调了 `HoverLine.Remember()`；塔脉动动画只在游戏刻推进（`FrameClock.UiTick`）；特效的粒子和亮度在 `PostUpdateEverything` 里算，`Draw` 只读。**未实测** |
| 8 | 每样新东西有图录页并写明由哪页 `See` 引出 | 4 页，第 6 节 |

## 1. 反编译依据（tML 1.4.4.9 `tModLoader.dll`，ilspycmd 8.2，`DOTNET_ROLL_FORWARD=Major`）

| 事实 | 位置 | 对本组的意义 |
|---|---|---|
| `WorldGen.UpdateWorld_Inner` 里先 `TileEntity.UpdateStart()`，再对 `ByID.Values` 逐个 `Update()`，再 `UpdateEnd()`；`UpdateWorld` 只在 `netMode != 1` 时调（`ModSystem.PostUpdateWorld` 同在其中） | `WorldGen` 行 66225–66260 | 塔的计时、矿石再生、灵气抬升只在服务器和单人跑；`Update()` 里不能增删 TE |
| `ModTileEntity.Generic_HookPostPlaceMyPlayer` 是 `PlacementHook(…, -1, 0, processedCoordinates: true)`；`Place(i, j)` 把 TE 放在传入坐标；`Kill(i, j)` 按 `ByPosition[(i,j)]` 找 | `ModTileEntity` 行 40、115、133 | 塔和池的 TE 都在**左上角**；`KillMultiTile` 传左上角坐标；换成深池的方块类型后 TE 仍在原位 |
| `ModTileEntity.IsTileValidForEntity` 是抽象方法，每个 TE 自己判 | `ModTileEntity` 行 294 | 池的 TE 同时认 `ManaPoolTile` 和 `DeepPoolTile` |
| `ModTile` 没有 `CanPlace(i, j)` 虚方法；有 `AnimationFrameHeight`、`AnimateTile(ref frame, ref frameCounter)`、`RightClick`、`MouseOver`、`GetItemDrops`、`LocalizationCategory` | `ModTile` 行 27、424、570、580、263、46 | 塔的"只能立在灵脉上"用 `TileObjectData.HookCheckIfCanPlace` 做（`TileObject.CanPlace` 行 701–708：钩子返回 `badReturn` 且 `badResponse == 0` 就拒绝） |
| `Main.AnimateTiles()`（里面调 `TileLoader.AnimateTiles`）在 `Main.DoUpdate` 里**每次调用**都跑，不在 `ShouldUpdateEntities` 的游戏刻部分里 | `Main` 行 17105、17233 | 原版动画方块在 240 Hz、帧跳过关时快 4 倍。塔的 `AnimateTile` 用 `FrameClock.UiTick` 门控，只在有游戏刻时推进 |
| `WorldGen.SavedOreTiers`：`Copper`、`Iron`、`Silver`、`Gold`、`Cobalt`、`Mythril`、`Adamantite`，是**本世界**的矿（锡、铅、钨、铂、钯、山铜、钛按世界选） | `WorldGen` 行 48–61 | 矿石再生按这张表取矿，不写死铜铁 |

没有核的原版机制：`NetMessage.SendTileSquare(-1, x, y, size)` 的 `size` 含义（我用 1 和 5，按"以 x、y 为中心的方形"理解）。

## 2. 做了什么

| 项 | 内容 | 文件 |
|---|---|---|
| 节点复合（S15） | 存档写魔素名、读档按名找，不再钳基础；`NetReceive`、`AddNode`、生成、Boss 新节点里 `< BaseCount` 改成 `< Count`；`NodeToTag`／`NodeFromTag`／`RoundTripMismatches` 抽出来给自检用 | `Content/World/AuraNodeSystem.cs` |
| 塔 | `TuningTowerTE`（晶体、当日已转矿数；存档 v1、网络只发晶体）、`TuningTowerTile`（2×4，4 帧脉动）、`TuningTowerItem`（铁砧合成，笔记"灵脉"后）；右键放晶体（世纪花后）、Shift＋右键取回；拆塔时晶体掉出 | `Content/World/Tuning/TuningTower.cs` |
| 塔网 | 见下"规则"；`TuningNetwork` 在每一端从同步过来的 TE、节点、灵脉线重建塔表、光线和倾向覆盖层；服务器每 300 刻抬升光线下的灵气；每 600 刻跑一次矿石再生；"抬升量"表存档（`m3a.tuning`） | `Content/World/Tuning/TuningNetwork.cs`、`OreRegrowth.cs` |
| 接口桩 | `TuningTowers.TryNearest`、`TendencyAt` 有函数体；另加 `All`、`EffectiveTendency`（塔覆盖层优先，否则格自己的倾向）、`MainAspect(crystal)` | `Common/Aura/TuningTowers.cs` |
| 网络 | 196 `SlotSet`、197 `SlotTake`、198 `DeepUpgrade`，199 空着；"先付、被拒再退"（`ClientRefunds`） | `Content/World/Tuning/TuningNet.cs` |
| 调谐池 | 池 TE 存档 v2（`level`、`tune0`、`tune1`；读 v1 档槽空、`level=0`）；网络多发 `Level` 和两个晶体槽；`Capacity` 改成实例属性（1000 或 3000）；R8 产出 ×1.2；R7 接口 `ManaPoolTuning`；悬停多两行 | `Content/Mana/ManaPool.cs`、`DeepPool.cs` |
| 深池 | `DeepPoolUpgrade`（工作台合成的"深池环"）、`DeepPoolTile`（原地换方块类型，TE 保留）；拆深池掉魔力池、深池环和槽里的晶体；池方块拆成 `PoolTileBase`＋`ManaPoolTile`＋`DeepPoolTile` | `Content/Mana/ManaPool.cs`、`DeepPool.cs` |
| 灵气 HUD | 倾向列用 `EffectiveTendency`；光线穿过此格或塔改调了倾向时，主行下多一行；手持塔也显示 | `Content/Ritual/AuraHud.cs` |
| 特效 | 光线（`TuningBeam` 条带按光线拉伸平铺、按实时间滚动、两端塔色渐变）、晶球辉光、塔上悬浮的晶体、沿光线跑的光点；池上悬浮调谐晶体 | `Content/World/Tuning/TuningFx.cs`、`Content/Mana/ManaFx.cs` |
| 研究 | `C.M3t.Tower`、`B.M3e.PoolTune`、`B.M3e.DeepPool`，挂在笔记"灵脉"和"酿造"上（`RegisterUnlock`） | `Content/World/Tuning/TuningResearch.cs` |
| 调试器 | 3 个动作，第 3 节 | `Content/World/Tuning/TuningDebug.cs` |
| 文本、图录 | `M3A.hjson`、`Codex.M3A.hjson` 各中英一份（键集合一致，已用 python hjson 比对）；4 页 | `Localization/*M3A*`、`Content/Codex/CodexData.M3A.cs` |
| 美术 | 5 张已复制，尺寸和帧布局都对得上代码，没有改原图 | 见下 |

### 规则（数值都在常量里，`TuningNetwork` 顶部）

- **立塔条件**：塔心在节点 8 格内，**或**离某条灵脉线段 12 格内。**偏离计划**：计划写"立在节点 8 格内"。节点之间至少隔 90 格（`MinSpacing`，至少一个方向），只立在节点旁的两座塔至少相距约 74 格，永远连不上"≤ 60 格"。所以我把"同一条灵脉"解释成"都在同一段灵脉线附近"，节点算线段的端点；立在节点旁仍然合法。
- **连线**：两塔共有一条灵脉线（节点或线段）、距离 ≤ 60 格；每座塔至多 3 条，近的先连；排序固定，各端结果一致。
- **灵气**：光线穿过的每个灵气格，Base 每 300 刻（5 秒）+2，至多比原值高 150；光线断了每 5 秒 −2。**用 `AuraSystem.AddBase`**，不是 `AddAura`：`AuraFlow` 会把临时抬升按每步至少 1 的速度削回去，+2 的抬升最多撑到约 +80，`+150` 就成了摆设。代价是抬升量要自己记账（`bonus` 表，存档），拆塔后才能还原。`AuraSystem.Seeded`（格子重播种）时清空这张表。
- **矿石**：每 600 刻每条光线最多转一块；光线两侧 3 格内、`TileID.Stone`、地表以下且在地狱以上、5×5 内没有带框架的方块（家具、门、火把、箱子……）也没有房屋墙；矿按阶段开放（铜；一王后加铁；三王之一后加银、金；肉后加钴；三机械王后加秘银；世纪花后加精金），取两次随机的小者，低阶更常见；每座塔每游戏日 ≤ 20 块（记在光线左端那座塔上，按塔的存活刻数 86400 刻清零）；读 `OreRegrowth` 配置。
- **塔晶**：世纪花后（`ArcaneZones.Stage() >= 5`）放一颗；塔所在灵气格向外 3 格（7×7）的倾向覆盖成晶体魔素；两素晶体若两素合成一个已登记的复合魔素，取复合魔素，否则取第一个素。多座塔覆盖同一格时，离得近的赢。
- **调谐池**：槽收阶数 ≥ 2 的晶体；晶体带的每种魔素都算；R7 同素字形耗魔 −10%（与书芯取大，不相加）；R8 槽内晶体与池所在格倾向相合时产出 ×1.2（塔的倾向算）；深池 2 个槽，两个都算。

## 3. 手测路径（调试器，DebugTools 开；动作在调试器模式列表最后 3 个，右键 +1 循环）

1. "调律：全套"：设世纪花后全套进度；在你头顶 6 格放一个**复合节点**（生＋虚）；给 4 座塔、2 个魔力池、1 个深池环、产能花种子、花盆、泥土、石块、占卜叉、3 种晶体；单人时解锁三条研究；回复里直接报"节点存读档自检：N 个节点，复合 M 个，读回不一致 K 个"（K 应为 0）。
2. 把塔立在节点附近（8 格内）。立到离灵脉线很远处，会提示"只能立在灵脉上"。再立第二座，相距 ≤ 60 格且在同一段线上：两塔之间亮起光线；站在线下，灵气栏下多一行"调律光线穿过此格"。
3. "调律：立即跑一步"：光线下的格 Base +2；每条光线试转一块矿（要地表以下的石头）。多按几次看灵气上涨；拆一座塔，再按几次，抬升按 −2 退回。
4. 手持晶体（全套里有）右键塔：世纪花后才收；悬停塔看"塔晶 …"；灵气栏出现"塔倾向 X"。Shift＋右键空手取回。
5. 放魔力池和几株成熟产能花；手持阶 ≥ 2 的晶体右键池放入；悬停池：槽里的晶体、此地倾向、是否相合；槽内魔素与倾向相合时产出 ×1.2。
6. 手持深池环右键魔力池：池变成深池，容量 3000，第二个槽出现；池里的魔力和槽里的晶体还在。拆深池，掉魔力池、深池环、晶体。
7. "调律：节点存读档自检"：任何时候可再跑。存档退出重进后，再跑一次，复合节点仍在、仍是复合魔素。
8. 悬停塔和池，在 240 Hz、帧跳过关下文字不闪；塔晶球的脉动速度与 60 Hz 一样。

## 4. 联机：谁算数，谁同步

- **塔、池、深池、槽里的晶体**：服务器（或单人）校验并改 TE，然后用 `TileEntitySharing` 发给所有人；客户端只显示。请求（196–198）里的每个字段都不可信：TE 必须在该位置、发送者要在 14 格内、晶体字节过 `CrystalData.Read` 校验、阶段门槛服务器再判一次（塔要世纪花后，深池要三机械王后，槽要阶 ≥ 2）；被拒就 `ClientRefunds.SendRefund`，服务器不凭请求造物品。取出晶体由服务器 `GiveCrystal`（数据是服务器自己的）。
- **塔表、光线、倾向覆盖层、光线格集合**：每一端自己从同步的 TE、节点（`WorldData`）、灵脉线（每端重建）算出来，**不发包**；排序固定，结果一致。
- **灵气抬升、矿石再生、深池换方块**：只在服务器（或单人）；抬升走 `AuraSystem` 的现有同步（1.5 秒一次的格增量），矿石走 `SendTileSquare`。
- **R7 的耗魔**：施法耗魔在施法者客户端算，所以 `ManaPoolTuning.LocalCut` 只回答本地玩家。
- **池旁回魔**：没有改动，沿用 T0 的按阶段属性。

## 5. 需集成

| 项 | 内容 |
|---|---|
| **R7 接进施法**（必需，否则图录里那行"耗魔少 10%"在游戏里不成立） | `Content/Glyphs/SpellCaster.cs`（T2-G 的文件）的 `CoreCut(SpellChain[] sentences, CrystalData core)` 里，在算完书芯的减耗之后加一行：把各句字形的魔素收进一个 `Span<int>`，`cut = Math.Max(cut, ManaPoolTuning.LocalCutOf(aspects))`，再 `ArcaneLimits.ClampManaCut(cut)`。`ManaPoolTuning`（`Content/Mana/DeepPool.cs`）是 `public static`，`LocalCutOf(ReadOnlySpan<int>)`、`LocalCut(int aspect)` 都只回答本地玩家，池旁 6 格内才有值。注意 `CoreCut` 现在在没有书芯时直接返回 0，要把这个早返回也改掉 |
| 主 hjson | `Research.Names.C_M3t_Tower` 调律塔、`Research.Names.B_M3e_PoolTune` 调谐池、`Research.Names.B_M3e_DeepPool` 深池（英文默认值已在代码里注册，键在 `TuningResearch.SetStaticDefaults`；这三个键属主文件的 `Research.Names`，不能放进组文件） |
| T2-E | `Crystals.ReadMainAspect` 的第 ③ 步（"4 格内有节点或调律塔取其魔素"）用 `TuningTowers.TryNearest(tile, 4, out TowerInfo t)`，取 `t.Aspect`（没有晶体的塔是 `None`，继续往下判）；第 ⑤ 步（格倾向）用 `TuningTowers.EffectiveTendency(cell)` 代替 `AuraSystem.GetTendency` |
| T2-C | `DiscordProtection` 把塔周围加进保护范围：读 `TuningTowers.All`（`TowerInfo.Tile` 是左上角，塔心 = `Tile + TuningTowers.CenterOffset`） |
| T5-b（不谐潮镇印） | "调律塔 20 格内"：`TuningTowers.TryNearest(阵心, 20, out _)`，现在是真实现 |
| 图录 | 本组在 `CodexData.M3A()` 里给 `world.ley`、`world.node`、`alchemy.mana_pool` 加了 `See`（它们在共用文件里）。集成者可以把这三条挪进 `CodexData.World.cs`、`CodexData.Craft.cs` 的原 `See(...)` |
| tML 改写 | 打包进游戏后 tML 可能改写 `*M3A*.hjson`（见 `8bf48a8`），单独提交 |

## 6. 新页清单（图录）

| id | 分类 | 挂的物品／方块 | 解锁条件 | 由哪页的 `See` 引出 |
|---|---|---|---|---|
| `world.tuning_tower` 调律塔 | world | `TuningTowerItem`、`TuningTowerTile` | 研究 `C.M3t.Tower`，或已拥有塔 | `world.ley`（旧页，本组在 `CodexData.M3A()` 里追加 `See`）、`world.node`（同） |
| `world.tuning_net` 塔网 | world | — | 同上 | `world.tuning_tower` |
| `alchemy.pool_tuning` 调谐池 | alchemy | — | 研究 `B.M3e.PoolTune` | `alchemy.mana_pool`（旧页，本组追加）、`world.tuning_tower` |
| `alchemy.deep_pool` 深池 | alchemy | `DeepPoolUpgrade`、`DeepPoolTile` | 研究 `B.M3e.DeepPool`，或已拥有深池环 | `alchemy.pool_tuning` |

P 键：塔物品和方块跳 `world.tuning_tower`；深池环和深池方块跳 `alchemy.deep_pool`；魔力池方块仍跳旧页 `alchemy.mana_pool`（它的 `See` 引到 `alchemy.pool_tuning`）。文案照 `copy-style.md`：引子 ≤ 2 句、每句 ≤ 16 字、无数字，`Brief` ≤ 24 字，笔录写条件、结果、代价，数字对过常量。

## 7. shortcut 清单

- 立塔条件与计划不同（第 2 节）：线上任意处，不限节点旁。
- 光线抬升用 `AddBase` 并自己记账；`bonus` 表只存 `(格下标, 抬升量)`，格子网格尺寸变了（重播种）就清空，抬升量随之丢失。
- 塔表每 30 刻重建一次（一遍 `TileEntity.ByID`），塔被拆时立刻置脏；塔数很大再改成放置／拆除钩子。
- "天然石块"无法与玩家放的石块区分（原版没有标记）：用"附近没有框架方块、没有房屋墙"近似。要精确就得记录玩家放置的方块。
- 每塔每日矿石额度按塔存活的刻数 86400 清零，读档后接着算（存了），但世界没加载时不走表。额度记在光线左端的塔上，一座塔同时是几条光线的左端时它们共用 20 块。
- 倾向覆盖层不写进格子：只有主动读 `TuningTowers`／`EffectiveTendency` 的代码看得到（HUD、池的 R8 已读；晶体生长要 T2-E 接）。
- 槽的使用没有研究门槛（服务器看不到研究，多人时研究在各自客户端）；研究只管配方和图录。
- 深池环配方是估的（铜／锡锭 15、神圣锭 4，工作台）。设计写的"黄铜＋灵晶"：配方不能要求带数据的晶体，所以没用灵晶。塔的配方也是估的。
- `LocalCut` 只管本地玩家；法术耗魔预览（书的提示）会一起变，因为读的是同一个函数。
- 光线的 `TuningBeam` 条带按 0.8 倍高度画（8 像素），为了不盖住游戏里的怪。
- 池的 `HoverLines` 每帧拼字符串（只在悬停时）。

## 8. 没核的

- 全部没有进游戏：塔的放置钩子（`HookCheckIfCanPlace` 的 `processedCoordinates` 下 x、y 是否真是左上角，按 `Generic_HookPostPlaceMyPlayer` 的同一约定推的）、`AnimateTile` 的参数顺序（`frame`、`frameCounter`，编译通过）、深池原地换方块后的帧与地图、`TileEntitySharing` 的同步、`AddBase` 的抬升与回退、`SendTileSquare` 的范围。
- "复合倾向的节点存读档后不变"：存档逻辑和自检都写了，**自检只在内存里走一遍 `NodeToTag`／`NodeFromTag`，没有真的写盘再读**；真正的存读档要手测：全套 → 存档退出 → 重进 → 再跑"节点存读档自检"。
- 双端同时算塔表和光线：靠"排序固定、输入同步"保证一致，没有两端实测。
- 中途进服：光线、倾向覆盖层由 TE 同步后重建，不需要额外消息；没有实测。
- 矿石再生在大世界的耗时没测：每 10 秒每条光线至多 6 次随机取格，每次 25 格的帧方块检查，预计可以忽略。
- 用到的原版接口名按反编译核过：`SavedOreTiers`、`ModTile`、`ModTileEntity`、`TileObject.CanPlace`；`NetMessage.SendTileSquare` 的重载没核。
