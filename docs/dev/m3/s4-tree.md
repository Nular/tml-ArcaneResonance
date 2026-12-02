# M3 S4：魔素合成树第 1 层

分支 `m3/s4`，worktree `C:\Dev\projects\misc_prj\tml_prj\ArcaneResonance-wt\s4`，从 main（6e64c9a，已含 S1、S2）开出。
按 `docs/design/m3-systems.md` 第 3.1-3.3 节、3.2.1（配方表）、3.2.2（对立）、3.6（连带）和第 7 节 S4 行实现：
树配方表（14 个，第 2-4 层只登记数据不开放）、对立 5 对、研究桌"合成"页、`DiscoveredAspects`、图录合成树页第 1 层、签名匹配的展开上限、`CrystalData.HasPart`/`Satisfies`、7 个新魔素图标接入。
`dotnet build --no-incremental`：0 error CS，0 warning CS（打包阶段也跑了一遍 `AspectRegistry`/`ResearchData.Validate`/`CodexRegistry.Finish` 等加载期校验，没有抛异常）。**没进游戏测，没测联机。**

## 范围与实现

- **树配方表**（`Common/Aspects/AspectTree.cs`，新）：14 个配方（层 1 六个：生＝水＋土、虚＝土＋风、律＝火＋风、乱＝火＋水、熔＝火＋土、雾＝水＋风；层 2 五个：育＝生＋水、晶构＝土＋律、腐＝生＋虚、暴＝风＋乱、光＝火＋律；层 3 两个：灵＝腐＋雾、霜＝晶构＋水；层 4 一个：以太＝光＋灵，M4 未登记 id）。生虚律乱（id 4-7）**不**变成 `AspectDef.IsComposite`（设计 3.1 #2），它们的配方只存在这张表里，不碰 `AspectRegistry.Combine`。`AspectTree.IsLayerOpen(layer)` 本轮硬编码只对层 1 返回 true，层 2-4 的配方和对立数据已登记但不可合成（设计"只登记数据，不开放"）。
- **新魔素注册**（`Common/Aspects/AspectRegistry.cs`）：在 `EnsureBase` 里追加 7 个复合（id 10-16，顺序 雾、晶构、腐、暴、光、灵、霜，和 `Content/UI/Aspects.png` 新增帧顺序一致）。熔(8)、育(9) 不动。灵、霜的父母本身是复合，注册顺序保证父母先于子节点存在。
- **对立 5 对**：`AspectTree.Opposites`（火⇄水、土⇄风、熔⇄雾、生⇄律、乱⇄虚），本次只作数据登记和 `AreOpposite` 查询，没有接到坩埚中和或镶嵌（design 3.3 坩埚/4.5 都是 E2，不在本次范围）。
- **签名匹配**（`Content/Ritual/Signatures.cs`）：`Signatures.Match`/`AddBase` 改成最多累计 3 个基础魔素（父母 A 的展开先取，父母 B 补到 3 为止），避免 3 层复合（如灵→腐＋雾→生·虚·水·风）变成万能阵核。M2 唯一会命中的组合（熔·律＝火·土·律，刚好 3 个）不受影响，**没有改动任何既有签名的匹配结果**（熔展开 2 个 + 一个精确基础 = 3，未触发上限）。
- **`CrystalData.HasPart`/`Satisfies`**（`Common/Data/CrystalData.cs`，新方法）：`HasPart(a)`＝`Has(a)` 或某个槛是复合且直接父母含 `a`；`Satisfies(x)`＝`Has(x)` 或两个槛正好是 `x` 的两个直接父母。`Has` 本身未改一行。这两个方法本次只新增，没有调用点改成用它们（书芯匹配属于 BookCore/SpellCaster，design 3.3 的"匹配"行不在用户给我的范围内，留给动那些文件的任务）。
- **`DiscoveredAspects`**（`Common/Players/ArcanePlayer.cs`）：玩家数据新增 `HashSet<string> DiscoveredAspects`，随存档（`core.player`，新增 `discovered` 列表，`SaveVersion` 未变，旧档读到空集合）、不联机同步（design 2.6/3.3）。`DiscoverAspect(id)`/`HasDiscovered(id)` 两个帮助方法。
- **研究笔记"初音"**（`Content/Research/S4ResearchIds.cs` 新；`Content/Research/ResearchData.cs` 追加）：复用 `NoteHerbs` 验证过的棋盘形状（同样的锚点格和封锁格，只换锚点魔素为火水土），开局可做，完成后解锁层 1 的合成。`Common/Research/ResearchIds.cs` 的 `M2Prefixes` 追加了 `"A.M3s4."` 一行（M3 之前没有自己的前缀桶，复用现成的注册/校验机制比新建一套更省）。
- **研究桌"合成"页**（`Content/Research/AspectSynthesisPanel.cs`，新；`Content/Research/ResearchUI.cs`、`ResearchPanel.cs` 接入）：研究桌面板新增"合成"按钮切到这一页；两个魔素槛（左键循环选、右键反向），各需 2 点，命中配方且层已开放则扣 4 点、给 3 点新魔素并标记发现，否则按"没有反应""更高处的东西还没显出形状""两格各需 2 点"分别提示。**完全走客户端本地数据**（`AspectPoints`/`DiscoveredAspects` 本来就是个人、不同步的数据，design 2.6/3.3），不需要新网络消息，不需要服务端校验。
- **图录合成树页第 1 层**（`Content/Codex/CodexEntry.cs` 新增 `.SynthesisTree()` 标记；`CodexPanel.cs` 新增 `Kind.Tree` 分支；`CodexSynthesisTreeView.cs` 新；`CodexData.Research.cs` 追加条目 `aspects.tree`）：背景只有纸面和装饰边框（`docs/art/m3/CodexTree/SynthesisTreePage.png`→`Content/UI/SynthesisTreePage.png`），18 个节点（4 根＋6＋5＋2＋1）由代码按比例坐标画：已发现显示配方图标和名字，悬停卡显示"为什么"；层 1 已解禁但未发现显示"?+?"，悬停给暗示（不点名父母）；未研究笔记或层 2-4 一律灰方块，悬停给统一的"更高处的东西，还没显出形状"。节点坐标是第一版比例布局，不是最终像素位置，留给 UI 分支精修（见"已知限制"）。
- **新魔素图标**（`tools/art/m3_s4_aspects_sheet.py`，新脚本；`Content/UI/Aspects.png` 400×44→680×44）：把 `docs/art/m3/Aspects/Aspect_{Mist,Crystalline,Decay,Storm,Light,Spirit,Frost}.png`（各 40×44）按注册顺序追加到现有 10 帧之后，变成 17 帧。`ResearchPanel.DrawGem` 的帧数判断从 `aspect < 10` 改成 `aspect < GemFrames(17)`。合成树底图直接复制到 `Content/UI/SynthesisTreePage.png`（放进 UI 贴图目录，复用现有 `UiTex.Get`，不用猜路径）。
- **调试器**（`Content/Debug/ArcaneDebugger.cs`，只追加）：新增 `AspectSynthKit` 模式，一键研究"初音"并给四根元素各 20 点，方便手测层 1 的 6 个配方。

