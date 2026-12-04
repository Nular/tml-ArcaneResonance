# M3 R4：方块/作物悬停文字闪烁

基线 main 7e923d2。只改悬停相关代码，未动 Content/Codex/ 与图录 hjson。

## 根因

悬停行（光标旁的图标和文字）在"没有游戏刻的绘制帧"里被原版清空，而本 mod 的方块只在游戏刻里重新设置它。

证据（ilspycmd 反编译 tModLoader.dll，Terraria.Main / Terraria.Player）：

1. `Main.DoUpdate` 开头调用 `MouseOversTryToClear()`：上一帧画过就把 `cursorItemIconEnabled / ID / Text` 清掉（`MouseOversClear`）。
2. 同一函数往后，`FrameSkipMode` 为 Off 或 Subtle 时用 `UpdateTimeAccumulator` 限速：不足 1/60 秒就 `return`，不跑本刻。Off 模式下不调 `SuppressDraw`，这一帧照样绘制。
3. Off/Subtle 模式下 `IsFixedTimeStep = false`、开垂直同步，所以每次屏幕刷新都调一次 Update 和 Draw。
4. 悬停行只在游戏刻里设：`Player.Update` → `LookForTileInteractions` → `TileLoader.MouseOver / MouseOverFar`。
5. 绘制层 `Vanilla: Interact Item Icon`（`DrawInterface_40_InteractItemIcon`）只在 `cursorItemIconEnabled` 为真时画图标和 `MouseText`。

用户机器：tModLoader `config.json` 里 `"FrameSkipMode": 0`（Off），显卡输出 240 Hz。每秒 60 刻、240 帧，4 帧里只有紧跟游戏刻的 1 帧有悬停行，看起来就是"一帧有一帧没有"。60 Hz 屏或帧跳过 On 时不出现，所以读代码推不出来，F1 也没能重现。

F1 的 `HoverLine` 方向对，但只有草药和魔力花接了它，坩埚、晶体、魔力池、研究桌、书斋、仪式核心、基座都没接；而且它靠 4 刻的时间窗和鼠标格坐标判断，离开方块后最多会多留 4 刻旧文字。

已排除的常见成因：
- 只在 MouseOver 设、MouseOverFar 不设：会造成"离远了没字"，不会逐帧闪。草药/魔力花两处都设（F1）。
- 在 Update 里设 `Main.hoverItemName`/`HoverItem`：原版在绘制里清它们（`hoverItemName` 在界面逻辑层清，`HoverItem` 在 DoDraw 开头清）。本 mod 的研究桌、字形组装、真名书、图录卡片都在 DrawSelf 里设，`UiCard` 也在绘制里 Show/Flush，没有这个问题。
- 多个 ModSystem 同帧打架、按奇偶帧设值：没有找到。`ArcaneUi` 只开关 HUD 层，不碰悬停行。

## 修法

`Common/HoverLine.cs` 改写：
- `UpdateUI`（每个游戏刻一次，暂停时也跑）里自增刻计数、清"本刻有标记"。
- 方块的 MouseOver 调 `HoverLine.Remember()` 打标记。
- 在 `Vanilla: Interact Item Icon` 之前插一层：悬停行开着且本刻有标记，就存下图标和文字（这时子类追加的文字也已在内，如秘银坩埚的"可融合"）；悬停行被清了、且存档就是本刻的（说明清空来自没跑刻的 DoUpdate），就原样放回。
- 放回前仍检查：鼠标没在界面上、没悬停 NPC、`Main.mouseText` 为假、本 mod 面板都关着、手上没拿物品。
- 新的一刻没人打标记，存档自动失效，离开方块后不会残留。

接入 `Remember()` 的方块：

| 文件 | 方块 |
|---|---|
| Content/Alchemy/HerbTileBase.cs | 全部草药（原有调用改无参） |
| Content/Mana/ManaBloom.cs | 魔力花（原有调用改无参） |
| Content/Alchemy/Crucible.cs | 坩埚（秘银坩埚继承） |
| Content/Alchemy/Crystals.cs | 晶体 |
| Content/Mana/ManaPool.cs | 魔力池 |
| Content/Research/ResearchTable.cs | 研究桌 |
| Content/Research/ResearchDesk.cs | 书斋 |
| Content/Ritual/RiteCore.cs | 仪式核心 |
| Content/Ritual/RiteParts.cs | 基座 |

原版自己的箱子名等悬停行在同样设置下也会闪，这次没有改原版行为。

## 验证

- `dotnet build`：0 错误 0 警告，已打包 Mods\ArcaneResonance.tmod。
- `tools/check_mods_folder.ps1`：通过。
- 未进游戏测试。

## 复测步骤

1. 设置 → 视频 → 帧跳过设为"关"，屏幕保持高刷新率（240 Hz）。
2. 在可及范围内悬停一株在长的草药、一朵魔力花：阶段文字稳定，不闪。
3. 依次悬停坩埚（放点东西）、秘银坩埚、晶体、魔力池、研究桌、仪式核心：图标和文字稳定不闪。
4. 鼠标移开方块：文字立刻消失，不残留。
5. 拿起一个物品或打开图录后再悬停：不出现方块的悬停行（与原版一致）。
