# M3 第二轮只读评审（3942a32..7254b05）

> 只读评审，未改代码、未编译打包、未提交、未推送。评审范围：`git log 3942a32..7254b05`（阵心回显、秘银坩埚/合成树/升书笔记门槛、字形组合 4 步）。对照：`docs/design/m3-glyph-combo.md`（含评审修订）、`docs/design/review/m3-glyph-combo-review.md`、`docs/design/m3-systems.md`、`docs/dev/m3/g1-order.md`、`g2-ui.md`、`g3-control.md`、`g4-react.md`、`r3-core.md`、`r3-tree.md`。
> 方法：逐文件读代码并按调用链推算；没有进游戏。凡"推算"都标了，手测清单在末尾。

## 结论先看

**必改 11 条，建议 15 条。** 最要紧的 4 条：

1. **必改 1（坏档）**：`GlyphBook.LoadData` / `NetReceive` 先读页、后读 `tier`，页校验用的是还没读进来的默认 `tier=1`。多格页（超过铅阶容量）每次读档、每次联机同步都会被换回默认页。
2. **必改 2（功能不可用）**：拼装界面放字形时 `row.Remove(g)`，同一页里放不了第二个同名字形。设计文档的示例 5、6（4 个"投射·分裂"）在界面里拼不出来。
3. **必改 3（死锁）**："顿"落在一发的第一项时，读出来是空发。施法器遇到空发直接返回 false 且不推进游标，这本书这一页从此打不出去。`GlyphPage.Check` 放行这种页。
4. **必改 5、6（数值）**：疾、重两个增强字形只有延迟和耗魔，没有任何伤害或弹速效果；双诵、三诵的耗魔没有计入每发耗魔。

## 一、必改

### 必改 1　读档/联机收包先读页后读 tier，多格页被换回默认页（坏档、丢档）

- `Content/Glyphs/GlyphBook.cs:434-437`：`LoadData` 里先 `LoadPages(...)`（调 `SetLoadedPage`），之后才读 `tier`。`SetLoadedPage`（`GlyphBook.cs:473-479`）调 `GlyphPage.Check(page, null, tier, ...)`，此刻 `tier` 字段还是 `= 1` 的初值。
- `GlyphBook.cs:491-495`：`NetReceive` 同样先 `LoadPages` 后读 `tier`。
- `Common/Casting/GlyphPage.cs:495`、`:507`：`Check` 用 `PageCapacityNow(tier)` 和 `PageHeadSlotsFor(tier)`。tier=1 时容量只有 3（或 4），页首位 0。所以铁阶以上的 5、6、…、12 格页，以及以页首字形开头的页，都会 `TooLong` / `Rule` 失败，被 `DefaultPages()` 换成默认页。
- 另一个叠加问题：铅阶本身的容量 3 或 4 取决于世界旗标 `PreHardmodeTier`（`SpellBalance.cs:26`、`:62`）。玩家档案先于世界加载，此时旗标是上一个世界遗留的静态值，所以铅阶 4 格页在读档时也可能被判超长。
- 后果：单机每次进游戏丢页；联机时书经过 `SyncEquipment`、箱子、掉落，服务端和其他客户端那份会被重置，只有持有者本地那份（内存里还在）看起来正常。这条比设计评审里"读旧档"的担心更直接：新档也会丢。
- 建议修法：两处都先读 `tier`，再读页。读档校验不要依赖世界旗标，容量按 `GlyphPage.MaxCells`（12）放宽，真正的容量限制留给拼装时的 `SetPage`。读档校验只判结构，不判容量。

### 必改 2　拼装界面同一页放不了两个同名字形

- `Content/Glyphs/UI/GlyphAssemblyUI.cs:362`：`Release()` 里 `row.Remove(g); // moving inside a row, or re-adding: each glyph once`。这是 M2 单链"每字形一次"的遗留。
- 设计 3.3 明确放宽：同一字形可在一页出现多次，只是同一句内不能重复（`SpellChain.IsValid` 已管句内）。现在从字形盘拖一个"投射"进已有"投射"的页，会把旧的删掉。页内移动一个有重名的字形，会误删另一个。
- 示例 5（四个"投射·分裂"）、示例 6、任何"双诵 A A"都拼不出来，字形组合的核心用法被界面卡死。
- 修法：删掉 `row.Remove(g)`。拖起时 `Press()` 已经 `RemoveAt(i)`（`:348`），位置是对的。

