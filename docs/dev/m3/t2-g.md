# M3 第三轮 T2-G：字形报告（印位槽、四印、射线 / 环绕 / 召唤 / 相位、六个新效）

> 条目 it_f58be43d，分支 `m3/t2-g`，基线 main `3f04f94`，worktree `..\ArcaneResonance-wt\t2g\ArcaneResonance`。依据 `docs/dev/m3/round3-plan.md` 2.1、2.4（T2-G 行）、`docs/design/m3-glyph-combo.md`、`docs/design/m3-systems.md` 5.2、5.3.2、`docs/dev/m3/round2-fix.md`、`docs/dev/m3/t3-integrate.md` 第 5 节。
> 编译一律走 `tools\build_locked.ps1`，最后一次 0 错误 0 警告，开始于 2026-12-04 20:25（单组耗时约 3 秒）。**未进游戏、未联机、未推送、未合并。所有行为结论来自读代码和读反编译，没有实机验证**，见第 9 节。
> 注意：我的编译把分支版 `Mods\ArcaneResonance.tmod` 打进了公共 Mods 目录，请勿用它进游戏，等集成者在 main 重新打包。

## 0. 验收对照

| 条目 | 结论 |
|---|---|
| 印位槽（书存档 v5、网络、拼装界面行首格，`GlyphKind.Seal`） | 做完。`GlyphBook` 存档 v5 加 `seals`（6 页 × 2 字节）；`NetSend/NetReceive` 带上它；拼装界面每行标签右侧画印位格（铜阶 1 格，金阶 2 格）。 |
| 4 个印位：回响、超载、转魔、契约 | 做完，第 2.1 节。 |
| 4 个形与增：射线、环绕（H1）、召唤、相位（H3） | 做完，第 2.2 节。 |
| 6 个新效：霜凝、雾隐、晶刺、腐朽、雷殛、灵缚 | 做完，只做控制和配伍，没有任何一个给命中加伤害，第 2.3 节。 |
| 符文图加 14 帧 | `GlyphRunes.png` 496×16 → 656×16，`SheetFrames` 31 → 41。合并脚本 `tools/art/m3g_merge_runes.py`（可重复运行）。射线条、环绕符、使灵三张图复制进 `Content/Glyphs/`。 |
| 研究门槛按阶段 | 3 张笔记，第 4 节。 |
| 旧书读档不崩 | v1–v4 的书没有 `seals` 键，读成"无印"，页、阶、书芯照读；`seals` 里的未知 id 和非印字形读成空。不要求重排字形。 |
| 新效伤害中性 | 第 2.3 节每个效果的写法。 |
| 只读 BookCore | 没有改它（只读了 `CrystalData.AspectA` 给转魔用）。 |

## 1. 改了什么（文件清单）

只动本组的文件（`Content/Glyphs/**`、`Common/Casting/**`、`Content/Codex/CodexData.M3G.cs`、本组 hjson）；另外加了 `tools/art/m3g_merge_runes.py` 和本报告。

