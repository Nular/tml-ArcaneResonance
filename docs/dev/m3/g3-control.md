
# M3-字序3：控制字形与引（m3-glyph-combo 第 10 节步骤 3）

分支 `m3/g3`，基于 main `cb59a87`，合并了同期落地的 `m3/g2`（字序 2 拼装界面，`ff86125`）。只做设计文档第 10 节
步骤 3：双诵、三诵、顿、触发、定时、疾、重 7 个新字形，子句（触发/定时的"再取一项"）、每发 ≤6 次与每人每秒 ≤20
次触发上限、Boss 单发 10% 账本，以及符文图的 7 个新帧。不碰 `Content/Glyphs/UI/`。

## 改了什么

| 文件 | 改动 |
|---|---|
| `Common/Casting/Glyph.cs` | 新 7 个 id（32-38）；`GlyphKind` 加 `Control`（诵）、`Trigger`（引）；`GlyphDef` 加 `Delay` 字段（每个字形自己的 tick 延迟），老字形的默认值（形10/其余0）保持不变，新字形在表里显式给值（疾 -4、重 +6、双诵 +2、三诵 +4、顿 0、触发 +2、定时 +2） |
| `Common/Casting/GlyphResearchIds.cs` | 7 个新研究 id（前缀仍是 `A.M2g.`，和其余字形一处注册：`ResearchIds.RegisterM2`），调试器"解锁全部 M2"自动覆盖；研究门槛按第 5 节意图写成注释（双诵/顿/触发 P1，三诵/定时/疾/重 P2），没有代码强制——这和现有 17 个 M2g 字形一样，谁发笔记/商店留给 A1/集成，不是这一步的事 |
| `Common/Casting/SpellChain.cs` | 句内允许一个"引"（Kind=Trigger）当修饰；`IsValid` 新增：引最多 1 个，触发只认投射/触碰/落雷，定时只认投射；新增 `HasSubClause`、`CanBeSubClause`（谁能当子句：投射/落雷/脚下/触碰） |
| `Common/Casting/GlyphPage.cs` | 核心改动。`Parsed` 加 `Tokens`（诵 token 和句引用交替的读序，`Sentences`/`Head` 字段不变，step1/没有控制字形的页 token 和句一一对应）；`Release` 加 `Subs`（子句，`SubClause` 新类，可递归到孙句）；`PlanRelease`/`Check` 共用同一套"取一项"递归（`TakeOne`/`ReadN`/`TakeSubClause`），顿/双诵/三诵、子句深度、Boss 无关；`DelayOf` 改读 `GlyphDef.Delay`；`SumDamageRatio`/`SumManaBase`/`Arrange`/`DisplayText` 各加一个带 `subs` 的重载（老的不带 subs 的签名不变，`GlyphBook.cs` 不在本步文件单里，继续调它们）；`Check` 新增 3 类问题（`CastEmpty`、`TriggerBad`、`TriggerEmpty`、`TooDeep`），GroupBad/TooManyProjectiles 现在把子句也算进去 |
| `Common/Casting/SpellBalance.cs` | 新常量：`TimerTicks`=30、`TriggerPerRelease`=6、`TriggerPerSecond`=20、`BossBurstShare`=0.10、`BossBurstMinLife`=2000 |
| `Content/Glyphs/SpellCaster.cs` | `ManaCost`/一样加带 `subs` 的重载；`CastGroup`：每次施放算一个 `releaseTag`（`Main.GameUpdateCount` 快照，纯本地）；capK 的 M 现在包含子句；每个主弹幕（投射/触碰/落雷）生成后都登记进 `GlyphPayloads`（子句伤害＝母句分裂前主弹幕数平分，一次性算好传给每个主弹幕）；`Spawn<T>` 改成返回新弹幕的 whoAmI |
| `Content/Glyphs/GlyphPayloads.cs`（新） | 子句表（按 whoAmI 登记，弹幕死亡时 `Forget`）、每发/每秒触发计数、Boss 10% 账本（key = `(releaseTag, NPC.whoAmI)`，评审必改 2：releaseTag 是本地 `GameUpdateCount` 快照，不进任何同步字段，不是循环的发序号）；过期账目按最近命中时间清掉 |
| `Content/Glyphs/GlyphSpellProj.cs` | `ModifyHitNPC` 按 Boss 账本剩余额度缩放伤害；`OnHitNPC` 把本次伤害记进账本，`触发` 在主弹幕（非子弹/非连锁弧）第一次命中时调用 `GlyphPayloads.FireTrigger`；`OnKill` 开头 `Forget` 这个 whoAmI |
| `Content/Glyphs/GlyphBoltProj.cs` | `定时`：飞行 ≥30 tick 在当前位置触发；`触发`：`OnTileCollide`（撞实心方块）也算命中 |
| `Content/Glyphs/GlyphStrikeProj.cs` | `触发`：telegraph 结束、落雷真正砸下的那一刻算命中，不要求真的打到敌人 |
| `Content/Glyphs/GlyphRunes.cs` / `GlyphRunes.png` | `SheetFrames` 20→27；贴图追加 7 帧（432x16），脚本 `tools/art/g3_control_runes.py`：疾＝一个箭头+两道速度线，重＝秤砣，双诵/三诵＝二/三个叠放的方框（复制图标语义），顿＝两道竖杠，触发＝十字准星，定时＝带指针的表盘，和原有符文一样纯白描边、alpha 只有 0/255 |
| `Localization/*/Mods.ArcaneResonance.hjson` | `Research.Names` 补 7 个新字形的中/英文名（疾/重/双诵/三诵/顿/触发/定时） |

