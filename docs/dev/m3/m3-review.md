# M3 只读评审：main 29f3cd2..530615d（S1-S5、S3c、美术、文案 v2）

> 只读评审，未改代码、未建分支、未编译打包、未提交、未推送。评审范围：`git log 29f3cd2..530615d`（24 个提交），设计依据 `docs/design/m3-systems.md`（v4）。逐条核对了 S1（装订）、S2（能量链）、S3/S3c（重装订七档）、S4（合成树第 1 层）、S5（多孔镶嵌、开孔三仪式、M2 旧孔迁移）、美术暂存、文案 v2 的报告与对应代码。`docs/dev/m3/m3-integrate.md` 不在本次范围内：它改的是 `m3/ui`、`m3/copy` 两个更早的分支，合入点早于 29f3cd2，diff 里没有它。

## 总体结论

代码质量整体扎实：服务端权威、`ClientRefunds` 先付后退、工件槛（`RiteCoreTE.Work`）失败/取消/掉线/存档中途都原样退回、一次性迁移的幂等标记都实现正确，没有发现会刷物品、多扣物品或联机不同步的问题。`RiteKind`、`ArcaneMessageType` 两套编号在 S5 与 S3c 合并后做了显式重排（64-67 给 S5 的重装订锡阶+开孔三档，68-72 给 S3c 的铁/铜/汞/银/金），代码注释里写明了重排原因，没有重号。书的装订伤害/耗魔表、R1-R3 能量链的全部常量都和设计文档的数字一一核对，完全一致。找到的问题集中在：一个 hjson 结构错误（物品名/提示在游戏里不会显示）、一处仪式阵型规模的数值表抄录错误、以及两个模块缺英文本地化。

## 必改

1. **`Localization/zh-Hans/Mods.ArcaneResonance.hjson:1705-1711`** —— `EnchantedMercury` 这个物品的中文文案块被写在了文件**根层级**（紧跟在 `Items: { ... }` 的两个收尾 `}` 之后，自己顶格另开一段），不在 `Items:` 块里。tModLoader 按 `Items.EnchantedMercury.DisplayName`/`.Tooltip` 这条路径去找文案，现在这条路径在文件里不存在，游戏里这个物品的名字和提示会显示成默认值（物品类名或空白），不是写好的"魔化汞液"文案。英文版（`Localization/en-US/Mods.ArcaneResonance.hjson`）里完全没有这个物品的任何文案（0 处匹配），中英文都要补。
   **改法**：把这 7 行挪进 `Items: { ... }` 块内（和其他物品同一层级、同样用 Tab 缩进），变成 `Items.EnchantedMercury.DisplayName`/`Items.EnchantedMercury.Tooltip`；同时在 `Localization/en-US/Mods.ArcaneResonance.hjson` 的 `Items:` 块里补上对应的英文 `DisplayName`/`Tooltip`。

2. **`Content/Ritual/RebindRiteTiers.cs:83`** —— 七曜台阵型规模（`MinPerSide`，每侧需要的七曜台数）与设计文档 5.7.3 节的表"规模随档位：每侧七曜台 1／1／2／2／3／3／4 座（装订 2–8）"不一致。设计表里装订 2-8 对应的每侧座数依次是 1、1、2、2、3、3、4（即锡 1、铁 1、铜 2、汞 2、银 3、金 3、精粹 4）。代码写的是：
   ```csharp
   MinPerSide = newTier switch { 3 or 4 => 1, 5 or 6 => 2, _ => 3 },
   ```
   代入后：铁(3)=1 ✓，**铜(4)=1（设计要求 2）✗**，汞(5)=2 ✓，**银(6)=2（设计要求 3）✗**，金(7)=3 ✓。铜阶和银阶的阵型比设计少要一座七曜台，门槛变松了，且报告（`docs/dev/m3/s3c-tiers.md`）的"已知限制"里没有提到这个偏差。
   **改法**：改成 `newTier switch { 3 => 1, 4 or 5 => 2, _ => 3 }`（铜、汞各 2 座；银、金各 3 座），和设计表对齐。

## 建议