| 文件 | 改动 |
|---|---|
| `Common/Casting/Glyph.cs` | `GlyphId` 加 28–31、39–48；`GlyphKind.Seal`；14 条字形定义；`DisplayName` 对 `A.M3s.` 的字形读本组 hjson（`M3G.Glyph.*`） |
| `Common/Casting/M3GIds.cs`（新） | 14 个字形研究 id、3 个笔记 id、复合魔素 id 10–16、`M3GText` |
| `Common/Casting/SpellBalance.cs` | 印位表 `SealSlots`、回响 / 超载 / 契约 / 射线 / 环绕 / 召唤 / 六效数值；`StageFactor`、`StageManaOf`、`StageFor(ticks, overload)` 认第 4 段；`ConvertGlyph`；三个新形的 `FormDamage` |
| `Common/Casting/SpellChain.cs` | `IsValid` 加：射线、环绕、召唤不能带分裂 / 连锁；相位只配投射和射线。预设追加 54–63 |
| `Common/Casting/GlyphPage.cs` | `Parsed.Convert` / `WithConvert`；`Effective` 在页首之后补转魔效果（只补进空的修饰位，不重复）；`Check` 现在也拒绝"页首并进句子后不合法"的页（例如追踪页首配脚下句）；每发环绕、召唤各 ≤ 1 |
| `Content/Glyphs/GlyphBook.cs` | 存档 v5；`seals`、`SealsOf`、`HasSeal`、`SetSeal`、`ConvertGlyphOf`、`ParsedOf`；`PageKey` 含印和转魔字形（改印后游标回 0）；提示行 `印：…`；契约施放门槛；`DebugFill` |
| `Content/Glyphs/SpellCaster.cs` | `CastGroup` 认第 4 段、契约扣血、回响排队和重放（`EchoReplay` 参数）、三个新形的生成；`DamageZone` 加 `sealBody`（契约 +3%）；`ManaCost` 用 `StageManaOf` |
| `Content/Glyphs/GlyphChargeProj.cs` | 超载：多蓄到 120 刻，第 4 段耗魔检查、掉段、画面（额外的大光晕） |
| `Content/Glyphs/GlyphSealPlayer.cs`（新） | 回响的本地队列（每刻减，到点重放）、`EchoReplay` |
| `Content/Glyphs/GlyphPlayer.cs` | 持书时身体区 +3%（契约），与 `DamageZone` 同值 |
| `Content/Glyphs/GlyphRayProj.cs` / `GlyphOrbitProj.cs` / `GlyphFamiliarProj.cs`（新） | 三个新形的弹幕 |
| `Content/Glyphs/GlyphBoltProj.cs` | 相位：带相位的投射 `tileCollide = false` |
| `Content/Glyphs/GlyphHexesM3.cs`（新） | 8 个 buff（霜凝、霜痕、雾隐、雾隐披风、晶刺、腐朽、雷殛、灵缚）和 `GlyphM3NPC`（全局 NPC 效果） |
| `Content/Glyphs/GlyphSpellProj.cs` | `OnHitNPC` 加六效的挂 buff；霜凝共用冰冻的冻水世用 |
| `Content/Glyphs/GlyphReactions.cs` | 雷殛的导电（`Conduct`）；霜凝也算"浸湿 + 冰冻"反应的冰冻 |
| `Content/Glyphs/M3GResearch.cs`（新） | 三张笔记、解锁表、英文默认文本 |
| `Content/Glyphs/M3GDebug.cs`（新） | 调试器动作"字形全套（T2-G）" |
| `Content/Glyphs/GlyphRunes.cs` / `GlyphRunes.png` | 帧数常量 41；14 帧并入 |
| `Content/Glyphs/UI/GlyphAssemblyUI.cs` / `GlyphLayout.cs` | 第 6 条"印"栏；行首印位格（拖入、拖出、右键取出）；预览带转魔 |
| `Content/Codex/CodexData.M3G.cs` + 两份 `Codex.M3G.hjson` | 图录 3 页 |
| `Localization/*_Mods.ArcaneResonance.M3G.hjson` | 字形名、buff、弹幕名、界面文字、研究笔记文字（中英同键） |

## 2. 数值与规则

### 2.1 印位和四印

印位数（`SpellBalance.SealSlots`）：装订 1–3 为 0，4–6 为 1，7–8 为 2（设计 5 节）。存档按每页 2 格存，升阶不需要再升版本。一页每种印最多一枚。印不进页的字形格，`GlyphPage.Check` 不看它；`SetSeal` 自己判（槽开着、格存在、是印、已研究、同页不重复）。

