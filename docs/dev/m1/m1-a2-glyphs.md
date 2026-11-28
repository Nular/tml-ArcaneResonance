# M1-A2 字形书报告

> 条目：M1 A2，字形书施法，8 个字形＋蓄力。依据：`docs/design/chosen-design.md` 6、7、9、10、11.1 节；`docs/design/candidates.md` A.1、A.3、A.4；`docs/dev/m1/plan-review.md` 4.1、4.2、6.4、6.9；`docs/dev/conventions.md`。
> 分支 `m1/a2`（worktree `C:\Dev\projects\misc_prj\tml_prj\ArcaneResonance-wt\a2\ArcaneResonance`），基于 main `dc7074e`。代码提交 `2d3d549`，本报告单独一个提交。没合 main，没 push。
> tML 1.4.4.9。没进游戏，只有编译结果。贴图是占位图。

## 1. 改动文件

只新建了 `Common/Casting/` 和 `Content/Glyphs/`，没改任何已有文件。

| 文件 | 内容 |
|---|---|
| `Common/Casting/Glyph.cs` | 8 个字形的 ID（`GlyphId`，存档和弹幕里用，永不改号）、种类（形态 / 效果）、研究 ID、魔素、基础耗蓝、符文帧；开局字形表 |
| `Common/Casting/SpellChain.cs` | 字形链（1 形态＋最多 2 效果）、18 条预设链、`SpellCode`（把链、段数、颜色、首弹标记压进一个 `ai` 浮点） |
| `Common/Casting/SpellBalance.cs` | 全部数值一张表：弹幕上限、蓄力阈值、段数倍率、形态倍率、效果强度、本体区和阶段上限 |
| `Common/Casting/CastingPlayer.cs` | 蓄力中减速 20%、受击掉一段、本 mod 存活弹幕计数 |
| `Content/Glyphs/GlyphBook.cs` | 字形书物品：3 槽、书芯、右键换槽、背包里换链 / 放取书芯、提示行、存档、联机同步、配方 |
| `Content/Glyphs/GlyphChargeProj.cs` | 手持蓄力弹幕：地面法阵每段多一圈，字形链逐个点亮，粒子向手汇聚；松开施放 |
| `Content/Glyphs/SpellCaster.cs` | 解释器：链＋段数＋书芯 → 耗蓝、伤害、弹幕；守 12 / 60 上限 |
| `Content/Glyphs/GlyphSpellProj.cs` | 所有法术弹幕的基类：解包 `ai[0]`、点燃 / 冰冻 / 推开的命中效果、世界效果、施放闪光 |
| `Content/Glyphs/GlyphBoltProj.cs` | 投射：带贴图的飞弹、旋转六芒星、拖尾、尾迹粒子 |
| `Content/Glyphs/GlyphTouchProj.cs` | 触碰：身前 100° 扇形横扫，贴脸也打得到；画细的锥形弧线和符文，不填色 |
| `Content/Glyphs/GlyphSelfProj.cs` | 自身：脚下大法阵光环，每 20 帧脉冲一次，每人只有 1 个 |
| `Content/Glyphs/GlyphStrikeProj.cs` | 落雷：地面法阵预警 0.4 秒，然后天上劈下锯齿雷光 |
| `Content/Glyphs/GlyphChill.cs` | 冰冻减益：普通怪慢 35%，Boss 慢 10% |
| `Content/Glyphs/GlyphWorld.cs` | 世界用法：挖掘（守镐力、矿脉连挖）、冰冻（水面变冰桥）、切割（蛛网、草、罐子） |
| `Content/Glyphs/GlyphFx.cs` | 特效扩展：命中小法阵印记、字形链闪光、地面波纹环、椭圆 / 弧线 / 闪电工具 |
| `Content/Glyphs/GlyphText.cs` | 自定义文本键（`Mods.ArcaneResonance.Glyphs.Book.*`） |
| `Content/Glyphs/GlyphBook.png`、`GlyphBoltProj.png`、`GlyphChill.png` | 占位图（脚本在仓库外 `ArcaneResonance-wt\a2\gen_a2_placeholders.py`） |

