# M3 评审修复

依据：`docs/dev/m3/m3-review.md`（main 29f3cd2..530615d 只读评审）的 2 条必改和建议#1、建议#2。本任务在 main 上直接改，没建分支，没推送。基线 530615d。

## 必改#1：魔化汞液文案层级

`Localization/zh-Hans/Mods.ArcaneResonance.hjson` 根层级的 `EnchantedMercury: { DisplayName / Tooltip }` 挪进了 `Items: { ... }` 块内（和其他物品同一层级），变成 `Items.EnchantedMercury.DisplayName`/`.Tooltip`，文案不变。
`Localization/en-US/Mods.ArcaneResonance.hjson` 的 `Items:` 块里补了对应英文：
```
DisplayName: Enchanted Mercury
Tooltip: Offering for the mercury-tier rebinding rite / "A metal that flows, and will not sit still even bottled."
```
用 Python `hjson` 库解析两份文件确认 `Items.EnchantedMercury.DisplayName`/`.Tooltip` 两边都能读到，根层级不再有游离的 `EnchantedMercury` 键。

## 必改#2：铜阶/银阶七曜台座数

`Content/Ritual/RebindRiteTiers.cs:83`：
```diff
- MinPerSide = newTier switch { 3 or 4 => 1, 5 or 6 => 2, _ => 3 },
+ MinPerSide = newTier switch { 3 => 1, 4 or 5 => 2, _ => 3 },
```
对齐 `docs/design/m3-systems.md` 5.7.3 节的表（装订 2-8 档每侧 1/1/2/2/3/3/4 座）：铁(3)=1、铜(4)=2、汞(5)=2、银(6)=3、金(7)=3。

**座数核对范围**：搜了 `docs/design/m3-systems.md`、`docs/dev/m3/s3c-tiers.md`、两份图录 hjson 里的 `rite.rebind` 页，只有设计文档已经写对，`s3c-tiers.md` 报告和图录页都没有写出具体"每侧几座"的数字（图录页只在门槛达成后动态显示阵核魔素/祭品/天时地利，不显示座数），所以只有 `RebindRiteTiers.cs` 这一处需要改，没有第二处要同步。

## 建议#1：补英文

用 `Content/Ritual/RebindRiteTiers.cs` 之外的一个一次性脚本（Python + `hjson` 库，flatten 两份主 hjson 和两份图录 hjson 的键路径做 `set` 差集）精确核对，而不是只信评审报告里数的"66 个"。结果：

- 主 hjson（`Mods.ArcaneResonance.hjson`）：中文独有、英文没有的键共 **56** 个（评审报告列出的 44 个属于 `Aspects`/`Glyphs.Book`/`Items.ArcaneDebugger`/`Research.Table`/`Research.Notes` 的键，加上报告正文没点名但同属 S3c 模块、同样只有中文的 `Ritual.Recipes.Rebind3..Rebind7`（10 个 Name/Success 键），再加必改#1 本身的 `EnchantedMercury.DisplayName`/`.Tooltip` 2 个）。全部 56 个已补上英文，补完后重跑 diff 脚本，**zh-only keys = 0**。
- 图录 hjson：`Entries.aspects.tree`（合成树）整页（`Title`/`Hint`/`Brief`/`Lore`/`What`/`How`）在中文版有、英文版没有，已按 `docs/design/copy-style.md` 附录 A 的英文翻译原则（意思数字对齐、弦=string/音=note 的意象族、Brief ≤ 60 字符）写了英文页。补完后重跑同一脚本比对两份图录 hjson，**zh-only keys = 0**。
- "初音"这个笔记名译成 `First Note`（弦/音的意象延续，"音"按附录 A 规则译 note，不译 tone）；`SynthLocked`/`Aspects.Tree.Locked` 两处共用同一句英文（和中文一样两处同文）。
- 术语核对：7 个新魔素（雾/晶构/腐/暴/光/灵/霜）英文名直接用 `Mist`/`Crystalline`/`Decay`/`Storm`/`Light`/`Spirit`/`Frost`（和它们在代码/`AspectRegistry` 里的 id 同名，不另造词）；5 档重装订（铁/铜/汞/银/金）英文沿用已有的 `Tier3..Tier7`=`Iron/Copper/Mercury/Silver/Gold` 命名。
- 本轮没有去追评审报告"共 8 个子键"这个数字：实际数一遍 `Research.Table.Synth*` 是 10 个键（报告少数了 2 个，`SynthBack`/`SynthGo` 大概被漏数），10 个全补了。