| 印 | 阶段 | 做法 | 预算记法 |
|---|---|---|---|
| 回响 | H1（铜阶） | 每发（非重放）6% 概率，0.6 秒后重放这一发：同样的句子、**没有子句**（必改 3）、伤害 ×0.5、不扣魔、不动游标、不再掷回响。重放沿用原发的 release tag，所以仍计入原发的 12 弹幕、Boss 10% 账本、世用总量。 | 期望 +3%，只在设计预算里折合，**没有**另加到身体区 |
| 超载 | H2 | 带它的页可以蓄到第 4 段（共按住 120 刻）：σ(4, D) = min((D+120)/D, 6.0)，耗魔 ×5.0。第 4 段的弹幕数、颜色、持续时间按第 3 段（`stage` 取 min 3），只有伤害和耗魔不同。D=22 时 σ=6.0，每秒输出 = 6.0 ÷ (22+120) ≈ 前三段的 93%。 | 0 |
| 转魔 | H2 | 按书芯主魔素（`Core.AspectA`）给整页每句补一个状态效果，不占页的字形格；句子修饰位已满、或已有这个效果就不补。映射表见 `SpellBalance.ConvertGlyph`：火、熔→点燃，水→冰冻，土→碎裂，风→疾风，生、育→缠根，虚→腐蚀，律、光→辉光，乱→干扰，雾→雾隐，晶构→晶刺，腐→腐朽，暴→雷殛，灵→灵缚，霜→霜凝。只取状态效果，没有治疗、挖掘、净化。没有书芯不起作用。补进去的效果在 `GlyphPage.Effective` 里，所以耗魔、预览、提示、施放读到同一份。 | 0 |
| 契约 | H3 | 每发扣最大生命 3%（至少 1），生命低于一半不能施放（`CanUseItem` 和 `CastGroup` 都判），不会致死（`Math.Max(1, …)`）；伤害 +3%，进身体区（`DamageZone` 和 `GlyphPlayer.PostUpdateEquips` 同值）。回响重放不扣血。 | 身体区 +3%（H3 的 15+12+3+3=33 不变） |

### 2.2 四个形和增

总伤害都是"本句伤害"，摊在能命中的次数上，和自身光环同一个口径（形系数 1.2）。

| 字形 | 形 / 增 | 延迟 | 耗魔 | 做法 |
|---|---|---|---|---|
| 射线 | 形 | 10 | 6 | 从手里沿准星 20 格；活 `RayHits(stage) × 5` 刻（20 / 30 / 40 刻）；每 5 刻打一次路上的敌人（本地免疫 5 刻）；遇实心方块停，相位除外；面积增 ×1.35 宽度。伤害 = 总伤害 ÷ 命中数。死亡时在终点做一次世用（挖、冻水等）。 |
| 环绕 | 形 | 10 | 6 | 3 / 4 / 5 枚符文绕身，半径 3.5 格，活 180 / 240 / 300 刻；每个敌人每 15 刻最多被打一次；一个弹幕管所有符文，位置是年龄的纯函数。同时只有一圈。伤害 = 总伤害 ÷ (寿命 ÷ 15)。结束时在身边做一次世用。 |
| 召唤 | 形 | 10 | 9 | 使灵跟在身后 6 秒；第 20 刻起每 40 刻向最近、看得见的敌人丢一枚"投射 + 本句效果"，一共 9 枚；每枚 = 总伤害 ÷ 9；弹幕数超过存活上限就不丢。同时只有一只。使灵自己不伤人，也不触发 `SpellLanded`。 |
| 相位 | 增 | 0 | 3 | 只配投射和射线（`IsValid`）；投射每刻 `tileCollide = !Phase`，射线不判方块。 |

形的组合限制（`SpellChain.IsValid`）：射线、环绕、召唤不带分裂、连锁；追踪、延时本来就只配投射、触碰、落雷或投射、落雷、脚下；触发只配投射、触碰、落雷，定时只配投射——所以这三个新形都不能带引，也不能当子句（`CanBeSubClause` 没改）。