## 2. 玩法

### 2.1 操作（单手鼠标）

| 操作 | 作用 |
|---|---|
| 左键点一下 | 放 1 段法术 |
| 按住左键 | 蓄力：0.5 秒到 2 段，1.2 秒到 3 段；松开施放。蓄力时移动慢 20% |
| 蓄力时挨打 | 掉一段（3→2，2→1），头顶飘字"蓄力被打断！" |
| 右键（世界里） | 换书槽 1→2→3 |
| 背包里右键书 | 当前槽换成下一条**已研究**的预设链（不和别的槽重复） |
| 鼠标拿晶体，右键书 | 放入书芯（旧书芯退回背包）；要先研究 `B.Crystal.BookCore` |
| 背包里 Shift + 右键书 | 取出书芯 |

魔力在松开时才扣。魔力不够下一段时，蓄力停在当前段。

### 2.2 8 个字形

| 字形 | 种类 | 魔素 | 战斗 | 世界 |
|---|---|---|---|---|
| 投射 Bolt | 形态 | 律 | 飞弹；2 段 2 发、3 段 3 发扇形 | — |
| 触碰 Touch | 形态 | 生 | 身前扇形横扫 4 / 5.5 / 7 格，贴脸也中，不穿墙 | — |
| 自身 Self | 形态 | 虚 | 光环 5 / 6.5 / 8 格，持续 2 / 3 / 4 秒，每 1/3 秒打一次 | — |
| 落雷 Strike | 形态 | 混 | 光标处（最远 32 格，贴到地面）预警后落雷；2 段 3 道、3 段 5 道 | — |
| 点燃 Ignite | 效果 | 火 | 着火 3 / 6 / 9 秒 | 烧掉命中处的蛛网 |
| 冰冻 Freeze | 效果 | 水 | 减速 35%（Boss 10%）＋霜火 | 水面冻成冰块桥（冰雪魔杖同款方块）；自身·冰冻边走边冻脚下 |
| 挖掘 Dig | 效果 | 土 | 伤害照常 | 按你最好的镐的镐力挖；打到矿石沿矿脉连挖 6 / 12 / 20 格；地牢砖要骷髅王后、神庙砖要世纪花后；不挖箱子 |
| 推开 Push | 效果 | 风 | 击退 +7.5 / +10 / +12.5，背离施法者（落雷背离落点） | 切掉草、藤、罐子、蛛网 |

### 2.3 预设链（M1 不拖拽）

存档按编号存，只能往后加。新书默认：槽 1 投射·点燃，槽 2 投射·推开，槽 3 触碰·点燃。

| # | 链 | # | 链 |
|---|---|---|---|
| 0 | 投射·点燃 | 9 | 自身·推开 |
| 1 | 投射·推开 | 10 | 自身·点燃 |
| 2 | 投射·冰冻 | 11 | 落雷·点燃 |
| 3 | 投射·挖掘 | 12 | 落雷·冰冻 |
| 4 | 触碰·点燃 | 13 | 落雷·推开 |
| 5 | 触碰·冰冻 | 14 | 投射·点燃·推开 |
| 6 | 触碰·挖掘 | 15 | 投射·冰冻·推开 |
| 7 | 触碰·推开 | 16 | 落雷·点燃·推开 |
| 8 | 自身·冰冻 | 17 | 落雷·挖掘 |

### 2.4 书芯

- 颜色：法术主色取书芯魔素（复合晶体优先取和链相同的那个）；没书芯就取第一个效果字形的魔素色。
- 书芯有一个魔素和链里任一字形相同：耗蓝 −10%，本体区 + 品质 × 10%。不同：本体区 + 品质 × 4%。

## 3. 数值与上限

