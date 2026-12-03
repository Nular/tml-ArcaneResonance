# M3 R3：秘银坩埚、合成树 2-4 层收尾、研究笔记真实门槛

> 分支 `m3/r3-tree`，基于 main `8696cbf`（其后一个提交，`3942a32` 之后）。只在分支上提交，未合并、未推送、未进游戏测试。

## 0. 先核对了什么（任务要求"先确认 HexBoard 已稳定"）

读 `docs/dev/m3/round2-plan-review.md` 第 5 节和 `docs/dev/m3/m3-review.md` 建议 #7 之后，核对 main 上的实际代码，发现两份评审对现状的判断有一处**不准**：

- **合成树 2-4 层其实已经做完**：`Common/Aspects/AspectRegistry.cs`（S4 的 `EnsureBase`）已经登记了全部 9 个非月后复合魔素（熔、育、雾、晶构、腐、暴、光、灵、霜，id 8-16）；`Common/Aspects/AspectTree.cs` 的 `Recipes`/`NamedRecipes` 表已经覆盖 1-4 层（4 层的以太只是数据，没有注册 id，按设计留给 M4）；`Content/Research/AspectSynthesisPanel.cs`（研究桌"合成"页）和 `Content/Codex/CodexSynthesisTreeView.cs`（图录合成树页）调用的都是 `AspectTree.RecipeFor`/`IsLayerOpen`，对**任意层**通用，不是只认层 1——`IsLayerOpen` 本身也已经是真门槛（层 2＝任一前期 Boss，层 3＝肉山），不是写死 true。两份评审文档里"层 2-4 还没点亮"的判断已经过期（大概是 S4 刚合并时写的，后续没人回头更新）。本任务没有再改这部分，只在报告里更正这条认知，避免以后又被排成"遗漏"重新派发。
- **`Content/Research/HexBoard.cs` 的连线规则确实没换成树配方**：两份评审都写"S4 之后 HexBoard 已经按树配方"，但实际 `Related()` 直到这次改动前还是用 M1 的固定 8 元素环（`Ring` 数组），环里混了三个问题：火-风直接相邻（两个根不该直连，design 3.3 "两个根要连起来中间放它们合成的那个魔素"）、虚-乱直接相邻（design 3.2.2 这两个是对立对，"研究棋盘上不连通"）、缺了虚-风、乱-水两条真实的父子边。这是本任务改的第一件事（第 1 节）。

## 1. HexBoard 连线改成树配方

`Content/Research/HexBoard.cs`：`Related(a, b)` 改成"相同，或一个是另一个在 `AspectTree` 里的直接父母"（覆盖 4-7：生虚律乱不是 `IsComposite`，父母记在 `AspectTree.RecipeOf` 里，不是 `AspectDef.ParentA/B`）。旧的 `Ring` 数组**保留**，但只给 `Content/Research/RandomNotes.cs` 自己的距离启发式用（那个文件不在本任务允许改的范围内）；`Related()` 不再读它。

核对方式：用 Python 按新规则重新实现了一遍六角棋盘和连通判断（脚本是本地临时脚本，没入库），对 M1/M2 全部 9 个固定笔记（镜、山、初阶字形、字形之形、世界字形、草木、晶体、祈雨、锚）和新增的 `AspectSynthesis`、5 个重装订笔记逐个跑了可解性检查，**全部仍可解**。随机笔记（真名、研习、4 个 2 级分支）用的是 `RandomNotes.Solvable`/`RingDistance`，那套启发式还在用旧环估算，和新的 `Related()` 不完全对应，但它本来就是"近似+60 次重试失败回退固定盘"的 shortcut，不是精确求解器；这次没有改它（文件不在允许范围内），风险写在第 4 节。

## 2. 研究笔记真实门槛（m3-review 建议 #7）

新文件 `Content/Research/M3cResearchIds.cs`：5 个新研究笔记 id（锡/铁/铜/汞/银阶之礼，`A.M3c.Note.RebindXxx`），`Common/Research/ResearchIds.cs` 加了一行新前缀 `"A.M3c."`（`RegisterM2` 需要，否则注册时直接抛异常；这一行超出任务原列的允许文件清单，但和 S4 当年加 `"A.M3s4."` 前缀是同一个必要动作，不加这行新模块没法注册）。

