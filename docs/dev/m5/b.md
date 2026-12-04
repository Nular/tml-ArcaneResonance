# M5 B 组报告：图录与界面

> 分支 `m5/b`，起点 main `6b18577`，提交前缀 `M5-B：`。没进游戏，没推送。
> 编译：`dotnet build --no-incremental` 0 error CS、0 warning CS；`python tools/codex_check.py` 0 ERROR 0 WARN（188 页，中英各 1320 键）。
> 编译前查过没有别的 `dotnet` 在跑；编完 `dotnet build-server shutdown`；`Mods\` 里只有 `ArcaneResonance.tmod`（时间戳 5:13:31 是本分支的版本，**集成者要重新打包 main**）。
> 本组**没有改任何游戏数值**，所以没有"数值变更表"；改的只有界面、图录可见性和检查脚本。

## 1. 改了什么（对应 plan 2.3 B 行 ①–⑦）

| # | 项 | 结果 | 文件 |
|---|---|---|---|
| ① | 四柱合页界面类 | 新类 `PillarSpreadView`（560×400，底图 `Content/UI/PillarSpreadPage.png` 复制自 `docs/art/m4/Codex/`），5 个圆圈（4 柱＋天穹封印）、4 条线，圆圈悬停出小卡（秘印名、魔素对、本事件取没取、克制一句）。接口见第 3 节 | `Content/Codex/PillarSpreadView.cs`、`CodexPanel.cs`、`CodexEntry.cs`、`CodexSystem.cs`、`Codex.hjson`（`UI.Spread.*`，中英） |
| ② | 三态核对 | 调试器动作"图录：按当前进度列各章 隐藏/待解锁/已解锁 页数"（单人用），并核 r4-codex 三条规则；新增离线脚本 `tools/codex_reveal.py`（起手状态与"打开某页会拖出哪些页"）。**核出两处与"教徒前应看不到三页"不符，已修**（第 2 节）；`guide.glossary` 一次浮出太多页，已改正文（43→36 页待解锁） | `Content/Codex/CodexDebug.cs`、`CodexPlayer.cs`、`CodexEntry.cs`、`CodexData.M5B.cs`、`tools/codex_reveal.py`、`Codex.hjson` |
| ③ | 字体与缩放 | 研究桌、合成页、真名之书、字形装配、图录合成树的文字全部改缩放 1，行高取整（按实测 `UiDraw.LineHeight(1)` 算），落点取整；放不下的文字改成"截断加省略号"，不再缩小；`BrassButton` 默认缩放 1 且不再缩字 | `Common/UiKit.cs`（新 `UiDraw.Border`）、`ResearchPanel.cs`、`AspectSynthesisPanel.cs`、`TrueNameBook.cs`、`GlyphAssemblyUI.cs`、`GlyphAssemblyFrame.cs`、`CodexSynthesisTreeView.cs` |
| ④ | 重叠审计 | `tools/ui_layout_audit.py` 按代码里的公式把各面板在 1366×768、1920×1080（界面缩放 1 与 1.45）、行高 24 与 30 下各算一遍；结果见第 4 节 | `tools/ui_layout_audit.py` |
| ⑤ | 补 `See` | 7 页都有引出了（第 5 节） | `Content/Codex/CodexData.M5B.cs`、`CodexData.cs`（加一行 `M5B();`） |
| ⑥ | `codex_check.py` 补查 `Brief` | 缺 `Brief` 报 WARN、空的或超长（中文 40、英文 120）报 ERROR；现状 188 页全有，最长 30 / 115 | `tools/codex_check.py` |
| ⑦ | 新方块悬停行 240 Hz 复核 | 读码核对，0 处问题（第 6 节） | 无改动 |

## 2. 三态核对的发现（②）

对照 `r4-codex.md` 第 1 节三条规则，读 `CodexPlayer.Reveal/RevealFrom/IsVisible`，用 `tools/codex_reveal.py` 在起手状态（只有无 `.Locked` 的 13 页打开）下算：

| 发现 | 处理 |
|---|---|
| 三条规则的实现与文档一致：开着的页的关键词、`See`、路线步骤链接浮出；有开着页的章，下一页浮出；`guide` 章永远可见；一章没有可见页就不列 | 无需改 |
| **与"教徒前应看不到月总、四柱、星核晶三页"不符**：`arcana.overview` 的 `See` 直接指向 `arcana.skyseal`、`arcana.pillar`；`alchemy.fuse` 指向 `alchemy.starcore`；`arcana.basics` 的正文里有"唤引铃座""三星同照"。所以第一次翻开秘仪总览，这三页就变成"待解锁"露出题目 | 新增 `CodexEntry.RevealOnly(gate)`：门没开时页面不能变成"待解锁"（自己的解锁条件不受影响）。三页的门是 `NPC.downedAncientCultist`（`CodexData.M5B.cs`）。教徒倒下后它们照旧规则浮出。`CodexPlayer.GateSig` 让目录在门开时重建 |
| **`参见` 列表会泄露隐藏页的标题**：`BuildBlocks` 对 `Related` 不看可见性，一页的"参见"里会列出隐藏页（带锁标记），点不开但标题已露 | 现在只列可见页；一页的"参见"都隐藏时连小标题也不画 |
| 起手就有 43 页待解锁（`guide.glossary` 正文一次点到 36 个关键词） | 改 `guide.glossary` 正文（中英）：保留魔素、魔素点、灵气、不谐、笔记、字形六条，去掉装订、阵件、秘仪、签名、克制、残印、适应，换成一句不含关键词的"更靠后的行话，等你第一次碰到，它们的页会自己浮上来"；并把"不谐""笔记"两条里的"仪式、炼金、配方、秘仪"换成不含关键词的说法。起手待解锁 43→36 |

起手状态（`python tools/codex_reveal.py`）：188 页，起手已开 13，待解锁 36，隐藏 139。剩下 36 页里，来自**始终开着的页**的还有：`settings.server` 的正文点到 天象仪式、不谐地、产能花、弹幕等；`aspects.points` 点到 血月、日食；`records.arcana` 点到 克苏鲁之眼、真名之书。这些是别的页（`settings.*` 在主 `Codex.hjson`，我没动），写进"建议"。

## 3. 四柱合页：给 C 的接口（①）

| 项 | 内容 |
|---|---|
| 类 | `ArcaneResonance.Content.Codex.PillarSpreadView`（internal，`UIElement`，560×400）。开在图录书上，作为书的子元素，放在书正中、不出屏（`PlaceAround` 把它夹回屏内） |
| **页面入口（C 在 `arcana.pillar` 的数据文件里加一行）** | `.PillarSpread()`：`E("arcana.pillar", "arcana")...PillarSpread();`。该页正文末尾（"来路"之后、"路线"之前）就多一个按钮，标签读 `UI.Spread.Open`（hjson 里没有这个键就不画按钮，和小标题同规矩） |
| 从代码里打开 | `CodexUISystem.OpenPillarSpread()`（图录没开就先开，再开合页）。合页自己的"合上"按钮关；重开图录时自动合上 |
| **"本事件已领取"的标志（C 必须接）** | 静态类 `PillarSpreadState`（`ModSystem`）：`PillarSpreadState.Mark(int row)`，`row` 是 `PillarResonanceRite.Rows` 的下标（0 日耀、1 星旋、2 星云、3 星尘）。**单机直接发放时**和**联机时客户端收到 `EmberGrant` 消息时**各调一次。月亮事件一结束（`!NPC.LunarApocalypseIsUp`）标志自动清零；不存档，不读背包 |
| 三态 | 已领取＝柱色亮圈；未领取＝灰圈加灰罩；天穹封印圈在四根都领取前是灰的小卡写"待解锁"，四根齐了变金 |
| 文字键 | `UI.Spread.Open / Close / Pair / Granted / NotGranted / Counter / SealPendingTag / SealPending / SealReadyTag / SealReady`（`Codex.hjson` 主文件，中英都有）。"克制一句"里的百分数读 `PillarShield.Fraction`；秘印名读 `Lang.GetItemNameValue`；魔素名读 `AspectRegistry`；封印名读 `arcana.skyseal` 页标题。**C 改了盾的 25% 不用改我的文字** |
| 调试入口 | 调试器动作"图录：开四柱合页，每按一次多点亮一根柱（四根都亮后清零）"，不用开月亮事件（`PillarSpreadState.Forced`） |
| C 还要做的 | ① `arcana.pillar` 加 `.PillarSpread()`；② `EmberGrant` 处调 `PillarSpreadState.Mark(row)`；③ 图录里写一句合页的说明（我没动那两页的数据文件和文字）；④ `arcana.skyseal` 页如要放入口同理加 `.PillarSpread()` |

## 4. 重叠审计结果（④，`python tools/ui_layout_audit.py`）

**前提**：原版 MouseText 字体的行高（`UiDraw.LineHeight(1)`）没人量过，字体文件压缩，这里读不出。审计按 24 和 30 两个行高各算一遍（原版可能落在这个范围）。公式抄自代码；改一边要改另一边。

| 面板 | 1366×768（缩放 1） | 1920×1080（缩放 1） | 1366×768（缩放 1.45，界面 942×529） | 备注 |
|---|---|---|---|---|
| 图录（书） | 通过；左栏列表够 4 行以上，页眉不压分隔线，书不出屏 | 通过 | 通过；行高 30 时左栏列表只够 3 行（142 px），能用 | 目录行、"下一步"条、搜索框都按实测字高排，无叠 |
| 四柱合页 560×400 | 通过 | 通过 | 通过（屏高 529 ≥ 416） | 界面缩放 ≥ 1.8 时屏高 < 416，上下被截（已知限制） |
| 研究桌 | 通过：六角盘区高 ≥ 231、宽 284 ≥ 254；托盘每格 24 px，3 位数字 21 px 放得下 | 通过 | 通过（桌高 440，六角盘区余 13 px 起） | 托盘加高到 `56 + 行高`（原固定 72），右栏按钮高 `max(28, 行高+6)`；右栏文字区可滚 |
| 合成页 | 通过 | 通过 | 通过（最小高 300→340） | 按钮与槽位按字高排 |
| 真名之书 | 通过 | 通过 | 通过 | 线索、提示、反制计数各占一行，超宽截断 |
| 字形装配 | 3 行以内通过；行高 24 时 4 行也通过，行高 30 时 4 行差 36 px；6 行（装订到银阶以上）都放不下，差 88–136 px | 通过 | **放不下**（可用高 333，最小配置也要 508+） | 旧版在 1366×768 下 ≥ 3 行槽位也放不下（旧公式 4 行约需 633，可用 572），所以不是新增的缺陷，只是边界略有移动；见下 |
| 洞见 HUD / 灵气 HUD | 彼此不叠：洞见图标 y 41–69，灵气行 y 81 起；灵气行居中，最宽约 500 时右缘 ≈ 930，在原版生命条（x ≳ 1066）左边 | 通过 | **水平位置错**（见下"需集成"） | 只核对，没改 |

字形装配的做法（因为文字变成一整行高）：①面板最宽 700→860，调色板每列多放一格，调色板变矮；②行名挪到格子左边的一列，不再单占一行，激活页改用金色字加金色竖条（原来的"（激活）"字样不再画，列宽只有"页 6"那么宽）；③`Fit()` 先让帮助文字让位（4 行→2 行→0），再让预览行数让位（5→3→2→1），再缩格子；预览块现在总是预留行数，面板高度不会随页内容跳。预览行（释放行）和编排数字各占各的位置，不再叠。

**需集成 / 建议（不是我的文件，或计划说不改）**：

1. **灵气 HUD（`Content/Ritual/AuraHud.cs`，归 C）和洞见 HUD（`Content/Research/Insight/InsightHud.cs`，我的文件但计划写"不改位置算法"）都用 `Main.screenWidth / 2` 居中，而它们画在 `InterfaceScaleType.UI` 层，坐标是界面单位**。界面缩放 ≠ 1 时（用户截图里是约 1.45）它们不在屏幕正中，偏到右侧，极端时出屏。改法是一行：`Main.screenWidth / 2f` → `Main.screenWidth / Main.UIScale / 2f`，截边夹取同样用 `Main.screenWidth / Main.UIScale`。我没改（计划明令洞见 HUD 不改算法，灵气 HUD 归 C）；**建议集成者或 C 在本轮改掉**，一处各一行。
2. 字形装配在界面缩放 1.45 下放不下（旧版同）。若用户常开 1.45，要给面板加滚动，不是 M5 的"修、换、接"范围，列入建议。
3. 非我的文字：`settings.server`、`aspects.points`、`records.arcana` 的正文把后期页（天象仪式、血月、日食、真名之书…）在起手就点成了"待解锁"。要压的话改这三页的正文（我没动，怕误改文案）。

## 5. 补 `See`（⑤）

写在 `Content/Codex/CodexData.M5B.cs`，在 `CodexData.Register` 末尾调 `M5B()`（`CodexData.cs` 加了一行，这个文件没有写进 2.4 的归属表，按"逻辑类"归我；集成时看一眼）。用脚本重新解析 `.See(...)` 和路线步骤链接，实际无引出的是 6 页（`arcana.brain` 已被路线页 `guide.route_arcana` 的步骤 s4 引出，t6-review 只数了 `See`）；7 页都补了：

| 页 | 由谁引出 |
|---|---|
| `guide.home` | `guide.glossary` |
| `guide.route_alchemy` | `guide.home` |
| `arcana.brain` | `arcana.overview` |
| `research.n_glyph3` | `research.notes` |
| `herbs.lingering` | `herbs.basics` |
| `settings.client` | `settings.server` |
| `settings.debug` | `settings.client` |

## 6. 新方块悬停行 240 Hz 复核（⑦）

读 `HoverLine`、`FrameClock` 和全部 `MouseOver` 覆盖。M4 新增的方块：`PhilosopherCauldronTile`、`MithrilCrucibleTile`（都走 `CrucibleTileBase.MouseOver`，里面调 `HoverLine.Remember()`，子类再往 `cursorItemIconText` 末尾追加行，层在下一帧的保存点读到完整文字）、`SummonBellTile`、`SkyDiscTile`、`BrokenPathStoneTile`、`BurstPedestalTile`、`ChainStakeTile`、`AnchorPileTile`（都继承 `PedestalTileBase`，`MouseOver` 里 `Remember`；没有仪式事件的基座本来就不设光标行，没东西要保）。**没有任何 `MouseOver` 覆盖绕过 `Remember`**，也没有在 `Draw` 里推进状态。游戏内 240 Hz 没测。

## 7. 手测怎么看（给集成者并入统一清单）

| 编号 | ★ | 入口 | 预期 | 最早可测进度 |
|---|---|---|---|---|
| B-1 | ★ | 调试器"图录：开四柱合页…"，连按 5 次 | 合页开在书正中，不出屏；每按一次多亮一根柱的圈（日耀橙、星旋青、星云粉、星尘蓝）；四根亮后天穹封印圈变金；第 5 次清零；悬停每个圈出小卡，卡不被屏边或书边切；"合上"按钮能关；点书外的 P 键关书时合页一起关 | 开局（不需月亮事件；单人） |
| B-2 | ★ | 起手新档，翻图录 | 目录里看不到 `arcana.skyseal`、`arcana.pillar`、`alchemy.starcore`（搜它们的名字也搜不到）；任何页的"参见"里也没有它们 | 开局 |
| B-3 | ★ | 打败月亮教徒后翻图录（可用调试器设 `downedAncientCultist`） | 三页变成"待解锁"露出题目；目录自动重建（不用重开图录） | 教徒后 |
| B-4 | ★ | 调试器"图录：按当前进度列各章 隐藏/待解锁/已解锁 页数" | 聊天里列各章三态页数、三页状态，最后一行"三条规则核对：0 处违反" | 开局（单人） |
| B-5 |  | `guide.glossary` 页 | 只有六条词条加一句"更靠后的行话…"；点开后目录里没有一下涌出十几页 | 开局 |
| B-6 | ★ | 研究桌、合成页、真名之书、字形装配，1366×768 与 1920×1080，界面缩放 100% 与 145% | 文字笔画粗细一致、不糊；没有文字叠在别的文字或格子上；托盘里的魔素点数在宝石下面；字形装配 2–3 行槽位时全部放得下；放不下时先看不到帮助文字、再看不到更多预览行 | 研究桌：开局；字形装配：做出字形书之后；真名之书：打一个 Boss 后 |
| B-7 |  | 字形装配：激活页的行 | 行名在格子左边，激活页是金色字加金色竖条；锁着的最后一行文字占整行宽 | 字形书之后 |
| B-8 |  | 图录合成树页 | 未知节点里是一个"？"，不是被挤出圈的"?+?"；悬停小卡仍写"？＋？"加提示 | 研究"合成"笔记之后 |
| B-9 |  | 新方块悬停行（贤者之釜、秘银坩埚、唤引铃座等），240 Hz 屏，帧跳过关 | 悬停文字不闪 | 各自出现之后 |
| B-10 |  | 英文界面开研究桌和字形装配 | 标题牌随标题变宽（原来固定 112）；按钮、笔记名超宽时是"..."，不缩字 | 开局 |

## 8. shortcut 清单

- `ui_layout_audit.py` 的字形装配行数、预览行数是假设；行高 24/30 是假设（没人量过 MouseText 的 `LineSpacing`）。游戏内一次测就能定，定了改脚本的默认值。
- 合页状态标志只在本机内存里，重连或重进世界会丢，显示"未领取"（计划已写明）。
- 合页固定 560×400 不缩放；屏高 < 416（界面缩放 ≥ 约 1.8）时被截。
- 魔素托盘每格 24 px 宽，数字 ≥ 4 位会压到邻格（现在点数不会那么大）。
- 字形装配的"（激活）"字样不再画；激活页只靠颜色和竖条（色弱玩家不友好，要的话补小图标）。
- `PreviewHeight` 总是预留行数，没有预览的页下面会有一块空。
- `codex_reveal.py` 只有中文关键词（别名表是中文），英文只按标题。
- 三个晚期页的门只看 `NPC.downedAncientCultist`；以后再有要藏的页，在 `CodexData.M5B.cs` 的数组里加 id。

## 9. 没查 / 风险

- **没进游戏**：所有版面数字是算的；最可能要调的是字形装配（行高 30 时 4 行槽位在 1366×768 放不下）和研究桌托盘加高后六角盘区的余量。
- 没测联机（本组全是客户端界面）。
- `CodexData.cs` 加了一行调用（不在 2.4 归属表里）。
- 本组的 `Mods\ArcaneResonance.tmod` 是 `m5/b` 的版本，集成者合并后重新打包。
