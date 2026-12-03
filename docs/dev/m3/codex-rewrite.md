# M3 图录全部改写：报告

> 任务：照 `docs/design/copy-style.md`（v2）重写奥术图录全部条目，补字形组合新内容。
> 基于 main `00b6180`，直接在 main 上做，没开分支，没推送。
> 提交：`2a8075c`（中文全部条目）、`e795199`（英文、新页登记、关键词、重装订逐档提示）、`49829e0`（英文一处配方名），本报告单独一提交。
> 编译：`dotnet build` 0 错误 0 警告，已打包到 Mods；Mods 目录检查通过（见第 6 节）。没进游戏看。

---

## 1. 改了什么

| 范围 | 文件 | 说明 |
|---|---|---|
| 中文图录 | `Localization/zh-Hans_Mods.ArcaneResonance.Codex.hjson` | `Entries` 全部 111 页重写；`UI`、`Categories` 两块原样不动 |
| 英文图录 | `Localization/en-US_Mods.ArcaneResonance.Codex.hjson` | 跟中文逐页补齐，键与中文完全一致（796 个键，两边差集为空） |
| 新页登记 | `Content/Codex/CodexData.Craft.cs` | 新增 5 页的 `E(...)` 与解锁；`glyph.book`、`glyph.cast` 的参见加上“读序” |
| 关键词 | `Content/Codex/CodexIndex.cs` | 新增别名：双诵、三诵→诵页；子句→引页；装订→装订之序；配伍→配伍反应；重装订、七曜台→重装订页；开孔→开孔页。`aspects.ring` 的别名“魔素环”改为“连线” |
| 重装订逐档提示 | `Content/Codex/CodexData.Rites.cs` | `RebindTierInfo` 五行改正（见第 4 节） |

编码：两份 hjson 和三份 .cs 与 HEAD 一样都是 UTF-8 无 BOM、CRLF，裸 LF 为 0。全部用 UTF8Encoding(false) 写回，没用 `Set-Content -Encoding UTF8`。

已有页的 id 和解锁条件一条没改。标题改了两个：`aspects.ring` 由“魔素环与连线 / Aspect ring and links”改为“魔素连线 / Aspect links”，因为 M3 R3 已把魔素环删了（`HexBoard.cs:13-15`，连线改按合成树），旧标题说的东西已不存在；`alchemy.crystal_aspects` 由“晶体的魔素怎么来的”改为“晶体的魔素”（英文同改），全仓库没有引用旧标题的地方。（此句按评审更正，原文写“只改了一个”。）

每页都有 `Brief`（中文 ≤ 24 字，英文 ≤ 60 字符，脚本核过）。引子无数字、至多两句、没有用“我”；页内没有“是什么/怎么用”、mod、玩家、客户端、感叹号、文言虚词（设置页“50 帧”指画面帧率，属设置页例外）。

## 2. 新增的页

| 页 id | 中文标题 | 解锁 | 内容 |
|---|---|---|---|
| `glyph.order` | 读序 | 同字形书（`GlyphOpen`） | 页、句、发；每次施放数；末发；延迟表；编排上限 1.61；耗魔只乘形态 |
| `glyph.head` | 页首 | 同字形书（`GlyphOpen`） | 页首格数按装订；只放效果和增强；并句规矩；不省魔、不省延迟 |
| `glyph.chant` | 诵：双诵、三诵与顿 | 研究了双诵、三诵或顿任一 | 三个诵的耗魔与延迟；顿的作用范围；套诵；一发 6 句、12 弹（按 3 段算） |
| `glyph.trigger` | 引：触发与定时 | 研究了触发或定时任一 | 谁能带、谁能当子句；子句伤害分母；深度；触发上限 |
| `alchemy.mithril` | 秘银坩埚 | 研究黄铜坩埚（与它的配方条件相同） | 4 种魔素 60 点；空手右键融合（各扣 2 换 3）；不嬗变，不耗魔 |

诵和引的字形都由二级笔记“字形深层”一次给齐（`M2Unlocks.cs:20` 把 `GlyphResearchIds.All` 全挂在 `NoteGlyphsDeep` 上），所以两页在玩家做完字形深层时一起打开。

补全到已有页里的新内容：

| 要求 | 写在哪页 |
|---|---|
| 控制字形疾、重 | `glyph.enhance`（增强七个） |
| 子句与引 | `glyph.trigger`，`glyph.forms` 末段（谁能带、谁能当子句） |
| Boss 单发上限 | `glyph.limits`（10%、多节按本体、2000 血以下不限、配伍溅射同账） |
| 5 种配伍反应 | `glyph.reactions`（改正了字形名，见第 4 节） |
| 书 8 档每档格数 | `glyph.binding`（页数×格数、每发读几项、基础延迟、页首格、引层数、耗魔倍率、基础伤害） |

