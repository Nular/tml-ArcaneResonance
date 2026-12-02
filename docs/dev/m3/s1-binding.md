# M3 S1：书的装订阶梯

分支 `m3/s1`，从 main（已先做本轮收尾：评审文档、本地化同步、合并 `m3/copy2` 文案 v2）开出。
按 `docs/design/m3-systems.md` 第 5.4、5.7.2 节和第 7 节 S1 行实现。
`dotnet build --no-incremental`：0 error CS，0 warning CS。**没进游戏测，没测联机。**

## 范围

- 书单物品 + `GlyphBook.Tier` 字段（装订 1-8，存档 v3）；M2 旧书读档为 `tier=1`（铅阶），槽数不退步。
- `SpellBalance.BindingDamage`（12→18→37→68→76→100→123→162）、`ManaMultiplier`（×1.0→×5.1）两张表，各一个 `XxxFor(tier)` 取值方法。
- `SpellBalance.SlotsNow(tier)` / `ChainLengthNow(tier)` 改成按装订阶：tier 1 仍用 M2 的世界旗标规则（打过前期 Boss 前 3/3，之后 4/4，不退步）；tier 2-3 = 4 槛；tier 4-5 = 5 槛；tier 6-8 = 6 槛；链长在 tier 1 之外恒为 4（结构上 `SpellChain` 只有 4 个字段，不需要扩位）。
- `SpellBalance.DelayDamage` 1.25→1.15（Q2 推荐方案 B，用户已同意）。
- 调试器新增 `BookTier` 模式：右键切到这个模式、左键用一次，循环切换手上（或背包里第一本）字形书的装订阶 1→2→…→8→1；没有仪式，这是本任务唯一的"升档"入口。
- 书的提示行新增一行："装订：{阶名}（{n}/8），基础 DPS {x}，耗魔倍率 ×{y}"。
- **不做仪式**，没有玩家可用的升档办法（Q2 已定"仪式升书"，仪式在 S3b）。
- 新文本中英文都加（`Localization/zh-Hans|en-US/Mods.ArcaneResonance.hjson` 的 `Glyphs.Book.*` 和 `Items.ArcaneDebugger.*`），中文按 `docs/design/copy-style.md`，装订阶名直接用设计文档第 5.7.2 节定的"铅阶..精粹阶"。

## 改动文件

- `Common/Casting/SpellBalance.cs`：`BindingDamage`、`ManaMultiplier` 表及取值方法；`SlotsNow(tier)`/`ChainLengthNow(tier)` 改签名；`Slots` 常量 4→6（书能存的槛数上限）；`DelayDamage` 1.25→1.15。
- `Common/Casting/SpellChain.cs`：`IsUnlockedFor(player)` 改成 `IsUnlockedFor(player, bookTier)`。
- `Content/Glyphs/GlyphBook.cs`：`Tier` 字段/属性、`DebugSetTier`、`ModifyWeaponDamage`（按装订阶改 `Item.damage`）、所有 `SlotsNow/ChainLengthNow/IsUnlockedFor` 调用点改传 `tier`、提示行、存档 v3（迁移 v1/v2→v3）、`NetSend/NetReceive`、`Clone`。
- `Content/Glyphs/SpellCaster.cs`：`Cast(...)` 新增 `bookTier` 参数。
- `Content/Glyphs/GlyphChargeProj.cs`：调用 `SpellCaster.Cast` 时传 `book.Tier`。
- `Content/Glyphs/UI/GlyphLayout.cs`：`Slots()`/`ChainLength()` 读当前打开书的 `Tier`（`GlyphAssemblySystem.Book?.Tier ?? 1`）。
- `Content/Glyphs/UI/GlyphAssemblyFrame.cs`：加一行 shortcut 注释（见"已知限制"）。
- `Content/Debug/ArcaneDebugger.cs`：新增 `Mode.BookTier`、`FindBook` 辅助方法。
- `Localization/zh-Hans|en-US/Mods.ArcaneResonance.hjson`：`Glyphs.Book.BindingLine`、`Tier1..Tier8`；`Items.ArcaneDebugger.Modes.BookTier`、`BookTierSet`、`NoBook`。