**没碰 `Content/Glyphs/GlyphTouchProj.cs`**：触碰的触发走 `GlyphSpellProj.OnHitNPC`（共享基类）已经够用，不用加代码。
**`Content/Glyphs/GlyphFootProj.cs` 也没改**：子句要生成一个"脚下"投射体时，`GlyphPayloads.cs` 直接 `Projectile.NewProjectile(ModContent.ProjectileType<GlyphFootProj>(), ...)`，和 `SpellCaster` 本来生成脚下的方式一样，脚下自己不需要知道它是不是子句。

## 验收自查：3 个组合页的推算伤害

环境限制没有进游戏（和 M3 历次任务一样），下面是按代码里的真实常量手算的，不是实测。

| 例 | 档（W、B、S） | 页 | D | M | k | 伤害 | DPS | 对照 |
|---|---|---|---|---|---|---|---|---|
| 双诵 | 铁阶（37、11、1） | 双诵 落雷·点燃 落雷·延时 | 11+2+10+10=33 | (1.4+1.4×1.15)×22/33=2.007 | 1.61/2.007=0.802 | 37×3.01×0.802=89.4 | 162.5 | 和 `m3-glyph-combo.md` 第 4 节例 3、`docs/dev/m3/g1-order.md` 的评审复算完全一致（这 3 个字形 id/耗魔/延迟数值没变，变的只是读序代码） |
| 触发 | 铜阶（68、10、2） | 投射·触发·分裂 → 落雷·点燃·范围 | 10+(10+2+0)+(10+0+0)=32 | (1.0+1.4)×22/32=1.65 | 1.61/1.65=0.976 | 主句 68×1×0.976=66.4，子句 68×1.4×0.976÷1(主弹幕数)=92.9，合计 159.3 | 298.7 | 和 `m3-glyph-combo-review.md` 第 1 节对例 4 的复算（D32/M1.65/k0.976/159.3/298.6）一致，差值是四舍五入 |
| 定时 | 汞阶（76、9、2，页首 1） | 投射·定时 → 投射·点燃 | 9+(10+2)+(10+0)=31 | (1.0+1.0)×22/31=1.419 | min(1,1.61/1.419)=1 | 主句 76，子句 76÷1=76，合计 152 | 294.2 | 设计文档没有现成的定时例子，这是本次新算的；M<T 所以 k=1，和例 5（银阶双分裂页，同样 M<T）的算法一致 |