### 必改 3　"顿"开头的发是空发，页被卡死；Check 放行

- `GlyphPage.cs:275-276`、`:297-303`：`顿` 被当作 n 次读取里的一次，吃掉后结束这次读。若它恰好是一发的第一项（例如 S=1 的页 `A 顿`，或 S=2 的页 `A B 顿 C`），这一发读出 0 句，`PlanRelease` 返回 `Sentences.Length == 0`（`:357-360`）。
- `SpellCaster.cs:146-147`：`CastGroup` 见到空发直接 `return false`，不推进游标（游标只在 `:281` 推进）。`GlyphBook.cs:196-203` 的 `CanUseItem` 也在空发时返回 false，并弹"未解锁"提示。游标永远停在那个"顿"上。
- `GlyphPage.Check` 的整轮模拟（`:536-555`）遇到空发只是不累加句数，返回 `None`，放行。拼装界面的预览（`GlyphLayout.cs:137`）遇空发直接 `break`，玩家只会看到预览"少了几发"，不会看到错误。
- 设计 3.2 本身有同样的漏洞（"顿"算一项），要么改设计，要么改读法。
- 修法（任选）：`PlanRelease` 遇到空发时继续向后读，直到读出至少一句或到页尾；或 `Check` 对空发返回新问题并让界面标红；或 `Check` 直接禁止"顿"位于一发开头。推荐第一种，改动最小且不会卡死。

### 必改 4　游标不随页编辑、升档重置，可能从子句中间开读

- `CastingPlayer.cs:74-81`：游标只有 `CursorOf/SetCursor`，只在 `SpellCaster.cs:281` 写。`GlyphBook.SetPage`（`GlyphBook.cs:109-120`）、`GlyphAssemblyUI.Commit`（`GlyphAssemblyUI.cs:138`）、`TryRebind`、`DebugSetTier`、右键轮换预设都不动游标。
- 后果：多发页打到一半，玩家改了这一页。游标仍指向旧下标，新页的这个下标可能正好是某句的子句、一个"诵"、甚至刚被删短的页尾。`PlanRelease` 对越界用取模兜底（`GlyphPage.cs:350`），不会崩，但会把子句当主句放出来（例如落雷子句被当成主弹幕发射，并按主句耗魔和伤害算）。
- 修法：`SetPage` 成功后、`TryRebind`/`DebugSetTier` 后，把对应槽（或全部槽）的游标置 0。`SetPage` 已有 `Player` 参数，可直接 `player.Casting().SetCursor(slot, 0)`。
- 设计 3.6 的"换页不清计时（防止靠换页跳过等待）"说的是等待计时，不是游标，两者不冲突。

### 必改 5　疾、重没有伤害/弹速效果

- `Common/Casting/Glyph.cs:161-162` 登记了疾（延迟 -4）、重（延迟 +6），代码里没有任何地方读 `GlyphId.Haste` / `GlyphId.Heavy`（全仓库 grep 只命中表项和研究 id）。`SpellBalance.FormDamage`（`:131`）、`GlyphPage.SumDamageRatio`（`:376-386`）、`SpellCaster.CastGroup` 的 `r`（`SpellCaster.cs:198`、`:224`）都只认延时 1.15。弹速没有处理（`GlyphBoltProj` 的速度常量 `Speed = 11f` 固定）。
- 设计 2.3 / 3.7：疾＝弹速 ×1.5、伤害 ×0.9；重＝伤害 ×1.25、弹速 ×0.8，两者都应计入 r_i 和 M。
- 现状：疾白送 4 tick 延迟，重白收 6 tick 延迟和 4 点耗魔，玩家会觉得字形坏了。`g3-control.md` 没把这点列入"已知限制"，等于漏做。
- 修法：`r_i` 乘 0.9 / 1.25（三处同步：`SumDamageRatio`、`SubDamageRatio`、`CastGroup`），`GlyphBoltProj` 初速度按字形缩放。

