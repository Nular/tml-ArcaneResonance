# M3 第二轮评审修复报告

> 依据：`docs/dev/m3/round2-review.md`（提交 6d47e88）。直接在 main 上改，基线 7254b05，没有开分支，没有推送。
> 代码提交（前缀"M3-评审修复："）：fd22a55（核心）、6628c8b（拼装界面与文案）、4717761（秘银坩埚、注释、脚本行尾）。
> 构建：`dotnet build` 0 错误 0 警告，已打包到 Mods 目录；`tools/check_mods_folder.ps1` 通过。
> 没进游戏，没测联机，全部是按代码推算，手测清单见末尾。

## 一、必改（11 条全部修复）

| # | 改了什么 | 文件 |
|---|---|---|
| 1 | `LoadData` 和 `NetReceive` 都先读 `tier` 再读页。读档校验新增 `structureOnly`：容量只对 `MaxCells`(12) 判，不依赖世界旗标；真正的容量限制仍在 `SetPage` 写入时判。 | `Content/Glyphs/GlyphBook.cs`，`Common/Casting/GlyphPage.cs`（`Check` 加参数） |
| 2 | 删掉放字形时的 `row.Remove(g)`。拖起时 `Press` 已经把那一格取出，位置不变。同名字形可在一页里放多次。 | `Content/Glyphs/UI/GlyphAssemblyUI.cs` |
| 3 | 按你定的第一种：`PlanRelease` 读空就继续往后读，直到读出至少一句或到页尾；剩下全是"顿"时本轮结束；游标落在全是"顿"的尾巴上时从头重来一次。`Check` 增加：整轮模拟里出现读不出任何句的一发，返回 `Empty`。 | `Common/Casting/GlyphPage.cs` |
| 4 | 游标改为带"页键"：`PageKey(slot)` 是（装订阶＋整页字形）的哈希，`CastingPlayer.CursorOf/SetCursor` 带键，键变了游标归 0。一个机制覆盖改页、升档、调试器改阶、换另一本书，不需要每个入口各改。 | `Common/Casting/CastingPlayer.cs`，`GlyphBook.cs`，`SpellCaster.cs` |
| 5 | 新增 `SpellBalance.DamageRatio(chain)`（形 × 延时 1.15 × 疾 0.9 × 重 1.25）和 `SpeedFactor`（疾 ×1.5、重 ×0.8）。`SumDamageRatio`、`SubDamageRatio`、`CastGroup`（主句和子句）都改用它；主弹幕和子句投射的初速度乘 `SpeedFactor`。 | `SpellBalance.cs`，`GlyphPage.cs`，`SpellCaster.cs`，`GlyphPayloads.cs` |
| 6 | `Release` 新增 `ControlMana`，`TakeOne` 读到诵时累加其原价耗魔。`ManaCost` 合并为唯一一个 `ManaCost(in Release, tier, stage, core)`，施放、书提示、蓄力检查、拼装预览、污染（tier 1 无倍率）全部走它。 | `GlyphPage.cs`，`SpellCaster.cs`，`GlyphBook.cs`，`GlyphChargeProj.cs`，`GlyphLayout.cs` |
| 7 | 子句为脚下时伤害除以 `GlyphFootProj.Pulses`（下限 1）。 | `Content/Glyphs/GlyphPayloads.cs` |
| 8 | 补 `CastEmpty`、`TriggerBad`、`TriggerEmpty`、`TooDeep` 四条问题文案，中英文都补，`GlyphUIText` 默认值同步；`GroupBad` 文案加上"自身/脚下"。顺带新增 `HeadHint`（建议 9 用）。 | `Localization/*/Mods.ArcaneResonance.hjson`，`GlyphUIText.cs` |
| 9 | 预览超过 7 发时，"…+N"和"一轮"汇总分两行画，`PreviewHeight` 多留一行。 | `GlyphAssemblyUI.cs` |
| 10 | `SpawnSub` 入口检查存活弹幕数，达到 min(60, 服务器 `MaxProjectilesPerPlayer`) 就不生成（魔已扣，不退）。 | `GlyphPayloads.cs` |
| 11 | `Arrange` 加 `final` 参数，末发分母取 `max(D, 22)`（`GlyphPage.WaitOf`）；施放、预览、耗魔三处都传 `rel.Final`。设计文档同步（3.2、3.4、3.6、3.7）。 | `GlyphPage.cs`，`SpellCaster.cs`，`GlyphLayout.cs`，`docs/design/m3-glyph-combo.md` |

新问题文案（必改 8），照 `copy-style.md` 的口吻写成"问题名：一句话"：

- 诵无可诵：双诵、三诵之后要有足够的句子，页尾不会绕回
- 引接不上：触发只配投射 / 触碰 / 落雷，定时只配投射；子句只能是投射 / 触碰 / 落雷 / 脚下
- 引后无句：触发、定时之后要紧跟一句，不能是页尾，也不能是诵
- 引套得太深：子句里再带引，要装订到第 4 阶以上；前三阶只容一层

## 二、建议

