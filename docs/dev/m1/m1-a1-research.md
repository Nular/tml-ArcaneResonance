# M1 A1 报告：扫描、图录、研究桌

> 条目：M1 A1（扫描 / 图录 / 研究桌六角连线＋TE 锁，M1 解锁表按 11.1 补齐）。依据：`docs/design/chosen-design.md` 3.1、4.2、4.6、9、10、11.1 节；`docs/dev/m1/plan-review.md`；`docs/dev/m1/m1-1-slice.md`；`docs/dev/conventions.md`。
> 分支 `m1/a1`（worktree `C:\Dev\projects\misc_prj\tml_prj\ArcaneResonance-wt\a1`），基于 main `dc7074e`。代码提交 `c4571f8`，本报告另一个提交。没合 main，没 push。
> tML 1.4.4.9。没进游戏，只有编译结果。新图是占位图。

## 1. 改动文件

只改了 `Content/Research/*` 和 `Common/Research/ResearchIds.cs`。

| 文件 | 状态 | 内容 |
|---|---|---|
| `Common/Research/ResearchIds.cs` | 改 | 新增 9 个 ID 并放进 `M1`：笔记 6 张（`A.Note.GlyphsFirst/GlyphsForms/GlyphsWorld/Herbs/Crystals/Rain`）、`A.Tool.GlyphBook`、`C.Tool.Chalk`。老 ID 没改名 |
| `Content/Research/ObservationPrism.cs` | 重写 | 按住 1 秒读条；目标换了就重来；读条时目标周围转一圈光点 |
| `Content/Research/ScanTargets.cs` | 新 | 找光标下的目标（顺序：怪 → 掉落物 → 物块 → 液体 → 天空）；key 与显示名互转；其他 mod 物品/怪/物块的猜测规则 |
| `Content/Research/ResearchData.cs` | 重写 | 8 张固定笔记（花费、解锁、前置、锚点、禁格）；扫描表：物块 55 种、液体 4、怪 19＋史莱姆池、天空 5 态、物品 23；Boss 线索表；加载时自检 `Validate()` |
| `Content/Research/HexBoard.cs` | 新 | 半径 3 的六角盘（37 格）、连线规则、连通判定、花费计算 |
| `Content/Research/ResearchTable.cs` | 重写 | 研究桌 Tile 加 TE `ResearchTableEntity`（存笔记和盘面，服务器权威，带锁）；`ResearchTableNet` 收发 8 种消息 |
| `Content/Research/ResearchMsg.cs` | 新 | A 组消息枚举，32-39 |
| `Content/Research/ResearchUI.cs` | 重写 | 研究桌面板：左笔记列表、中六角盘、右说明/花费/按钮、下魔素色板 |
| `Content/Research/ResearchPlayer.cs` | 新 | A 组个人数据：每个递减池的次数、图录条目、签名线索、见过的克制、秘印尝试；存档键 `a.research` ver 1 |
| `Content/Research/Codex.cs` | 新 | 图录物品 `ArcaneCodex`、图录面板（下一步＋三页）、`CodexSystem`（自动记"克制对谁生效"，`RecordAttempt` 接口） |
| `Content/Research/ResearchText.cs` | 新 | A 组系统文本的键和英文默认值（hjson 由集成填） |
| `Content/Research/HexCell.png`、`ArcaneCodex.png` | 新 | 占位图（白色六角格 40×46、书 28×30），本机 PIL 生成，没留脚本 |

## 2. 规则

### 2.1 扫描

| 项 | 规则 |
|---|---|
| 操作 | 手持观测棱镜，按住左键对准 15 格内的目标 1 秒。目标换了读条重来。读完一个要松手或换目标 |
| 目标 | 怪（含城镇 NPC、Boss）、地上的掉落物、物块、液体（水/岩浆/蜂蜜/微光）、地表空中的天空（血月 / 日食 / 雨 / 夜 / 昼） |
| 递减 | 同一"池"第 1 次全额，第 2 次 50%，第 3 次 25%（每项至少 1），之后不给点，提示"已经读透了" |
| 池 | 默认一种东西一个池；所有史莱姆共用一个池；同一旗帜的怪变种共用一个池 |
| 没在表里的 | 物品：先查本组表，再查 `AspectSystem` 表（×2），再查它放出的物块，再按类型猜（工具=土律，魔法=律虚，召唤=生混，远程=风律，近战=火土，饰品=律风，药=生水……，量随稀有度 1-5）。物块：实心给土 1，非实心不给。怪：城镇=律2生1，小动物=生风，敌怪=混（按伤害 1-4，Boss 最多 6）＋生1 |
| 签名线索 | 扫克眼本体或可疑眼球：图录记下克眼签名里的"律"。扫史莱姆王或史莱姆王冠：记下"土"（4.6 节） |
| 数据 | 全在客户端，个人的，不同步。key 也写进共享的 `ArcanePlayer.Scanned`。竖切存档里扫过的火把算 1 次 |