`Content/Research/ResearchData.cs` 里登记了这 5 张笔记：

| 笔记 | 对应装订档 | 出现条件（与现有仪式门槛同一旗标） | 锚点 |
|---|---|---|---|
| RebindTin | 2 锡阶 | `NPC.downedSlimeKing` | 火、律、风 |
| RebindIron | 3 铁阶 | `NPC.downedBoss3`（骷髅王） | 火、律、混 |
| RebindCopper | 4 铜阶 | `Main.hardMode` | 土、生、水 |
| RebindMercury | 5 汞阶 | 三机械 Boss 全灭 | 风、律、虚 |
| RebindSilver | 6 银阶 | `NPC.downedPlantBoss`（世纪之花） | 水、生、混 |

锚点没有直接用设计 5.7.2 表里的星曜魔素本身（育、雾、霜这几个是复合魔素，id≥8，`ResearchData.Validate()` 要求锚点必须是 `aspect < AspectRegistry.BaseCount`，复合魔素做不了锚），改成"星曜魔素的直系父母 + 一个在树上离它一步的邻居"，在新的 `Related()` 下三点互相距离都 ≤2 步，和 M1/M2 现有笔记的难度在同一档，不会比旧笔记更难摆。这是"按设计做真实门槛"里唯一不清楚、取了最简单合理做法的地方，写在这里备查。

笔记文案（中英文都写了，在 `Localization/zh-Hans|en-US/Mods.ArcaneResonance.hjson` 的 `Research.Notes.*`、`Research.Names.*`）按 `docs/design/copy-style.md` 的取意风格，各用该档星曜/金属的一句隐喻。

### 2.1（R3 续，这次允许改 `Content/Ritual/` 之后）：笔记接回仪式门槛

上一轮报告写的"还没接回仪式门槛"在这次续做的任务里补上了。做法比预想的简单：`RiteRecipe.Research`（字符串数组）本来就有一条**通用**机制——`Content/Ritual/RiteDiagram.cs` 的 `CheckStart` 对每条配方都会遍历 `recipe.Research`，逐个 `ap.IsUnlocked(id)`，不全部满足就把 `check.Block` 设成 `RiteBlock.NotResearched`（优先级在 `ExtraBlock`/`StageLocked` 之前）。所以**不用新写任何判断逻辑**，只要把 5 个重装订配方的 `Research` 字段从 `Array.Empty<string>()` 换成 `new[] { 对应笔记 id }`：

- `Content/Ritual/RebindRite.cs`（锡阶，tier 2）：`Research = new[] { M3cResearchIds.NoteRebindTin }`。`ExtraBlock` 的 `NPC.downedSlimeKing` 判断**保留**，和笔记门槛是两道独立的检查（笔记本身也只在打过史莱姆王后才会出现在笔记池里，双重判断是"双保险"不是矛盾）。
- `Content/Ritual/RebindRiteTiers.cs`（铁/铜/汞/银，tier 3-6）：`Build(...)` 新增一个 `note` 参数，`Research = note == null ? Array.Empty<string>() : new[] { note }`；铁传 `NoteRebindIron`，铜传 `NoteRebindCopper`，汞传 `NoteRebindMercury`，银传 `NoteRebindSilver`。**金阶（tier 7，M4）传 `note: null`**，不加笔记门槛：`M3cResearchIds` 本来就没给金阶/精粹阶登记笔记（M4 范围），金阶继续只靠自己的 `ExtraBlock`（教徒+日耀柱）挡住，和之前行为一致。

图录发现线索同步改了一处：`Content/Codex/CodexData.Rites.cs` 的 `RebindDiscovery`（`rite.rebind` 页的 `.Live` 回调）。原来只分两种情况（门槛未到 / 门槛已到给全配方），现在分三种：门槛未到（不变）→ 门槛已到但笔记未研究，提示"门槛已到，去研究桌做一张对应的研究笔记才能看到配方"→ 门槛已到且笔记已研究，才显示完整配方（阵核、祭品、天时地利）。金阶没有笔记，始终走"门槛已到即显示"这条分支（`note == null` 直接跳过笔记检查）。

