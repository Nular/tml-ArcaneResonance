# M3 S3：工件槛（S3a）与重装订仪式·锡阶（S3b）

分支 `m3/s3`，worktree `C:\Dev\projects\misc_prj\tml_prj\ArcaneResonance-wt\s3`，从新的 main（15a4ee9，已含 S2）开出。
按 `docs/design/m3-systems.md` 第 5.6、5.7 节和第 7 节 S3a/S3b 行实现。
`dotnet build --no-incremental`：0 error CS，0 warning CS。**没进游戏测，没测联机。**

## 范围

- **S3a 工件槛**：仪式阵心新增 `RiteCoreTE.Work`（一件带数据的物品，默认空），走"先付、被拒再退"（`ClientRefunds`），新增网络消息 `RiteWorkInsert`/`RiteWorkTake`（放在 `Common/Net/ArcaneMessageType.cs` 的核心消息段，不是 `RitualMsg`——`RitualMsg` 自己的号段 128-136 后面紧接着就是 C1 的 `DiscordMsg=137`，已经没有空位）。放入/取回仿照阵核晶体的右键流程；Shift+右键优先取工件、工件空了才取阵核。失败/取消/断线/存档时正在进行，工件都原样退回或掉在阵心旁，从不丢失、从不在失败时被改写。
- **`RiteOutput.Craft`**：新的产出类型，配方给 `Produce`（算产出物）和可选 `WorkFilter`（工件要满足什么），`RiteCoreTE.Finish` 统一处理"产出掉落、清空工件、按配方退还阵核"，之后新的制作类仪式（融晶、淬晶……）只用写 `Produce`，不用各自重复这套管道。
- **`RiteDiagram.PickRecipe`**：新增一步"按工件筛选"（没放工件时这一步不收紧，交给后续的阵核/天时/地利/祭品几步），排在最前面，因为工件通常是唯一能把"同一种基座对应几个不同装订阶"分开的信号。`RiteCheck` 新增 `WorkOk`；`Evaluate` 新增 `RiteBlock.NoWork`（没放对工件）和 `RiteBlock.StageLocked`（世界进度不够，走 `ExtraBlock`）。
- **七曜台**（`QiyaoAltarTile`/`Item`，`Content/Ritual/RiteParts.cs`）：新的 1x2 基座，重装订和将来的开孔仪式共用同一个物块类型，靠工件而不是基座外观区分配方。贴图复制自 `docs/art/m3/QiyaoAltar/`。合成：10 石块 + 2 金锭，工作台旁，要先打倒史莱姆王（见"已知限制"，没有走研究笔记）。
- **重装订·锡阶**（`Content/Ritual/RebindRite.cs`，唯一登记的一条配方）：阵核要含"律"、阶 ≥2；工件要是铅阶的字形书；祭品 12 锡锭 + 30 凝胶 + 1 火律剂；白天、地表、45 秒；条件不对**不能开始**（没有"残本"）；成功后书原样升到锡阶，阵核退还。`GlyphBook.TryRebind(newTier)` 做实际的 tier+1（只允许恰好 +1）。
- **图录**：新增 `glyph.binding`（装订之序，装订阶梯总览）和 `rite.rebind`（重装订·七曜之序），中文按 `docs/design/copy-style.md` 的调性写（金属喻、短句、不堆形容词），英文随中文改写。`glyph.book` 加了到 `glyph.binding` 的链接。

## 改动文件

- `Common/Net/ArcaneMessageType.cs`：`RiteWorkInsert=7`、`RiteWorkTake=8`
- `Content/Ritual/RiteRecipes.cs`：`RiteOutput.Craft`、`RiteRecipe.WorkFilter/Produce/ReturnCore`、`AcceptsAsWork`、`RiteKind.Rebind2=64`
- `Content/Ritual/RiteDiagram.cs`：`RitePartKind.QiyaoAltar`、`RiteBlock.NoWork/StageLocked`、`RiteCheck.WorkOk`、`PickRecipe` 按工件筛选、`Evaluate` 新判断、`RiteParts` 注册七曜台
- `Content/Ritual/RiteCore.cs`：`Work` 字段，存档 v2→v3，网络同步，`FinishCraft`/`ReturnWork`，接入 `Finish`/`OnKill`/待退还逻辑
- `Content/Ritual/RiteParts.cs`：`QiyaoAltarTile`/`QiyaoAltarItem`
- `Content/Ritual/RebindRite.cs`（新）：锡阶配方登记
- `Content/Ritual/RitualNet.cs`：工件的客户端/服务端流程，`Send` 改成泛型（给 `ArcaneMessageType` 也能用），法阵预览加一行工件状态
- `Content/Ritual/Signatures.cs`：`RiteForm.Qiyao`（只用作配方的"形态"标记，从不随秘印/镇印存档，所以不碰现有的 `Math.Min(..., RiteForm.Summon)` 夹断逻辑）
- `Content/Glyphs/GlyphBook.cs`：`TryRebind(newTier)`
- `Content/Codex/CodexData.Craft.cs`、`CodexData.Rites.cs`：两个新图录页
- `Content/Ritual/QiyaoAltarTile.png`、`QiyaoAltarItem.png`：复制自 `docs/art/m3/QiyaoAltar/`，尺寸核对过（18×36、16×30，和现有基座一致）
- `Localization/zh-Hans|en-US/Mods.ArcaneResonance.hjson`：`Conditions.NeedsSlimeKing`、`Ritual.Recipes.Rebind2.*`、`Ritual.Rite.Block.NoWork/StageLocked`、`Ritual.Rite.PreviewWork`、`Items.QiyaoAltarItem.*`
- `Localization/zh-Hans|en-US_Mods.ArcaneResonance.Codex.hjson`：`Entries.glyph.binding`、`Entries.rite.rebind`（两份文件键集合核对一致，643 个）