### 2.2 研究桌

| 项 | 规则 |
|---|---|
| 盘 | 六角 37 格。每张笔记有 3 个锚点（金边，固定魔素）和 1-3 个禁格（黑） |
| 连线 | 相邻两格相连，当它们是：同一魔素；魔素环上相邻；复合魔素和它的一个母魔素。环：火 - 律 - 风 - 水 - 生 - 土 - 虚 - 混 - 火。所以"熔"能把火和土接上 |
| 完成 | 所有锚点在一个连通块里。从第一个锚点连到的格会变亮，连线变金 |
| 操作 | 下面色板点选魔素；左键盘格放下，右键拿掉；"清空"按钮清盘 |
| 花费 | 完成时扣：笔记基础花费＋每个放下的格 1 点该魔素。放之前先查点数够不够，不够不让放 |
| 辅助模式 | "辅助完成"：不用连线，付基础花费 ×2（3.1 节"可多花魔素点跳过"） |
| 前置 | 有前置的笔记要先研究前置（客户端和服务器都查） |
| 锁 | 一张桌同时一人。服务器给锁；关面板、走开 12 格（面板 10 格就关）、死亡、掉线、60 秒没操作，服务器自动解锁。别人来开时提示"X 正在使用" |
| 存档 | 盘面和当前笔记存在 TE 里（世界存档，键 `data` ver 1，魔素按名字存）；锁不存 |
| 老桌子 | 竖切放下的研究桌没有 TE：第一次右键时服务器补建 |

### 2.3 M1 笔记表（11.1 解锁表）

| # | 笔记 | 基础花费 | 锚点 | 前置 | 解锁 |
|---|---|---|---|---|---|
| 0 | 镜 `A.Note.Mirror` | 火3 律3 | 火、律、虚 | — | 夜焰花、晶种、镜像法阵图、镜光帷幕 |
| 1 | 山 `A.Note.Mountain` | 土3 水3 | 土、水、风 | — | 重山印、领域法阵图 |
| 2 | 初阶字形 `A.Note.GlyphsFirst` | 风2 火2 | 风、火、律 | — | 投射、点燃、推开 |
| 3 | 字形之形 `A.Note.GlyphsForms` | 律3 生2 | 生、律、混 | 2 | 触碰、自身、落雷、字形书 |
| 4 | 世界字形 `A.Note.GlyphsWorld` | 水2 土3 | 水、土、虚 | 2 | 冰冻、挖掘 |
| 5 | 草木 `A.Note.Herbs` | 生3 水2 | 生、水、火 | — | 苔铃草、雨百合、陶锅 |
| 6 | 晶体 `A.Note.Crystals` | 土2 律2 | 土、律、火 | — | 晶种、书芯 |
| 7 | 祈雨 `A.Note.Rain` | 水2 风2 | 水、风、律 | — | 祈雨、粉笔 |

`ResearchIds.M1` 现在 30 个 ID，覆盖 11.1 M1 的 A（字形 8＋字形书）、B（草药 3、晶种、书芯、陶锅）、C（粉笔、两张法阵图、两个秘仪、祈雨）。笔记序号就是网络编号，以后只能往后加。

### 2.4 图录