| 项 | 值 | 依据 |
|---|---|---|
| 基础伤害 / 用时 | 12 / 22 帧 | 点按约 31 DPS，在紫晶法杖和钻石法杖之间【估算，待实测】 |
| 形态倍率 | 投射 1.0、触碰 1.35、自身 1.2（分摊到每次脉冲）、落雷 1.4 | 近身和延时换倍率 |
| 段数伤害 | ×1 / ×2.35 / ×4.25 | 等于 (22 + 蓄力帧) / 22：**单体 DPS 不变**，蓄力换范围、效果强度、省蓝 |
| 段数耗蓝 | ×1 / ×1.9 / ×3.2 | 例：投射·点燃 6 / 11 / 19 |
| 多弹分伤 | 一次施法的总伤害按计划弹数平分 | 打单体不会多 |
| 本体区 | 1 + 已研究字形数 × 1% + 书芯加成，**上限 ×1.25** | 第 7.3 节 |
| 阶段上限 | 开局 1.25、史莱姆王后 1.30、肉前 Boss 后 1.35、肉后 1.40、世纪花后 1.45、拜月后 1.50 | 第 7.2 节，读原版旗标 |
| 耗蓝减免 | 书芯 −10%，总上限 −35% | 第 7.4 节 |
| 每次施法弹幕 | 最多 5（落雷 3 段），硬上限 12 | 第 9 节 |
| 每人存活弹幕 | 本 mod 合计 ≤ 60，超了少发或不发，提示"法术太多" | 第 9 节 |
| 分裂 / 连锁 | M1 没有这类字形；多发弹是施法时一次生成，弹幕自己不再生成弹幕 | 第 9 节 |

## 4. 联机

| 东西 | 做法 |
|---|---|
| 蓄力 | 施法者本地的手持弹幕；`ai[0]` 带链，`ai[1]` 带蓄力帧，段变化时 `netUpdate` |
| 法术弹幕 | 只在施法者客户端 `NewProjectile`，原版同步；`ai[0]` 是压缩的 `SpellCode`，别人按它画同样的特效 |
| 命中减益 | 命中方客户端 `AddBuff`，原版同步给服务器；减速在服务器和客户端的 `PostAI` 里一致执行 |
| 方块 | 挖掘走 `Player.PickTile`（和挥镐一样）；冰桥和切割走 `MessageID.TileManipulation`（和冰雪魔杖、弹幕切草一样）。服务器按原版规则执行 |
| 书的数据 | 物品 `SaveData` / `NetSend`；换槽时发 `SyncEquipment` |
| 消息号 | 没用新消息，所以没占 A 段号码 |
| 解锁 | 读 `IsUnlocked`；拿到书时本地 `Unlock` 开局字形（投射、点燃、推开，设计 A.3） |

## 5. 特效

| 环节 | 画面 | 层 |
|---|---|---|
| 蓄力 | 脚下扁平法阵：1 段五芒星＋符文环，2 段加六芒星＋刻度环，3 段加八边形＋符文环＋升起的光线；手前小法阵；链上字形在手前排成一排，按蓄力进度逐个点亮；光点向手汇聚；每升一段一圈波纹＋粒子爆散＋音效 | NPC 后 |
| 施放 | 字形链在手前一闪，粒子爆散 | NPC 后 |
| 投射 | 贴图弹体（火 / 奥术类发光，水 / 土 / 风类受光＋发光核）、旋转六芒星、两层拖尾、尾迹粒子 | NPC 上、所有弹幕下 |
| 触碰 | 沿扇形外沿的细锥形弧线（不填色）、弧头符文和星芒、手前竖立小法阵 | NPC 上、所有弹幕下 |
| 自身 | 脚下七层法阵（脉冲时微胀）、边缘升光线、绕身符文、地面光点、螺旋火花、每次脉冲一圈波纹 | NPC 后 |
| 落雷 | 地面预警法阵逐层画出、光点汇聚；锯齿雷光（宽软外层＋亮芯＋两条分叉）、链字形竖排、落点爆散和波纹 | NPC 后 |
| 命中 | 0.3 秒的小法阵印记（六芒星＋刻度＋符文）＋两层粒子 | NPC 后 / NPC 上 |

- 粒子和拖尾按"高"档写，交给 `FxQuality.Particles` / `FxTrail` 缩放；圆周分段用 `FxQuality.Segments`。
- 所有发光强度乘 `FxSafety.Intensity`（85% 顶格、敌人在里面 60%、队友按设置）；队友粒子 ×0.5。
- 发光的（火、律、虚、混）加 `Lighting.AddLight`；受光的（水、土、风、生）只加三分之一的弱光。
- 大的地面法阵和雷光都在 NPC 后面；飞弹在 NPC 上但在所有弹幕下，不盖敌弹。

