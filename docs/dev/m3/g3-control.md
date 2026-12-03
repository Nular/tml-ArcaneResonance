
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
