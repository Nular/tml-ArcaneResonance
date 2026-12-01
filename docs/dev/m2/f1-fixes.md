# F1：手测杂项修复

分支 `m2/f1`（从 main `3fe8213` 开），代码提交 `4f58ea8`。没合并 main，没 push。
`dotnet build --no-incremental`：0 error CS，0 warning CS。**没进游戏测过，没测联机。**

## 改动文件清单

新增（`Common/`）：
- `Common/ArcaneUi.cs`：本 mod 大面板的统一管理（隐藏 HUD、同时只开一个面板）
- `Common/HoverLine.cs`：作物悬停提示的"保底"层
- `Common/HeldItems.cs`：取"真正拿在手里的物品"
- `Common/F1Text.cs`：F1 文本取值（键在 `Mods.ArcaneResonance.F1.*`）
- `Localization/zh-Hans_Mods.ArcaneResonance.F1.hjson`
- `Localization/en-US_Mods.ArcaneResonance.F1.hjson`

修改：
- `Content/Research/ResearchUI.cs`（研究桌右栏排版）
- `Content/Research/TrueNameBook.cs`（只加了一个 `IsOpen` 属性）
- `Content/Glyphs/UI/GlyphAssemblySystem.cs`（附近有桌或书斋）
- `Content/Glyphs/UI/GlyphAssemblyUI.cs`（面板高度随字形数增长）
- `Content/Alchemy/HerbTileBase.cs`、`Content/Alchemy/Lingering.cs`、`Content/Mana/ManaBloom.cs`（悬停）
- `Content/Ritual/SigilSystem.cs`、`SigilItemBase.cs`、`RitualMsg.cs`（注释）、`Arcana/Burst/BurstRite.cs`（注释）
- `Content/Alchemy/Crucible.cs`、`Content/Alchemy/CrucibleNet.cs`、`Content/Ritual/RitualNet.cs`（扣物品、去聊天回显）

没碰：`Codex*.cs`、图录 UI、现有 `Localization/*/Mods.ArcaneResonance.hjson`。

文件编码：全部 UTF-8 无 BOM，CRLF，裸 LF 为 0（与 HEAD 一致）。

## 1. UI 叠在一起

**原因**
- 本 mod 的面板层插在 `Vanilla: Mouse Text` 前面。别的 mod（以及顶部的本 mod 灵气 HUD）的文字层可以排在它后面，所以画在面板上面。左上角那行"伤害/秒/帧"在本仓库里查不到：不是本 mod 画的，是别的 mod 的层，源头不明。
- 研究桌右栏四段文字（说明、解锁、花费、状态）和三个按钮都是写死的 Top（30/140/205/232/258）。"花费"一行带多种魔素会折成两行，压住"状态"，再往下贴到按钮。
- 四个面板（研究桌、字形拼装、真名之书、图录）互相不知道对方开没开，可以叠着开。
- 字形拼装面板高度写死 520。字形多到调色板排 3 行时，底部帮助文字会掉出面板。

**改法**
- `ArcaneUi`：在层表最前面插一个"守卫层"。它在画的时候看全表（含后加载的 mod 的层），任何本 mod 大面板开着时，把这些层关掉：`Vanilla: Info Accessories Bar`、`Vanilla: Debug Stuff`、`Vanilla: Diagnose Net/Video`、本 mod 的灵气 HUD、以及别的 mod 的层（层名里带 Cursor / Mouse / Hover / Tooltip / Chat / Pointer 的留下）。
- `ArcaneUi.UpdateUI`：每 tick 看哪些面板开着。同时开两个以上时，保留最新开的，其余关掉（研究桌、字形拼装、真名之书、图录）。不用改这四个面板各自的文件。
- 图录（`CodexUISystem`）归另一组，没有 `IsOpen`。这里用反射读它私有的 `ui` 字段判断是否开着（`shortcut` 注释已写）。它加上 `IsOpen` 后改成直接读。
- `ResearchPanel`：四段文字按各自折行后的真实高度自上而下排，段间 8 px，`WrappedTextBottomPadding` 从 20 改 2。三个按钮固定在 308 / 342 / 376，永远在文字下面。文字改成"变了才 SetText"。
- `GlyphAssemblyPanel`：高度 = 调色板 + 4 行槽 + 4 行帮助，最小 520，最大到屏幕高 −110。