## 6. 需集成

### 6.1 本地化（两份 hjson）

物品 / 弹幕 / Buff：

```hjson
// en-US
Items: { GlyphBook: { DisplayName: Glyph Book, Tooltip: A book of glyph chains. It grows with your research } }
Projectiles: {
	GlyphBoltProj.DisplayName: Glyph Bolt
	GlyphTouchProj.DisplayName: Glyph Touch
	GlyphSelfProj.DisplayName: Glyph Aura
	GlyphStrikeProj.DisplayName: Glyph Strike
	GlyphChargeProj.DisplayName: Glyph Charge
}
Buffs: { GlyphChill: { DisplayName: Glyph Chill, Description: Slowed by frost } }

// zh-Hans
Items: { GlyphBook: { DisplayName: 字形书, Tooltip: 装着字形链的书，随研究成长 } }
Projectiles: {
	GlyphBoltProj.DisplayName: 字形飞弹
	GlyphTouchProj.DisplayName: 字形触击
	GlyphSelfProj.DisplayName: 字形光环
	GlyphStrikeProj.DisplayName: 字形落雷
	GlyphChargeProj.DisplayName: 字形蓄力
}
Buffs: { GlyphChill: { DisplayName: 字形霜冻, Description: 被寒霜拖慢 } }
```

字形名（并进已有的 `Research.Names`，`ResearchConditions.Unlocked` 也读这里）：

```hjson
// en-US
Research: { Names: {
	A_Glyph_Bolt: Bolt
	A_Glyph_Touch: Touch
	A_Glyph_Self: Self
	A_Glyph_Strike: Strike
	A_Glyph_Ignite: Ignite
	A_Glyph_Freeze: Freeze
	A_Glyph_Dig: Dig
	A_Glyph_Push: Push
	B_Crystal_BookCore: Book Core
} }

// zh-Hans
Research: { Names: {
	A_Glyph_Bolt: 投射
	A_Glyph_Touch: 触碰
	A_Glyph_Self: 自身
	A_Glyph_Strike: 落雷
	A_Glyph_Ignite: 点燃
	A_Glyph_Freeze: 冰冻
	A_Glyph_Dig: 挖掘
	A_Glyph_Push: 推开
	B_Crystal_BookCore: 书芯
} }
```

书的自定义文本（新段 `Glyphs`）：

```hjson
// en-US
Glyphs: { Book: {
	SlotLine: "{0}Slot {1}: {2}"
	SlotLocked: "{0}Slot {1}: {2} (not researched)"
	ActiveMark: "> "
	StatsLine: "Charge 1/2/3: {0} / {1} / {2} mana, up to {3} projectiles"
	CoreLine: "Book core: {0} (quality {1}), body zone {2}"
	NoCore: No book core. Right-click this book with a crystal on the cursor
	Controls:
		'''
		Hold left to charge, release to cast. Right-click to switch slot
		In the inventory: right-click to change this slot's chain; Shift + right-click takes the core out
		'''
	SlotSwitched: "Slot {0}: {1}"
	PresetChanged: Slot {0} now holds {1}
	Locked: A glyph of this chain is not researched yet.
	TooMany: Too many of your spells are in the air.
	StarterLearned: "You learn the first glyphs: {0}"
	CoreInserted: "Book core set: {0}"
	CoreRemoved: Book core taken out.
	CoreNeedsResearch: You have not researched book cores yet.
	StageUp: Charge {0}
	StageLost: Charge broken!
} }

// zh-Hans
Glyphs: { Book: {
	SlotLine: "{0}槽 {1}：{2}"
	SlotLocked: "{0}槽 {1}：{2}（未研究）"
	ActiveMark: "▶ "
	StatsLine: "蓄力 1/2/3 段：{0} / {1} / {2} 魔力，最多 {3} 个弹幕"
	CoreLine: "书芯：{0}（品质 {1}），本体区 {2}"
	NoCore: 没有书芯。鼠标拿着晶体，右键这本书放入
	Controls:
		'''
		按住左键蓄力，松开施放。右键换书槽
		背包里：右键换本槽的字形链；Shift + 右键取出书芯
		'''
	SlotSwitched: "槽 {0}：{1}"
	PresetChanged: "槽 {0} 换成 {1}"
	Locked: 这条链里有还没研究的字形。
	TooMany: 你放出的法术太多了，等一会儿。
	StarterLearned: "你学会了最初的字形：{0}"
	CoreInserted: "书芯已放入：{0}"
	CoreRemoved: 书芯已取出。
	CoreNeedsResearch: 你还没研究书芯。
	StageUp: "蓄力 {0} 段"
	StageLost: 蓄力被打断！
} }
```