### 2.3 六个新效（只控场，不加伤害）

| 效果 | 魔素 | 做法 |
|---|---|---|
| 霜凝 | 霜 | 迟缓 35%（Boss 10%）；霜凝未散时再中一次，普通敌人冻住 30 刻（原版 Frozen），每 360 刻一次（`霜痕` buff 记着）；对湿的敌人算冰冻，触发"冻结"反应；世用：冻水，和冰冻共用一发的 24 格 |
| 雾隐 | 雾 | 敌人接触伤害 ×0.75（Boss ×0.9，`ModifyHitPlayer`）；施法者挂 `雾隐披风`，`player.aggro -= 300`（原版隐身药水同一个量级） |
| 晶刺 | 晶构 | 命中后 30 刻，晶刺破土：普通敌人钉住 36 刻（位置减去本刻速度），Boss 只减速 15%；一次生效后才能再挂 |
| 腐朽 | 腐 | 防御 -2，之后每 45 刻再 -1，最多 -10（`GlyphM3NPC.DecayAge` 在 buff 存在时按刻累加，buff 消失归 0） |
| 雷殛 | 暴 | 敌人带电 3–5 秒；带电时再受一次法术命中，花掉这层电，向 6 格内最近的 2 个其他敌人电去这一击的 25%（`SimpleStrikeNPC`，走 release tag 的 Boss 账本）；**被打的那个不吃这份** |
| 灵缚 | 灵 | 拴在被缚点 5 格内，越界就拉回、扣掉朝外的速度分量；Boss 只减速 10% |

没有任何一个效果给被命中的敌人加伤害：雷殛只给"其他敌人"，晶刺只是定身，腐朽 / 霜凝 / 灵缚 / 雾隐都是状态。Boss 的接受度：晶刺和灵缚、霜凝都对 Boss 降到减速；Frozen 不对 Boss 用。

## 3. 手测路径（单人，打开 DebugTools）

1. 调试器切到模式"字形全套（T2-G）"左键。背包得：精粹阶字形书（6 页，页带印）、火 / 霜 / 暴 / 灵晶体各一、木人桩；世界进度到世纪之花后。
2. **提示行**：悬停书，每页下面应有一行"印：…"（页 1 回响、契约；页 2 超载、转魔；页 3 回响、超载……）。
3. **拼装界面**（靠近研究桌按键位）：每行标签右边 2 个紫框印位格，上方多一栏"印"。把"回响"拖进某页印位，右键取出；拖第二枚相同的印进同页应提示拒绝。
4. **页 1 射线 + 点燃 + 相位**：对着墙后的木人桩按住放：光束穿墙命中；在拼装界面把相位拖出这一页再放，光束应停在墙上。
5. **页 2 环绕**：放出后 3 枚符文绕身，木人桩靠近被打，身上应出现霜凝和雾隐的 buff。页 2 带转魔：把灵晶体右键放进书当书芯，这一页的句子已有 2 个修饰，应补上灵缚（满 3 个就不补）；预览和提示行里都能看到。
6. **页 3 召唤 + 雷殛 + 范围**：使灵出现 6 秒，每 0.67 秒丢弹；对两个木人桩，其中一个中雷殛后，下一发命中它，另一个应掉一小份伤害。
7. **超载**：页 2 或页 3 按住 2 秒，充能画面多一个大光晕，松手伤害大约是第 3 段的 1.4 倍，耗魔 ×5。
8. **契约**：页 1：每发应扣 3% 最大生命；把生命打到一半以下应放不出并提示。
9. **回响**：页 1、3 连放几十发，约 6% 的发会在 0.6 秒后再放一遍。
10. **存读档**：存档退出再进，印和页原样；联机时另一人悬停你的书，印行与你本地一致。
11. **旧书**：用 v4 存档的书（没有 `seals`）进游戏，应不报错、印位全空。

## 4. 研究门槛按阶段