### 必改 6　双诵、三诵的耗魔没计入

- 设计 3.8：每发耗魔＝段系数×k×(Σ每句实耗＋**Σ诵的耗魔（原价）**)×(1−书芯减免)。示例 3 的 42.0 就是 (24.2＋25.2＋**3**)×0.802。
- `GlyphPage.SumManaBase`（`:416-435`）只求和句和子句。`Release`（`:205-225`）没有携带"这一发读了哪些诵"。`SpellCaster.ManaCost`（`SpellCaster.cs:98-122`）因此漏掉诵。
- 照代码算示例 3 是 (24.2＋25.2)×0.802＝39.6，不是 42.0。三诵（耗魔 6）漏得更多。预览、书提示、实扣三处一致地偏低，所以界面上看不出矛盾。
- 修法：`PlanRelease`/`TakeOne` 里把读到的诵的 `GlyphDef.Mana` 累加成 `Release.ControlMana`，`ManaCost` 与预览的 `SumManaBase` 都加上，乘 k 和段系数。

### 必改 7　脚下子句每次触发伤害是设计的 3 倍

- `GlyphPayloads.cs:117-120`：子句为脚下时，`Projectile.NewProjectile(..., parent.Damage, ...)` 直接用 `subDamage`（整句子句总伤害÷母句主弹幕数）。
- 主路径对脚下是 `Math.Max(1, (int)(total / GlyphFootProj.Pulses))`（`SpellCaster.cs:254`），因为脚下会爆发 `Pulses = 3` 次（`GlyphFootProj.cs:22`），每次命中都吃 `projectile.damage`。子句路径没有除以 3。
- 后果：`投射·触发 → 脚下·…` 的子句总伤害是预算的 3 倍，且不受 M 截顶，因为 k 是按"子句只算一次"算好的。这是设计允许的子句形态（2.2、3.4），不是边角用法。
- 修法：`SpawnSub` 的 `Foot` 分支传 `Math.Max(1, parent.Damage / GlyphFootProj.Pulses)`。

### 必改 8　4 个新问题类型没有任何文案，界面会显示键名

- `PageProblem` 新增 `CastEmpty`、`TriggerBad`、`TriggerEmpty`、`TooDeep`（`GlyphPage.cs:22-29`）。界面用 `GlyphUIText.Get("Problem." + p)`（`GlyphAssemblyUI.cs:156`）取文字。
- `GlyphUIText.cs:40-47` 的默认字典里没有这 4 个键，`Localization/zh-Hans/Mods.ArcaneResonance.hjson:525-533` 和 `en-US/...:525-533` 的 `Problem:` 块里也没有。`Get` 找不到默认值时用键名本身当默认文本（`GlyphUIText.cs:63`），玩家会看到 `Problem.CastEmpty` 这样的字样。
- 中英两边是"成对地缺"，所以对齐检查看不出来。引、诵是第 3 步才加的，第 2 步（界面）当时还没有这些问题类型，第 3 步没回头补文案。
- 修法：四个键中英各补一句，并同步 `GlyphUIText.cs` 默认值。

### 必改 9　预览区"…+N"和"一轮"汇总画在同一行

- `GlyphAssemblyUI.cs:676-678`：当 `list.Count > MaxPreviewLines(7)` 时，`"... +N"` 画在 `pos + (shown+1)*PreviewLineH`，`RotationLine`（一轮 DPS/耗魔）也画在完全相同的位置，两段文字叠在一起。
- `PreviewHeight`（`:229`）只给 `shown + 1` 行留高度，所以第 8 行也没留出来。
- 触发条件：一页一轮超过 7 发（铅/锡阶容量 3-5 格不会，铁阶起 S 小而容量大就可能，例如铁阶 6 格页每发 1 句）。
- 修法：汇总行改画在 `(shown + 2) * PreviewLineH`（有"…+N"时），`PreviewHeight` 同步 +1 行。

### 必改 10　子句生成不看存活弹幕上限