**怎么验证**
1. ★ 拿一个仪式物品（粉笔）站桌边，右键研究桌：顶部灵气 HUD 消失，左上角其他 mod 的 HUD 文字不再压在面板上。关面板后恢复。
2. ★ 选一条要多种魔素的笔记：右栏"花费"折成两行时，"状态"在它下面隔一段，三个按钮不贴文字。选"已学会"的笔记，"已学会。去合成栏看看"和按钮之间有空隙。
3. 开着研究桌按 K（有书）、或开真名之书：旧面板自动关，不叠。
4. 字形多的存档开字形拼装：帮助文字在面板里面。

**自查**：其他面板（字形拼装、真名之书）的内部排版没有别的写死重叠；真名之书右页最多 4 条反制行，高度够。图录的内部排版没看（归 codex 组）。

## 2. 研究书斋继承研究桌

**原因**：只有一处判定"附近有研究桌"：`GlyphAssemblySystem.NearTable`（按 K 用），它只认 `ResearchTableTile`。书斋是另一种地块 `ResearchDeskTile`，所以认不到。研究本身（右键开面板、锁、棋盘、网络）书斋早就共用 `ResearchTableEntity`，不受影响。

**改法**：`NearTable` 同时认桌和书斋。全仓库搜过 `ResearchTableTile` / `ResearchDeskTile` / `NearTable` / `AdjTiles`，只有这一处；合成配方用的都是原版工作台、铁砧、书架，不依赖研究桌。

**怎么验证**
1. ★ 只摆研究书斋（旁边没有研究桌），带字形书，按 K：能打开字形拼装。
2. 书斋右键能开研究面板，做 1 级和 2 级笔记，助研只要 1.5 倍（本来就有）。

**自查**：提示文字"站在研究桌旁"没改（书斋是 2 级研究桌，意思没错）。需要时集成者可改 `Glyphs.Assembly.NeedTable` 和 `BookHint` 两条。

## 3. 作物悬停文字一帧有一帧没有

**原因（没在游戏里复现，下面是读原版源码得出的）**
- 草药和产能花没有 `RightClick`，只有 `MouseOver`。原版每 tick 对鼠标下的格子先调 `MouseOverFar`，再在手够得到时调 `MouseOver`，但 `MouseOver` 只在"智能交互格 == 鼠标格"时才会走到（`TileInteractionsMouseOver` 第一行 `myX != tileTargetX` 就返回）。鼠标附近有可交互的方块（坩埚、研究桌、工作台等）时，智能交互会选中那个方块，smartInteractX/Y 不等于鼠标格，这一帧草药的 MouseOver 就不会被调用；选中的方块一帧有一帧无时，草药的文字就一帧有一帧没有。
- 本 mod 的草药只实现了 `MouseOver`，没实现 `MouseOverFar`。有右键的坩埚、研究桌这些不受影响，因为智能交互会固定选它们。
- 没有找到按 tick 取模或只在部分帧设值的代码。

**改法**
- `HerbTileBase`（含余韵植物）、`ManaBloomTile`：`MouseOver` 和 `MouseOverFar` 都显示同一行（`ShowHover`）。手够得到时，`MouseOverFar` 每 tick 都以鼠标格调用（原版先调它再调 `MouseOver`），不受智能交互影响。
- 余韵植物的"本区域余韵植物数量"那行改成虚方法 `HoverExtra`，两个钩子都带上。
- `HoverLine`（保底）：记下最后一次悬停的格子和文字。绘制"交互物品图标"层前，如果光标图标被别处清掉、鼠标还在同一格、4 tick 内、没有鼠标界面/NPC 悬停/本 mod 面板/光标物品，就把那行放回去。

**怎么验证**
1. ★ 在草药旁边放一个坩埚或研究桌（可交互方块），把鼠标放在苔铃、雨百合、余烬花、产能花上不动，走动 / 跳起时看：文字不闪。
2. 远离那些方块、也开关一次智能光标，再试一次。
3. 把鼠标放在地上掉落的物品上：显示的是物品名，不是草药行（保底层在 `cursorItemIconEnabled` 被原版关掉时才补，已排除光标上有物品的情形；鼠标正好在草药格上又有地面物品时可能补出草药行，没处理）。