编码：全部 UTF-8 无 BOM、CRLF、裸 LF 为 0（与 HEAD 一致，已用 `UTF8Encoding($false)` 规范化并复核）。

## 和 S4 并行：没碰的东西

没有改 `Common/Aspects/**`、`Content/Research/HexBoard.cs`、研究桌合成页或图录合成树页。
`ArcaneDebugger.cs` 本次完全没有改动（锡阶所需材料都是常规合成，不需要新的调试模式）。
hjson 的改动都是在既有 `{...}` 块里追加新键，紧挨着块末尾的 `}` 插入，没有改动或挪动任何既有键的顺序。
`RiteOutput`/`RiteBlock`/`RitePartKind`/`RiteForm` 几个无显式数值的 byte 枚举，新增值都加在枚举末尾（真正的 append）；`RiteKind` 本来就用显式数值，新值 `Rebind2=64` 不影响其他值。

## 已知限制 / 未做完（按任务要求写清）

- **只登记了锡阶这一条重装订配方**。其余 6 档（铁、铜、汞、银、金、精粹）和 3 条开孔仪式都没有写，连"只登记数据"的占位也没做——它们各自需要的阵核魔素、祭品、天时地利、（汞阶还需要新物料"魔化汞液"）都还没定下来，强行填占位数据风险比价值大。好消息是管道已经通了：按设计 5.7.7 节的说法，之后每一档就是"再写一个 `RiteRecipes.Register`"，不需要再改 `RiteCoreTE`、`RiteDiagram`、`RitualNet` 这些共享文件。
- **没有研究笔记门槛**：设计 5.7.4 节的"发现流程"（扫描材料→出现笔记→笔记解锁阵型页→学者传闻）整条没做。原因：笔记走的六边形棋盘（`HexBoard`/`RandomNotes`）这一版正在被 S4 改造（设计 6.1 节"① HexBoard.Ring 环删除"），现在接上旧棋盘后面大概率要跟着重做。改成直接用 `NPC.downedSlimeKing` 当"阶段门槛"（七曜台的合成条件、仪式的 `ExtraBlock`、图录页的解锁条件三处都是这个世界旗标），效果上和设计要的"锡阶要先打史莱姆王"一致，只是玩家看不到笔记提示这一步。等 S4 定下新的合成树/笔记管线后，把这三处换成"解锁某个研究 id"即可。
- **没有装订按阶换外观**：`docs/art/m3/Binding/` 的 8 张书图没有用上（也就没有复制进 `Content/`）。设计 5.4 节"实现"表提到 `PreDrawInInventory`/`PreDrawInWorld` 按 tier 选帧，但本仓库目前没有任何物品用这两个钩子，没有可对照的写法，且不在 S3a/S3b 的明确范围内（任务原文只列七曜台、Produce、锡阶配方、`TryRebind`、`PickRecipe`），所以没做，留着给下一个任务，到时候 8 张图还在。
- **没做压力/联机测试**：工件槛的"先付后退"、存档迁移（v2 存档没有 `work` 字段，读档后 `Work` 是空气）只核对了代码逻辑和编译，没有实际存读档或双人验证。

## 手测步骤（照第 7 节 S3a/S3b 那行）

**S3a 工件槛**
1. 放一个阵心（`RiteCoreItem`），不摆任何基座。手持一本字形书右键阵心：书应该被放进工件槛（光标上的书消失，聊天没有拒绝提示）。
2. Shift+右键阵心：书应该原样退回背包（和放进去前完全一样，装订阶、链、书芯都不变）。
3. 手持一件和任何配方的 `WorkFilter` 都不匹配的东西（比如一把原版剑）右键阵心：不会被放进去，光标上的物品不变。
4. 退出再进入世界（单人）：若阵心没有仪式在跑，工件槛应该是空的（之前测试已经取出）；若故意存档时工件还在槛里，重进应该看到书掉在阵心旁，没有消失。

**S3b 重装订·锡阶**
1. 打倒史莱姆王（或用已有存档）。合成七曜台（10 石块 + 2 金锭，工作台旁）、准备一本装订 1（铅阶）的字形书、一颗含"律"、阶 ≥2 的晶体、粉笔、12 锡锭 + 30 凝胶 + 1 火律剂。
2. 阵心左右各摆 1 个七曜台（镜像）、至少 8 个粉笔印。
3. 右键阵心放入字形书（工件），再手持晶体右键阵心放入阵核。
4. 白天、在地表，右键阵心看预览：应该显示"重装订·锡阶"，工件、阵核、天时、地利都是"有"。
5. 再右键开始；等 45 秒（期间不谐和灵气按现有仪式规则变化）。
6. 成功：书从阵心旁掉出来，装订变成"锡阶"（悬停书确认基础 DPS 从 32.7 变成 49.1，耗魔倍率从 ×1.0 变成 ×1.8，见 S1 的报告）；阵核晶体退回玩家背包，不消耗。
7. 失败对照：故意在夜间开始（天时不对），应该直接不能开始（聊天提示，不会做出"残本"）；故意中途把书拿不出来测试——由于设计就是"工件取不出直到仪式结束或失败"，这一步只需确认取不出（Shift+右键无效），失败/取消后书原样退回。
8. 图录：打开奥术图录，确认出现"装订之序"（glyph 分类）和"重装订·七曜之序"（rite 分类）两页，文字和数字对得上。

以上 12 步本次均未在游戏里执行（这是代码交付，不是手测环节），留给下一步真正进游戏验证。