- 设计 6.1：每人存活弹幕 ≤60，"子句生成时没空位就不生成"。
- `GlyphPayloads.SpawnSub`（`:102-133`）直接 `Projectile.NewProjectile`，不查 `casting.LiveModProjectiles()`，也不看服务器配置 `MaxProjectilesPerPlayer`（`SpellCaster.cs:170-176` 只在松手那刻用过）。
- 触发每发 ≤6 次、每秒 ≤20 次，每个子句本身可能带 4 弹（落雷蓄满按第 1 段只 1 弹，脚下 1 弹），上限是有的，但持续 60 秒以上的触发流（脚下子句存活 ~2 秒）仍可能把存活数推到 60 以上；服务器管理员调低 `MaxProjectilesPerPlayer` 时子句会绕过配置。
- 修法：`SpawnSub` 入口加一次 `LiveModProjectiles() >= min(60, 配置上限)` 判断，满了就不生成（魔已扣，同"触发没发生也不退"）。

### 必改 11　高档单句页的单体 DPS 比改前低，与设计"单句页不变"矛盾

- 设计 3.6、4 节例 1/2：单句页每发都是末发，等待 max(D,22)，"单句书的 DPS 不随档变化，BindingDamage 表不用重新校准"。这个结论假设 D＝12＋10＝22。
- 代码里 B 随档降到 6（`SpellBalance.cs` 的 `ReleaseBaseDelay`），单句页 D＝B＋10 低至 16，但 M 仍用 D 算：`GlyphPage.Arrange`（`:400`、`:404`）＝Σr×22÷D。
- 推算（精粹阶 B＝6，D＝16）：落雷单句 M＝1.4×22÷16＝1.925，k＝0.836，每发 162×1.4×0.836＝189.7，等待 22，DPS＝**517**，设计预期 162×1.4×60÷22＝**618**，低 16%。落雷·延时 k＝0.727，DPS 低 27%。触碰（1.35）、脚下（1.3）同样偏低。银阶（B＝8，D＝18）、金阶（B＝7）同理，铁阶（B＝11，D＝21）只低约 4%。
- `g1-order.md` 的"已知限制"一节已经看到这个现象，但判断为"设计公式边界"留给后续。结论是：单句页 DPS 因升档而下降，升档反而变弱，应修。
- 修法：对末发，M 的分母用 `max(D, R)`，即 `M = Σr × 22 ÷ (Final ? max(D, 22) : D)`。非末发等待就是 D，不用改。预览（`GlyphLayout.cs:139`）和施法（`SpellCaster.cs:178`）两处同改，`Arrange` 加一个 `final` 参数即可。

## 二、建议

### 建议 1　Boss 10% 账本：分节 Boss 按 `realLife` 归一

- `GlyphPayloads.BossAllowance/AddBossDamage`（`:138-153`）key 是 `(tag, target.whoAmI)`，上限用 `target.lifeMax`。设计 6.3 写了"带 `realLife` 的分节 Boss 用本体的最大生命"，并标"实现前核：世吞、毁灭者的 `boss` 和 `realLife` 字段"，代码没做。
- 毁灭者每一节 `lifeMax` 约 8 万、`realLife` 指向本体：现在每节各有一个 10% 账，一发扫过 N 节就是 N×10%。世吞者每节 `lifeMax` 很小（<2000），整条不受限，这是设计允许的，但毁灭者那一类应归一。
- 修法：key 和 `lifeMax` 取 `target.realLife >= 0 ? Main.npc[target.realLife] : target`。

### 建议 2　账本只登记了主弹、子句、分裂、电弧、蒸腾，自身/脚下/阵/治疗/辉光没登记

- 登记点：`SpellCaster.cs:235/241/266`（Bolt/Touch/Strike）、`GlyphPayloads.cs:129-132`（子句）、`GlyphShardProj.cs`、`GlyphArcProj.cs`、`GlyphReactions.cs:69-86`（蒸腾）。
- 未登记：`GlyphSelfProj`（`SpellCaster.cs:244-250`）、`GlyphFootProj`（`:251-256`）、`CircleProj`（`:205-211`）。它们打 Boss 不进账本。伤害仍受单发 W×r×k×σ 预算约束，所以不会爆表，但"一发 ≤10%"对这三类不成立。
- 另外 `GlyphReactions.Apply` 对所有 `GlyphSpellProj` 子类都生效，自身光环每个脉冲都能触发蒸腾（`浸湿`＋`点燃`同句时隔一脉冲溅射一次），溅射伤害也没进账本（因为没 release tag）。
- 修法：自身、脚下主句生成后也 `RegisterRelease`；阵的归属另议。

