# M3 第二轮计划只读评审：字形组合 / 书槛 / 阵心回显 / 删迁移 / 并行调度

> 只读评审，未改代码、未建分支、未编译打包、未提交、未推送。评审对象：chat-103 拟派发的 R3b 三项并行任务（字形组合设计/Opus、阵心回显+删一次性迁移/Sonnet、秘银坩埚+合成树2-4层+研究笔记门槛/Sonnet）。对照现状：main `47fd0be`，`docs/design/m3-systems.md`（v4）、`docs/dev/m3/m3-review.md`（S1-S5 的既有评审）、`docs/dev/worktree-rules.md`，以及 `Content/Glyphs/`、`Content/Ritual/RiteCore.cs`、`Content/Inlay/`、`Common/Casting/SpellBalance.cs`、`Common/Casting/SpellChain.cs`、`Common/Casting/Glyph.cs`、`Common/Data/InlayData.cs`、`Content/Ritual/RebindRiteTiers.cs` 的现状代码。

## 0. 先纠正一个前提：书升阶加槛已经实现，不是待办

用户原话"书升阶应当也增加槛位"，但这件事在 M3 S1（提交 `5c76bce`）已经做完：`Common/Casting/SpellBalance.cs:33` 的
`SlotsNow(tier)`：装订 1 仍按 M2 的世界旗标（打过前期 Boss 前 3 槛，之后 4 槛，不退步）；2-3 阶 = 4 槛；4-5 阶 = 5 槛；6-8 阶 = 6 槛，与设计 5.2 节的表完全一致。`Content/Glyphs/GlyphBook.cs` 里所有读槛位的地方（`CanUseItem`、`UseItem`、`RightClick`/`CyclePreset`、`ModifyTooltips`）和 `Content/Glyphs/UI/GlyphLayout.cs` 的 `Slots()` 都调用的是这同一个 `SpellBalance.SlotsNow(tier)`，书的 `Tier` 一旦被 `TryRebind` 提高（无论是调试器手动设档，还是以后的重装订仪式），槛位数会立即跟着变，不需要再写代码联动。

**必改**：R3b 的任务简报里要写清这一条，告诉 Opus 和两个 Sonnet worker——槛位数量已经随装订阶自动变化，不要重新设计或重复实现"升阶加槛"。当前目前排出的 R3b 三项清单里本来就没有单列"书槛"这一项，和这条核对结果一致，只是要在简报里明说原因，避免以后又被当成遗漏重新排期。若用户在实机手测里仍然看到槛位没变化，问题方向是 UI 刷新或面板溢出（`docs/dev/m3/s1-binding.md`"已知限制"已经写明 5、6 槛从没有进游戏测过，`GlyphAssemblyFrame` 的面板高度上限未验证），不是 `SlotsNow` 公式错。

## 1. 三项会不会改同一文件

| 项 | 只许改的文件（建议清单） | 依据 |
|---|---|---|
| **字形组合设计**（Opus） | 只写 `docs/design/m3-glyph-combo.md`，不改任何代码文件 | 任务本身就是设计稿 |
| **阵心回显 + 删迁移**（Sonnet，分支） | 回显：`Content/Ritual/RiteCore.cs`（`RiteCoreTile` 新增绘制钩子，或新开一个小文件如 `RiteCoreFx.cs` 专管绘制，更安全）；删迁移：删除 `Content/Inlay/InlayMigration.cs` 整文件，连带 `Content/Inlay/InlayGlobalItem.cs` 里对 `InlayPlayerMigration`/`InlayWorldMigration` 的引用点（若有） | design 4.6、5.6 |
| **秘银坩埚+合成树2-4层+研究笔记门槛**（Sonnet，分支） | `Content/Alchemy/MithrilCrucible.cs`（新文件）；`Common/Aspects/AspectRegistry.cs`（追加层 2-4 的树配方）；`Content/Research/HexBoard.cs`、`Content/Research/ResearchData.cs`、`Content/Research/ResearchTable.cs`（笔记门槛）；对应 `Localization/*.hjson` | design 3.3、3.6、6.2（E2 分组） |

**三项本轮没有文件冲突**：字形组合不产出代码；阵心回显+删迁移在 `Content/Ritual/`、`Content/Inlay/`；秘银坩埚+合成树+笔记在 `Content/Alchemy/`、`Content/Research/`、`Common/Aspects/`。`Common/Aspects/AspectRegistry.cs` 和 `Content/Research/HexBoard.cs` 在 S4（提交 `eeec102`）已经被改过一次（登记层 1 的树配方、连线按树配方），本轮第三项是在**同一文件上接着加**层 2-4，不涉及另外两项，归属没有歧义。