三个例子的 D、M、k 推导都严格走 `GlyphPage.SentenceDelay`/`SumDamageRatio`/`Cap` 的真实实现（不是另外拿纸笔套公式），触发/定时例子里"子句伤害÷母句分裂前主弹幕数"也和 `SpellCaster.CastGroup` 里 `subDamage = subTotal / count` 的代码一致。

**单句页 DPS 不变**：单句页没有诵/引 token，`Parsed.Tokens` 退化成和 `Parsed.Sentences` 一一对应（和 M3-g1 完全一样的读法），`g1-order.md` 已经核对过的铅/铜/银三档 32.7/185.5/272.7 DPS 不受影响——没有诵/引的页，读序代码路径和 g1 时一字不差。

**连发 60 秒不超弹幕和触发上限**：弹幕上限是拼装时 `GlyphPage.Check`（含子句）和施放时 `room` 变量共同卡住的，和发多少次没关系，恒定不超。触发上限是 `GlyphPayloads.TakeBudget` 按 `releaseTag`（每发≤6）和按玩家所在的秒桶（每秒≤20）分别累计：铜阶例子（D=32，单句单子句）连发 60 秒 ≈3600÷32≈112 发、每发最多 1 次触发，折合 ≈1.9 次/秒，远低于 20/秒，不会被截；要撞到 20/秒上限需要同一秒内多个书槛/多个主弹幕各自触发，账本按本地 `GameUpdateCount÷60` 分桶，天然不会漏记也不会跨秒误记。

**联机**：子句只由弹幕主人（`Projectile.owner == Main.myPlayer`）生成，新弹幕照常走原版 `Projectile.NewProjectile` 同步，其余客户端不需要知道子句表——和现有分裂碎片、连锁电弧的机制一样（`m3-glyph-combo.md` 第 8 节）。`GlyphPayloads` 的所有表都是纯本地内存，不存档、不发包。

## 手测步骤（含调试器，留给人工）

1. `tools/check_mods_folder.ps1` 本次按等效内联命令跑过（执行策略限制了直接跑 .ps1），Mods 目录和 enabled.json 都没有疑似误打包条目。
2. 进游戏，奥术调试器 `Kit`/`KitM2` 拿字形书，`UnlockAllM2` 解锁（覆盖新 7 个字形），`BookTier` 切到铜阶以上（容量 ≥7 才放得下三字形的组合页）。
3. 用拼装界面（m3/g2 已合入）编一页"双诵 落雷·点燃 落雷·延时"，验证一次松手打出两句（原地看聊天栏或肉眼数弹幕）。
4. 编一页"投射·触发·分裂"后面接一句"落雷·点燃·范围"，命中敌人时应该在命中点看到额外一次落雷；连续命中（分裂碎片除外）确认只在主弹幕触发，不会无限叠加。
5. 编一页"投射·定时"接"投射·点燃"，不打任何东西，看弹幕飞行半秒左右（30 tick）后原地弹出第二颗弹幕。
6. 对着一个 Boss（生命 ≥2000）用高伤书猛打，确认同一次松手的总伤害不会远超其最大生命的 10%（账本在 `ModifyHitNPC`/`OnHitNPC` 里按 `Projectile.damage` 估算截，不是精确的"打多少记多少"）。

## 已知限制