- 图录物品：木材 5＋火把 1，工作台，不要研究。使用开关面板；开背包或死亡时关。
- 顶部"下一步"：按 M1 链条给第一步没做的事：扫 5 种 → 完成一张笔记 → 研究"镜" → 养火·律晶 → 摆阵 → 对克眼放秘印 → 研究"山" → 剩下的笔记。
- 三页：**已扫描**（名字＋池次数 n/3，读透变灰）；**研究**（每张笔记 已完成 / 可研究 / 要先完成谁，下面列解锁）；**秘仪**（已知秘仪、签名线索 "律 ?"、见过的克制 "克苏鲁之眼：镜光眩目 生效 ×n"、秘印尝试 无共鸣 / 微弱共鸣 / 生效）。
- "克制对谁生效"自动记：每个客户端每 15 帧看 150 格内的 Boss，身上出现它签名表里的克制 debuff 就记一次（队友放的也算，因为原版同步 NPC buff），并把签名魔素全部写进线索。没改 C 组文件。

### 2.5 联机

| 消息 | 方向 | 服务器检查 |
|---|---|---|
| 32 TableOpen | C→S | 玩家在线、在 12 格内、桌子有效、没被别人锁 |
| 33 TableLockResult | S→C | — |
| 34 TableClose | C→S | 锁是自己的 |
| 35 TableSelectNote | C→S | 锁、笔记号范围、前置（服务器有研究表镜像） |
| 36 TablePlace | C→S | 锁、格号可放（非锚点非禁格）、魔素号范围 |
| 37 TableComplete | C→S | 锁、有笔记、非辅助时必须连通 |
| 38 TableCompleted | S→C | 只发给锁主：笔记号、是否辅助、花费 |
| 39 TableClear | C→S | 锁 |

每次改盘服务器用 `TileEntitySharing` 广播 TE。单机直接调服务器函数，走同一段代码。魔素点是客户端个人数据，服务器查不到，所以服务器只管盘面和锁，客户端收到"完成"后自己扣点、解锁（解锁自动同步给服务器）。

## 3. 需集成

### 3.1 本地化（两个 hjson）

`Research` 段下**替换**原来的 `Table` 段，并加 `Scan`、`Codex`、`Notes`、补全 `Names`。旧键 `Table.MirrorNote.Body`、`Table.Research` 和 `Items.ObservationPrism.ScanGain/ScanKnown/ScanNothing` 不再使用，可以删。`Table.Title`、`Table.Unlocks`、`Table.Learned` 意思变了（现在带 `{0}`），要按下面改。

en-US：