编码：全部 UTF-8 无 BOM，CRLF，裸 LF 为 0（与 HEAD 一致，已用 `UTF8Encoding($false)` 规范化）。

## 先数清的调用点（任务要求）

全仓库 grep 的结果（即改动文件列表里的调用点，无遗漏）：

- `SpellBalance.SlotsNow`/`ChainLengthNow`（原两处定义）：`SpellBalance.cs:26,28`
- `SpellChain.IsUnlockedFor`：`SpellChain.cs:75`（定义），调用于 `GlyphBook.cs:84,185,223`、`SpellCaster.cs:82`
- `GlyphBook.cs`：`44,81,87,97,179,196,215,216,252,266,268,273,289,297,299`（`SlotsNow`/`ChainLengthNow`/`SpellBalance.Slots` 各处）
- `GlyphLayout.cs:30,33`（`Slots()`/`ChainLength()`）

与任务描述里给的行号（`GlyphBook.cs:44,81,84,87,97,179,185,215,223` 等）有少量偏移，是因为那组行号来自旧版本文件；本次先重新数过当前代码再改，上面是当前代码里的实际位置。

## 已知限制 / 风险

- **6 槛 UI 没有在游戏里测过**：只有装订阶 ≥4 才会出现 5、6 槛（本任务只搭好公式和调试器，没有仪式能把书升到那么高）。字形拼装面板（`GlyphAssemblyUI`/`GlyphAssemblyFrame`）按 `GlyphLayout.MaxSlots` 自动画行、按高度自适应，理论上能长到 6 行，但面板高度有上限（`maxH`），6 行是否会溢出没有验证，已在 `GlyphAssemblyFrame.cs` 加了一行 `shortcut` 注释：溢出时需要给面板加滚动条。
- **GlyphId 的 5→6 位扩位、`SpellChain.Packed` 20→24 位、印位字段**（设计文档第 6.1 节）**不在本任务范围**，S1 的槛数扩展（4→6）只是扩大 `chains` 数组和存档，不涉及单个字形的编码位数，两者互不依赖。
- 打包会把 `Mods\ArcaneResonance.tmod` 覆盖成本分支版本，main 还需要重新打包。
- 没有测联机（`ModifyWeaponDamage`、`NetSend/NetReceive` 的 `tier` 字段按现有模式实现，两端同构建号一致，理论上没问题，但没有实机验证）。

## 手测步骤（照第 7 节 S1 行）

1. 进单人世界，确认服务器设置里的"调试工具"（`DebugTools`）已打开。
2. 用调试器的 `Kit` 模式给自己一本字形书（或用已有的字形书）。
3. 切出调试器的 `BookTier` 模式（右键循环模式名，念到"循环切换手上字形书的装订阶"为止），左键使用一次：聊天提示"书已设为 2 阶（锡阶）：基础 DPS 49.1，耗魔倍率 ×1.8"，书的提示行同步显示"装订：锡阶（2/8）…"。
4. 在木人桩上用 Bolt 单发敲一次，记下伤害；与装订 1（铅阶，基础 DPS 32.7）时的 Bolt 单发伤害比较，应接近 1.5 倍（49.1 / 32.7 ≈ 1.50）。
5. 换成 Strike 链，蓄满（3 段）并挂一个带"延迟"的字形，比较装订 2 和装订 1 的伤害比例，核对落在设计文档第 5.4 节"Strike＋延迟（×1.61）"那一列的量级（延迟系数已改成 1.15）。
6. 和原版魔法飞弹（基础 DPS 95，P1 锚点 70）对比：装订 2 的 Bolt 满投入应明显低于魔法飞弹（随手/认真档，参照 5.4 节"Bolt 随手/认真"两列），满投入时接近。
7. 用调试器把一本 M2 旧存档的字形书（没有 `tier` 字段）读进 M3：应显示为"装订：铅阶（1/8）"，槛数按原来的规则（打过前期 Boss 前 3 槛，之后 4 槛），不比 M2 时退步。
8. 把 `BookTier` 一路循环到 8（精粹阶）再回到 1，确认每一步的基础 DPS、耗魔倍率数字与第 5.4 节表格一致，且没有报错或崩溃。

以上 8 步本次均未在游戏里执行（环境限制：这是代码交付，不是手测环节），留给下一步真正进游戏验证。