**必改**：要把"阵心"这个词的范围写清楚。设计 5.6.3 节写明制作类仪式（开孔、重装订、融晶、铸符……）的工件都放在 `RiteCoreTE.Work`（"阵心"），不是放在七曜台/各种基座（`QiyaoAltarTile` 等只是摆法阵用的基座，不持有物品）。所以"阵心回显"只需要改 `RiteCoreTE`/`RiteCoreTile` 这一处，就能覆盖全部制作类仪式的工件和阵核显示，范围是单一的；如果任务简报含糊地写"阵心"，worker 可能误以为要给每种基座都加回显，多绕路。

## 2. "书升阶加槛"放进字形设计再实现，还是现在先单独做

现状是两者都不必再单独排期（见第 0 节），**真正的风险在另一头**：字形组合设计如果参照 Noita/Magicraft 把"链"从"4 字段固定长度"改成"总容量 + 修饰符/触发器/多重施放"的结构，那它动的不是槛位数量，而是槛位的**定义本身**——现在一个槛＝一条 `SpellChain`（`Form, EffectA, EffectB, EffectC` 四个字段，5 位打包，`Common/Casting/SpellChain.cs:20,138`），`SpellBalance.SlotsNow` 只决定"书有几条这样的链"。如果新设计要求"一个槛＝一个可变长度的指令序列"，`SlotsNow`/`GlyphBook` 的槛位实现要推翻重做，而且会牵动存档 v3（`chains: int[6]`）、网络同步、`GlyphAssemblyUI`/`GlyphLayout`。

**必改**：给 Opus 的任务说明里必须加一条硬性要求——设计稿要明确回答"是否保留现有『一槛 = 一条最多 4 字形的固定链』外部接口"：
- 若保留（新的组合规则只发生在链内部，例如新增修饰符/触发器字形、允许同一字形在链里出现多次、调整形态字形的语义），现有槛位实现零返工，直接继续用。
- 若要替换（例如改成容量池、可变长度链），必须在设计稿里列出对 `GlyphBook`/`SpellChain`/`SpellBalance.SlotsNow`/存档 v3/网络同步/`GlyphAssemblyUI` 的改动面，和一份"字形 id 位宽要不要从 5→6 位扩（设计 6.1 节已经指出这是技术债，S1 明确排除在外）"的结论，不能默认沿用也不能默认推翻。
**哪个返工少**：不是"先做书槛还是先做字形设计"的顺序问题（书槛已经做完），是"字形设计必须先声明保不保留现有接口"的问题——声明清楚了，不管先后顺序都不会返工；不声明，谁先做都可能被动返工。

## 3. 删除迁移代码会不会破坏非迁移逻辑

用户原话"一次性迁移不用特地适配，开发阶段大不了重建角色"，对应的是 M2→M3 的**行为迁移**（给旧存档里已有的魔法武器补发孔位），不是整个存档版本框架。两者不是一回事：

**该删**：
- `Content/Inlay/InlayMigration.cs` 整文件（`InlayPlayerMigration` ModPlayer + `InlayWorldMigration` ModSystem）。这是专门给 M2"能力模型"（研究过镶嵌即可放 1 颗晶体，不占存档字段）补发 M3"字段模型"（`sockets` 字段）的一次性行为迁移，用户已经明确不需要这件事，重建角色即可覆盖。

**不该删**（都不是用户说的"迁移"，是通用的存档版本/格式兼容框架，删了会牵连一大片）：
- `Common/Save/ArcaneSave.cs` 本身的 `Read`/`Write`/版本号机制：全仓库 19 个文件、38 处调用（`GlyphBook.cs`、`RiteCore.cs`、`AuraSystem.cs`、`Crucible.cs`、`Crystals.cs`、`ManaPool.cs`、`ResearchPlayer.cs` 等），删除会让所有这些系统的存档升级逻辑失效，远超本任务范围。
- `Common/Data/InlayData.cs` 里 `Load` 对 v1（"gem0"）格式的兼容读取（`InlayPiece.OfLegacy`）：这是**数据格式**兼容（防止读到旧 tag 结构直接报错/丢数据），不是"给老玩家补孔"的游戏性迁移。用户说的"重建角色"能让新角色不再产生 v1 数据，但不保证世界箱子、离线玩家背包里不再有已经序列化过的旧数据；删掉这段兼容在那些情形下有读档炸裂的风险，不在本次授权范围内，应保留。
- `Content/Glyphs/GlyphBook.cs` 存档 v3 的 `migrate` 回调（v1 slots→chains、v2 chains 补槛到 6、`tier` 缺省为 1）、`Content/Ritual/RiteCore.cs` 的 `SaveVersion=3` 版本检查：同样是数据结构层面的"读旧格式不崩"机制，不是"重建角色就能绕开"的游戏性迁移，建议保留，若要一并简化需要用户单独确认。