**没验证**：我没法在游戏里复现这个闪烁。如果改完还闪，请告诉我旁边有什么方块、是否开了智能光标、是否有别的 mod 的悬停（HEROsMod、Census 等），再查。

## 4. 去掉秘印"每场 Boss 战每人一次"

**原因**：`SigilSystem` 里 `usedThisFight[256]`，服务器在 `ServerCast` 里检查并置位，再广播 4 个 64 位掩码给客户端；`SigilItemBase.CanUseItem` 看 `LocalUsedThisFight` 拒绝使用并提示。

**改法**
- 删掉 `usedThisFight`、`LocalUsedThisFight`、`AlreadyUsed`、`ServerCast` 里的检查和置位，以及两处 `Array.Clear`。
- `SigilFightState` 包只发 `fightActive` + 队伍反制计数（原来还带 4 个掩码）。服务器和客户端同一个版本，无兼容问题。
- 保留：队伍反制数上限（`TeamCounterCap` = min(3, 1 + 人数/2)）、一次只能有一个反制、适应、携带上限 3、没有 Boss 时只出基础效果。
- 提示文字：主本地化文件里四个秘印（重山印、镜光帷幕、脉链、安魂）的 Tooltip 最后一行是"每场 Boss 战只能放一枚 / One per boss fight"。我没改主文件。`SigilItemBase.ModifyTooltips` 把"整行等于 `F1.Sigil.LegacyLimitLine`"的 Tooltip 行删掉，文字在两个 F1 文件里。
  - 不用"F1 文件覆盖同名键"的办法：我读了 tML 源码和打出来的 `.tmod`，文件表的顺序不是按文件名，子文件夹里的文件排在主文件前面，同名键谁覆盖谁没有保证。
  - 集成者把那四条 Tooltip 的最后一行从主文件删掉后，这段过滤什么也不做，可以留着，也可以删。
- 主文件里已经没用的 `Ritual.Sigil.AlreadyUsed` 可以删。

**怎么验证**
1. ★ 有 Boss 在场（用调试器召唤测试 Boss），连续放两个秘印：第二个也能放，没有"已经放过"的红字。
2. 队伍反制上限还在：单人最多同时 1 个反制，第二个有克制的秘印不会再上第二个反制。
3. 看四个秘印的物品提示，最后一行"每场 Boss 战只能放一枚"没了（英文 "One per boss fight" 同理）。

**自查**：搜过 `usedThisFight`、`AlreadyUsed`、`LocalUsedThisFight`，别处没用。镇印（守卫）从来不受这条限制，没变。

## 5. 炼药锅不扣物品、聊天栏回显

### 5a. 扣不掉物品（刷物品）

**原因**：Terraria 的 `Player.Update` 每 tick 执行 `inventory[58] = Main.mouseItem.Clone()`。当**光标上拿着物品**（点了背包里的物品拿起来，再对锅右键）时 `selectedItem == 58`，`player.HeldItem` 就是这份**每 tick 重建的克隆**。`CrucibleNet.Pay` 扣的是克隆，下一 tick 就被真正的 `Main.mouseItem` 覆盖，物品原样回来，但锅里已经加了魔素。玻璃瓶、水桶、嬗变矿石走同一个 `Pay`，同样刷得出来。

**改法**：新增 `HeldItems.Real(player)`：本机玩家光标上有物品（`selectedItem == 58`）时返回 `Main.mouseItem` 本身，否则 `HeldItem`。`CrucibleNet.ClientInteract` 和 `RitualNet.ClientInteract`（阵心放晶体，同样的写法同样的洞）用它。

**联机谁扣**：没变，仍是"客户端付、服务器验"：客户端扣自己的物品并记账本票号，服务器只校验，拒绝时只回票号，客户端按自己的账本退（`ClientRefunds`）。服务器不扣物品、不生成物品，所以不会重复扣。单人模式本地同一套函数。

### 5b. 聊天栏回显

**原因**：`ClientInteract` 末尾 `Say(te.ContentsText())`（"清水：土 6"、黄铜的"锅里有律 2 时……"）；拿瓶子配不成时 `Say(NoRecipe.Format(CrucibleRecipes.Describe(...)))`（整张配方表）。