- `GlyphBook.cs` 不在本步文件单里（题目要求不碰），它的提示文字仍调 `SpellCaster.ManaCost`/`GlyphPage.Arrange`/`DisplayText` 的老（不带 subs）签名：带触发/定时的页，书的工具提示会把耗魔算得偏低、不画"→"子句箭头，真正结算（`CastGroup`）用的是新签名，数值是对的，只是预览文字暂时没跟上。等 `GlyphBook.cs` 被允许改动时切到新重载即可。
- Boss 10% 账本在 `ModifyHitNPC` 里用 `Projectile.damage`（未扣防御的基础值）估算"这一下大概多少血"，不是等命中算出 `damageDone` 再回头改——这是一个前置估算，账本记的是估算后又按 `damageDone` 校正的值，两者有小偏差，但不会让账本长期偏离（design 本身也只要求"大致 10%"）。
- Boss 10% 账本、子句登记（`GlyphPayloads`）目前只覆盖 `SpellCaster.CastGroup` 直接生成的主弹幕和子句自己生成的弹幕；分裂碎片（`GlyphShardProj`）、连锁电弧（`GlyphArcProj`）的生成代码不在本步文件单里，没有登记，所以它们打在 Boss 身上不计入 10% 账本（只会让实际伤害略高于账本显示的量，不会出现截过头）。
- "回响重放不触发子句"（评审必改 3）没有可测的落点：回响（印字形）还没实现。约定写在 `GlyphPayloads.cs` 顶部注释里——回响的重放代码只应调用 `RegisterReleaseTag`（计入 Boss 账本），不应调用带 `sub` 的 `Register`。
- 研究门槛（P1/P2）只写了注释，没有代码强制，和现有 17 个 M2g 字形的现状一致（门槛笔记/商店由另一个任务接）。
- 子句的"脚下"不会 `KillOwn` 玩家自己手动施放的"脚下"主句（两者可以短暂共存）；这是本步的简化选择，不是 bug。
- 没有进游戏实测，所有伤害/DPS/上限都是公式推算，Boss 最大生命等数字沿用项目里已有的【未核实】标注。

## 补充：合并进 main，补三处缺口（文件限制解除后）

在 main 上 `git merge --no-ff m3/g3`，然后直接在 main 上补齐下面几处；不再开分支。

### 发现并修的一个 bug：`GlyphTable.Get` 按数组下标查表

写第一版 g3 时，`GlyphTable`（`Common/Casting/Glyph.cs`）的 `Get(id)` 是 `defs[(int)id]`——这假设 `defs` 数组第 N 项
的 id 正好是 N。老的 28 个字形（id 0-27）确实挨着排，这条假设一直成立；但 M3-g3 的新字形 id 是 32-38（28-31 留给
以后的射线/环绕/召唤/相位），数组却是紧接着追加在后面（下标 28-34），`defs[32]` 查到的其实是下标 32 那一项（顿），
不是 id=32 的疾；id 35-38（三诵/顿/触发/定时）干脆超出数组长度，永远查到 `null`。同理 `GlyphRunes.cs` 的
`frame = id - 8` 也假设没有空档，我把 7 个新图标直接接在第 20 帧后面，实际应该空出 id 28-31 对应的 4 帧。

两处都修了：

- `GlyphTable` 加一个按真实 id 建的查找表 `byId`（`BuildById()` 遍历 `defs` 填 `table[(int)d.Id]=d`），`Get` 改读这个表，不再假设数组顺序。
- 重跑 `tools/art/g3_control_runes.py`（脚本改成先裁出已知良好的前 20 帧，再空 4 帧给 id 28-31，7 个新图标落在 id 32-38 对应的帧位），`GlyphRunes.SheetFrames` 20→31（不是上一版写的 27）。

这个 bug 不进游戏测不出来（编译期不报错，是运行期查表查错），这次是在接手 UI 字形盘那部分时重新读代码才发现的。

### 1. `GlyphBook.cs` 提示改用带 subs 的新重载

新增私有方法 `PageDisplay(parsed, tier)`：按页的读序逐发模拟（和 `GlyphPage.Check`"建议 2"同一个循环），每发用
`GlyphPage.DisplayText(rel.Sentences, rel.Subs)`（带"→"子句箭头）拼接。三处调用点改过来：槛切换的战斗文字提示、
每槛一行的工具提示、`GlyphStats` 这一行的耗魔（`SpellCaster.ManaCost` 换成带 `subs` 的新重载）和最大弹幕数（现在
把子句也递归累加进去）。

### 2. `Content/Glyphs/UI/` 画出诵（控制类）和引（触发类）