代码里这些键都带英文默认值，集成前 tML 加载时会自动补进 hjson（中文档会先显示英文）。

### 6.2 研究（A1）

| 要什么 | 原因 |
|---|---|
| 笔记解锁 `GlyphTouch`、`GlyphSelf`、`GlyphStrike`、`GlyphFreeze`、`GlyphDig` | 现在只有拿书送的 3 个开局字形；其余 5 个只能靠调试器"解锁全部"。设计 A.3：克眼前给冰冻、触碰、挖掘 |
| 笔记解锁 `CrystalBookCore` | 放书芯要它 |
| 可选：字形书配方加研究条件 | 现在是开局物品：木材 8＋落星 2＋火把 3，工作台 |

ID 表里 8 个字形和书芯都已有，**没有缺的 ID**。

### 6.3 调试器（`Content/Debug/ArcaneDebugger.cs`）

建议"给竖切全套物品"里加一本 `GlyphBook`，"给一颗火·律晶体"已能测书芯。

### 6.4 特效库（建议并入 `Common/Fx`）

| 扩展 | 现在在哪 | 建议 |
|---|---|---|
| 世界印记池（没有弹幕的短命特效：命中印记、波纹环、字形闪光） | `Content/Glyphs/GlyphFx.cs` | 做成通用 `FxMarks`，秘仪和秘印也能用 |
| `DrawEllipse`、`DrawArc`（两头尖的弧）、`Lightning`（定种子的锯齿线） | 同上 | 并进 `FxPrim` 或 `MagicCircle` 旁边 |
| `SpellLook`（主色 / 副色 / 受光本体＋发光核） | 同上 | 通用的"按魔素决定发光还是受光"小工具 |

`MagicCircle` 的线宽和符文大小会跟 `scale` 一起放大。画大圆要按像素半径建、用 `scale = 半径 / 参考半径` 画，不要建单位圆。这条建议写进库的注释。

### 6.5 乘区

第 7.5 节要每个乘区一个 `ModPlayer` 字段，在 `ModifyWeaponDamage` 里合成再截断。现在只有本体区，我在 `SpellCaster.DamageZone` 里算本体区并截到阶段上限（`SpellBalance.StageCap`）。装备区、环境区、药剂区出现后，阶段上限要挪到共享的乘区系统里统一截，别各算各的。

## 7. 编译结果

在 worktree 里 `dotnet build`（代码提交 `2d3d549` 的内容）：

```
  ArcaneResonance -> C:\Dev\projects\misc_prj\tml_prj\ArcaneResonance-wt\a2\ArcaneResonance\bin\Debug\net8.0\ArcaneResonance.dll
  Reading properties: ArcaneResonance
  Building: ArcaneResonance
  Edit and continue path: C:\Dev\projects\misc_prj\tml_prj\ArcaneResonance-wt\a2\ArcaneResonance\bin\Debug\net8.0\ArcaneResonance.pdb
  Loading pre-compiled ArcaneResonance.dll from ArcaneResonance.dll
  Packaging: ArcaneResonance

已成功生成。
    0 个警告
    0 个错误
```

- 打包会写 `Mods\ArcaneResonance.tmod`。我打包前备份、打包后还原了原文件，分支版另存在 `ArcaneResonance-wt\a2\out\ArcaneResonance.a2.tmod`。
- 16 个新 `.cs` 和本报告：UTF-8 无 BOM、CRLF、裸 LF 为 0。