### 建议 3　设计 3.9 规则 8 的后半（自身、脚下各最多 1 个）没做

- `GlyphPage.Check` 只数句数（`:548`，`items > 6`）。设计规定自身、脚下、召唤、每种阵一发各 ≤1，运行时靠 `KillOwn`（`SpellCaster.cs:246`、`:253`）让后放的杀掉先放的。
- 后果：`双诵 自身·治疗 自身·点燃` 两句都付耗魔，只剩第二句，第一句白付。
- 修法：`Check` 对同一发出现第二个自身/脚下返回 `GroupBad`。

### 建议 4　世用（挖掘/冻水/净化）的"每发总量"上限没做

- 设计 6.1："一发的挖掘格数 ≤40、冻水 ≤24、净化 ≤45，按句累加，超出的句不做世用"。代码里每句各自按 `SpellBalance.DigTiles(stage)` 等执行（`GlyphSpellProj.cs:189-190`、`:184`、`:198`），没有发级累计。
- 三句各 20 格挖掘是 60 格，超设计 40。不影响战斗平衡，影响世界破坏量，建议做或在设计里放宽。

### 建议 5　秘银坩埚融合可能让锅里魔素种类超过 4

- `MithrilCrucible.cs:152-154`：扣 a、b 各 2 点，加产物 3 点，没有 `WouldSpoil`/种类数检查（`Crucible.cs:139-146` 的检查只在丢料时用）。
- 当锅里已有 4 种、a 和 b 都还有余量、产物是第 5 种时，融合后种类变 5，超过 `MaxAspects=4`。之后 `CrucibleRecipes.Find(Contents, MaxAspects)` 对 5 种匹配行为未知。
- 修法：融合前算融合后的种类数，超出就跳过该对（`FindFusable` 里一起判）。

### 建议 6　`Projectile.NewProjectile` 失败返回 1000 而不是 -1

- `SpellCaster.cs:330`、`GlyphPayloads.cs:126`、`GlyphShardProj.cs`、`GlyphArcProj.cs` 的 `who >= 0` / `< 0` 判断，在没有空槽时拿到的是 `Main.maxProjectiles`（1000），会被登记成 `pending[1000]`。无害（只有一个 key，被下一次覆盖），但应改成 `who >= 0 && who < Main.maxProjectiles`。

### 建议 7　书的"能否施放"和蓄力中途的耗魔检查没带子句

- `GlyphBook.cs:205`、`GlyphChargeProj.cs:126-127` 用的是不带 `subs` 的 5 参数 `ManaCost`。带触发的页，"够不够魔"的判断偏低，进 `CastGroup` 后被真实公式拦下，表现是"能按下但放不出，也没有提示"。
- 修法：两处改用带 `rel.Subs` 的重载。

### 建议 8　触碰子句生成在玩家身上，不在命中点

- `GlyphPayloads.cs:121-124`：`Touch` 子句生成点是 `owner.MountedCenter`，方向取母弹速度。设计 3.4"放在哪：命中点"。触碰本来就是近战扇形，生成在命中点远处的意义不大，设计与实现取其一，建议在设计里写明"触碰子句在玩家处放出"。

### 建议 9　拼装界面页首格的画法与解析不一致

- `GlyphPage.Parse`（`:150`）只在页首字形是效/增时才吃进页首；`GlyphAssemblyUI.cs:521-536` 无条件把前 `HeadSlots` 个格子画成页首（金色框、无下划线、分隔线）。铁阶起的页如果以"形"开头（最常见），第一个"形"格会被画成页首格，没有句下划线，玩家会以为它没生效。
- 修法：页首格数按 `parsed.Head.Length` 画，分隔线在实际页首之后；页首空位的提示改成"可拖入效/增作页首"。