- `GlyphAssemblyUI.cs` 的 `LaneOf`：`GlyphKind.Control`→第 4 栏，`GlyphKind.Trigger`→第 5 栏（字形盘的"诵｜引"两栏
  从空的变成真的能拖字形进去）。
- 顺手发现并修了 `SentenceRanges`/`ReleaseShades` 的另一个 bug：两个方法原来都假设"句挨着句、没有空档"，
  按 `Sentences[k].Length` 累加来反推每句占哪些格；现在页里可能插着独立的诵格（不属于任何句），会把它后面
  每一句的下划线/底色位置算错一格。改成走 `Parsed.Tokens`（诵 token 单独站一个格，句 token 按自己的长度占格），
  和 `GlyphPage.Parse` 实际切出来的格区间保持一致。
- 加了 `DrawControlAndSubClauseHints`：诵格（双诵/三诵/顿）画一圈紫色发光底色；双诵/三诵额外画一条短横线，
  从它自己的格延伸到它读的 2/3 格之外（嵌套诵/引会让它实际吃的格数和这条线不完全对应，只是阅读提示，不喂任何数字）；
  带触发/定时的句画一条粉色短线+小火花，从这句的最后一格指向下一句的第一格（子句）。

### 3. `GlyphShardProj`、`GlyphArcProj` 生成处登记 Boss 10% 账本

两处 `SpawnFrom<...>` 调用都改成接住返回的新弹幕 whoAmI，查一次父弹幕的 `GlyphPayloads.TryGetReleaseTag`，命中就对
新弹幕调 `RegisterReleaseTag`（不带 sub——分裂碎片、连锁电弧本来就不该触发，`m3-glyph-combo.md` 3.4 "几次"一条）。
这样它们打在 Boss 身上的伤害也会被 10% 账本截，不再是"只多不少"的已知限制。

### 编译、打包、check_mods_folder

`dotnet build ArcaneResonance.csproj -t:Rebuild`：0 错误、0 警告（强制全量重编，不是增量缓存）。内联跑了
`tools/check_mods_folder.ps1` 的检查逻辑（执行策略仍然挡着直接跑 .ps1）两次（合并前、这批改动后）：Mods 目录、
`enabled.json` 都没有疑似误打包条目。

### 补充手测步骤

8. 拼装界面字形盘最右两栏（诵｜引）现在应该能看到疾/重旁边的双诵、三诵、顿，和触发、定时——确认能拖进格子、
   悬停能看到类名（"诵"/"引"）、延迟、耗魔。
9. 在一个容量 ≥7 的槛里编"双诵 投射·点燃 投射·推开"：确认双诵格出现紫色发光，并有一条短线延伸到它后面 2 格；
   再编"投射·触发 落雷·点燃"：确认"投射·触发"那一格到"落雷"格之间有一条粉色短线和一点火花。
10. 编一个"句 1、诵、句 2、句 3"这种诵夹在中间的页，确认句 2、句 3 的下划线和底色格对整齐（不比正确位置偏左一格）——这是本轮修的 `SentenceRanges`/`ReleaseShades` 偏移 bug 的手测点。
11. 书的物品提示（不开拼装界面，直接看鼠标悬停字形书）：槛里有触发/定时的页，确认提示文字里出现"→"，且
    `GlyphStats` 一行的三个耗魔数字比只数主句耗魔时略高（子句的耗魔也算进去了）。
12. 对着 Boss 连续命中一个带分裂或连锁的高伤句，确认分裂碎片/连锁电弧打出的伤害也会让 10% 账本更快封顶
    （肉眼看：到某个点之后追加的分裂/电弧伤害数字明显变小，而不是和主弹幕一样大小不受限）。
13. `GlyphTable.Get`/符文帧映射的 bug 修复：用调试器切到任意装订阶，打开拼装界面，确认字形盘"增"栏能看到
    "疾""重"两个正确的图标（不是和"顿""触发"撞成一样的图标），"诵"栏三个图标互不相同，"引"栏两个图标互不相同。