```hjson
Research: {
	Names: {
		A_Note_Mirror: Note: Mirror
		A_Note_Mountain: Note: Mountain
		A_Note_GlyphsFirst: Note: First Glyphs
		A_Note_GlyphsForms: Note: Glyph Forms
		A_Note_GlyphsWorld: Note: Glyphs of the World
		A_Note_Herbs: Note: Herbalism
		A_Note_Crystals: Note: Crystals
		A_Note_Rain: Note: Rain Calling
		A_Tool_GlyphBook: Glyph Book
		A_Glyph_Bolt: Glyph: Bolt
		A_Glyph_Touch: Glyph: Touch
		A_Glyph_Self: Glyph: Self
		A_Glyph_Strike: Glyph: Strike
		A_Glyph_Ignite: Glyph: Ignite
		A_Glyph_Freeze: Glyph: Freeze
		A_Glyph_Dig: Glyph: Dig
		A_Glyph_Push: Glyph: Push
		B_Herb_Emberbloom: Emberbloom
		B_Herb_Mossbell: Mossbell
		B_Herb_Rainlily: Rainlily
		B_Crystal_Seed: Crystal Seed
		B_Crystal_BookCore: Book Core
		B_Crucible_Clay: Clay Crucible
		C_Diagram_Mirror: Mirror Diagram
		C_Diagram_Domain: Domain Diagram
		C_Arcanum_MirrorVeil: Arcanum: Mirror Veil
		C_Arcanum_MountainSeal: Arcanum: Mountain Seal
		C_Rite_Rain: Rite: Rain Calling
		C_Tool_Chalk: Chalk
	}

	Scan: {
		Gain: "Scanned {0}: {1}"
		Diminished: "Scanned {0} again: {1} (less each time)"
		Exhausted: "You have learned all {0} can teach."
		Nothing: Nothing to read there.
		Clue: "Signature clue for {0}: {1}"
	}

	Table: {
		Title: Research Table
		Notes: Notes
		Cost: "Cost:"
		Complete: Complete
		Assist: Assist (x2 cost)
		Clear: Clear board
		Help: Link every anchor. Neighbours link when they are the same aspect, next on the ring, or a composite and its part. Left-click places the chosen aspect, right-click removes it. Each placed hex costs 1 point when you complete.
		Linked: All anchors linked.
		NotLinked: Anchors not linked yet.
		Done: Already researched.
		Locked: "Needs first: {0}"
		Unlocks: "Unlocks: {0}"
		NotEnough: Not enough aspect points. Scan more things with the Observation Prism.
		Learned: "Research complete: {0}. New recipes unlocked."
		InUse: "{0} is using this table."
		Pick: Pick a note on the left.
	}

	Codex: {
		Title: Codex
		Next: "Next: {0}"
		TabScans: Scanned
		TabResearch: Research
		TabArcana: Arcana
		ScanCount: "{0} kinds scanned"
		ScanRow: "{0}  ({1}/{2})"
		NoteDone: "[done] {0}"
		NoteOpen: "[open] {0}"
		NoteLocked: "[locked] {0} - needs {1}"
		KnownArcana: Known arcana
		None: (none yet)
		Clues: Signature clues
		Counters: Counters seen
		CounterRow: "{0}: {1} worked (x{2})"
		Attempts: Tries
		AttemptNone: "{0}: {1} - no resonance"
		AttemptWeak: "{0}: {1} - faint resonance"
		AttemptWorked: "{0}: {1} - it worked"

		Hint: {
			Scan: Scan {0} more kinds of things with the Observation Prism (hold left mouse for 1 second).
			Table: Build a Research Table and link your first note.
			Mirror: Research the note 'Mirror' at the Research Table.
			Crystal: Grow a Fire-Order crystal next to lava where the aura is strong.
			Rite: At night on the surface, set mirror pedestals in pairs around a rite core.
			Eye: Release the Mirror Veil sigil when the Eye of Cthulhu starts dashing.
			Mountain: "Research the note 'Mountain': the slime king fears mud."
			Done: Every M1 note is done. Wait for the next layer of the research tree.
		}
	}

	Notes: {
		Mirror: {
			Name: Mirror
			Body: An eye opened too wide fears mirrors. Bind fire into order, set it between two mirrors at night.
		}
		Mountain: {
			Name: Mountain
			Body: What is sticky fears mud. Earth and water, pressed down under rain.
		}
		GlyphsFirst: {
			Name: First Glyphs
			Body: A spell is a shape that flies, burns and pushes.
		}
		GlyphsForms: {
			Name: Glyph Forms
			Body: The same fire can be thrown, held in the hand, or called from the sky.
		}
		GlyphsWorld: {
			Name: Glyphs of the World
			Body: "Every spell also works on the world: cold makes bridges, force digs."
		}
		Herbs: {
			Name: Herbalism
			Body: Plants drink the aura. A clay pot cooks what they hold.
		}
		Crystals: {
			Name: Crystals
			Body: Stone remembers what flows around it. A seed of glass learns it slowly.
		}
		Rain: {
			Name: Rain Calling
			Body: Draw a circle in chalk and ask the sky.
		}
	}
}
```

zh-Hans：