## 建议#2：美术清单

`docs/art/m3/manifest.md` 逐行核对（`Get-ChildItem Content/...` 查文件是否存在，`grep` 查 `.cs` 是否真的加载它）：

- 装订 8 档贴图、魔化汞液贴图、孔位图标 2 张、七曜台贴图 2 张、魔素图标 7 张、合成树底图，共 **21 张**，已在表格里标"已接入"并写实际路径。其中合成树底图的真实路径是 `Content/UI/SynthesisTreePage.png`，不是清单原先猜的 `Content/Research/SynthesisTreePage.png`（`ResearchPanel.cs` 注释直接写了 `Aspects.png` 从 10 帧扩到 17 帧，`CodexSynthesisTreeView.cs`/`AspectSynthesisPanel.cs` 引用了合成树底图）。
- 秘银坩埚 2 张、符文片 6 张、特性标记 6 张（共 14 张）仍标"未接入"：这三个系统本身在 M3 里都还没有任何任务写过代码（`Content/` 下搜不到 `MithrilCrucible`/`Runes`/`TraitMarks` 相关文件）。
- 顺带核对了阶 4 晶体的 2 张图（清单原来没点名是否接入）：`Content/Alchemy/ArcaneCrystal.png` 仍是 26x30 单帧、`CrystalClusterTile.png` 仍是 54x18（3 帧），都没有按阶切出第 4 帧，所以也标成"未接入（推测）"，没有算进"已接入"的 21 张。

## 编译与打包

`dotnet build --no-incremental`：0 个警告，0 个错误。打包把 `Mods\ArcaneResonance.tmod` 重新生成了一份（和此前各轮一致，main 上编译会覆盖这个文件；本次打包时 Terraria 没有在跑，没有失败）。

## 改动文件

代码提交（一个提交）：
- `Content/Ritual/RebindRiteTiers.cs`（必改#2）
- `Localization/zh-Hans/Mods.ArcaneResonance.hjson`（必改#1）
- `Localization/en-US/Mods.ArcaneResonance.hjson`（必改#1 + 建议#1 的 56 个主 hjson 键）
- `Localization/en-US_Mods.ArcaneResonance.Codex.hjson`（建议#1 的 `aspects.tree` 页）
- `docs/art/m3/manifest.md`（建议#2）

本报告单独一个提交：`docs/dev/m3/m3-review-fix.md`。

两次编码检查都确认：改动文件各自保持原有 BOM 状态（全部无 BOM）和 CRLF，裸 LF 为 0。

## 复测步骤（只覆盖本次 4 项）

1. **魔化汞液显示**：合成一个魔化汞液（瓶装水×2＋银锭×2，瓶架旁），背包里悬停，确认物品名显示"魔化汞液"、提示显示两行中文（之前会显示默认值，类名或空白）。切换语言到英文，确认显示 "Enchanted Mercury" 和对应英文提示，不是占位英文。
2. **铜阶/银阶七曜台座数**：手持调试器用 `RebindStagesAll` 一次性打开铁/铜/汞/银的装订门槛。铜阶（装订 4）重装订仪式现在每侧要摆 2 座七曜台才能开始（摆 1 座应提示不满足，不能开始）；银阶（装订 6）每侧要 3 座。顺带确认铁阶（1 座）、汞阶（2 座）、金阶（3 座，需要 M4 门槛所以打不到也没关系，看代码逻辑即可）没有被这次改动影响。
3. **英文本地化**：切换语言到英文。打开图录"合成树"页，确认标题、引子、"手法"段落显示正式英文（不是空白或内联默认值）；打开研究桌的"合成"面板，确认按钮（Synthesize/Back to board）和提示文字是英文；观察 7 个新复合魔素（雾/晶构/腐/暴/光/灵/霜）图标旁的名字显示 Mist/Crystalline/Decay/Storm/Light/Spirit/Frost；完成一次铁/铜/汞/银/金重装订仪式，确认成功提示是英文句子而不是空白。
4. **美术清单**：对照 `docs/art/m3/manifest.md` 新表格，在游戏里确认标"已接入"的 21 张图确实能看到（装订书随阶换图、七曜台贴图、2 种孔位图标、7 个新魔素图标、合成树底图）；标"未接入"的秘银坩埚/符文片/特性标记/阶 4 晶体相关图样，确认游戏里确实还没有对应的物品或视觉效果（这些本来就不在本次修复范围内，只是确认清单没写错）。