1. **英文本地化缺失（S4、S3c 两个模块）** —— 用 Python `hjson` 库精确解析并比较中英文两份主 hjson 和两份图录 hjson 的键集合，发现 S4（合成树）和 S3c（装订/调试器/魔化汞液）只写了中文，没写英文，和其余四个模块（S1、S2、S3、S5）"zh-Hans|en-US 都加"的做法不一致：
   - 主 hjson 只有中文、没有英文的新键（共 66 个）：`Aspects.{Mist,Crystalline,Decay,Storm,Light,Spirit,Frost}.DisplayName`、`Aspects.Tree.Hint.*`、`Aspects.Tree.Why.*`、`Aspects.Tree.Locked`、`Glyphs.Book.NextTierLine`/`NextTierUnknown`、`Items.ArcaneDebugger.Modes.{AspectSynthKit,RebindStagesAll}`、`Research.Notes.AspectSynthesis.*`、`Research.Table.Synth*`（共 8 个子键）。
   - 图录 hjson 只有中文、没有英文的新页：`Entries.aspects.tree`（整页，含 `Title`/`Lore`/`What`/`How`/`Brief`）。
   这些 key 不存在时，游戏会用代码里 `GetLocalization(key, () => "...")` 的内联默认值兜底，不会崩溃，但英文客户端看到的是占位英文（很多是空字符串默认值），不是正式文案。按本项目其余模块的一贯做法补齐英文。
2. **`docs/art/m3/manifest.md` 已过时** —— 清单把 `GlyphBookTier1-8.png`、`EnchantedMercury.png`、`InlaySocket_Empty/Locked.png`、`QiyaoAltarItem/Tile.png`、7 个新魔素图标（追加进 `Content/UI/Aspects.png`）、`SynthesisTreePage.png` 全部标注成"推测"的未来路径，但这些文件在 S3/S3c/S4/S5 里已经真的复制进了 `Content/` 并接入代码（`git diff --stat` 可见）。清单没有同步更新成"已接入"，容易让后面的任务误以为这些图还没用上。秘银坩埚 2 张、符文片 6 张、特性标记 6 张（共 14 张）确实还没接入，这部分清单写对了。建议下次改动这些文件时顺手把已接入的条目标记掉。
3. **`Content/Alchemy/EnchantedMercury.cs` 简化配方（设计偏离，已被 S3c 自己的报告声明，判断：合理）** —— 设计原文是"黄铜坩埚用'雾'魔素量 3 点＋瓶装水"，但雾魔素目前进不了坩埚的"含量"（需要秘银坩埚的"融合"，这套系统本轮没有任何任务建过）。改成银锭×2＋瓶装水×2 的普通合成配方，是在现有代码基础上能做到的最小改法，且报告里写清了理由和"等融合或雾原料出现后再换回"的后续动作。合理，待秘银坩埚上线后按设计原文换回。
4. **`Content/Alchemy/Crystals.cs` 的 `TryFrost`（design 3.3"回落成第一个父母"的简化，已声明，判断：合理）** —— 霜（晶构+水）的非合成来源按设计应"回落成它的第一个父母"（晶构），但晶构自己也没有原始晶体形态，S3c 报告把回落简化成了普通的土/水培养基规则，并说明了"层 3 没开时理论上不会发生（银阶门槛本身晚于硬核模式）"。推导成立，合理。
5. **开孔仪式材料简化**（"任一魔法草药"→固定草药 `EmberbloomHerb`，"钴或钯锭"→固定 `CobaltBar`，`Content/Ritual/OpenSocketRite.cs`）——`RiteRecipe.Offerings` 目前没有"任选一种"的概念，简化成固定材料是对的取舍，已在报告里声明，合理。
6. **汞阶"4 格内有水"换算、金阶"正午"窗口**（`Content/Ritual/RebindRiteTiers.cs` 的 `NearWater`、`Build(7, ...)` 的 `time` 判断）——两处都是在设计原文没给出精确数字时做的估算（9×9 格取样范围折算 20×255 液体量；正午取 `Main.time` 24300-27300 约 50 秒窗口），S3c 报告已如实标注为估算，没有核实原版正午的确切 tick。属于可接受的实现期望，建议进游戏手测后回填准确值到设计文档。
7. **研究笔记门槛整条未做**（S1 之外的 S3、S3c、S5 都提到）——装订 2-8、开孔·壹/贰的"阶段门槛"都直接判断世界旗标（`ExtraBlock`），没有走设计 5.7.4 节"扫描材料→出现笔记→笔记解锁"的发现流程，理由是六边形棋盘正在被 S4 改造。三个任务的报告都一致地写明了这个简化和后续怎么补，判断合理，不是遗漏。