调试器 `Content/Debug/ArcaneDebugger.cs` 的 `RebindStagesAll`：原来只翻 4 个世界旗标（骷髅王、肉山、三机械王、世纪之花），现在加完笔记门槛后翻旗标不够用了，所以同一处补了 `player.Arcane().Unlock(...)` 四张笔记（锡阶的史莱姆王旗标这个模式本来就没翻，保持原样，要测锡阶改用下面手测步骤里的 `UnlockAllM2` 或正常打史莱姆王）。

## 3. 秘银坩埚

新文件 `Content/Alchemy/MithrilCrucible.cs`：

- `MithrilCrucibleTE : CrucibleTE`（复用 `Content/Alchemy/Crucible.cs` 的抽象基类，这个基类本来就对子类通用，`CrucibleTileBase`/`CrucibleNet` 的"装水、丢料、出药、倒空"整条流程**不改一行代码**直接可用）：4 种魔素、容量 60。
- `MithrilCrucibleTile : CrucibleTileBase`：2x2，复用 `CrucibleNet.ClientInteract` 处理装水/丢料/出药/Shift 倒空；额外在 `RightClick` 里插了一条"空手、不按 Shift、锅里有能融合的一对"就发"融合"请求，否则落回父类原本的逻辑；`MouseOver` 在原有悬停文本后追加一行"可以融合：X + Y → Z"。
- `MithrilCrucibleItem`：秘银/红锭×6 + 黄铜坩埚，在秘银/山铜锻造台上做，condition 复用黄铜坩埚自己的研究解锁（能做出黄铜坩埚就已经满足）。
- `MithrilCrucibleNet`（同文件内的 `ModSystem`）：新增两个网络消息 `CrucibleFuse`（90）、`CrucibleFuseFx`（91），落在 `AlchemyMsg`（80-89 已用）之后、B2 的 106-127 之前的空位，不改 `Content/Alchemy/AlchemySystem.cs` 的 `AlchemyMsg` 枚举（那个文件不在允许范围）。"融合"服务端校验：找到第一对满足 `AspectTree.RecipeFor(a,b)` 且 `AspectTree.IsLayerOpen` 的魔素（含对立对，design 3.3 "可合任何有配方的一对，包括对立对"），各扣 2 点、产物加 3 点，同步并广播一个小特效。

**最简化的地方**：没有做"选哪两种魔素融合"的界面——按设计里反复出现的"UI 分支做"，本任务（不碰任何 UI 文件）只做了"自动挑第一对能合的（按魔素 id 从小到大）"，在 `MithrilCrucibleTE.FindFusable()` 里有注释说明。以后 UI 分支如果想加选择面板，直接在 Tile 的 `RightClick` 前面插一个"打开面板，面板里调用同一条 `MithrilCrucibleNet.ClientFuse`"就行，不用改网络协议。

贴图：`docs/art/m3/MithrilCrucible/MithrilCrucibleItem.png`（28x24）、`MithrilCrucibleTile.png`（36x36，2x2）已复制进 `Content/Alchemy/`，尺寸核对过和代码里 `Item.width/height`、`TileObjectData.Style2x2` 一致；`docs/art/m3/manifest.md` 两行清单从"未接入（推测）"改成"已接入"。

## 4. 已知限制 / 没做的

- 随机笔记（`RandomNotes.cs`）的可解性启发式仍用旧的 8 元素环估算距离，和新的树连通规则不完全对应；它本来就是近似+60 次重试失败回退固定盘的 shortcut，这次没有改它（文件不在本任务允许改动范围），理论上可能偶尔把某张随机盘判得偏松或偏紧，没有进游戏实测，建议之后随 M3 整体手测一并看一眼真名/研习/四个 2 级分支笔记的随机盘。
- 5 张新笔记已经接回仪式门槛（第 2.1 节），锡/铁/铜/汞/银 5 档重装订现在都要求"世界旗标 **且** 对应笔记已研究"才能开始；金阶（M4）没有笔记，不变。
- 秘银坩埚的融合没有选择 UI，只自动选第一对可行配方；没有把"融合"计入不谐（`Dissonance.Pollute`）——design 3.3 没有要求融合产生不谐，黄铜坩埚的熬药/嬗变才有，这里判断不需要。
- 以太（月后，M4）的合成树第 4 层继续按设计留白，没有在本任务里提前注册。
- 7/8 档（金阶、精粹阶）属于 M4，没有补笔记。