## 8. 手测步骤

先把本分支合进集成版并编译（或者手动用 `out\ArcaneResonance.a2.tmod`）。

1. 新角色进世界。工作台合成字形书（木材 8、落星 2、火把 3）。
2. ★ 书进背包时，聊天栏"你学会了最初的字形：投射、点燃、推开"。
3. 悬停书：3 行槽位（槽 1 带标记），耗蓝行、书芯行、操作说明。
4. 手持书，点一下左键：手前字形链一闪，橙色飞弹带拖尾飞出，打怪着火；命中处闪一个小法阵。
5. ★ 按住左键：脚下法阵画出第一圈，手前的"投射""点燃"两个符文依次点亮；0.5 秒飘字"蓄力 2 段"、多一圈；1.2 秒"蓄力 3 段"，第三圈和光线升起。走路明显变慢。松开：3 发扇形飞弹。
6. ★ 蓄力到 3 段时让怪碰一下：飘字"蓄力被打断！"，法阵退一圈。
7. 右键：飘字"槽 2：投射·推开"。打怪，怪被推远；对着草和罐子打，草和罐子碎掉。
8. 调试器"解锁全部 M1 研究"。背包里右键书：聊天栏"槽 X 换成 ……"，依次能换到 18 条链里没被别的槽占的。
9. ★ 触碰·点燃：贴脸和 4 格内的怪都被扫到；画面是细弧线，不是一大片色块；隔墙打不到。
10. ★ 自身·冰冻：脚下大法阵持续 2-4 秒，圈里的怪每 1/3 秒挨一下并变慢发蓝；走到水面上，脚下水面结成冰块。再放一次，旧光环被替换（不叠两个）。
11. ★ 落雷·点燃：光标处地面先出现法阵，0.4 秒后雷光劈下；3 段时 5 道雷左右依次落下。雷光和法阵都在怪物后面，怪物看得清。
12. 投射·挖掘 / 落雷·挖掘：打到石头挖掉一格（3 段 3x3）；打到铜矿整条矿脉连着挖掉。★ 手上只有铜镐时打陨石 / 地牢砖：挖不动。
13. 投射·冰冻：从水面上方斜射进水，水面结出一小段冰桥。
14. ★ 书芯：调试器"给一颗火·律晶体"，鼠标拿起晶体，右键书：聊天栏"书芯已放入：火·律"（没研究书芯会提示）；投射·点燃变省蓝，提示行显示本体区倍率。Shift + 右键：书芯回到背包。
15. ★ 魔力快空时蓄力：停在付得起的那一段；完全没魔力时点不出来。
16. ★ 连续放很多落雷和自身：同时存活的本 mod 弹幕到 60 时提示"你放出的法术太多了"。
17. 设置"特效档位"切低 / 极致：粒子数量和圆的平滑度要变；低档也要看得清。
18. ★ 存档退出重进：书的 3 个槽、当前槽、书芯都还在。
19. ★ 自己开服再进：另一个玩家能看到你的蓄力法阵、飞弹、雷光；冰桥和挖掉的方块两边一致；冰冻减速在两边都生效；你的特效在对方屏幕上暗一半。

## 9. 没做或简化的事

- 没进游戏、没联机测。所有效果只有编译保证。
- 没有拖拽拼装（M2），换链是按顺序循环预设。
- "被打断时魔力散开伤附近敌人"（A.4）没做，只掉一段。
- "形态·阵"是 M2，没做。
- 背包里"鼠标拿晶体右键书"依赖原版在光标有物品时仍调用 `ModItem.RightClick`，没实测；不行的话要换成别的放入方式。
- 落雷从 35 格高处劈下，在洞里也会穿过天花板（视觉上）；伤害只在落点和雷柱。
- 别的客户端看蓄力进度只在段数变化时同步，填圈动画会跳一下。
- 敌弹描边（M1-0 遗留）没做；本模块靠绘制层保证不盖敌弹。
- 音效用原版的，没有程序合成的专用音效。
- 数值全是估算，没测锚点 DPS。