**必改**：阵心回显+删迁移任务的简报要明确写删除范围只到 `Content/Inlay/InlayMigration.cs` 这一个文件（及其注册点），不要让 worker 顺手去动 `ArcaneSave.cs` 或任何 `SaveVersion`/`migrate` 框架代码，否则很容易演变成"连存档兼容也删了"的误伤。

## 4. 阵心回显需要的同步：放入物品的数据是否已经同步给所有客户端

**已经同步，不需要新增任何网络消息**。`Content/Ritual/RiteCore.cs` 的 `RiteCoreTE.Core`（晶体）和 `RiteCoreTE.Work`（M3 S3 新增的工件槛，`ItemIO.Send/Receive`）都在 `NetSend`/`NetReceive` 里完整序列化（`RiteCore.cs` 的 `NetSend`/`NetReceive` 方法），并且 `Sync()` 在放入晶体、`Begin`、`Update` 的关键节点都调用 `NetMessage.SendData(MessageID.TileEntitySharing, ...)` 把整个 TE 广播给所有客户端——服务端权威，`docs/dev/m3/m3-review.md` 的"联机"一节已经核对过这条路径，没有刷物品或不同步的问题。

**建议**：阵心回显的实现只需要纯客户端的绘制代码，读本地已经同步到的 `RiteCoreTE.Core.AspectText`/颜色和 `RiteCoreTE.Work.ModItem` 的贴图，在一个绘制钩子里（`RiteCoreTile` 的 tile 绘制，或仿照 `RiteCoreTE.All` 现成的"全部阵心"缓存列表遍历后在 `ModSystem.PostDrawTiles` 里画）加悬浮旋转动画即可；不要新增 `RitualNet` 消息或改动 `NetSend`/`NetReceive`，那是多余的改动面。

## 5. 计划里的错误前提、漏项、同一轮内互相等待的项

- **错误前提**：书槛联动已经实现（第 0 节），R3b 当前清单里确实没有单列这项，和代码核对结果一致，只是要在简报里写明原因，避免后续又被重复排期。
- **漏项 a（字形设计可能牵出的技术债）**：`Common/Casting/Glyph.cs:52` 的 `GlyphId.None=31`、`Common/Casting/SpellChain.cs:138` 的 20 位打包，当前只能容纳到 30 个字形 id、4 个固定字段的链；设计文档 6.1 节已点名这是"必须做、但不显眼"的欠账，S1 明确排除在外。字形组合设计一旦要做出超过现有 25 个字形（`Glyph.cs:130` 的 `Count=25`）或要求可变长度链的方案，**必须**在设计稿里给出位宽/存档版本改动清单，否则会在 R3c 实现阶段才发现要连带改存档格式和网络同步，返工面不小。
- **漏项 b（笔记门槛的时机）**：`docs/dev/m3/m3-review.md` 建议 #7 指出研究笔记门槛此前一直被简化成世界旗标判断，理由是"六边形棋盘正在被 S4 改造"。S4 已经合并进 main（提交 `eeec102`），这个"等 S4"的理由在本轮已经不成立，现在确实是可以认真做笔记门槛的时机；但第三项任务要先确认 S4 之后 `HexBoard` 的连线规则（按树配方、不再有环）已经在当前 main 稳定下来，再往上接笔记门槛，否则建在一个还可能再改的规则上会跟着返工。
- **互相等待**：字形组合设计（Opus，纯文档）不产出代码，不阻塞另外两个 Sonnet 分支的开工，三项本轮可以真正并行；"阵心回显"所需的数据同步已经就位（第 4 节），不依赖另外两项。真正隐藏的等待点在时间线上：删掉 `InlayMigration.cs` 之后，老测试角色/世界箱子里的旧魔法武器不会再自动获得第 1 个孔（需要走开孔·壹），这是用户已经认可的预期行为（design 已写明"没研究镶嵌的角色不受影响"），但要在 R3b 完成报告里讲清楚，并提醒在 R3d 合并评审前清空或重建测试角色，避免被误判成"回归"。R3c（字形设计评审→实现，含书槛）本身依赖 R3b 第一项（Opus 设计）先定稿，这个顺序计划里已经体现，没有问题。