## 其余逐项核对结果（未发现问题）

- **联机**：书装订（`GlyphBook.Tier`，`NetSend/NetReceive`）、多孔镶嵌（`InlayData.Write/Read`）、制作类仪式（`RiteCoreTE.Work` 走 `ItemIO.Send/Receive`）、七曜台工件槛（`RitualNet.ServerInsertWork/ServerTakeWork`）都是服务端权威、校验齐全；客户端插入工件/阵核先用 `ClientRefunds.Record` 记账，被拒绝时服务端回 `SendRefund`，没有发现能刷出物品或被多扣一次的路径。`RitualNet.ServerStart` 还核对了"服务端挑的配方是不是客户端付款时那条"（`RiteBlock.RecipeChanged`），避免错配方。
- **仪式失败退书只发生一次**：`RiteCoreTE.Finish` 结束时把 `Running` 置为 `false`，`Update()` 开头 `if (!Running) return;` 挡住重入，`ReturnWork`/`DropOfferings` 只在 `Finish`/`OnKill`/`pendingRefund`（读档时一次性补发）三个互斥路径各触发一次，没有重复退还。
- **存档迁移**：`InlayData` v1→v2（旧晶体读成 `LegacyCrystal`，`Sockets=1`，数值不变）、`GlyphBook` v1/v2→v3（`tier` 缺省为 1，`chains` 从 4 槛补到 6 槛）、M2 旧孔一次性迁移（`InlayPlayerMigration`/`InlayWorldMigration` 各自一个布尔标记，随存档走，世界箱子与玩家背包各自只补一次，逻辑幂等，重复运行不会二次加孔）都核对过读写代码，没有丢数据或重复迁移的问题。
- **数值**：`SpellBalance.BindingDamage`＝{12,18,37,68,76,100,123,162}、`ManaMultiplier`＝{1.0,1.8,2.9,4.0,4.0,4.4,4.8,5.1}、`DelayDamage`=1.15、`SlotsNow`/`ChainLengthNow` 的槛数表，和设计 5.2/5.4 节完全一致。`ManaPoolTE.FreeBloomsPerCell=6`、`ExtraDrainPerCycle=0.5`、`AuraSystem.DrainedBelow=100`、`HighDissonance=300`、`AuraFlow` 的 R3 衰减公式 `m=1+不谐/250` 都和设计 2.4/2.4.1 节一致。七曜台的粉笔数 `MinChalk`（8/10/12/14/16/18/20，装订 2-8）和设计表一致（唯一不一致的是上面必改#2 的座数）。
- **消息编号**：`ArcaneMessageType`（核心号段 0-8，含本轮新增的 `RiteWorkInsert=7`/`RiteWorkTake=8`）和 `RiteKind`（64-72）都没有重号；`RitualMsg` 的工件消息因为号段 128-136 已满，改放进核心号段，代码注释写清了原因。收发两端字段顺序逐一核对（`NetSend`/`NetReceive` 成对检查），没有错位。
- **图录标题**：本轮新增的图录页（`glyph.binding`、`rite.rebind`、`rite.open`、`aspects.tree`）都没有在 `.cs` 里硬编码"是什么/怎么用"这类小标题，`CodexSynthesisTreeView` 也只从 `Aspects.Tree.*` 的本地化键取文案，没有发现违反"标题只能来自 UI.* 键"的地方。
- **净化**：对比本次 diff，`Content/Ritual/Purify`、`Common/Aura/Dissonance.cs` 没有任何改动，净化仍然只清不谐、不触碰灵气，符合用户 Q6 的决定。
- **编码**：对本次 diff 涉及的全部 `.cs`/`.hjson`/`.md` 文件逐个检查 BOM 和换行，全部 UTF-8 无 BOM、CRLF、裸 LF 为 0，没有发现编码问题。
- **美术接入**：除上面建议#2 提到的清单过时问题外，已完成的接入（装订 8 档贴图、魔化汞液贴图、孔位图标、七曜台贴图、魔素图标扩充、合成树底图）在代码里都能找到对应的加载调用（`PreDrawInInventory`/`PreDrawInWorld`、`UiTex.Get`、`Aspects.png` 扩帧），没有"图在 docs/art 里但代码没接"的遗漏。未接入的秘银坩埚、符文片、特性标记对应的系统本身也还没做，属于预期之内。

