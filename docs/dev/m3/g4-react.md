
# M3-字序4：配伍反应（m3-glyph-combo 第 10 节步骤 4）

分支 `m3/g4`，基于 main `b6e01fd`。只做设计文档第 3.10 节、第 10 节步骤 4：5 条配伍反应、Boss 10% 账本联动、
图录条目。评审（`docs/design/review/m3-glyph-combo-review.md`）没有专门针对第 3.10 节的必改项，这一步按设计原文实现。

## 改了什么

| 文件 | 改动 |
|---|---|
| `Content/Glyphs/GlyphReactions.cs`（新） | 反应判定与效果，`Apply(source, target, code, damageDone)`；两个新 debuff（`GlyphReactionSlow` 冻结反应的 Boss 减速、`GlyphReactionCorrode` 溃甲反应的额外减防）和它们的 `GlobalNPC`（慢速、变色） |
| `Content/Glyphs/GlyphSpellProj.cs` | `OnHitNPC` 最前面（在任何效果字形自己的加 buff 代码之前）调用 `GlyphReactions.Apply`，这样"先有"读到的是上一次命中留下的状态，不是这一下自己刚加的 |
| `Content/Glyphs/GlyphArcProj.cs` | `Jump`（连锁选目标）：有辉光标记的目标优先于单纯最近的目标 |
| `Common/Casting/SpellBalance.cs` | 新常量：`ReactionFreezeTicks`=60、`ReactionSlowTicks`=90、`ReactionBossSlow`=0.15、`VaporShare`=0.3、`VaporRadius`=4 格、`WildfireRadius`=6 格、`WildfireMaxTargets`=4、`WildfireTicks`=180（固定值，不随蓄力段数变化，design 3.10 原文没写随段数缩放）、`CorrodeShatterExtraDefense`=4、`CorrodeShatterTicks`=150 |
| `Content/Codex/CodexData.Craft.cs` | 图录新条目 `glyph.reactions`，挂在"字形施法"分类，解锁条件和"效果字形（二）"同一道门（二级笔记"字形深层"，因为浸湿/辉光标记这些状态字形都在那批） |
| `Localization/zh-Hans_Mods.ArcaneResonance.Codex.hjson`、`en-US_Mods.ArcaneResonance.Codex.hjson` | 对应条目的中/英文，中文照 `docs/design/copy-style.md`：学者口吻，引子两句各 ≤16 字无数字，笔录按"·"清单写条件/结果/代价，手法里一条"页边："提示 |

## 5 条反应怎么判定、怎么生效

| 反应 | 判定（身上已有＋新命中） | 普通敌人 | Boss |
|---|---|---|---|
| 冻结 | 有浸湿（`BuffID.Wet`）＋这一下带冰冻 | 消耗浸湿，定身（`BuffID.Frozen`）60 帧 | 消耗浸湿，减速 15%（新 debuff），90 帧 |
| 蒸腾 | 有浸湿＋这一下带点燃 | 消耗浸湿；4 格内其他敌人各挨这一下 `damageDone` 的 30%（`NPC.SimpleStrikeNPC`，走原版同步） | 同（只打其他敌人，这个 Boss 自己不额外吃） |
| 燎原 | 已经在着火（`BuffID.OnFire`）＋这一下带疾风 | 6 格内最近的至多 4 个其他敌人点燃 180 帧 | 同 |
| 溃甲 | 已经中毒（`BuffID.Poisoned`）＋这一下带碎裂 | 额外 −4 防御（新 debuff，叠在碎裂自己的 −8 上，合计 −12），150 帧 | 不触发，维持碎裂自己的 −8 |
| 引雷 | 连锁要选下一跳目标时 | 候选里有辉光标记（`GlyphMarked`）的敌人就优先选它，没有才退回选最近的 | 同 |

判定统一写在 `GlyphReactions.Apply`，`GlyphSpellProj.OnHitNPC` 在它自己任何 `AddBuff` 之前调用它一次——"身上已有"永远是上一次命中留下的，不会读到这一下自己刚加的浸湿/点燃/中毒。连锁的引雷是唯一一条改"选哪个目标"而不是"加什么效果"的反应，放在 `GlyphArcProj.Jump` 里。

### 补充（合并进 main 之后）：引雷的"跳数 +1"已经补上

原来这里记的是"没做"，因为 `SpellCode.Children`（分裂的碎片数和连锁的剩余跳数共用这一个字段）在打包进弹幕 `ai[2]`
时硬编码成 2 bit（0-3）。合并进 main 后按指挥的决定把这个字段本身放宽到了 3 bit（0-7，逻辑上限用新常量
`SpellCode.MaxChildren`＝4 卡住），`ai[2]` 的位布局从"0-1 段数、2 首弹、3-4 children、5 子弹、6-13 主色"改成
"0-1 段数、2 首弹、3-5 children、6 子弹、7-14 主色"，一共多用了 1 bit，仍在 24 bit 的浮点精确范围内。这个字段
从来不写存档（每次施法都是现算现用，读的是活着的弹幕自己的 `ai`，不是读档），所以放宽位宽不需要任何旧档迁移；
`GlyphBook` 的存档（字形链/页，另一套 `GlyphId[]` 表示）完全不碰这段改动，读旧档照样走它自己已有的
`GlyphPage.Check` 校验，不会因为这次改动多出任何新的崩溃点。