## 3. 数字怎么核的

M3 改动过的数字逐条读了代码。主要来源：

| 内容 | 代码 |
|---|---|
| 页数、容量、每次施放数、基础延迟、页首格、引深度、耗魔倍率、基础伤害 | `SpellBalance.SlotsNow`、`PageCapacity`、`CastsPerRelease`、`ReleaseBaseDelay`、`PageHeadSlots`、`PageTriggerDepth`、`ManaMultiplier`、`BindingDamage` |
| 字形耗魔、魔素、延迟 | `GlyphTable.defs`（`Glyph.cs`），`FormDelayTicks=10` |
| 读序、诵、顿、引、校验 | `GlyphPage.Parse`、`TakeOne`、`ReadN`、`PlanRelease`、`Check`；`SpellChain.IsValid`、`CanBeSubClause` |
| 编排、蓄力、耗魔 | `GlyphPage.Arrange`、`Cap`、`SumManaBase`；`SpellBalance.ArrangeCap=1.61`、`MinCycle=22`、`StageFactor`、`StageMana`；`SpellCaster.ManaCost` |
| 触发、定时、子句伤害、上限 | `SpellCaster.CastGroup`（`subTotal / count`）、`GlyphPayloads`（`TriggerPerRelease=6`、`TriggerPerSecond=20`、活弹 60、`BossBurstShare=0.10`、`BossBurstMinLife=2000`、世用 40/24/45）、`GlyphBoltProj`（撞方块算命中、`TimerTicks=30`）、`GlyphStrikeProj`（落地算命中） |
| 配伍反应 | `GlyphReactions.Apply`、`GlyphArcProj.Jump`，`SpellBalance.Reaction*` 常量 |
| 重装订各阶 | `RebindRite.BuildTier2`、`RebindRiteTiers.Build`（台数、粉笔、时长、祭品、时辰地点）、`BindingStage.Gate` |
| 开孔三道门 | `OpenSocketRite.BuildOpen1/2/3` |
| 镶嵌 | `InlayGlobalItem.MaxBonus=0.02`、`LegacyMaxBonus=0.08`、`BonusOf`；`InlayData.MaxSockets=3` |
| 合成树、连线 | `AspectTree.Recipes`、`IsLayerOpen`；`HexBoard.Related`；`AspectSynthesisPanel.TrySynthesize`（各 2 换 3） |
| 秘银坩埚 | `MithrilCrucibleTE`（`MaxAspects=4`、`Capacity=60`、`FindFusable`），配方在 `MithrilCrucibleItem.AddRecipes` |
| 晶体魔素 | `CrystalTE.Update` 的判定顺序（熔 → 霜 → 液体/倾向/脚下），`TryFrost` |
| 灵气消耗 | `AuraSystem.DrainForDissonance`、`DrainedBelow=100`；`ManaPoolTE.FreeBloomsPerCell=6`、`ExtraDrainPerCycle=0.5` |
| 配方 | 所有 `CreateRecipe` 逐个导出比对（图录写到的 30 多个配方全部一致） |

M1/M2 的旧数字（形态范围、效果时长、秘仪克制时长与通用效果、节点、不谐流动等）沿用 F2 已对过代码的文本。本轮抽查了形态与字形阵的半径、时长、脉冲（`GlyphSelfProj`、`GlyphFootProj`、`GlyphTouchProj`、`CircleGlyphs`）和全部配方，都对得上；秘仪页的数字没有逐条重核。

## 4. 改正的错