## M3 手测重点清单（共 15 条，★ 先测）

1. ★ **S1 装订**：调试器 `BookTier` 把书循环设到 2-8 阶，确认提示行"基础 DPS／耗魔倍率"与设计表一致；用 M2 旧存档的书读进 M3 应显示"铅阶（1/8）"且槛数不退步。
2. ★ **S3b 锡阶仪式**：七曜台每侧 1 座、8 枚粉笔，阵核含"律"的晶体，白天地表，45 秒；成功后书变锡阶，链、书芯、选中槛不变；故意夜间开始应直接不能开始，不做"残封书"。
3. ★ **S3c 铜阶/银阶仪式阵型**：用 `RebindStagesAll` 跳门槛，摆铜阶/银阶的七曜台，先验证修复必改#2 之后每侧需要的座数（铜 2、银 3）是否生效。
4. ★ **S5 开孔·壹/贰**：研究镶嵌后对 0 孔武器做开孔·壹，确认 `sockets` 变 1；对 1 孔武器做开孔·贰（夜晚、地下、本格灵气≥300），确认变 2；阵核、工件、祭品核对第 4.7 节。
5. ★ **S5 一次性迁移**：用 M2 旧存档（已研究镶嵌的角色，背包、猪猪存钱罐、一个世界箱子里各放一件魔法武器）进入 M3，三处武器都应变成 1 孔；退出重进不再变化；没研究镶嵌的角色背包里的武器不受影响。
6. ★ **EnchantedMercury 显示**：修复必改#1 后，合成一个魔化汞液，悬停确认物品名和提示正常显示中文（切到英文确认也显示英文，不是占位）。
7. **S2 能量链稳态**：节点格养 12 朵成熟产能花，池悬停"本轮(2秒)汲取"应接近 10 点；普通地表 12 朵挤一格应接近 3.6 点（1.8/秒×2秒）；12 朵分两格（每格 6 朵）应和不受 R1 影响的现状一致。
8. **S2 不谐与恢复**：在一格连续施法到不谐 ≥250，持仪式类工具查看 HUD 应显示"恢复 ×1/2"；净化后恢复倍率立刻变回正常，但灵气数值本身不跳升。
9. **S4 合成树层 1**：研究"初音"笔记后，用 `AspectSynthKit` 给四根元素各 20 点，火+水合出乱、火+土合出熔等 6 个层 1 配方都能成功；选一个层 2 组合（如土+律）应提示"更高处的东西，还没显出形状"且不扣点数。
10. **S4 图录合成树页**：已发现的节点显示图标和"为什么"；层 1 未发现的节点显示"?+?"和暗示；层 2 及以上一律灰块，不区分已/未解禁。
11. **联机掉线不丢物品**：双人游戏里，一人把书/武器放进阵心工件槛后立刻断线，确认物品原样掉落在阵心旁，没有消失；另一人同时尝试插入另一件物品被拒绝时，物品应原样退回发起者的背包。
12. **多孔镶嵌交互**：开孔后用晶体右键镶入"第一个空孔"；Shift+右键取出"编号最靠后的有内容的孔"；悬停提示逐孔列出（孔 n/总数）。
13. **图录小标题**：打开"装订之序""重装订·七曜之序""开孔·里普利十二门""合成树"几个新页，确认小标题是"笔录/手法/来路"而不是硬编码的旧标题。
14. **装订按阶换外观**：`BookTier` 循环 1-8，确认背包图标和世界贴图都切换为对应的 `GlyphBookTier{N}.png`（含铅阶也用了新图，不是旧的 `GlyphBook.png`）。
15. **英文客户端**：切换语言到英文，检查魔化汞液、7 个新复合魔素名字、"合成树"图录页是否显示正式文案（验证建议#1 补齐英文之后的效果）。
