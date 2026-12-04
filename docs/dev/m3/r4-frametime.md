# M3 R4：逻辑刻与画面帧审计（240Hz / 帧跳过关）

基线 main ad4039e。只改刻/帧时序相关代码，不改玩法数值，未动 docs/dev/m3/round3-plan.md。

## 原版时序（ilspycmd 反编译 tModLoader.dll 核对）

| 事 | 在哪跑 | 频率（240Hz、帧跳过关） | 依据 |
|---|---|---|---|
| `Main.DoUpdate` 整体 | 每画面帧一次 | 240/秒 | `Main.Update` |
| 清悬停行 `MouseOversTryToClear` | DoUpdate 开头，限速判断之前 | 240/秒 | `Main.DoUpdate` |
| `GlobalTimeWrappedHourly` | DoUpdate 开头，真实时间 | 240/秒，平滑；暂停时照走 | `Main.DoUpdate` |
| 限速 `UpdateTimeAccumulator < 1/60` 就 `return` | DoUpdate 中段 | — | Off 不 `SuppressDraw`，照画；Subtle 会跳画 |
| `ModSystem.UpdateUI`、`UserInterface.Update`（点击/悬停事件） | 限速之后 | 60/秒；暂停、失焦也跑 | `UpdateUIStates` 在失焦/暂停 return 之前 |
| 输入 `PlayerInput.UpdateInput`（`mouseLeft`/`mouseLeftRelease`、`ModKeybind.JustPressed`、`keyState`，并清 `WritingText`） | `DoUpdate_HandleInput`，在 UpdateUI 之后 | 60/秒；单机失焦时不跑 | `Main.DoUpdate`、`PlayerInput` |
| `timeForVisualEffects += 1` | 同上，失焦 return 之后 | 60/秒；单机失焦停，暂停照走 | `Main.DoUpdate` |
| `GameUpdateCount++`、实体、`PostUpdateEverything`、`PostUpdateDusts`、`ProcessTriggers`（在 `Player.Update` 里） | `DoUpdateInWorld` | 60/秒；暂停停 | `Main.DoUpdateInWorld`、`TriggersSet.CopyInto` |
| `mouseInterface = false`、`lastMouseInterface = mouseInterface`、`HoverItem = new Item()` | `DoDraw` 开头 | 240/秒 | `Main.DoDraw` |
| `UpdateMainMouse`（鼠标坐标） | DoDraw 开头 | 240/秒 | `Main.DoDraw` |
| `hoverItemName` / `mouseText` 清空 | 界面绘制的逻辑层 | 240/秒 | `DrawInterface_24`、`InterfaceLogic` |
| NPC 名、牌子文字、光标样式读 `mouseInterface` | 绘制（Mouse Over 层、Cursor 层） | 240/秒 | `HoverOverNPCs`、`DrawMouseOver`、`DrawCursor` |
| `Main.GetInputText` 退格连删计数 | 每调用一次减一 | 调用多少次算多少次 | `Main.GetInputText` |
| `TileLoader.NearbyEffects` | `SceneMetrics` 扫描（刻） | 60/秒 | `SceneMetrics` |

结论：240Hz、帧跳过关时，4 帧里只有 1 帧带游戏刻。帧跳过开（固定步长）或 Subtle 时每帧都带刻，等于 60Hz。

## 统一工具

新文件 `Common/FrameClock.cs`：

- `FrameClock.UiTick`：在 `UpdateUI` 里自增，每刻一次，暂停、失焦也走。界面里按刻计时的东西都用它。`HoverLine` 改用它，去掉自己的计数。
- `FrameClock.HoldMouse(bool over, string scrollLock)`：鼠标在本 mod 面板上时设 `mouseInterface`，可选锁原版滚轮。面板的 Update（刻）和 Draw（帧）都调用。
- `FrameClock.RealDelta(ref float last)`：两次调用间的真实秒数（取 `GlobalTimeWrappedHourly`，处理整点回绕，上限 0.1 秒）。画面里按会变的速度转动时用 `phase += speed * dt`。
- 类注释写明规则：状态在刻里推进，画面只读；只在画面上存在的运动可读 `GlobalTimeWrappedHourly`。

## 审计清单

类别：1 = 刻里设、帧里清的状态；2 = 画面里推进状态；3 = 刻/帧读点击按键；4 = 时间源做判定；5 = 暂停/失焦/帧跳过。