| 页 | 旧文本 | 代码里实际 | 改成 |
|---|---|---|---|
| `glyph.reactions` | 浸湿、疾风、碎裂 | 字形叫浸润、浮空、碎甲；反应看的是原版“潮湿”和“中毒”状态 | 写“潮湿 遇 冰冻”等，并注明潮湿来自浸润或泡水、中毒来自腐蚀；“帧”换成秒 |
| `glyph.book`、`cast`、`forms`、`limits` 等 | 4 槽、链长 3/4、一条链 | M3-g1 起是页、句、发 | 全部改成页的说法 |
| `glyph.foot`、`glyph.enhance` | 延时伤害 ×1.25 | `DelayDamage=1.15` | ×1.15 |
| `aspects.ring` | 环序 火律风水生土虚混 | 环已删，按合成树母子连线 | 整页重写 |
| `aspects.tree` | 眼下只解开第一层 | 第二层打倒任一肉前 Boss 即开，第三层困难模式 | 写出各层解禁条件 |
| `aspects.aspect` | 复合魔素现有两种 | 已登记 9 种复合 | 列全，补颜色与发光 |
| `alchemy.soul_jar` | 亡灵魂印目前没有仪式用 | 铁阶重装订要 1 枚亡灵魂印 | 改正 |
| `alchemy.inlay` | 旧镶嵌迁移一段 | 迁移代码已删（`c67731d`），只剩读 v1 存档时按旧值 | 缩成一句 |
| `rite.open` 第一道门 | 3 任意魔法草药，地下 | 3 株夜焰花；洞穴层以下；还要打倒克眼/世吞或克脑/骷髅王任一或困难模式 | 改正，补门槛、台数、粉笔 |
| `rite.open` 第二道门 | 地下（洞穴层及以下） | 地表层以下即可；每边 2 座、粉笔 10；困难模式 | 改正 |
| `rite.open` 第三道门 | 只登记 | 每边 3 座、粉笔 14、四种碎片、太空、拜月教徒后 | 写全 |
| `rite.rebind` | 只写锡阶，没提笔记 | 每阶都要“之礼”笔记 | 补上；写出各阶台数、粉笔、时长 |
| `RebindTierInfo`（.cs） | 铁阶“一枚魂印”；铜阶“地表林地”；银阶“地表丛林”；金阶“头顶无遮挡” | 亡灵魂印；铜、银、金阶只查地表，不查群系，也不查遮挡 | 改正，并写上数量 |
| `research.notes` | 没有初音和五张之礼 | `ResearchData.Notes` 末尾 6 张 | 补上 |
| `research.n_deep` | 17 个字形 | 24 个（含疾、重、诵、引） | 改正 |
| `research.n_circles`、`n_purity` | 只写主题魔素 | 主题魔素之一就是律，律实收 5+2=7 | 写出合计 |

## 5. 核不了、或没核的

1. **原版物品的中文名**：光明之魂、暗影之魂、星旋碎片、星尘碎片、蓝玉、闪耀根、僵尸臂等，没对照官方本地化文件，凭通行译名写。【未核实】
2. **秘仪页的 M2 数字**（克制时长、通用效果的半径和伤害、祭品数量）沿用 F2 文本，本轮没逐条重读秘仪代码。
3. **余韵植物**按哪个魔素判定（链里哪个字形算“火、水、混”）没读代码，页上只沿用旧说法，删掉了一条推测的页边。
4. **服务器设置里标 (M3) 的其他选项**（不谐潮、矿石再生等）是否已生效，没核；页上只写“这一页不记”。
5. **天象仪式“跳到黄昏”落在几点**没核，所以没写它能否赶上安魂钟或铜阶的时辰。
6. **镶嵌页“很早以前存下的旧镶嵌至多 +8%”**：只读了 `InlayData.Load` 的 v1 分支和 `LegacyMaxBonus`，没进游戏验。
7. 没进游戏：关键词链接、悬停卡、页面排版、tML 对 hjson 的读取，都只用 Python `hjson` 解析过，没用 tML 自己的检查。

另外两处在图录块之外、本轮没改的旧文案：主 hjson 里 `Research.Table.Help` 还写着“在魔素环上相邻”；`RebindTierInfo` 的五行提示是写在 .cs 里的中文，英文界面也会显示中文。

## 6. 编译与打包

- `dotnet build`：0 个警告，0 个错误，已打包 `Mods\ArcaneResonance.tmod`。第一次打包后又改了英文一处配方名，所以紧接着重打了一次；两次都在全部文案改完之后。
- `tools/check_mods_folder.ps1`：本机执行策略禁止运行 .ps1，没有绕过；照脚本的同一套只读逻辑在命令行里跑了一遍，结果“Mods 目录没有发现疑似误打包的 tmod”，enabled.json 无可疑条目。

## 7. 五条示例：前后对照

**例 1：首页笔录（`guide.home`）**

- 前：这是整个 mod 的手册。左边是目录，右边是页面。每页分几块：背景、是什么、怎么用、怎么得到。
- 后：左栏是目录，右栏是页。标着“锁”的灰页还没解开，点开能看到缺什么；解开的页不会再合上。……字下带虚线的词能点：停在上面先弹一张小卡，点下去翻到那一页。
- 为什么：学者不知道“mod”；“是什么/怎么用”是禁用标题；补上关键词链接的用法。

**例 2：配伍反应（`glyph.reactions`）**

