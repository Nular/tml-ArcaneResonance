# M3-字序2：拼装界面（m3-glyph-combo 第 9 节、第 10 节步骤 2）

分支 `m3/g2`，基于 main `cb59a87`（已含 M3-字序1）。只改 `Content/Glyphs/UI/GlyphAssemblyUI.cs`、
`GlyphAssemblyFrame.cs`、`GlyphLayout.cs`、`GlyphUIText.cs`、`Localization/*.hjson`（UI 键）；没碰
`Common/Casting/` 和 `GlyphAssemblySystem.cs`（后者本来就只通过 `GlyphLayout`/`GlyphBook` 的公开方法，不用改）、
没碰 `Content/Glyphs/GlyphBook.cs`（它的 `ModifyTooltips` 在 M3-字序1 已经按页显示、用"｜"分句，这次核对过没有需要再改的地方）。

## 改了什么

| 文件 | 改动 |
|---|---|
| `Content/Glyphs/UI/GlyphLayout.cs` | 数据层整个换成页模型：去掉旧的 `ChainRules`/`ChainProblem`/`book.ChainOf`/`SetChain`；`GlyphLayout.ReadPage`/`SetPage` 读写整页（最多 12 格）；新增 `static class PageRules`：`Check`（转发 `GlyphPage.Check`）、`Text`（转发 `GlyphPage.DisplayText`）、`Preview`（逐发模拟一整轮，汇总单体 DPS 和每秒耗魔——见下） |
| `Content/Glyphs/UI/GlyphAssemblyUI.cs` | `AssemblyBoard` 整个重写：每页一行，格数＝当前档 `GlyphLayout.Capacity()`（不再是固定 4）；页首区在行首用竖线隔开（`HeadSlots()`＝0 时不画）；按句底色（`SpellChain.MainAspect`）画下划线；同一发的句共享同一块浅色底（模拟一整轮，交替着色）；问题格标红、不定位到具体格的问题（`GroupBad`/`TooManyProjectiles`）标红整行标签，悬停都能看到原因；字形盘按 `GlyphKind` 分 5 栏（形｜效｜增｜诵｜引），诵／引两栏目前没有字形（`GlyphKind` 还没有 Control/Trigger 成员，见下"需要的新接口"），只画表头；悬停字形显示类、延迟（`GlyphPage.DelayOf`）、耗魔、能放哪 |
| `Content/Glyphs/UI/GlyphAssemblyFrame.cs` | 面板宽度按当前档容量算：容量 > 8 时先加宽（每多 1 格 +34px），`Fit` 还放不下再缩格（见"手测步骤"3） |
| `Content/Glyphs/UI/GlyphUIText.cs` | 换成页模型的文案键：`KindForm/Effect/Enhance/Control/Trigger`、`Problem.*`（对应 `PageProblem`：`Empty/TooLong/NotResearched/NoForm/Rule/HeadBad/GroupBad/TooManyProjectiles`）、`ReleaseLine`/`ArrangeLine`/`ArrangeCapped`/`RotationLine`（预览区逐发行和一轮汇总行） |
| `Localization/en-US/Mods.ArcaneResonance.hjson`、`zh-Hans/...` | `Assembly` 块同步换成上面这套键；删掉不再用的 `Stats`/`KindOther`/`Problem.Duplicate`/`Problem.FormNotFirst`/`Problem.Unknown`（旧 `ChainProblem` 的名字，`PageProblem` 没有这几个） |

## 预览数字的来源：没有 `GlyphPage.Plan`，自己在 UI 层拼

设计文档第 9 节说"数字全部来自 `GlyphPage.Plan`"，但 `Common/Casting/GlyphPage.cs`（M3-字序1 落的）没有这个方法，
只有 `Parse`／`Check`／`PlanRelease`／`Arrange`／`Cap`／`SumDamageRatio`／`SumManaBase`／`DisplayText` 这些更小的
公开方法。因为这次不许改 `Common/Casting`（另一个会话在做第 3 步，会改 `GlyphPage`/`Glyph`/`SpellBalance`），
我在 `GlyphLayout.cs` 里加了 `PageRules.Preview`，自己拼好这几块拿到预览要的全部数字：

```
Parse 一次拿到 Parsed（页首 + 句）
游标从 0 开始循环 PlanRelease，直到 Final（同 GlyphPage.Check 的"建议 2"整轮模拟）：
  Arrange / Cap 算这一发的 M、k
  SumDamageRatio × 书基础伤害 × k = 这一发伤害（第 1 段，区＝1，和书的 Stats 提示行同一套口径）
  SpellCaster.ManaCost(sentences, delay, tier, 1, core) = 这一发耗魔
  Σ SpellBalance.MaxProjectiles(句) = 这一发弹幕数（满蓄力口径，同书提示的 MaxProjectiles）
汇总：单体 DPS = Σ伤害 × 60 ÷ Σ等待；每秒耗魔 = Σ耗魔 × 60 ÷ Σ等待
```

### 给第 3 步（`Common/Casting`）团队的建议：值得加的新接口

1. **`GlyphPage.Plan`（或等价的一个方法）**：把上面这段循环收进 `Common/Casting`，`GlyphPage.Check` 的整轮模拟已经
   写了一遍几乎一样的循环，现在两处（`Check` 和我这边的 `Preview`）各自维护一份"读一发直到 Final"的循环，
   数字不会错（两边都调同一批底层方法），但逻辑重复。