| 文件 | 位置 | 类别 | 结论 | 怎么修 / 理由 |
|---|---|---|---|---|
| Content/Codex/CodexPanel.cs | `CodexSearchBox.DrawSelf`：`blink++` | 2 | 有问题 | 光标闪烁按画面帧计，240Hz 快 4 倍。改用 `FrameClock.UiTick / 20`（1/3 秒一换，同 60Hz 原样） |
| Content/Codex/CodexPanel.cs | `CodexSearchBox.DrawSelf`：`GetInputText`、`HandleIME`、`WritingText` | 3 | 有问题 | 每帧调用一次，按住退格 240Hz 删得快 4 倍。移到 `Update`（每刻一次，同原版聊天框 `DoUpdate_HandleChat`）。UpdateUI 在本刻输入之前，`WritingText` 仍能挡住热键 |
| Content/Codex/CodexPanel.cs | `Update`：鼠标在书上设 `mouseInterface` | 1 | 有问题 | 只在刻里设，DoDraw 每帧清，绘制时 NPC 名字、牌子字会透过书显示，`lastMouseInterface` 在 240Hz 下为假。改 `FrameClock.HoldMouse`，Update 和 Draw 各调一次 |
| Content/Codex/CodexPanel.cs | `Update`：`GameUpdateCount % 10` 刷新"下一步" | 5 | 有问题（轻） | 暂停时 GameUpdateCount 不走，余数卡住：要么每刻都刷，要么一直不刷。改 `FrameClock.UiTick % 10` |
| Content/Research/ResearchPanel.cs | `Update`：`mouseInterface` | 1 | 有问题 | 同上，改 `HoldMouse`，Draw 补一次 |
| Content/Research/AspectSynthesisPanel.cs | `Update`：`mouseInterface` | 1 | 有问题 | 同上 |
| Content/Research/TrueNameBook.cs | `TrueNamePanel.Update`：`mouseInterface` | 1 | 有问题 | 同上，新加 `Draw` 覆写 |
| Content/Glyphs/UI/GlyphAssemblyFrame.cs | `Update`：`mouseInterface`（含拖拽中） | 1 | 有问题 | 同上，新加 `Draw` 覆写 |
| Content/Codex/CodexSystem.cs | `CodexHover.Find`：用 `lastMouseInterface` 判断鼠标在界面上 | 1 | 有问题 | `lastMouseInterface` 是上一画面帧开头的值；240Hz 时那帧多半没刻，面板的标志不在里面，按 P 会去找面板后面的 NPC/方块。`ProcessTriggers` 在 `Player.Update` 里，本刻 UpdateUI 之后，`mouseInterface` 就是当前值。改为 `mouseInterface \|\| lastMouseInterface`，修正旧注释 |
| Content/Ritual/AuraHud.cs | HUD 层：趋势箭头与"上一画面帧"的灵气比 | 2 | 有问题 | 灵气每 1.5–5 秒才变一次，箭头只亮 1 帧；240Hz 下更短，看着像闪。改在 `PostUpdateEverything`（刻）算，变化后保持 390 刻（一次流动 300 刻 + 一次广播 90 刻） |
| Content/Ritual/RiteCoreFx.cs | `Draw`：`time * 1.1f * speed`，仪式运行时 speed 1→1.6 | 2 | 有问题 | 速度一变，角度跳 `time × 0.6` 弧度（time 可到 3600 秒），起仪式/停仪式时阵心晶体和书猛跳。改为每个阵心一个相位，`phase += RealDelta × speed`，60/240Hz 一样快，换速不跳 |
| Content/Ritual/RiteCoreFx.cs | `PostUpdateEverything`：光和光点生成 | 2 | 没问题 | 已在刻里，画面只画 |
| Common/HoverLine.cs | 自带刻计数 | 1 | 没问题（并入工具） | 改用 `FrameClock.UiTick`，逻辑不变 |
| 9 个方块的 `MouseOver`（草药、魔力花、坩埚/秘银坩埚、晶体、魔力池、研究桌、书斋、仪式核心、基座） | 设 `cursorItemIcon*` | 1 | 没问题 | 上轮 63c5110 已接 `HoverLine.Remember()` |
| CodexPanel / CodexRichText / GlyphAssemblyUI / ResearchPanel / TrueNameBook 的 `DrawSelf` | 设 `Main.hoverItemName`、`Main.HoverItem`、`UiCard.Show` | 1 | 没问题 | 在绘制里设、同帧画出，同原版物品格写法 |
| Content/Codex/CodexSystem.cs | `CodexKeyPlayer.ProcessTriggers`：`Keybind.JustPressed` | 3 | 没问题 | 在刻里读，同 ExampleMod |
| Content/Glyphs/UI/GlyphAssemblySystem.cs | `ProcessTriggers`：`Keybind.JustPressed` | 3 | 没问题 | 同上 |
| Content/Glyphs/UI/GlyphAssemblyUI.cs | `Update`：`mouseLeft` 与 `lastLeft` 做按下/松开边沿 | 3 | 没问题 | 输入和 Update 都按刻，边沿每刻最多一次 |
| Common/UiKit.cs | 滚动条 `Update`：`Main.mouseLeft` 拖动 | 3 | 没问题 | 刻里读 |
| Content/Codex/CodexPanel.cs | `CodexSearchBox.Update`：点外面失焦 | 3 | 没问题 | 刻里读 |
| 各 UI 的 `LeftClick`/`RightClick`/`LeftMouseDown`/`MouseOver` 事件（研究格、书签、按钮、关键词链接） | `UserInterface.Update` 派发 | 3 | 没问题 | 按刻派发，一次点击一次事件；画面里没有任何 `mouseLeft && mouseLeftRelease` |
| Content/Codex/CodexRichText.cs | `HoveredHit`：`IsMouseHovering`（刻）+ `MouseScreen`（帧） | 1 | 没问题 | 只决定高亮与卡片，点击在刻里重算 |
| Content/Alchemy/CrucibleNet.cs、RitualNet.cs、MithrilCrucible.cs、InlayGlobalItem.cs | `keyState.PressingShift()` | 3 | 没问题 | 都在右键/交互（刻）里读 |
| Common/Fx/FxSystem.cs、FxParticles.cs | 粒子池 `Update` 在 `PostUpdateDusts`，`Draw` 只读 | 2 | 没问题 | 粒子年龄、移动、跟随玩家都按刻 |
| 全部 `FxParticles.Spawn/Burst`、`Dust.New*`、`Lighting.AddLight`、`PlaySound`（约 170 处，60 个方法） | AI、PostAI、PostUpdate*、NearbyEffects、UseItem、网络回调 | 2 | 没问题 | 逐个查了调用方，没有一处在绘制路径里 |
| Common/Fx/FxTrail.cs | `Push` 只在 GlyphBoltProj/GlyphShardProj/FxSampleCircleProj 的 AI 里 | 2 | 没问题 | 拖尾按刻采样 |
| 14 个 FX 系统的 `Draw`（RiteFx、ResearchDesk、ManaFx、AuraNodeFx、LeyFx、WardFx、PurifyFx、WeatherFx、BrokenPathFx、CrimsonTideFx、BrassCrucible、TrueNameFx、DiscordFx、RiteCoreFx） | 读 `Age`/`ProgressFraction` 与 `GlobalTimeWrappedHourly` | 2 | 没问题 | 年龄、法阵成形进度都在刻里推进，画面只读；转动用真实时间 |
| 约 20 个投射物 / GlobalNPC 的 `PreDraw`、`DrawBehind`、`PostDraw` | 只加列表、画图；`BrainPhantom` 的 `borrowedLife` 同帧借还 | 2 | 没问题 | 没有改 `Projectile`/`NPC` 字段，没有随机数 |
| 12 个投射物 PreDraw、GlyphFx、GlyphAssemblyUI | 用 `timeForVisualEffects / 60` 转动 | 4 | 没问题 | 按刻走，不会加速，只是 60 级步进（同原版）；失焦时停 |
| 各 `DrawEffects`（GlyphChill、GlyphHexes、GlyphReactions） | 只改颜色 | 2 | 没问题 | 不生成粒子 |
| 各 `ModifyLight`、`SetSpriteEffects`、`Crystals.PreDraw`、`DiscordTiles.PostDraw` | 只返回颜色/画图 | 2 | 没问题 | 无状态 |
| 各 `ModifyInterfaceLayers` 的层（ArcaneUi、HoverLine、Codex、Research、TrueName、GlyphAssembly、AuraHud） | 只调 `ui.Draw` 或画 HUD | 2 | 没问题（AuraHud 箭头除外，见上） | ArcaneUi 每帧还原/隐藏层，无计时 |
| 各 `UpdateUI`（Codex、Research、TrueName、GlyphAssembly、ArcaneUi） | `ui.Update` 每刻一次 | 3 | 没问题 | 同 ExampleMod |
| GlyphAssemblySystem.cs | `GameUpdateCount % 30` 查危险 | 5 | 没问题 | 暂停时不会变危险，卡住无害 |
| 服务器逻辑（BrokenPathRite、CrimsonTideRite、VeinChainCounter、MountainSeal、GlyphPayloads、AuraSystem、Dissonance、ClientRefunds、GlyphWorldNet、TrueNameSystem 等约 40 处） | `Main.GameUpdateCount` 计窗口、冷却、节流 | 4 | 没问题 | 在刻里用，只与同一端自己的计数比较 |
| RequiemRite、RebindRiteTiers | `Main.time` 判黄昏/黎明 | 4 | 没问题 | 游戏内时间，刻里判 |
| 全仓 | 逻辑里用 `GlobalTimeWrappedHourly` | 4 | 没问题 | 只在画面函数里出现（`AuraNodeFx.Bob` 也只被 Draw 调用） |
| Content/Research/ObservationPrism.cs | `HoldItem`：`!player.mouseInterface` | 1 | 没问题 | 刻里读，本刻 UpdateUI 已设 |
| 全仓 | `Main.mouseText`、`Main.blockMouse`、`IgnoreMouseInterface` | 1 | 没问题 | 本 mod 不设 |
| 暂停（单机自动暂停 / 设置菜单） | 粒子、年龄、生成停；画面转动照走；UI 照常更新 | 5 | 没问题 | 同原版：世界停，界面动 |
| 失焦（单机） | UpdateUI 照跑，输入不更新，世界停 | 5 | 没问题 | 搜索框 `GetInputText` 失焦时原版直接返回原文 |
| 帧跳过 On / Subtle | 每帧都带刻 | 5 | 没问题 | 表现等于 60Hz |