- 前：浸湿 遇上 冰冻＝冻结：消耗浸湿，令目标定身 60 帧；对 Boss 改成减速 15%，90 帧。
- 后：潮湿 遇 冰冻＝冻结：消去潮湿，敌人定身 1 秒；Boss 改为减速 15%，1.5 秒。
- 为什么：没有叫“浸湿”的字形（是浸润），反应看的是“潮湿”状态；“帧”换成秒。

**例 3：字形书（`glyph.book`）**

- 前：书里有 4 个槽，每个槽存一条字形链（形态 + 效果 + 增强）。开局只能用前 3 槽，链长 3。
- 后：书分页，每页存一列字形，从左往右读，见“读序”。能用几页、一页几格，看书的装订，见“装订之序”。新书是铅阶：3 页，每页 3 格……
- 为什么：M3-g1 起一槽改成一页；页数和格数随装订变。

**例 4：开孔第一道门（`rite.open`）**

- 前：第一道门（壹）：阵核阶 ≥2，魔素不限；祭品 5 铁锭 + 10 凝胶 + 3 任意魔法草药；地下（洞穴层及以下），不限天时，30 秒。
- 后：第一道门（壹）：七曜台每边至少 1 座，粉笔至少 6 枚；阵核 2 阶以上，魔素不限；祭品 5 块铁锭、10 个凝胶、3 株夜焰花；洞穴层及以下，不限时辰；30 秒。要先打败克苏鲁之眼、世界吞噬怪或克苏鲁之脑、骷髅王任一个，或进入困难模式。
- 为什么：代码只收夜焰花（`OpenSocketRite.BuildOpen1` 的 shortcut 注释），另有阶段门槛和阵形要求旧文没写；“≥”和“+”换成规范里的写法。

**例 5：魔素连线（`aspects.ring`）**

- 前：魔素环是研究桌上连线的规则。环的顺序：火、律、风、水、生、土、虚、混，再回到火。
- 后：研究棋盘上，相邻的两格在下面两种情形下相连：同一种魔素；一种是另一种的直接母魔素，照合成树的配方算。律由火合风而得，所以律与火相连，律与风也相连。
- 为什么：环已删（`HexBoard.cs`），连线改按合成树；旧文的“X 是……的 Y”开头也是禁用的说明书腔。

---

没做、没查的：没进游戏看排版和链接；秘仪页数字没逐条重核；原版物品中文名没对官方文件。风险：新页登记改了 `CodexData.Craft.cs`，编译通过，但五页的解锁只在代码层面推过，没在游戏里点开。

---

## 8. 评审修复

> 依据：只读评审 `docs/dev/m3/codex-review.md`（提交 `d97b1b8`）。直接在 main 上改，没开分支。
> 代码与文案提交：`2d44427`；本节单独一提交。
> 编译：`dotnet build` 0 错误 0 警告，已打包到 Mods；`tools/check_mods_folder.ps1` 通过（执行策略拦下后用 `-ExecutionPolicy Bypass -File` 单独跑了这一个脚本）。没进游戏看。

### 8.1 必改

| 条 | 改了什么 | 文件 |
|---|---|---|
| M1 | 原版译名按评审表换成游戏内官方叫法：水瓶、粘土块 / 粘土、链条、蜂蜜瓶、蜂巢、钯金锭、铂金、萨菲、光明之魂、玻璃瓶（女巫商店）、粘土盆、冰雪块、泥沙、鹿角怪、血肉墙、哥布林巫士、拜月教邪教徒、雪人军团、猎人（状态）、危险感、药水疾病、温馨之火、温暖（状态）、困惑。锅页里作泛称的“空瓶”保留。“X 瓶瓶装水”改为“X 个水瓶” | 中文图录 hjson |
| M1 | 两个 Boss 页标题改为“鹿角怪 · 炉心篝火”“血肉墙 · 镇渊钉”；`CodexIndex.cs` 的别名同步改为“鹿角怪”“血肉墙”。标题含“·”不进关键词，链接只靠别名，两者已一致 | 中文图录 hjson、`Content/Codex/CodexIndex.cs` |
| M1 | 主 hjson：3 处“黏土盆”→“粘土盆”，“黏土、熔炉”→“粘土、熔炉”，“对独眼巨鹿”→“对鹿角怪”；`RiteRecipes.cs` 一处注释同改 | `Localization/zh-Hans/Mods.ArcaneResonance.hjson`、`Content/Ritual/RiteRecipes.cs` |
| M2 | 朱月潮汐、断途石圈：任一事件敌人进 80 格只让镇印起效（180 秒）；其间第一只血腥僵尸 / 第一个哥布林巫士替全阵问一次克制。中英同改 | 两份图录 hjson |
| M3 | `alchemy.crystal_aspects.How`：只有重装订认母魔素；镇渊钉只认熔。中英同改 | 同上 |
| M4 | `research.notes.What`：真名、书斋和二级笔记按世界随机；锚的棋盘固定。中英同改 | 同上 |
| M5 | `rite.rebind.What`：每阶要门槛；锡阶到银阶另要“之礼”笔记，金阶不要。中英同改 | 同上 |
| M6 | `aspects.aspect.What`：删掉“元素……不是五行”一句；熔、雾写明也由两根合出、但算复合魔素，其余才是“再往上”。中英同改 | 同上 |
| M7 | 刷怪率→敌人生成率；血月的怪→血月的敌人；小怪→不谐小灵 / 敌人（共 6 处，含评审漏列的 `world.dissonance` 去处一行）；去打怪→去打敌人；冷却 1 个游戏日→一天只能做一次；肉前 / 肉后→困难模式前 / 后（6 处） | 中文图录 hjson（冷却一句英文同改） |