## 改动文件

- `Common/Aspects/AspectRegistry.cs`：追加 7 个复合注册
- `Common/Aspects/AspectTree.cs`：新，树配方表、对立表、层开放判断
- `Common/Data/CrystalData.cs`：新增 `HasPart`、`Satisfies`
- `Content/Ritual/Signatures.cs`：`Match`/`AddBase` 加 3 个基础魔素的上限
- `Common/Players/ArcanePlayer.cs`：新增 `DiscoveredAspects`
- `Common/Research/ResearchIds.cs`：`M2Prefixes` 追加 `"A.M3s4."`
- `Content/Research/S4ResearchIds.cs`：新，笔记"初音"的 id
- `Content/Research/ResearchData.cs`：追加笔记"初音"
- `Content/Research/ResearchText.cs`：追加合成页/笔记的英文兜底文本
- `Content/Research/ResearchPanel.cs`：新增"合成"按钮和布局；`DrawGem` 帧数 10→17
- `Content/Research/ResearchUI.cs`：`AspectSynthesisPanel` 的打开/返回
- `Content/Research/AspectSynthesisPanel.cs`：新，合成页 UI
- `Content/Codex/CodexEntry.cs`：新增 `.SynthesisTree()` 标记
- `Content/Codex/CodexData.Research.cs`：追加条目 `aspects.tree`，`aspects.ring` 追加一条 `See`
- `Content/Codex/CodexPanel.cs`：新增 `Kind.Tree` 分支
- `Content/Codex/CodexSynthesisTreeView.cs`：新，合成树页的画法
- `Content/Debug/ArcaneDebugger.cs`：只追加 `AspectSynthKit` 模式
- `Content/UI/Aspects.png`：400×44 → 680×44（追加 7 帧）
- `Content/UI/SynthesisTreePage.png`：新（合成树页底图）
- `tools/art/m3_s4_aspects_sheet.py`：新，生成上面的 Aspects.png（可重跑）
- `Localization/zh-Hans/Mods.ArcaneResonance.hjson`：`Aspects` 块追加 7 个 `DisplayName` 和 `Tree` 子块（为什么/暗示/锁定文案）；`Research.Table` 块追加 `Synth*`；`Research.Notes` 块追加 `AspectSynthesis`
- `Localization/zh-Hans_Mods.ArcaneResonance.Codex.hjson`：`Entries.aspects` 块追加 `tree` 条目