### 建议 10　1366×768 下拼装面板高度推算会溢出

- `GlyphAssemblyPanel.Update`（`GlyphAssemblyFrame.cs:59-70`）把面板高度夹在 `maxH = scr.Y - 80`，`Fit` 先缩格子到 27px 再放弃。`RowsBottom` 固定画满 6 行（`GlyphAssemblyUI.cs:215`，包含锁定的槽）。
- 推算（768 高，容量 12，面板宽 700）：可用高度 578；调色盘缩到 27px 约 4 行（124px），`SlotsTop≈168`，6 行 324，预览至少 52，帮助文字 64，合计约 **618**，帮助文字落到托盘下沿之外约 40 px，预览发数每多一发再加 15px。1080p 无此问题（可用 890）。
- 修法：锁定的槽只画一行"此槽尚未开启"，或者只画开启槽数 +1 行。

### 建议 11　预览发行文字与"编排"文字在窄面板上推算会相交

- `GlyphAssemblyUI.cs:663-674`：每发一行文字（"发 1：2 句｜延迟 28｜等待 28｜伤害 200｜耗魔 114｜弹幕 8/12"，约 35 个汉字，0.65 倍缩放，每字约 12-13 px）从 x=0 画起，编排文字固定画在 `d.Width - 150`。面板宽 580-700 时左段约 420-455 px，右段起点 362-482 px，推算在窄屏会相交。需要手测确认。
- 修法：编排文字改成放第二行，或拆成两列。

### 建议 12　拼装界面每帧重算预览

- `GlyphAssemblyUI.cs:328-329`：`Update` 每帧调 `RebuildPreview`，里面整轮模拟 + 一堆 `List`、`Release` 分配。页长 12 时每帧几十个小对象，不致命，但可以只在 `Commit`/`Reload` 后重算。

### 建议 13　定时字形：弹幕在 30 tick 前命中会丢掉子句

- `GlyphBoltProj.cs:44`（`penetrate = 1`）、`:71`（30 tick 计时）。投射 30 tick 内命中敌人就死亡，子句不会放出（`Timer` 不走命中触发），但整发魔已扣。设计 2.3 没写明。要么让定时在弹幕死亡时也放出，要么在设计和图录里写明"定时的弹幕要飞满 0.5 秒"。

### 建议 14　蒸腾溅射没有目标数上限；每秒触发限速在整秒边界可放双倍

- `GlyphReactions.cs:70-87`：燎原限 4 个目标，蒸腾对半径内所有敌人溅射，多弹幕同帧命中时是 N×M 次 `SimpleStrikeNPC`。设计没写上限，但要知道。
- `GlyphPayloads.cs:93-97`：每秒限速按 `GameUpdateCount / 60` 分桶，桶边界前后各 20 次，相邻两帧最多 40 次。上限目的是防止卡顿，影响很小。

### 建议 15　小清理

- `Common/Casting/SpellChain.cs:244` 注释仍写"20 bits"（现为 24 位）。
- `tools/art/g3_control_runes.py` 有 32 处裸 LF（其余 64 行为 CRLF），行尾混用；其余 47 个文本文件裸 LF 为 0。
- 随机笔记（`RandomNotes.cs`）的可解性估算仍用旧环，`r3-tree.md` 第 4 节已声明，留待随 M3 整体手测观察。
- 回响（印字形）尚未实现。"重放不触发子句/反应"的约定只存在于 `GlyphPayloads.cs:20-23` 与 `GlyphReactions.cs:20-22` 的注释里，没有代码或测试，等回响落地时必须再核一次。

## 三、已核对无问题

**存档与联机**