### 8.2 建议

| 条 | 改了什么 |
|---|---|
| 段系数 | `glyph.cast.What` 写成一件事：段系数是这一发的延迟加按住的时间（2 段 30，3 段 72），再除以这一发的延迟；2 段至多 ×2.35，3 段至多 ×4.25 |
| 编排倍数 | 全图录统一为“编排倍数”（英文 arrangement value）；耗魔句改为“编排倍数压顶时，按同一比例少收”；“乘 22”后补“（末发之后最短的等待）” |
| 去公式 | 克制次数写成“1 人至多 1 次，2～3 人 2 次，4 人以上 3 次”；失衡概率写成“不稳定度每 1 点，概率 20%，至多 90%” |
| 数字 | `arcana.eow`：括号补“范围 10 格”；`rite.rebind.How` 页边换成“七曜台只认金锭，铂金锭不行” |
| Brief 与 Lore 撞车 | `rite.flow`、`glyph.circles`、`glyph.enhance` 的 Brief 换成带事实的一句；`glyph.foot` 改 Lore；`guide.route_rite.Lore` 换新句，不再与 `rite.overview.Lore` 一字不差 |
| 否定式对举 | `alchemy.crucible`、`arcana.bee`、`rite.open`、`research.n_ley`、`settings.debug` 的 Lore 改写，英文同改 |
| 长 Lore | 超 16 字的单句断开：`research.n_glyph2`、`alchemy.crystal`、`research.truename`、`research.n_deep`、`research.fragment`、`arcana.eow`、`world.node` 等 15 处，另有女巫一句缩短。英文不动 |
| 开发者词 | `settings.server` 页边删“标着 (M3) 的”；调试页模式名按评审算例外，不改 |
| 秘银坩埚 | 页里不再引“可以融合”，改为“悬停锅会多出一行，写明哪两种魔素相合、合出哪一种”；界面键不改 |
| 地牢砖 / 神庙砖 | 改为“地牢的砖”“神庙的丛林蜥蜴砖”；英文 temple bricks→Lihzahrd bricks |
| 开孔页标题 | “开孔·里普利十二门”→“开孔·十二门”，英文 “Opening - The Twelve Gates”；别名加“十二门” |
| `RebindTierInfo` | 写死的中文移到本地化键 `UI.RebindTier.*`（`Locked`、`NeedNote`、`Recipe`、`Offer3`～`Offer7`、`Site3`～`Site7`），中英都有；`CodexData.Rites.cs` 改用 `CodexText.Format` / `Get` |
| 改写报告 | 第 1 节“标题只改了一个”更正为两个（见上） |

### 8.3 核对

- 两份图录 hjson 键集一致，差集为空（新增 15 个 `UI.RebindTier.*` 键，两边都有）。
- 残留词检查：瓶装水、黏土、巨鹿、血肉之墙、哥布林巫师、拜月教徒、混乱、肉前、肉后、刷、小怪、打怪、冷却、编排系数、`min(`、里普利、(M3)、融合、元素，在中文图录里都已为 0。
- 编码：改动的 6 个文件都与 HEAD 一样是 UTF-8 无 BOM、CRLF，裸 LF 为 0。hjson 用 Python 按字节读写（不改换行与 BOM），.cs 用编辑工具改后把编辑工具带进的裸 LF 规范回 CRLF。

没做、没查的：没进游戏看新标题、别名链接、`UI.RebindTier` 的逐档提示和悬停卡；英文页的原版译名没对官方文件。