编码：全部 UTF-8 无 BOM、CRLF、裸 LF 为 0（新文件和改动过的既有文件都核对过，用 `UTF8Encoding($false)` 规范化）。

## 已知限制 / 风险

- **节点坐标是第一版比例布局**：`CodexSynthesisTreeView.Nodes` 的 18 个 `(Fx, Fy)` 是估算位置，不是按最终像素画出来的构图；节点画成实心方块，不是圆（代码注释标了 shortcut）。按设计"背景只有纸面和装饰边框，圆和线都由代码画"的要求，这版代码画了方块当圆，交给 UI 分支精修。
- **`CrystalData.HasPart`/`Satisfies` 本次只新增方法体，没有改任何调用点**：书芯"同魔素"匹配（`BookCore.cs`、`SpellCaster.cs`）仍用旧的 `Has`，因为那两个文件不在本次任务范围内，也没有被要求改。
- **对立 5 对只是数据**：没有接到坩埚中和、镶嵌不能同装、研究棋盘连线（这些分别是 E2 和一般的研究桌连线改造，design 3.6 写明连线归 E2，没有改 `HexBoard.cs`）。
- **层 2-4 完全不可达**：`AspectTree.IsLayerOpen` 硬编码只对层 1 返回 true；没有接 Boss 旗标和月后旗标（那些旗标是为以后解锁用的，design 表里写了，但本轮"只登记数据，不开放"，所以没有现在就接上判断逻辑，免得在没有对应效果/图标用途时打开一个空壳）。
- **研究笔记"初音"复用了 `NoteHerbs` 的棋盘形状**（同样的锚点格、封锁格），只换了锚点魔素，图上和"草木"笔记长得一样；这是为了保证一定能通过 `ResearchData.Validate()` 的连通性检查，没有单独设计新棋型。
- M2 存档里已有的晶体、阵核、签名结果：核对过展开逻辑后应不受影响（新增的 7 个复合不会被任何 M2 内容引用到），但这是静态推理，没有用真实旧存档跑一遍。
- **打包会产生本地 `s4.tmod`，不是 `Mods\ArcaneResonance.tmod`**：worktree 目录直接叫 `s4`，和 S2 报告记录的现象一致；`ArcaneResonance.tmod` 本身没被覆盖。

## 手测步骤（照第 7 节 S4 那行）

准备：服务器设置打开"调试工具"（DebugTools）。

1. 用调试器切到 `AspectSynthKit` 模式并左键使用：确认聊天提示"研究完成：初音"，背包/研究点数里火水土风各 +20（原有的 `AspectPoints` 模式按钮如果用过要注意叠加）。
2. 打开研究桌，点右侧"合成"按钮切到合成页；左键两个槛位循环选择，右键反向循环；确认悬停有魔素名和点数的提示卡。
3. 选火＋水（乱的配方）点"合成"：应提示"合出了混"（乱），火水点数各 −2，混（乱）点数 +3；再合一次应仍能成功（点数够的话）。
4. 选火＋土点"合成"：应提示"合出了熔"；选土＋风应提示"合出了虚"；选火＋风应提示"合出了律"；选水＋土应提示"合出了生"；选水＋风应提示"合出了雾"（新魔素，确认弹出的是新图标，不是灰格）。
5. 选两个没有配方的组合（例如火＋生）：应提示"没有反应"，点数不变。
6. 选一个层 2 的组合（例如土＋律，凝成晶构）：应提示"更高处的东西，还没显出形状"，不扣点数（这是"只登记数据不开放"的体现）。
7. 打开图录，进"魔素"分类的"合成树"页：根节点（火水土风）应显示图标；已经合成过的（按步骤 3-4）节点应显示图标和名字，悬停显示"为什么"一行；还没合成的层 1 节点（生、虚、律、乱、熔、雾中没做过的）应显示"?+?"，悬停显示暗示；层 2 以上的节点应是统一的灰方块，悬停显示统一的锁定提示。
8. 不研究"初音"直接去图录"合成树"页（新角色或新存档）：层 1 的全部节点应显示为灰方块（不研究笔记时等同未解禁）。
9. 退出重进存档，确认 `DiscoveredAspects` 不丢（已发现的节点仍显示图标，不退回"?+?"）。
10. 用调试器确认 M2 旧内容不受影响：给一颗熔·律晶体（`Crystal` 模式）在克眼的镜光帷幕秘仪上测试，应仍能正常触发克制（签名匹配的 3 个上限对熔·律这种 2+1=3 的组合没有影响）。

以上 10 步本次均未在游戏里执行（这是代码交付，不是手测环节），留给下一步真正进游戏验证。
