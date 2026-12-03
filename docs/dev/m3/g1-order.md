# M3-字序1：读序与存档（m3-glyph-combo 第 10 节步骤 1）

分支 `m3/g1`，基于 main `d75bdea`。只做设计文档第 11 节 5 个待定问题的"已定"落实、4 条必改、2 条建议的落实（commit 1），
以及第 10 节步骤 1"读序与存档"的实现（commit 2）。不加新字形，不做拼装界面（第 10 节步骤 2），不做控制字形与配伍反应
（步骤 3、4）。

## 改了什么（commit 2，代码）

| 文件 | 改动 |
|---|---|
| `Common/Casting/Glyph.cs` | `GlyphId.None` 31→63（为 6 位 id 让路；id 本身不变，本步不加字形） |
| `Common/Casting/SpellChain.cs` | `Packed`/`FromPacked` 改 6 位打包（掩码 63，位移 6/12/18）；新增 `FormMana`/`OtherMana`（耗魔新公式用）；`IsUnlockedFor` 去掉"按装订阶限链长"的检查（职责移交 `GlyphPage.Check`），签名简化为 `(Player)` |
| `Common/Casting/SpellBalance.cs` | 新增页表：`PageCapacity`/`CastsPerRelease`/`ReleaseBaseDelay`/`PageHeadSlots`/`PageTriggerDepth`（容量、S、B、页首位、引深度，按装订阶 1-8）；`MinCycle`=22（R，各档一致）；`ArrangeCap`=1.61（T）；`FormDelayTicks`=10；`StageFactor(stage, D)`（σ(s,D)，复用现有 `StageTicks`/`StageDamage`，不新增数组） |
| `Common/Casting/GlyphPage.cs`（新） | 页的纯逻辑：`Parse`（页首+句）、`Effective`（页首合并进句）、`PlanRelease`（读一发，游标推进，末发判定）、`SumDamageRatio`/`Arrange`/`Cap`/`SumManaBase`（M、k、耗魔基数）、`Check`（结构+研究+整轮模拟校验，建议 2） |
| `Common/Casting/CastingPlayer.cs` | 加每页游标（本地，不存档不同步，`CursorOf`/`SetCursor`） |
| `Content/Glyphs/GlyphBook.cs` | `chains[6]`→`pages[6][12]`；存档 v4（`pages` 压扁 byte[72]，不转换旧 `chains`，`tier`/`active` 照读）；`NetSend`/`NetReceive` 按页收发，未知 id 当 None，整页 `Check` 不过换默认页；提示行、右键轮换预设改走页 |
| `Content/Glyphs/SpellCaster.cs` | `Cast(chain,...)`→`CastGroup(...)`：读当前发（`GlyphPage.PlanRelease`），逐句生成弹幕，伤害共享这一发的 k（编排乘数截顶）和 σ(stage,D)；耗魔新公式只对形乘装订倍率；污染量改用"tier=1"调用同一公式取未缩放基数（保持 `SpellBalance.Pollution` 的既有约定） |
| `Content/Glyphs/GlyphChargeProj.cs` | 松手调 `CastGroup`；蓄力中途的"下一档够不够魔"检查、松手后的 `SetDummyItemTime` 都改成按这一发的 D/等待算，不再是固定 22 |
| `Content/Glyphs/UI/GlyphLayout.cs` | 编译适配：`Read`/`SetSlot` 改成读写"该槛页的第 1 句"（单句页），不改这个文件对外的方法签名，`GlyphAssemblyUI.cs`/`GlyphAssemblySystem.cs` 不用动 |
| `Content/Debug/ArcaneDebugger.cs` | 加一个调试模式 `PageTest`：往手持书的当前槛写一页"投射·点燃｜投射·推开"（2 句），用于手测轮换和 B 随档变化 |

未改：`Content/Glyphs/GlyphSpellProj.cs`、`GlyphBoltProj.cs`、`GlyphStrikeProj.cs`、`GlyphTouchProj.cs`、`GlyphSelfProj.cs`、
`GlyphFootProj.cs`、`CircleProj.cs`、`GlyphFx.cs`——评审 grep 出来的"为编译而动的引用点"实际都只用 `SpellChain` 不变的公开接口
（`Form`/`Glyphs()`/`Has()`），6 位打包只在 `SpellChain.Packed`/`FromPacked` 内部，这几个文件不需要改一行。
`Localization/*.hjson` 未改：没新增玩家可见文案（锁定提示复用现有 `GlyphText.Locked`），调试器新模式的英文默认文案走
`Mod.GetLocalization(..., () => "...")` 内联兜底，和既有的 `AbyssKit` 等模式一致。

## 改了什么（commit 1，设计文档）

见 commit 1 本身（`M3-设计：字形组合按评审修订`），落实评审的 4 条必改、2 条建议、第 11 节 5 个已定问题；详见
`docs/design/m3-glyph-combo.md` 本身的改动。

## 验收自查：单句页 DPS 与改前一致