- `GlyphBook.NetSend`（`:482-489`）与 `NetReceive`（`:491-497`）读写顺序对称：72 字节页、`active`、`tier`、`Core`。`ReadBytes` 短读由 `LoadPages` 的 `i < flat.Length` 兜住（`:464`）。（读写顺序没问题，问题是收包后的校验用错 tier，见必改 1。）
- 未知字形 id：`GlyphTable.Get` 对 `>=63` 返回 null（`Glyph.cs` 的 `byId` 长度 63），`SetLoadedPage` 把它们换成 `None`（`:476-477`），不越界不崩。`byId` 修掉了 id 非连续时按数组下标取错字形的 bug，`GlyphRunes.png` 宽 496＝31 帧×16，与 `SheetFrames=31` 对得上。
- v1–v3 旧档：`ArcaneSave` 的 `migrate` 补 `tier`，`pages` 缺失时保留 `DefaultPages`，`chains` 键被忽略，不崩；`tier`、`active`、`core` 的键名未变，照读。
- 弹幕 `ai[0]`＝24 位（最大 63<<18＋…＜2^24）、`ai[2]`＝15 位，均在 float 精确范围内；`SpellCode` 子弹数位宽放到 3 位后，分裂最多 3 片仍由 `ChildrenPerPrimary` 封住。
- 联机判定：配伍反应、子句生成、触发计数、Boss 账本全部在 `Projectile.owner == Main.myPlayer` 的客户端跑（`GlyphSpellProj.cs:76`、`:95`、`:133-137`），没有新网络包，效果靠原版 buff/`SimpleStrikeNPC` 同步。`GlyphPayloads` 的表都是纯本地内存，不存档不发包。
- 只在客户端画的东西：`RiteCoreFx` 的 `Load/Unload/PostUpdateEverything` 都有 `Main.dedServ` 守卫；阵心的 `Core/Work` 走原版 `TileEntitySharing`，没有新增网络消息。秘银坩埚融合是"客户端发请求、服务端校验距离和内容并扣料"，`MithrilMsg 90/91` 不与既有消息号冲突，融合不扣玩家物品，无刷物品路径。
- 删迁移：`InlayMigration.cs` 整文件删除，全仓库没有残留引用，`ArcaneSave` 版本框架没动。

**Boss 账本与触发限速**

- 账本 key 是松手时的 `Main.GameUpdateCount` 快照，不进 `ai`，不同步，不会像 4 位发序号那样几秒内撞号；一发内的子句、孙句、碎片、电弧、蒸腾用同一个 tag（`GlyphPayloads.cs:129-132`、`GlyphShardProj`、`GlyphArcProj`、`GlyphReactions.cs:69-86`）。
- 同帧多弹幕命中同一 Boss：tML 对每个弹幕顺序执行 `ModifyHitNPC → 伤害 → OnHitNPC`，账本在两次命中之间已更新，不会出现 12 个弹幕同时读到满额度。
- 触发限速有效：`TakeBudget` 同时扣每发 6 次和每人每秒 20 次（`GlyphPayloads.cs:87-100`），不够就不生成，`Fired` 在判额度之前置位，一个母弹最多一次，孙句也过同一道。
- 子句只在 `!code.Child` 的主弹幕上触发（`GlyphSpellProj.cs:136`），碎片和电弧只注册 `RegisterReleaseTag`，不挂子句。回响的约定见建议 15。
- `OnKill` 里 `Forget(whoAmI)`（`GlyphSpellProj.cs:148`）在 sealed 基类里统一执行，所有子类都经过。

**数值与设计表**

- 档表逐项对设计 5 节：容量 {3/4,5,6,7,8,9,10,12}、S {1,1,1,2,2,2,3,3}、B {12,12,11,10,9,8,7,6}、页首 {0,0,1,1,1,2,2,2}、引深度 {1,1,1,2,2,2,2,2}、耗魔倍率 {1.0,1.8,2.9,4.0,4.0,4.4,4.8,5.1}、`BindingDamage` {12,18,37,68,76,100,123,162}、槽数（`SlotsNow`）与设计"页(槽)"列都一致。
- 新字形耗魔和延迟对设计 2.3 表：疾 2/−4、重 4/+6、双诵 3/+2、三诵 6/+4、顿 0/0、触发 3/+2、定时 3/+2，一致。现有形延迟 10、效/增 0 一致（`GlyphDef` 默认值）。
- 示例 3、4、5 的 D、M、k、每发伤害、DPS（D≥22 的档）按代码常量重算，与设计一致；示例 3 的耗魔受必改 6 影响，其余未受影响。
- 配伍反应数值对设计 3.10：冻结 60 tick/Boss 减速 15% 90 tick、蒸腾 30%/4 格、燎原 6 格/4 个/180 tick、溃甲减防 +4（8→12）150 tick、引雷优先标记且首跳 +1，均一致。反应读的是"上一次命中留下的状态"（`Apply` 在 `OnHitNPC` 里先于本次加 buff）。
- 笔记门槛：5 个重装订配方的 `Research` 字段已接上 `M3cResearchIds`，金阶无笔记（M4）；`RiteDiagram.CheckStart` 的通用检查生效；`HexBoard.Related` 改成树边后，`r3-tree.md` 称 M1/M2 全部固定笔记仍可解（我没有重跑该脚本，采信其说明）。