"+1"只在连锁的**第一跳**（`from` 还不是 `GlyphArcProj`，就是刚被原始弹幕命中之后的那一跳）且这一跳选中的恰好是
标记目标时才给一次，`GlyphArcProj.Jump` 里写的是 `code.Children - 1 + (isFirstJump && next == marked ? 1 : 0)`；
后续的跳即使又选中标记目标，也不会再加一次——总跳数硬上限仍是 3+1=4，不会因为连续撞到好几个标记目标就无限拉长。
`SpellBalance.MaxProjectiles`（页校验用来估算"这一句最多打出几个弹幕"的函数）也同步加了这 1 个名额，带连锁的
句子现在估算里会多算 1 个弹幕，`GlyphPage.Check` 规则 9（每发 ≤12 弹幕）用的就是这个数，不会因为这次改动而把一个
实际能打出 4 跳的页错误判定为"安全"。

## Boss 10% 账本：反应伤害怎么计入

只有"蒸腾"直接造成伤害（其余 4 条是减益或目标选择，不产生新的直接伤害）。`GlyphReactions.Splash` 从触发反应的那颗弹幕（`source.Projectile.whoAmI`）查 `GlyphPayloads.TryGetReleaseTag`，查到就用同一个 `releaseTag`：先问 `GlyphPayloads.BossAllowance` 还剩多少额度把溅射伤害封顶，`NPC.SimpleStrikeNPC` 打完之后再把实际造成的伤害 `AddBossDamage` 记回账本——和触发字形的子句走的是同一套账，蒸腾不会绕开 10% 上限多打。

## 回响重放不触发反应的子句

和 M3-字序3 的"必改 3"同一个约定：回响（印字形）还没实现，这里没有也不该有任何"是不是回响重放"的特判。`GlyphReactions.Apply`、`GlyphPayloads.cs` 顶部注释都写明了：等回响落地，它生成弹幕的那段代码自己应该避免让重放出来的弹幕走到会调用 `OnHitNPC`→`GlyphReactions.Apply` 的命中路径（或者给它们一个专门的标记，在 `Apply` 最前面 return），不是让这个文件去猜一个目前不存在的信号。

## 联机：谁判定、怎么同步