链"投射·点燃"（Bolt+Ignite），第 1 段（不蓄力），区＝1。D＝B(装订阶)+10，wait＝max(D, 22)。因为每个装订阶的 B
（12/12/11/10/9/8/7/6）都 ≤12，所以 D 永远 ≤22，wait 永远是 22（和改前的固定 `UseTime=22` 一致）；M＝1.0×22/D ≤1.61（Bolt
的 r 只有 1.0，远够不到 T），k 永远是 1。于是伤害＝W×1×1×1×区＝W，和改前的"W×FormDamage×StageDamage[0]×区"完全一样。

| 装订阶 | W（BindingDamage） | B | D | wait | k | 每发伤害 | DPS＝伤害×60/wait | 改前 DPS |
|---|---|---|---|---|---|---|---|---|
| 铅阶（1） | 12 | 12 | 22 | 22 | 1 | 12 | **32.7** | 32.7 |
| 铜阶（4） | 68 | 10 | 20 | 22 | 1 | 68 | **185.5** | 185.5 |
| 银阶（6） | 100 | 8 | 18 | 22 | 1 | 100 | **272.7** | 272.7 |

三档都和改前相同；铜阶、银阶的数字也正好和 `docs/design/m3-glyph-combo.md` 第 4 节示例 4、5 的"对照"列（投射单句 185.5
DPS / 272.7）对得上，不是巧合，是同一条公式。

## 已知限制（不在这次必改/建议范围内，未改）

T＝1.61 的截顶用的是"这一发的 D"而不是固定 22：早期档 B 更大、D 更接近 22，越到后面 B 变小、D 变小，M＝r×22/D 会变大。
对 Bolt 这种 r＝1.0 的简单句，M 在所有档都远小于 1.61，k 始终是 1，DPS 不受影响（上面的自查已覆盖）。但对已经贴着
T 的组合（例如落雷＋延时，r＝1.4×1.15＝1.61，正好等于 T），到了高档（D 更小）M 会超过 1.61，k<1，这类链在高档的单体 DPS
会比改前略降（精粹阶算出 k≈0.73）。m3-glyph-combo 的示例 3、4、6 本来就是"顶到 T"的案例，设计文档也承认到顶后
"单体 DPS＝W×1.61×60÷22"是意料之中的封顶，但它假定的是 D＝22，没注意到 D 会随档变小，这是设计公式本身的一处边界情况，
不是本步实现引入的偏差；按验收要求只需要单句页 DPS 一致，上面三档的自查已满足，这里记录下来留给后续版本（例如把 M
公式里的分母换成"这一发的 wait"而不是"D"）去看要不要收紧。

## 手测步骤

1. 用 `tools/check_mods_folder.ps1`（本次运行过，Mods 目录和 enabled.json 都没有疑似误打包条目）确认后，进游戏，
   用奥术调试器给自己一套 M1/M2 工具包（`Kit` 模式）拿到字形书。
2. 单句对照：书默认槛就是单句页（投射·点燃等），正常蓄力 1/2/3 段施放，手感应该和改前一样。
3. 轮换测试：调试器切到 `BookTier` 模式按几次把书的装订阶调到 2 档以上（容量 ≥5，`PageTest` 写的 4 格页才放得下），
   再切到 `PageTest` 模式用一次：往当前槛写"投射·点燃｜投射·推开"。低档（铅/锡/铁，S=1）应该看到一发点燃、下一发
   推开交替；铜阶起（S=2）应该看到一次松手同时打出点燃和推开（两句合并进一发）。聊天栏会打印这一发的 D、本档的 B、
   S、等待 tick，方便和上表对账。
4. 再用 `BookTier` 切几档，重复第 3 步，确认等待 tick（蓄力松手后的下一次可施放间隔）随 B 变化：B 越小（高档）单句页
   的 wait 仍钳在 22（因为 R=22 的下限），但多句页的 wait 会跟着变，和上面"已知限制"一节的 D 公式一致。

## 编译与打包

`dotnet build ArcaneResonance.csproj`：0 错误、0 警告。内联跑了 `tools/check_mods_folder.ps1` 的检查逻辑（执行策略
限制了直接跑 .ps1，改用等价的内联命令）：Mods 目录没有疑似误打包的 .tmod，`enabled.json` 没有分支名条目。

## 未测、未做

- 没进游戏手测（环境限制，上面"手测步骤"留给人工）；DPS/耗魔全部是公式推算。
- 页首（页首位 >0 的档，第 3.3 节的"页首合并进每句"）的合并逻辑写了（`GlyphPage.Effective`/`HeadFits`），但目前没有
  任何授权渠道能真的往页首写字形（拼装界面是第 10 节步骤 2），只有单元逻辑层面可用；不在本步验收范围。
- `SpellBalance.PageTriggerDepth` 表已经按设计写好，但没有任何代码读它（触发字形是步骤 3 才加），是为步骤 3 预留的
  纯数据，本身不是死代码风险（不会被误调用出错的路径）。