```hjson
Research: {
	Names: {
		A_Note_Mirror: 笔记：镜
		A_Note_Mountain: 笔记：山
		A_Note_GlyphsFirst: 笔记：初阶字形
		A_Note_GlyphsForms: 笔记：字形之形
		A_Note_GlyphsWorld: 笔记：世界字形
		A_Note_Herbs: 笔记：草木
		A_Note_Crystals: 笔记：晶体
		A_Note_Rain: 笔记：祈雨
		A_Tool_GlyphBook: 字形书
		A_Glyph_Bolt: 字形：投射
		A_Glyph_Touch: 字形：触碰
		A_Glyph_Self: 字形：自身
		A_Glyph_Strike: 字形：落雷
		A_Glyph_Ignite: 字形：点燃
		A_Glyph_Freeze: 字形：冰冻
		A_Glyph_Dig: 字形：挖掘
		A_Glyph_Push: 字形：推开
		B_Herb_Emberbloom: 夜焰花
		B_Herb_Mossbell: 苔铃草
		B_Herb_Rainlily: 雨百合
		B_Crystal_Seed: 晶种
		B_Crystal_BookCore: 书芯
		B_Crucible_Clay: 陶锅
		C_Diagram_Mirror: 镜像法阵图
		C_Diagram_Domain: 领域法阵图
		C_Arcanum_MirrorVeil: 秘仪：镜光帷幕
		C_Arcanum_MountainSeal: 秘仪：重山印
		C_Rite_Rain: 仪式：祈雨
		C_Tool_Chalk: 粉笔
	}

	Scan: {
		Gain: 扫描 {0}：{1}
		Diminished: 再次扫描 {0}：{1}（一次比一次少）
		Exhausted: "{0} 能教你的你都学会了。"
		Nothing: 那里没什么可读的。
		Clue: "{0} 的签名线索：{1}"
	}

	Table: {
		Title: 研究桌
		Notes: 笔记
		Cost: 花费：
		Complete: 完成研究
		Assist: 辅助完成（花费 ×2）
		Clear: 清空
		Help: 把所有锚点连起来。相邻两格是同一魔素、在魔素环上相邻、或是复合魔素和它的一个母魔素时相连。左键放下选中的魔素，右键拿掉。完成时每个放下的格花 1 点该魔素。
		Linked: 锚点全部连通了。
		NotLinked: 锚点还没连通。
		Done: 已学会。去合成栏看看。
		Locked: 要先研究：{0}
		Unlocks: 解锁：{0}
		NotEnough: 魔素点不够。用观测棱镜多扫描一些东西。
		Learned: 研究完成：{0}。新配方已解锁。
		InUse: "{0} 正在使用这张研究桌。"
		Pick: 在左边选一张笔记。
	}

	Codex: {
		Title: 图录
		Next: 下一步：{0}
		TabScans: 已扫描
		TabResearch: 研究
		TabArcana: 秘仪
		ScanCount: 已扫描 {0} 种
		ScanRow: "{0}  （{1}/{2}）"
		NoteDone: "[已完成] {0}"
		NoteOpen: "[可研究] {0}"
		NoteLocked: "[未开放] {0} - 要先研究 {1}"
		KnownArcana: 已知秘仪
		None: （还没有）
		Clues: 签名线索
		Counters: 见过的克制
		CounterRow: "{0}：{1} 生效（×{2}）"
		Attempts: 尝试记录
		AttemptNone: "{0}：{1} - 无共鸣"
		AttemptWeak: "{0}：{1} - 有微弱共鸣"
		AttemptWorked: "{0}：{1} - 生效"

		Hint: {
			Scan: 用观测棱镜再扫描 {0} 种东西（按住左键 1 秒）。
			Table: 做一张研究桌，连通你的第一张笔记。
			Mirror: 在研究桌上研究笔记"镜"。
			Crystal: 在岩浆边、灵气浓的地方培育一颗火·律晶体。
			Rite: 夜里在地表，围着阵心成对摆好镜面基座。
			Eye: 克苏鲁之眼开始冲锋时，放出镜光帷幕秘印。
			Mountain: 研究笔记"山"：粘的东西怕泥。
			Done: M1 的笔记都研究完了。等研究树的下一层。
		}
	}

	Notes: {
		Mirror: {
			Name: 镜
			Body: 睁得太大的眼睛，就怕镜子。把火纳入秩序，夜里置于两面镜之间，或许能晃瞎它。
		}
		Mountain: {
			Name: 山
			Body: 粘的东西怕泥。土和水，在雨里压下去。
		}
		GlyphsFirst: {
			Name: 初阶字形
			Body: 一个法术，就是一个会飞、会烧、会推的形状。
		}
		GlyphsForms: {
			Name: 字形之形
			Body: 同一团火，可以扔出去，可以握在手里，也可以从天上叫下来。
		}
		GlyphsWorld: {
			Name: 世界字形
			Body: 每个法术也作用于世界：冷能架桥，力能挖掘。
		}
		Herbs: {
			Name: 草木
			Body: 草木喝的是灵气。一口陶锅能把它们存下的东西熬出来。
		}
		Crystals: {
			Name: 晶体
			Body: 石头记得它身边流过的东西。一颗玻璃的种子，会慢慢学会。
		}
		Rain: {
			Name: 祈雨
			Body: 用粉笔画一个圈，向天空开口。
		}
	}
}
```