**改法**
- 删掉空手 / 无关物品右键时的聊天回显。
- 配不成药：聊天只说一句"锅里的东西还配不成药。"，不列配方。
- 鼠标悬停提示（`ContentsText`）现在是：
  - 第 1 行：清水 / 空锅 / `水：土 6 火 2`
  - 第 2 行（有可配的）：`瓶子可配成：<药名>`，黄铜带 `（20 魔力）`。显示的是拿玻璃瓶右键真正会出的那个（三魔素优先）。
  - 第 3 行（黄铜，律 ≥ 2）：`手持 3 个矿或锭可嬗变`
- 去掉了原来很长的 `TransmuteHint` 那行。配方大全不在这里列（留给图录）。

**怎么验证**
1. ★ 点起背包里一堆火焰花（光标上拿着），对陶锅右键：数量减 1，锅里魔素加；松开光标再试，也只减 1，不多不少。
2. ★ 光标上拿玻璃瓶、水桶，同样检查数量。
3. ★ 空手右键锅：聊天栏什么也不出。鼠标放在锅上：看到上面三行。
4. 手拿玻璃瓶右键一个配不成的锅：聊天只有一句"配不成药"，没有配方。
5. 黄铜坩埚：放 3 个铜矿，锅里有律 2：悬停出现"可嬗变"一行；光标拿着 3 个铜矿右键，被扣 3 个。
6. 联机：另一台客户端做同样的事，数量只扣一次（没测）。

**自查**：搜过所有 `HeldItem`、`.stack -=`、`TurnToAir`、`mouseItem`。会扣物品的只有 `CrucibleNet` 和 `RitualNet.ClientInteract`（阵心放晶体）；`GlyphBook`、`InlayGlobalItem` 本来就直接用 `Main.mouseItem`，没问题。阵心的"祭品"用 `ConsumeItem`（扣背包，不涉及光标物品），没有这个洞。

## 本地化

- `Localization/*_Mods.ArcaneResonance.F1.hjson`：文件名按 tML 规则，前缀取成 `Mods.ArcaneResonance.F1`，键是 `Mods.ArcaneResonance.F1.Crucible.CanBrew` 等。我读了 `LocalizationLoader.TryGetCultureAndPrefixFromPath`，并用 Hjson 库解析过两个文件。没进游戏确认过加载。
- 代码里每个 F1 键都带英文默认，所以文件没加载时显示英文。
- 新键：`Crucible.CanBrew`、`Crucible.CanBrewBrass`、`Crucible.CanTransmute`、`Crucible.NoBrew`、`Sigil.LegacyLimitLine`。

## 给集成者

1. 主 `.tmod`：我在 worktree 里 `dotnet build` 把 `Mods\ArcaneResonance.tmod` 写成了 f1 版（最后一次 04:11）。进游戏前要在 main 上重新打包。Mods 里没有 f1 文件，`enabled.json` 没动。
2. 图录组：`CodexUISystem` 加 `public static bool IsOpen => ui?.CurrentState != null;` 后，把 `ArcaneUi.CodexOpen` 里的反射换成它。图录打开时 `ArcaneUi` 会自动关掉别的面板，不用图录组另写。
3. 主 hjson 里四条秘印 Tooltip 的最后一行可以删（见第 4 节）。
4. `Sigil.AlreadyUsed` 键没用了。

## 没做 / 没查 / 风险

- 没进游戏，没测联机；第 3 条的闪烁我没复现，是按原版源码推断的改法。
- 左上角那行"伤害 0/秒 0/帧"不知道是哪个 mod 画的。我关的是"所有不在白名单的非原版层 + 几个原版文字层"，可能多关了别的 mod 的 HUD（只在本 mod 大面板开着时）。若某个 mod 的有用层被关了，把它的层名加进 `ArcaneUi.KeepWords`。
- 守卫层改的是别的 mod 层的 `Active`，别的 mod 如果每帧重建层表、层是在我们之后才画时机插入的，仍然安全（守卫层画的时候读的是同一张表）；但某个 mod 如果在自己的 Draw 里临时画文字（不走层），管不到。