合计：表 42 行，覆盖约 290 处调用点；有问题 11 处，全部已修（另把 HoverLine 的刻计数并入工具）。

## 没做的

- 没给刻驱动的动画加帧间插值（投射物位置、`Age` 淡入淡出）。它们在 240Hz 下是 60 级步进，不会变快、不会多粒子，与原版一致。要更顺滑需要另开一项。
- 原版自己的悬停行、NPC 名在 240Hz 下的表现没改。
- 搜索框失焦后不主动关输入法，保持旧行为。

## 验证

- `dotnet build`：0 错误 0 警告，已打包 Mods\ArcaneResonance.tmod。
- `tools/check_mods_folder.ps1`：通过。
- 改动文件 UTF-8 无 BOM（与 HEAD 一致）、CRLF、0 裸 LF。
- 未进游戏测试。

## 复测步骤

先测带 ★ 的。每项先在 240Hz + 帧跳过"关"下看，再在 60Hz（或帧跳过"开"）下看一遍，两边应一样。

1. ★ 图录搜索框：点进去，看竖线光标约每 1/3 秒闪一次（两种设置一样快）。按住退格，删字速度两种设置一样，不会一下删光。打字时按 P、I 等键不触发游戏热键。
2. ★ 仪式核心：放晶体和书，看它们缓慢悬浮转动。开始仪式时转速变快，但不猛跳；仪式结束时变慢，也不跳。240Hz 和 60Hz 转速一样。
3. ★ 灵气 HUD：手持粉笔站在灵气在变的格子（刚施法或刚净化处），↑/↓ 箭头稳定显示几秒，不闪；换格子后箭头消失。
4. ★ 打开研究台、字形拼装、真名书、图录，把鼠标停在面板上、后面有城镇 NPC 或牌子：面板上不出现 NPC 名字或牌子字，光标样式不变。
5. 图录开着，鼠标在书上，背后有 NPC，按 P：图录关闭，不跳到那个 NPC 的页。
6. 方块悬停字（草药、坩埚等）仍稳定不闪（上轮修复未受影响）。
7. 暂停（开背包自动暂停）时打开图录："下一步"一行正常，面板不卡。