反应的判定和效果都只在弹幕主人的客户端跑——调用点在 `GlyphSpellProj.OnHitNPC` 里，已经有 `Projectile.owner == Main.myPlayer` 守着（这次新加的调用复用了同一处判断，没有再重复判断一次）。效果落地之后靠 NPC 自己原版就会同步的几个字段带给其他客户端：`AddBuff`/`DelBuff`（冻结、蒸腾消耗浸湿、燎原点燃、溃甲）、`defense`（溃甲，`Update` 里直接减，和原有的 `GlyphShattered` 一个套路，不需要同步，因为防御是每帧从 `defDefense` 重算的。**2026-12-28 更正**：防御不会每帧重算，这种写法会一直扣下去，已改为[命中时结算并封顶](../../design/decisions.md#减防按次结算合计封顶)）、`NPC.life`（蒸腾的溅射伤害，`SimpleStrikeNPC` 自带同步）。连锁引雷改的只是"该生成哪个 `GlyphArcProj`"这个决定本身，弹幕一旦生成就是原版同步的普通弹幕，不需要额外消息。没有新增的网络包。

## 自查：3 个反应的推算结果

环境限制没有进游戏，下面按代码里的真实常量手算，不是实测。

1. **冻结，Boss**：敌方生命 20000 的 Boss 先中了一句"投射·浸湿"（命中落下 `BuffID.Wet`），下一句"投射·冰冻"命中：`GlyphReactions.Apply` 发现 `target.boss==true` 且找到 Wet 索引，`target.DelBuff` 消耗浸湿，`target.AddBuff(GlyphReactionSlow, 90)`；`GlyphReactionNPC.PostAI` 每帧 `npc.position -= npc.velocity * 0.15f`，和现有 `GlyphChillNPC` 的 10%/35% 减速走的是同一个"吃一部分这一帧的位移"套路，不会因为连续两帧叠加而越减越多。
2. **蒸腾，普通敌人**：一句"投射·浸湿"先命中 A（A 身上有 Wet），紧接着的"投射·点燃"也命中 A，`damageDone`＝100：`GlyphReactions.Apply` 消耗 A 的 Wet，`Splash` 算出 `dmg = max(1, 100*0.3) = 30`，扫一遍 64px 内的其他活跃 NPC（B、C……，不含 A 自己），每个用 `SimpleStrikeNPC(30, ...)` 单独命中一次；若 B 恰好是生命 20000 的 Boss 且这一次释放已经打了 1900 点（账本剩余 100），`BossAllowance` 返回 100，`allowed=min(30,100)=30` 不受影响；若账本只剩 10，`allowed=10`，B 只吃 10 点，账本记满。
3. **引雷，目标优先**：A（无标记）在 10 格，B（有 `GlyphMarked`）在 15 格，都在连锁 18 格范围内且连锁可视。`Jump` 两个距离都记下：`best`（任意最近）选中 A（10 格更近），`bestMarked` 只在遍历到 B 时更新为 15 格；循环结束后 `next = marked ?? next` 选中 B，即使 B 比 A 远，因为 B 带着辉光标记。

单句页 DPS、触发/定时/双诵三诵这些 M3-字序3 已经验证过的数字，这一步没有改任何相关代码，不受影响。

## 手测步骤（含调试器，留给人工）

1. `tools/check_mods_folder.ps1` 本次按等效内联命令跑过，Mods 目录和 `enabled.json` 都没有疑似误打包条目。
2. 进游戏，奥术调试器拿齐字形书和研究解锁（`UnlockAll`/`UnlockAllM2`），拼装两页：一页"投射·浸湿"，一页"投射·冰冻"；对普通怪交替施放（先浸湿再冰冻），确认怪物定身且身上的"潮湿"状态消失；换一个 Boss 重复，确认是减速而不是定身。
3. 一页"投射·浸湿"接一页"投射·点燃"（或同一页用诵拼成一发两句），确认命中目标后旁边的其他怪也掉血（肉眼看血条或聊天栏伤害数字），目标自己的潮湿状态消失。
4. 一页"投射·点燃"打中一只怪，等它着火后再用一页"投射·疾风"打同一只怪，确认附近其他怪（≤4 个）跟着着火。
5. 一页"投射·腐蚀"打中怪，再用一页"投射·碎裂"打同一只怪，用调试器或肉眼对比防御数值（或打击感），确认普通怪减防比单独碎裂更多；换 Boss 确认没有额外减防。
6. 一页"投射·辉光"先标记一只怪，另再放一只不带标记的怪在更近的位置，用带"连锁"的链打第三只怪，确认连锁跳向更远但带标记的那只，不是跳向更近的那只。
7. 对着一个生命 ≥2000 的目标反复触发蒸腾的溅射，确认账本封顶后，溅射到其他怪的伤害数字明显变小甚至归零（和 M3-字序3 的触发子句被封顶时的现象一致）。
8. 引雷"+1 跳"：铜阶以上拼一页"投射·连锁"（连锁够用的话也行，确保 `ChildrenPerPrimary` 算出来有 3 跳的空间），用"投射·辉光"先给一只较远的怪打上标记，附近另放 2-3 只不带标记、离第一跳落点更近的怪。打出带连锁的链命中其中一只怪：
   - 确认第一跳优先跳向带标记的那只（即使它更远）；
   - 数一数这条链总共命中了几只怪（含最初那一下）：命中带标记目标之后应该能数到 4 下连锁（原来最多 3 跳＋这次的 1 跳），比不带标记目标时多一下；
   - 再试一次让第一跳落在**不带**标记的目标上（周围先不放标记怪），确认这次还是最多 3 跳，没有多给。
9. 正常的分裂（Split）链（不带连锁）照常测一遍，确认分裂的碎片数还是封在 3 个，没有被这次位宽改动误放宽。

## 已知限制

- 引雷"+1 跳"只在连锁的第一跳触发时判定一次，后续跳即使也命中标记目标也不会再加；这是为了让总跳数仍然严格封在 4，避免连续撞中标记目标时无限拉长（详见上面"补充"一节）。
- 连锁的递归跳跃本身不会在每一跳重新检查全局"还能再发多少弹幕"（`SpellCaster.CastGroup` 的 `room` 只在松手那一刻算过一次，分给这条链的起始 children 预算），所以这次 +1 的名额理论上可能让极少数页（连锁链本来就已经把 `room` 用到刚好卡满）的某一次施放比 `GlyphPage.Check` 估的上限多打出 1 个弹幕；已经把 `SpellBalance.MaxProjectiles` 的估算也加上了这 1 个名额（见上面"补充"一节），把这个偏差在拼装校验这一层先堵掉大半，运行时仍有极小概率的 ±1 没有再加更重的实时计数器去堵，判断是这个量级不值得为之改动施法的全局预算结构。
- 蒸腾的溅射用 `Projectile.damage` 之外的 `damageDone`（命中后的真实数字）做基数，比 M3-字序3 触发子句用的"预先按公式算好的固定值"更准，但也意味着同一句在不同次命中（比如分裂碎片各自命中）会算出不同的溅射量——这是故意的，"这一下的伤害"本来就该是这一下真实打出的数。
- 反应不检查目标是否已经被同一反应打過（比如同一只怪在一帧内被两颗浸湿弹幕命中又各自被两颗冰冻弹幕命中，理论上能连续消耗两次浸湿触发两次冻结）；设计原文没有对"一次冻结之后多久不能再冻结"提任何免疫期，这里跟着设计走，不加免疫。
- 没有进游戏实测，所有数字和流程都是读代码手算、按既有写法类推，Boss 生命等数字沿用项目里已有的【未核实】标注。