物品（两份都要；`ObservationPrism` 和 `ResearchTableItem` 是改 Tooltip）：

```hjson
// en-US
Items: {
	ObservationPrism: {
		DisplayName: Observation Prism
		Tooltip:
			'''
			Hold the use button on something within 15 tiles for 1 second to read its aspects
			Tiles, liquids, dropped items, creatures and the open sky all work
			Each kind gives less every time you read it
			'''
	}
	ResearchTableItem: {
		DisplayName: Research Table
		Tooltip: Right-click to link aspects on research notes
	}
	ArcaneCodex: {
		DisplayName: Arcane Codex
		Tooltip:
			'''
			Records what you scanned, researched and which sigils worked on whom
			Shows the next step
			'''
	}
}

// zh-Hans
Items: {
	ObservationPrism: {
		DisplayName: 观测棱镜
		Tooltip:
			'''
			对准 15 格内的东西按住左键 1 秒，读出它的魔素
			物块、液体、地上的物品、生物和天空都能读
			同一种东西每次读到的都更少
			'''
	}
	ResearchTableItem: {
		DisplayName: 研究桌
		Tooltip: 右键在研究笔记上连通魔素
	}
	ArcaneCodex: {
		DisplayName: 奥术图录
		Tooltip:
			'''
			记下你扫过的、研究过的，以及哪枚秘印对谁生效
			告诉你下一步做什么
			'''
	}
}
```

### 3.2 调试器（`Content/Debug/ArcaneDebugger.cs`）

"给竖切全套物品"里加一行图录（在给研究桌那行后面）：

```csharp
player.QuickSpawnItem(src, ModContent.ItemType<ArcaneCodex>());
```

"解锁全部 M1 研究"已经走 `ResearchIds.M1`，新 ID 自动包括，不用改。

### 3.3 秘印尝试记录（`Content/Ritual/MirrorVeilSigil.cs`，C 组或集成改）

图录"无共鸣 / 有微弱共鸣"要秘印告诉 A。在 `Shoot` 里 `SigilSystem.RequestCast(Data);` 后面加（只在放秘印的客户端跑）：

```csharp
foreach (NPC npc in Main.ActiveNPCs) {
	if (!npc.boss || npc.Distance(player.Center) > SigilSystem.CounterRange || Signatures.Get(npc.type) is not Signature sig)
		continue;
	Research.CodexSystem.RecordAttempt(npc.type, Common.Research.ResearchIds.ArcanumMirrorVeil, Signatures.Match(sig, Data));
}
```

不加也能编、能玩：只是"尝试"一栏空着，"生效"一栏照样自动记。

### 3.4 不需要改的共享文件

`ArcaneResonance.cs`、`Common/Net`、`Common/Players`、`Common/Save`、`Common/Configs`、`Common/Fx`、`Common/Aspects` 都没碰。A 组消息自己注册（32-39）。A 组数据在自己的 `ResearchPlayer`，没往 `ArcanePlayer` 加字段。

## 4. 编译结果

worktree 目录名是 `a1`，所以 tML 打包成 `a1.tmod`（不会覆盖 main 的 `ArcaneResonance.tmod`）。C# 编译是同一个 `ArcaneResonance.dll`。

```
  ArcaneResonance -> C:\Dev\projects\misc_prj\tml_prj\ArcaneResonance-wt\a1\bin\Debug\net8.0\ArcaneResonance.dll
  Reading properties: a1
  Building: a1
  Loading pre-compiled a1.dll from ArcaneResonance.dll
  Packaging: a1

已成功生成。
    0 个警告
    0 个错误
```

新建和改过的 11 个 `.cs` 和本报告都是 UTF-8 无 BOM、CRLF、裸 LF 为 0。第 3.1 节的 hjson 片段用 tML 自带的 Hjson 3.0.0 逐块解析通过。

## 5. 手测步骤

合到 main 并由集成填好 hjson 之后测（没填时界面显示英文默认文本，功能一样）。

### 5.1 调试器捷径

打开服务器设置"调试工具"，用奥术调试器：
1. "每种魔素点 +20"：有点数研究。
2. "给竖切全套物品"：拿棱镜和研究桌（集成加了那行就也有图录）。

### 5.2 从新档走一遍