**中英文与编码**

- 本范围新增的 hjson 键：`Localization/*/Mods.ArcaneResonance.hjson` 中英成对（拼装界面、`Research.Names.A_M2g_*`、5 张笔记、秘银坩埚、`CanFuse`），图录 `reactions` 条目中英成对（英文把"Margin:"写在 `How` 文末，中文写成"页边："，是既有写法）。例外：必改 8 的 4 个问题文案两边都缺。
- 文件编码：范围内新增/修改的 48 个文本文件（`.cs`、`.hjson`、`.md`、`.py`）UTF-8 合法；与 `3942a32` 相比 BOM 状态一致，新文件均无 BOM；裸 LF 为 0，唯一例外是 `tools/art/g3_control_runes.py`（见建议 15）。工作区干净（`git status` 无改动）。

## 四、手测重点（15 条以内，★ 最要紧）

1. ★ **存读档与联机收包**：把书调到铁阶以上，拼一页 6 格以上（带页首更好），保存退出再进，看页还在不在；联机时让另一人看你的书提示。验证必改 1。
2. ★ **同字形多次**：在一页里放 4 个"投射"，再拼示例 5。验证必改 2。
3. ★ **顿**：S=1 的书拼 `投射 顿`，连续按住松手 5 次，看是否每次都能放出。验证必改 3。
4. ★ **疾/重**：对着木桩看弹速和伤害有没有变化，对比不带疾/重时的 DPS。验证必改 5。
5. ★ **双诵页耗魔**：铁阶 `双诵 落雷·点燃 落雷·延时`，设计应为 42.0，看书提示和实扣。验证必改 6。
6. ★ **触发 → 脚下**：`投射·触发 → 脚下`，对木桩打一发，看脚下三次爆发的总伤害是否约等于一次子句预算。验证必改 7。
7. ★ **Boss 单发 10%**：用调试器给高伤书，对 Boss 蓄满放一发（带分裂/连锁/蒸腾更好），看总伤害不超过 10% 最大生命，并试一次打毁灭者各节。验证建议 1、2。
8. **编辑后游标**：多发页打一发后改动页内容，下一发读的是不是预期那一项。验证必改 4。
9. **界面重叠**：1366×768 和 1080p 各开一次拼装界面，铁阶、银阶、精粹阶各看一次；预览超过 7 发时看"…+N"与汇总行。验证必改 9、建议 10、11。
10. **错误提示**：故意拼"双诵"放页尾、"触发"后面不带形、超过引深度的页，看提示文字（中英各一次）。验证必改 8。
11. **配伍反应**：5 条各打一次；联机时让另一客户端观察"浸湿被消耗/冻结"是否一致（`DelBuff` 是否同步为未核实项，设计 8 节标了"实现前核"）。
12. **高档单句落雷**：精粹阶（调试器）单句"落雷"和"落雷·延时"的 DPS：设计预期落雷 618，按代码推算约 517，延时版低 27%。验证必改 11。
13. **秘银坩埚**：放进 4 种魔素，其中融合产物是第 5 种，右键融合，看锅内种类和是否报错；对立对（火+水）也试一次。验证建议 5。
14. **阵心回显**：晶体、书、武器各放一次，联机时第二个客户端也看；专用服务器日志无报错。
15. **升档笔记门槛**：5 档重装订在"世界旗标已到、笔记未做"时被挡住，做完笔记后放行；旧的 M1/M2 笔记（山、镜等）仍能摆盘解开。