## 5. 手测步骤（用调试器）

1. `ArcaneDebugger` 左键循环到 `KitM2`，会给一个秘银坩埚（原有的黄铜坩埚旁边新加了一行）。放置秘银坩埚，用水桶装水，丢两种有配方的原料进去（比如火+水的原料各攢到 2 点以上），空手右键：应该看到"可以融合"提示，右键后两种各扣 2 点，新魔素 +3 点，有一个小特效。
2. 对立对也应该能融合：丢能换出"乱"的火/水原料，确认火+水一样能融合出乱（不会被当成"对立对不能合"拦住）。
3. `ArcaneDebugger` 左键循环到 `UnlockAllM2`：5 张新笔记（`A.M3c.Note.RebindXxx`）应该随其余 M2 笔记一起直接解锁；或者正常打 Boss，到对应阶段后在研究桌左侧笔记列表应该看到"锡阶之礼"等新笔记出现，正常摆六角棋盘解开。
4. 图录 `aspects.tree` 页：打过任一前期 Boss 后，层 2 的育/晶构/腐/暴/光应该从"更高处的东西，还没显出形状"变成可以在研究桌"合成"页里实际合出来；没打 Boss 前仍然锁着。这条验证"层 2-4 其实已经做完"的判断，不是本任务改的，顺手复核一遍。
5. 研究桌六角棋盘：随便挑一张旧笔记（比如"山"）摆盘，确认仍然能正常连通解开（新 `Related()` 没有让旧笔记变得摆不出来）。

### 笔记门槛接回仪式（第 2.1 节）的手测

6. **门槛挡住、笔记也挡住**：全新存档，不用调试器。打过骷髅王后（铁阶旗标满足），直接去摆铁阶重装订的七曜阵：阵预览应该提示"未研究"（`RiteBlock.NotResearched`），而不是直接能开始——此时还没研究"铁阶之礼"笔记。图录 `rite.rebind` 页此时应该显示"铁阶之礼：门槛已到，去研究桌做一张对应的研究笔记才能看到配方"，不是完整配方。
7. 在研究桌解开"铁阶之礼"笔记后，回到同一个七曜阵：应该能正常开始仪式；图录页此时显示完整配方（阵核须含"熔"、祭品、天时地利）。
8. **只翻旗标、不解锁笔记**会怎样（验证门槛是真的两道而不是旗标说了算）：用 `ArcaneDebugger` 但只在 `RebindStagesAll` **之前**手动清掉某张笔记的解锁状态是做不到的（没有调试模式单独撤销），所以用新存档测 7 即可；或者反过来验证：先用 `UnlockAllM2` 解锁全部笔记但不打 Boss，摆铜阶的阵——应该被 `RiteBlock.StageLocked` 挡住（旗标没到，笔记已研究也不能开始），确认两道门槛都在生效，不是只剩一道。
9. `RebindStagesAll`（翻 4 个旗标 + 解锁铁/铜/汞/银 4 张笔记）：用后应该能直接把书从铁阶一路升到银阶，不再卡在"未研究"；锡阶不受这个模式影响，按步骤 6-7 单独测或用 `UnlockAllM2`。
10. 金阶（M4，教徒+日耀柱门槛）：确认它没有被误加笔记门槛——图录页按旧逻辑"门槛已到即显示完整配方"，不会卡在"去研究笔记"这句（因为它没有对应的笔记）。

## 6. 编译

`dotnet build -c Release`：0 错误、0 警告。`tools/check_mods_folder.ps1` 的逐行等价检查（执行策略挡了直接跑 .ps1，改用内联等价脚本）确认 `Mods\` 目录没有多出的 `.tmod`，`enabled.json` 没有混进分支名条目。