| # | 状态 | 做法 |
|---|---|---|
| 1 | 已修 | Boss 账本的 key 和最大生命取 `realLife` 指向的本体（`LedgerNpc`）。 |
| 2 | 已修 | 自身、脚下主句生成后登记 release tag，计入 Boss 账本和世用总量。阵不动。 |
| 3 | 已修 | `Check` 对同一发里第二个自身或脚下返回 `GroupBad`。 |
| 4 | 已修 | `GlyphPayloads.TakeWorld/RefundWorld`：一发内挖掘 ≤40、冻水 ≤24、净化 ≤45，用不完的退回。`ApplyWorld` 的冻水和挖掘走它，净化按整份判。 |
| 5 | 已修 | `MithrilCrucibleTE.FindFusable` 先算融合后的魔素种类数，超过 `MaxAspects` 的配对不提供。 |
| 6 | 已修 | `RegisterRelease` 和 `SpawnSub` 判断 `0 <= who < Main.maxProjectiles`。 |
| 7 | 已修 | 能否施放和蓄力检查都改用带子句、诵的 `ManaCost(rel, …)`（与必改 6 同一处）。 |
| 8 | 写进设计 | 不改代码；设计 3.4"放在哪"写明触碰子句在玩家处放出。 |
| 9 | 已修 | 页首格按 `parsed.Head.Length` 画，分隔线跟着实际页首；页首空位拖入时悬停显示 `HeadHint`；诵的提示线从实际页首之后开始找。 |
| 10 | 已修 | 拼装界面只画已开启的槽加一行"未开启"（`VisibleRows`）。 |
| 11、12、14 | 未做 | 评审标为可选。 |
| 13 | 已修 | `GlyphSpellProj` 新增 `BeforeForget()` 钩子，`GlyphBoltProj` 在死亡前（命中、撞墙、超时）把还没放的定时子句放出。设计 3.4 同步。 |
| 15 | 已修 | `SpellChain.cs` 注释改 24 位；`tools/art/g3_control_runes.py` 行尾统一 CRLF。回响、随机笔记两项评审标为"留待"，没动。 |

## 三、已知限制

- 净化的世用总量只在"整份放得下"时才执行，放不下就整句跳过，不做部分净化（代码里有 `shortcut` 注释）。部分放得下时那一份预留不会退回，同一发里后面的净化可能被挡。
- 自身光环的"冰面"（`GlyphSelfProj` 每脉冲的冻水）和投射飞行途中的冻水仍用各自的单弹幕预算，没进一发总量。
- 读档只判结构，不判容量：铅阶旗标未开时，一页 4 格的旧档读进来保留，拼装界面会按"不通过"标红，施放不受影响。
- 编码：改过的文件保持与 HEAD 一致的无 BOM、CRLF，裸 LF 为 0（已检查）。

## 四、合并手测清单（修后应看到的结果，★ 最要紧）

1. ★ **存读档与联机收包**：把书调到铁阶以上，拼一页 6 格以上（带页首更好），保存退出再进。应看到：页原样还在，没有被换回默认页。联机时让另一人看你的书提示，应与你本地一致。
2. ★ **同字形多次**：一页里放 4 个"投射"，再拼设计示例 5（四个"投射·分裂"）。应看到：每个都能放进去，不会少；页内拖动一个有重名的字形，只动被拖的那一个。
3. ★ **顿**：S＝1 的书拼 `投射 顿`，连续按住松手 5 次。应看到：每次都能放出，不卡住，不弹"未解锁"。再拼 `双诵 顿`（页里再无别的句）：应标红"空"，不保存。
4. ★ **疾/重**：对着木桩，带疾的投射应明显更快、单发伤害略低（×0.9）；带重的更慢、单发伤害更高（×1.25）。与不带时对比 DPS，应有变化，不再只是延迟变化。
5. ★ **双诵页耗魔**：铁阶 `双诵 落雷·点燃 落雷·延时`。设计值 42.0，书提示、预览、实扣三处应都是 42 左右（修前是 39.6）。
6. ★ **触发 → 脚下**：`投射·触发 → 脚下`，对木桩打一发。应看到：脚下三次爆发的总伤害约等于一份子句预算，不再是 3 倍。
7. ★ **Boss 单发 10%**：用调试器给高伤书，对 Boss 蓄满放一发（带分裂 / 连锁 / 蒸腾更好），总伤害不超过 10% 最大生命。再打毁灭者：整条各节合计不超过本体最大生命的 10%（修前每节各有 10%）。自身、脚下打 Boss 也应计入。
8. ★ **高档单句落雷 DPS**：精粹阶（调试器）单句"落雷"，DPS 应接近设计值 618（修前约 517）；"落雷·延时"同理。预览里这一页的"编排"值应是 Σr（不再除以小于 22 的 D）。
9. **编辑后游标**：多发页打一发后改动页内容，下一发应从头（第 0 项）读，不会把子句当主句放出。调试器改阶、升档后同理。
10. **界面重叠**：1366×768 和 1080p 各开一次拼装界面，铁阶、银阶、精粹阶各看一次。应看到：只有已开启的槽加一行"未开启"；预览超过 7 发时"…+N"和"一轮"各占一行；铁阶以形开头的页，第一个"形"格是普通格（有下划线），页首空位拖入时悬停提示"页首空位：可拖入效 / 增"。
11. **错误提示**：故意拼"双诵"放页尾、"触发"后面不带形（或带自身）、前三阶带两层引、同一发放两个自身，应分别看到上面四条新文案和更新后的"这一发的句数…自身、脚下…"（中英各看一次），不再出现 `Problem.CastEmpty` 之类的键名。
12. **子句上限**：持续触发流（定时 / 触发母弹连发）把存活弹幕推到 60 时，子句不再生成；服务器配置调低 `MaxProjectilesPerPlayer` 时同样被挡。
13. **定时提前死亡**：定时投射在 0.5 秒前命中敌人或撞墙，子句应在它消失的位置放出。
14. **世用总量**：一发里放三句"投射·挖掘"（蓄满），挖掘总格数不超过 40；冻水 ≤24。
15. **秘银坩埚**：锅里已有 4 种魔素，其中两种各 ≥2 点，融合产物是第 5 种：不应提供融合（悬停和右键都没有），已有种类内的融合照常。
16. **配伍反应、阵心回显、升档笔记门槛**：照评审第四节原清单（11、14、15 条）复测，本轮没改这些。