1. 新角色新世界。合成观测棱镜（玻璃 5＋铁/铅锭 2）和图录（木材 5＋火把 1）。
2. 用图录：★ 顶部"下一步：再扫 5 种东西"。
3. 手持棱镜，按住左键对准草块 1 秒：★ 目标周围转一圈金色光点，满一圈后聊天栏"扫描 草块：生+2 土+1"。
4. 不松手：不会重复扫。松开再按：★ "再次扫描"，点数减半。第 4 次：★ "能教你的你都学会了"。
5. 分别扫：岩浆（火+3 土+2）、白天的天空（指地表空中）、一只史莱姆、扔在地上的凝胶、一只兔子。★ 两种不同颜色的史莱姆共用一个递减次数。
6. 开图录"已扫描"页：★ 名字和 n/3 正确，读透的变灰。"下一步"变成"做研究桌"。
7. 放研究桌，右键：面板打开。左边 8 张笔记，"字形之形""世界字形"是灰的（要先研究"初阶字形"）。
8. 点"镜"：中间出现六角盘，3 个金边锚点（火、律、虚），3 个黑格。
9. 色板选"火"，左键在锚点"火"旁边的空格放下；连到"律"锚点；从中间拉一条"混"接到"虚"锚点。★ 相连的格之间有线，从第一个锚点连到的变亮、线变金。右键能拿掉。
10. ★ 点数不够时放不下，提示"魔素点不够"。右边"花费"随放下的格数增加，够绿不够红。
11. 全连上后右边显示"锚点全部连通了"，点"完成研究"：★ 扣点、"研究完成：镜"、金色爆散，合成栏出现夜焰花种子、晶种、阵心、镜面基座（和竖切一样）。
12. 选"山"，点"辅助完成"：★ 不用连线，扣基础花费 ×2。
13. 盘上放几格后关面板，存档退出重进，再开：★ 盘面还在。
14. 召唤克眼前，用可疑眼球（扔在地上）扫一下：★ 聊天栏"克苏鲁之眼 的签名线索：律"，图录"秘仪"页显示"克苏鲁之眼：律 ?"。
15. 按竖切流程对克眼放镜光帷幕（调试器给秘印最快）：★ 图录"秘仪"页出现"克苏鲁之眼：镜光眩目 生效（×1）"，线索变成"律 火"。
16. ★ **自己开服再进（两个客户端）**：A 开着研究桌时 B 右键同一张桌，提示"A 正在使用这张研究桌"。A 走开 12 格或关面板后 B 能打开，并看到 A 留下的盘面。A 开着面板不动 60 秒：锁自动解开，A 的面板自己关掉。

## 6. 没做或简化的事

- 没进游戏，没联机测。研究桌锁、TE 同步、UI 点击只有编译保证。`ResearchData.Validate()` 在加载时查笔记表，表错了 mod 会加载失败并报哪张笔记。
- 研究桌只有 1 级（设计 3 级，高阶要灵气 ≥ 某值，M2 再做）。笔记固定，不随机。
- 魔素环是我定的 M1 规则（火-律-风-水-生-土-虚-混），设计里没写死。以后要改环，只改 `HexBoard.Ring`。
- 魔素点不在服务器上，服务器不查点数；改过的客户端可以白拿研究。研究是个人进度，按 10.1 节判为低风险。
- 收到"完成"时点数不够（极少见：发请求后点数又被花掉），盘已被服务器清空，研究不会完成。
- 扫 Boss 只给 1 个签名线索；真名之书、学者 NPC 是 M2。签名随机（配置 `RandomSignatures`）没接，线索按默认签名。
- 史莱姆王没有签名表条目（C 组还没加），图录线索那行显示"土 ?"。
- 扫描没有"灵感碎片"，没有稀有目标加成（萤火虫只是表里给得多一点）。
- 物品只能扫地上的掉落物，不能扫背包里的。
- 图录没有快捷键（要加 `ModKeybind` 和本地化键，没做）；没有"残破图录"开局宝箱（设计在 candidates.md，不在 11.1）。
- 研究完成的提示、读条光点都很简单，没有专门的特效和音效；新图都是占位。
- 没有自动测试（仓库没有测试工程）。连线、花费、连通判定只有编译和加载时自检。
- `plan-review.md` 和 main 上未提交的 hjson 改动不是本条目的，没动。