| 笔记 | 世界条件 | 解锁 |
|---|---|---|
| `A.M3s.Note.Seal`（印与开掌） | 血肉之墙（`Main.hardMode`）；需要先做"字形·首批"笔记 | 回响、射线、环绕、雾隐、腐朽 |
| `A.M3s.Note.Seal2`（重印） | 三个机械 Boss 都已击败；需要上一张 | 超载、转魔、晶刺、雷殛 |
| `A.M3s.Note.Seal3`（债印） | 世纪之花已击败；需要上一张 | 契约、召唤、相位、霜凝、灵缚 |

m3-systems 5.2 只规定了印和形的阶段，对新效只写了"H2 效果 2 个"，所以六个效果按两个一阶段分到三张笔记里（作者定）。棋盘：每张笔记的三个锚点是"两个父母＋一个孩子"（火、律、风；火、乱、水；土、生、水），孩子一排就能连通，形状沿用重装订笔记的（-3,0）（3,0）（0,3），挡格（0,-1）（0,0）。

## 5. 联机：谁算数、谁同步

| 系统 | 谁算数、谁同步 |
|---|---|
| 书的印 | 随书物品的 `NetSend/NetReceive`（页、active、tier、**印 12 字节**、书芯）同步，拼装界面改完走 `SyncEquipment`；服务器不算。 |
| 回响 | 只在施法者本地：掷骰、排队、重放；重放出来的弹幕是普通法术弹幕，走原版弹幕同步（客户端权威）。 |
| 超载 | 蓄力弹幕的 `ai[1]` 照旧同步；第 4 段由持书的物品数据判定（各客户端都有），施放时伤害和耗魔在施法者本地算。 |
| 契约 | 扣血在施法者本地，原版会把生命变化发给别人（`Main` 里对比 `statLife` 后置 `netLife`，我也显式置了一次）。 |
| 转魔 | 页的解析在施法者本地（用书芯），弹幕里已经带着补好的句子，其余客户端只照弹幕画和结算。 |
| 射线 | 弹幕主人的客户端每刻把准星方向写进 `velocity`（每 6 刻 `netUpdate`）；每个客户端按同一份方块自己算长度，不需要新消息。命中由主人的客户端结算。 |
| 环绕 | 符文位置是弹幕年龄的纯函数，各客户端从同步的弹幕自己算；命中由主人的客户端结算。 |
| 召唤 | 使灵位置是主人位置和年龄的函数；**丢弹只在主人客户端**，丢出的投射走原版同步。 |
| 六效的 buff | 由命中的客户端 `AddBuff`，原版 NPC buff 消息同步；效果在 NPC AI 跑的地方（服务器 / 单人）算，与现有的缠根、碎裂一致。晶刺的引信、腐朽的年龄、灵缚的锚点是各端 `GlyphM3NPC` 自己的计数，不存档不同步。雾隐披风是玩家 buff，`aggro` 在各端都算。 |
| 雷殛导电 | 命中方客户端结算，走 release tag 的 Boss 10% 账本。 |

没有新的网络号：占用段 210–211 一个都没用，原样留着。

## 6. 反编译依据（tML 1.4.4.9 `tModLoader.dll`，ilspycmd，`DOTNET_ROLL_FORWARD=Major`）

| 事实 | 对本组的意义 |
|---|---|
| `Player.aggro` 是 int，药水 / 饰品加（+250 / +400），隐身类减（-400）；`Player.netLife` 是 bool，`Main` 里每刻对比自己的 `statLife` 和同步副本，不一样就置 `netLife = true` | 雾隐披风用 `aggro -= 300`；契约扣血后不需要新消息 |
| `NPC.SimpleStrikeNPC(int, int, bool, float, DamageClass, ...)` 存在，会同步 | 雷殛导电沿用蒸腾溅射的写法 |
| `NPC.CanBeChasedBy(object)` 可用弹幕做参数 | 使灵选目标、导电选目标 |