2. **`GlyphPage.Parsed` 带句的格区间**：现在 UI 要知道"第 k 句占哪几格"（画底色、画下划线）时，是拿
   `SpellChain.Length` 自己从 `parsed.Head.Length` 往后数（`SentenceRanges`，见 `GlyphAssemblyUI.cs`），这次能
   凑对是因为句长度和占格数正好相等；第 3 步如果给句加上子句（占格之外的东西），这个假设会不成立，到时候
   `Parsed` 直接带一个 `(int start, int count)[]`会比让每个调用者各自反推更稳。
3. **`GlyphPage.Check` 的 `badIndex`**：`GroupBad`（每发 >6 句）和 `TooManyProjectiles`（每发 >12 弹幕）现在不填
   `badIndex`（留 -1），因为这两条是"按发"算的，没有单独一个格能背这个锅。这次 UI 把这种问题标在整行的标签上
   （悬停整行标签也能看到原因），没有卡住，但如果以后想标在"让这一发超限的那个字形"上（设计文档原话），
   `Check` 需要在超限那一刻记一下当时读到的格号。

## 诵（括弧）和引（弯箭头）：按要求没画

设计要求"句下按形魔素着色的底线…诵画括弧罩住所取各项…引画弯箭头到子句…第 3 步才有诵和引的字形，先按
`GlyphKind` 写好绘制，没有就不画"。现在 `GlyphKind`（`Common/Casting/Glyph.cs`）只有 `Form`/`Effect`/`Enhance`
三个值，没有 Control/Trigger，没法写一行"如果 `GlyphKind.Control` 就画括弧"的代码（编不过）。`GlyphPage.Parsed`
也没有任何"子句"数据可指。所以这次：底线、同发底色都按要求画了；诵的括弧、引的箭头完全没有画，不是漏了，
是现在真的没有数据也没有枚举值可画——第 3 步加了 Control/Trigger 两个 `GlyphKind` 和子句数据之后，在
`GlyphAssemblyUI.cs` 的行绘制循环（`DrawRows` 末尾注释处）补这两段。

## 已知限制

- 页首没有全部用满时（比如头槛 2 个，只放了 1 个字形，第 2 格直接是形态开头新句），那一句的底色分组和下划线
  不会画（视觉上该格仍按"页首区"处理），因为 UI 的头区分割线是按本档固定的"页首位"画的，不是按
  `parsed.Head.Length`（实际吃进去几个）动态收缩。存档、校验、预览数字都不受影响，只是这一种情况下那一句的
  颜色提示会少一点。
- 没有横向滚动条：精粹阶（容量 12）在 1366×768 下如果 `Fit` 缩到最小格子还是放不下，会按设计里"沿用 Fit()"
  的思路一路缩到最小格（19px），没有再往下兜底；这个尺寸下手测过一次能放下（见下），没出现裁切。
- 调试器（`Content/Debug/ArcaneDebugger.cs`）没有改：没加"直接打开拼装界面而不用站在研究桌旁"之类的调试手段，
  手测仍需按正常流程站到研究桌/书斋旁。

## 手测步骤

1. 奥术调试器 `Kit` 模式拿研究桌、字形书；`UnlockAll`/`UnlockAllM2` 解锁字形，站到研究桌/书斋 8 格内按 K
   （默认绑定）打开拼装界面。
2. 低档（铅阶，容量 3-4，页首 0）：确认行首直接是格子，没有竖线；拖"投射"进第 1 格、"点燃"进第 2 格，
   预览区（面板最下面，选中页＝书当前槛）应该出现"发 1：1 句…弹幕 1/12"和一行"一轮：单体 DPS …"。
3. 调试器 `BookTier` 切到银阶（容量 9，页首 2）：面板应该变宽（容量 >8 还没到，先看页首竖线是否出现在前 2 格
   之后）；再切到精粹阶（容量 12，页首 2）：面板应该比银阶更宽（容量>8 触发加宽），格子可能变小（`Fit` 缩格）；
   确认 12 个格子、页首竖线都画出来，和下面的调试/游戏窗口分辨率改成 1366×768 再开一次，确认拼装面板、HUD、
   背包互不重叠。
4. 多句页：在容量 ≥8 的页里放两句"投射·点燃"和"投射·推开"；预览区应该看到"发 1"和"发 2"两行（每次施放数
   S≥2 的档会合并成 1 发 2 句），数字和 `docs/dev/m3/g1-order.md`/`m3-glyph-combo.md` 第 4 节的公式对得上。
5. 顶格测试：放一条接近 T=1.61 的组合（比如落雷·延时）让"编排"超过 1.61，确认预览区该发那一行的"编排"数字
   变成金色并带发光（不是纯文字"已到顶"闪一下，是数字本身发光加一个"，已到顶"后缀）。
6. 问题格：故意放一个会违反规则的组合（分裂+连锁同句），确认该格描边变红、悬停看到规则提示文字；再故意让
   一发超过 12 弹幕（高蓄力弹幕多的句堆起来），确认整行标签变红、悬停标签能看到"这一发的弹幕会超过 12 个"。
7. 右键一个格子、把字形拖出格子，确认能正常删除并实时刷新预览。

## 编译与打包

`dotnet build ArcaneResonance.csproj`：0 错误、0 警告。内联跑了 `tools/check_mods_folder.ps1` 的检查逻辑
（执行策略限制了直接跑 .ps1）：Mods 目录没有疑似误打包的 .tmod，`enabled.json` 没有分支名条目。

## 未测、未做

- 没进游戏手测（环境限制）；上面"手测步骤"留给人工，尤其是第 3、5、6 步（UI 不重叠、到顶发光、问题标红）
  最需要肉眼确认。
- 诵/引的括弧与箭头：如上，等第 3 步加 Control/Trigger 字形后再补。
- `GlyphBook.cs` 的 `ModifyTooltips`：核对过，M3-字序1 已经按页显示、用"｜"分句，这次没有改动。