## 7. shortcut 清单

1. 射线、环绕、召唤不能带触发 / 定时（设计 3.4 允许环绕带触发）；要做时在 `SpellChain.IsValid` 放开并在 `GlyphOrbitProj` 里首次命中调 `GlyphPayloads.FireTrigger`。
2. 新效的世用只有霜凝（冻水）；其余五个没有世用。设计 2.1 说"每个效都有世用"，等内容组定。
3. 转魔每页只补一个效果，修饰位满就不补；同一个核心魔素复合时只看 `AspectA`。
4. 回响重放按"当时准星"重新瞄准（不是原来的方向），且重放的"编排系数 k"按没有子句的那一发重算，对带子句的页略宽松（重放只有半伤，且没有子句）。
5. 超载预览：拼装界面的预览仍按第 1 段算，不显示第 4 段。
6. 使灵不会复活：同一时间一只，新放的会顶掉旧的；离敌人太远时空转。
7. 晶刺、霜凝的"钉住"是把 NPC 每刻的位移减回去，和缠根同一个办法，对靠碰撞走动的敌人手感没验证。
8. buff 图标共用 `GlyphHexBuff.png` 占位图（和 M2 的 buff 一样）。
9. 召唤、射线、环绕没有专门的声音，沿用 `Item8` / `Item10`。
10. 研究笔记的文字要在游戏里读 `Research.*`（主文件键）。我让这些键的默认值取自本组 hjson（`M3G.Research.*`），所以中文能显示；主文件里没有它们。

## 8. 需集成

- **不需要改的**：`CodexData.cs`（`M3G()` 本来就接在 `Register` 里）、`ArcaneDebugger.cs`、`ResearchData.cs`、`Signatures.cs`、`Common/Players/**`、`Common/Net/**`（没有新网络号）。
- 可选：把 `M3G.Research.*` 的中英文复制进主 hjson 的 `Research.Notes.Seal*`、`Research.Names.A_M3s_*`；复制了就把 `M3GResearch.SetStaticDefaults` 里的 `Note(...)` 辅助方法删掉。不复制也能用（默认值取自本组 hjson）。
- 合并后跑一次打包，看 tML 有没有改写 `M3G` 两份 hjson 和两份 `Codex.M3G.hjson`，有就单独提交（照 `8bf48a8`）。
- 图录三页的引出（`See`）已经在 `CodexData.M3G.cs` 里加到 `glyph.order`、`glyph.binding`、`glyph.forms`、`glyph.effects2`、`glyph.reactions`；如果集成者想把这几条挪进 `CodexData.Craft.cs`，删掉这里的五行即可。
- 起到的对外契约：`SpellBalance.SealSlotsFor(tier)`、`GlyphBook.HasSeal / SealsOf / SetSeal`、`GlyphId` 28–31、39–48。T2-E 的书芯特性若要做"印位 +1"，从这里读。

## 9. 没验证的、风险

- **没有进游戏，没有联机**。所有数值是公式推算。射线的方块扫描、环绕的碰撞、使灵的丢弹、晶刺 / 灵缚的位置修正，都没有实机验证。
- 拼装界面加了第 6 栏和行首印位格后，窄分辨率下的版面没有看过（`Fit()` 会缩格，但没验证重叠）。1366×768 要看一眼。
- 雷殛的导电在 Boss 战里走 10% 账本；对分节 Boss 用本体。
- 契约扣血在多人时依赖原版的生命同步，没验证。
- 没有自动化测试：仓库没有测试项目，`tools/rite_matrix` 只覆盖仪式。新逻辑（转魔补句、印的存读、页首并句校验）未测，已在第 3 节列手测。
- 读档校验：`Check` 现在多拒绝一类页（页首并进句子后不合法）。已有存档里如果有"追踪页首配脚下句"这类页，读档会回默认页（不报错）。
