# F2：奥术图录手册（微缩 wiki）

> 条目：it_36bcb2bb。分支 `m2/codex`，worktree `..\ArcaneResonance-wt\codex\ArcaneResonance`，从 main `3fe8213` 开。
> 没进游戏，只有编译结果（`dotnet build --no-incremental`：0 错误 0 警告）。没合并 main，没 push。
> 图录相关文件都在 `Content/Codex/`、`Content/Research/Codex.cs`、两对 Codex 本地化文件；没改 F1 的研究桌、书斋、作物、坩埚、秘印系统的任何逻辑，也没改现有的两个大 hjson。

## 1. 做了什么

| 项 | 结果 |
|---|---|
| 手册 | 把图录从"三个标签页"改成一本 106 页、12 个分类的手册：入门、魔素与灵气、研究、字形施法、炼金与晶体、草药培育、仪式与法阵、秘仪与克制（每个 Boss / 事件一页）、改世界与不谐、人物、设置与调试、我的记录 |
| 页面结构 | 每页最多五块：背景（Lore）、是什么（What）、怎么用（How）、怎么得到（Obtain，**第 4 块，是我加的**，合成表里查不到的来源都写在这里）、锁住时的提示（Hint，一句话说怎么解锁） |
| 逐步解锁 | 每页一条解锁规则：研究 ID、扫描数、世界进度（打败 Boss）、"拿到过某物品"、"见过某克制"，可以 Any / All 组合。一旦开了就存进玩家存档，不会再锁回去。刚解锁的页在目录里带红色 `*`，开新页时聊天栏提示一次（进世界后第一次检查不提示） |
| 路线清单 | 4 页路线（研究、炼金与晶体、仪式与灵气、秘仪与 Boss），每页 9 步，做完自动打勾，每步可点跳到对应页。窗口顶上一行金字"下一步"取第一个没做完的步骤，点它跳过去 |
| 快捷键 | `ModKeybind` "OpenCodex"，默认 **P**。鼠标悬停物品（背包、箱子、商店、合成栏、地上的掉落物）、怪物、方块再按，直接翻到对应页；没有单独页就翻到最近的分类（本 mod 的东西按类所在的命名空间归类，原版东西归"魔素与灵气"），并在聊天栏提一句。什么都没悬停时按键就是开关图录。有页面的物品，提示框末尾多一行"按 P 在图录中查看" |
| UI | 原版蓝色面板，居中，宽 600~900、高 360~600 像素（按分辨率算），避开左上的热键栏和右上的小地图；左边目录树（分类可折叠，带 解锁数/总数），右边页面，两边都有滚动条和鼠标滚轮；顶栏有"首页""返回""搜索""×"。搜索按标题查，已解锁页还查正文。开背包、死亡、打开研究桌或字形拼装界面时自动关；打开图录时反过来关掉它们，不会叠在一起 |
| 我的记录 | 原来的"已扫描 / 研究 / 秘仪"三个标签搬成三个"实时页"（`records.*`），内容一样，用的还是原来的 `Research.Codex.*` 文本 |
| 数据驱动 | 条目数据在 `CodexData.*.cs`（一行一页），正文在两个新 hjson。检查脚本 `tools/codex_check.py` 查键齐不齐、链接对不对、锁页有没有提示 |

### 1.1 我定的事

| 项 | 定了什么 | 为什么 |
|---|---|---|
| 默认键 | **P** | 你的 `input profiles.json` 里 Y 已被配方浏览器、愚者等占用；I、P、T 没人占。K 是字形拼装 |
| 第 4 块"怎么得到" | 加了，不是必填 | 你要求"合成表查不到的获取方式写清"，放在"怎么用"里会很长，单列一块更好找 |
| 解锁锁存 | 开了就不再锁 | 图录是玩家的知识，不是世界状态；换世界、换存档也保留 |
| "拿到过某物品" | 每 20 帧扫背包、护甲栏、猪猪存钱罐，记进玩家存档 | 不用改任何合成或掉落代码就能做"做出物品后开页" |
| 数字写在正文里 | 不从代码读 | 照代码和各组报告逐项核对过；以后改数值要同步改文本，见第 6 节清单 |
| 英文 | 键全齐，文字比中文短 | 你说英文可以简短 |

## 2. 改动文件清单

| 文件 | 新 / 改 | 内容 |
|---|---|---|
| `Content/Codex/CodexEntry.cs` | 新 | 条目类（id、分类、解锁规则、关联物品 / 方块 / NPC、相关页、路线步骤）、解锁条件助手 `CodexCond`、注册表 `CodexRegistry`（含悬停查找表和"最近分类"表） |
| `Content/Codex/CodexData.cs` + `.Guide.cs`、`.Research.cs`、`.Craft.cs`、`.Rites.cs`、`.World.cs` | 新 | **条目表**：106 页，一页一行 |
| `Content/Codex/CodexPlayer.cs` | 新 | 玩家数据：已开的页、已读的页、拿到过的物品、上次翻到的页；存档键 `a.codex` v1；每 20 帧检查解锁 |
| `Content/Codex/CodexRecords.cs` | 新 | 三个实时记录页的内容（原三标签搬来） |
| `Content/Codex/CodexPanel.cs` | 新 | 窗口：目录树、页面、搜索框、返回 / 首页、物品图标（悬停出原版提示）、"下一步"行 |
| `Content/Codex/CodexSystem.cs` | 新 | 窗口宿主、快捷键、悬停查找 `CodexHover`、提示框附加行 `CodexTooltipItem`、与研究桌 / 拼装界面互斥 |
| `Content/Codex/CodexText.cs` | 新 | 取文本的小工具（键在 `Mods.ArcaneResonance.Codex.*` 下，只读不注册，tML 不会改写文件） |
| `Content/Research/Codex.cs` | 改 | 删掉旧的面板和宿主（`CodexPanel`、`CodexUISystem` 搬到上面）；保留 `ArcaneCodex` 物品（用 `Codex.CodexUISystem.Toggle()`）和 `CodexSystem`（克制记录，`RecordAttempt` 接口不变） |
| `Localization/zh-Hans_Mods.ArcaneResonance.Codex.hjson`、`en-US_...Codex.hjson` | 新 | 正文：625 个键，中英对齐 |
| `Localization/zh-Hans_Mods.ArcaneResonance.Keybinds.hjson`、`en-US_...Keybinds.hjson` | 新 | 快捷键名 `OpenCodex.DisplayName` |
| `tools/codex_check.py` | 新 | 检查脚本；`--catalog` 输出页面清单表（第 3 节就是它生成的） |
| `docs/dev/m2/f2-codex-manual.md` | 新 | 本报告 |

**多文件本地化已确认能加载**：反编译 tML 1.4.4.9 的 `LocalizationLoader.TryGetCultureAndPrefixFromPath`，`Localization/zh-Hans_Mods.ArcaneResonance.Codex.hjson` 会被解析成语言 zh-Hans、前缀 `Mods.ArcaneResonance.Codex`，文件里的键自动加这个前缀。两个文件都用 tML 自带的 Hjson 3.0.0 解析通过。

## 3. 条目目录（分类 / 页面 / 解锁条件）

"开局就开放"的页一开始就在。其余的写的是锁住时显示的那句提示。

| 分类 | 页面 id | 标题 | 解锁条件 |
|---|---|---|---|
| 入门 | guide.home | 奥术图录 | 开局就开放 |
| 入门 | guide.prism | 观测棱镜 | 开局就开放 |
| 入门 | guide.glossary | 关键词速查 | 开局就开放 |
| 入门 | guide.route_research | 路线一：研究 | 开局就开放 |
| 入门 | guide.route_alchemy | 路线二：炼金与晶体 | 完成任意一张研究笔记 |
| 入门 | guide.route_rite | 路线三：仪式与灵气 | 研究笔记“镜”“山”或“祈雨”中的任意一张 |
| 入门 | guide.route_arcana | 路线四：秘仪与 Boss | 研究笔记“镜”或“山” |
| 魔素与灵气 | aspects.aspect | 魔素 | 开局就开放 |
| 魔素与灵气 | aspects.points | 魔素点与扫描 | 开局就开放 |
| 魔素与灵气 | aspects.ring | 魔素环与连线 | 做出研究桌 |
| 魔素与灵气 | aspects.aura | 灵气 | 完成任意一张研究笔记，或做出粉笔 |
| 魔素与灵气 | aspects.zones | 伤害乘区与上限 | 做出字形书，或研究镶嵌、药剂 |
| 研究 | research.table | 研究桌 | 开局就开放 |
| 研究 | research.notes | 笔记总览 | 做出研究桌 |
| 研究 | research.n_mirror / n_mountain / n_glyph1 / n_herbs / n_crystals / n_rain | 笔记：镜 / 山 / 初阶字形 / 草木 / 晶体 / 祈雨 | 做出研究桌 |
| 研究 | research.n_glyph2 / n_glyph3 | 笔记：字形之形 / 世界字形 | 先完成笔记“初阶字形” |
| 研究 | research.n_anchor | 笔记：锚 | 打败克眼、世吞或克脑，并做出研究桌 |
| 研究 | research.n_truename | 笔记：真名 | 打败史莱姆王或克眼，并做出研究桌 |
| 研究 | research.n_desk | 笔记：书斋 | 打败克眼、世吞或克脑，并做出研究桌 |
| 研究 | research.n_deep / n_brewing / n_circles / n_purity / n_ley | 二级笔记：字形深层 / 炼成二层 / 阵学二层 / 净化 / 灵脉 | 完成笔记“书斋” |
| 研究 | research.desk | 研究书斋 | 完成笔记“书斋” |
| 研究 | research.fragment | 笔记残页 | 拿到过残页，或完成笔记“书斋” |
| 研究 | research.truename | 真名之书 | 完成笔记“真名” |
| 研究 | research.signature | 签名与线索 | 读出任一 Boss 的线索，或完成笔记“真名” |
| 字形施法 | glyph.book / cast / forms / effects / assembly / limits | 字形书、施法操作、形态字形、效果字形（一）、字形拼装、弹幕与上限 | 做出字形书，或完成笔记“初阶字形” |
| 字形施法 | glyph.foot / effects2 / enhance | 脚下、效果字形（二）、增强字形 | 完成二级笔记“字形深层” |
| 字形施法 | glyph.circles | 字形阵 | 完成二级笔记“阵学二层” |
| 字形施法 | glyph.core | 书芯 | 完成笔记“晶体” |
| 炼金与晶体 | alchemy.crystal / crystal_aspects / crystal_use | 晶体培育、晶体的魔素怎么来的、晶体的用途 | 完成笔记“镜”或“晶体” |
| 炼金与晶体 | alchemy.crucible / recipes / potions | 陶锅、**坩埚配方大全**、药剂总览 | 完成笔记“镜”或“草木” |
| 炼金与晶体 | alchemy.brass / transmute / soul_jar / mana_pool / mana_bloom / inlay | 黄铜坩埚、嬗变表、空魂瓶与魂印、魔力池、产能花、镶嵌 | 完成二级笔记“炼成二层” |
| 草药培育 | herbs.basics | 草药总览 | 完成笔记“镜”或“草木” |
| 草药培育 | herbs.emberbloom / mossbell / rainlily | 夜焰花 / 苔铃草 / 雨百合 | 各自的研究（镜 / 草木 / 草木） |
| 草药培育 | herbs.hybrid / biome | 杂交与性状、群系亲本 | 夜焰花和雨百合都已研究 |
| 草药培育 | herbs.lingering | 余韵植物 | 采到过余烬苔、霜蕨或血苔 |
| 仪式与法阵 | rite.overview / chalk / pedestal / candle / diagram / flow / instability | 仪式总览、粉笔、基座、稳定烛台、法阵怎么摆、做一次仪式、失衡事件 | 研究任意法阵图或祈雨，或做出粉笔 |
| 仪式与法阵 | rite.core | 阵心 | 研究任意法阵图 |
| 仪式与法阵 | rite.rain | 祈雨 | 完成笔记“祈雨” |
| 仪式与法阵 | rite.weather_wind / weather_time / moonlock | 天象仪式（风与雨、晨昏与血月）、锁月相 | 完成二级笔记“灵脉” |
| 仪式与法阵 | rite.purify | 净化法阵 | 完成二级笔记“净化” |
| 秘仪与克制 | arcana.overview / signature | 秘印秘仪与克制、签名与阵核匹配 | 研究笔记“镜”或“山” |
| 秘仪与克制 | arcana.slime / eye | 史莱姆王·重山印、克苏鲁之眼·镜光帷幕 | 完成笔记“山” / “镜” |
| 秘仪与克制 | arcana.brain | 克苏鲁之脑·真视之眼 | 完成笔记“真名” |
| 秘仪与克制 | arcana.wall / ward | 血肉之墙·镇渊钉、镇印 | 完成笔记“锚”（镇印页：任一镇印秘仪） |
| 秘仪与克制 | arcana.eow | 世界吞噬怪·脉锁链 | 完成二级笔记“灵脉” |
| 秘仪与克制 | arcana.bee / skeletron / bloodmoon | 蜂王·安眠香云、骷髅王·安魂钟、血月·朱月潮汐 | 完成二级笔记“净化” |
| 秘仪与克制 | arcana.deerclops | 独眼巨鹿·炉心篝火 | 完成二级笔记“炼成二层” |
| 秘仪与克制 | arcana.goblin / burst | 哥布林军队·断途石圈、通用爆发 | 完成二级笔记“阵学二层” |
| 改世界与不谐 | world.dissonance / discord_land | 不谐、不谐地 | 研究任意法阵图或祈雨，或做出粉笔 |
| 改世界与不谐 | world.node | 灵气节点 | 做出粉笔或占卜叉 |
| 改世界与不谐 | world.ley / rod / stake | 灵脉、占卜叉与灵视护符、灵桩 | 完成二级笔记“灵脉” |
| 人物 | npc.scholar / witch | 学者、女巫 | 完成任一笔记 / 打败克眼或研究陶锅 |
| 设置与调试 | settings.keys / server / client | 快捷键、服务器设置、画面设置 | 开局就开放 |
| 设置与调试 | settings.debug | 奥术调试器 | 拿到过调试器 |
| 我的记录 | records.scans / notes / arcana | 已扫描的东西、笔记进度、秘仪记录 | 开局就开放（实时页） |

完整的逐页清单（含每页标题）用 `python tools/codex_check.py --catalog` 生成。

### 3.1 获取方式都写在哪

| 东西 | 页面 |
|---|---|
| 仪式产物（秘印、镇印、阵） | 每个 Boss 页的"怎么用"（研究、阵、祭品、天时地利）和"怎么得到" |
| 基座、阵心、粉笔、烛台配方 | 基座、阵心、粉笔、稳定烛台 |
| 晶体培育 | 晶体培育、晶体的魔素怎么来的 |
| 坩埚药剂 | **坩埚配方大全**（5 条配方，魔素数、产物、用途、凑魔素的例子）、药剂总览 |
| 杂交草药、群系亲本 | 杂交与性状、群系亲本、各草药页 |
| 魂印 | 空魂瓶与魂印 |
| NPC 出售 | 学者（棱镜、图录、书、残页 75 银）、女巫（空瓶、种子、晶种、产能花种子、明眸药剂 50 银、律药剂 80 银） |
| 不谐、灵气、灵脉 | 对应分类的页面 |

## 4. 解锁条件怎么写

| 写法（`CodexData.cs` 的助手） | 含义 |
|---|---|
| 没写 `.Locked(...)` | 开局就开放 |
| `R("研究 id")` | 研究过这个 id（笔记完成后解锁的任何东西都有 id） |
| `Owned<T>()` / `Owned(物品 id)` | 背包里拿到过这个物品（做出来、买到、捡到都算） |
| `CodexCond.Scans(n)` | 扫描过 n 种东西 |
| `CodexCond.World(() => NPC.downedBoss1)` | 世界标志 |
| `CounterOn(NPCID.x)` | 在这个 NPC 身上见过克制生效 |
| `AnyNote`、`AnyClue`、`AnyCounter` | 做完任一笔记、读到任一线索、见过任一克制 |
| `Any(...)` / `All(...)` | 组合 |
| `p => ...` | 自己写 `Func<Player,bool>` |

## 5. 快捷键

| 键 | 默认 | 作用 |
|---|---|---|
| 图录 `OpenCodex` | P（设置 > 控制 > 模组快捷键 里改） | 悬停物品 / 怪物 / 方块：翻到那页；什么都没悬停：开关图录；图录开着再按悬停物：直接换页 |
| 字形拼装 `GlyphAssembly`（原有） | K | 不变 |

悬停查找顺序：`Main.HoverItem`（背包、箱子、商店、合成栏、图录里的图标）→ 地上的掉落物 → 怪物 → 方块。物品映射用页面登记的 `.Item<T>()`；方块 `.Tile<T>()`；怪物 `.Npc<T>()` / `.Npc(NPCID.x)`。多个页登记同一件东西时，先登记的页赢。没映射时：本 mod 的物品 / 方块 / 怪物按它的类所在命名空间归到分类（`CodexRegistry.NamespaceCategories`），原版物品归"魔素与灵气"。

## 6. 以后怎么加条目

### 6.1 加一页

1. 想好 id（小写加点，`分类.名字`，例 `herbs.crimson`）。**id 一旦发布不要改名**（存档里记着哪些页开过；改名后页会按规则重新开，但"已读"标记会丢）。
2. 在 `Content/Codex/CodexData.*.cs` 对应分类的方法里加一行：

   ```csharp
   E("herbs.crimson", "herbs").Locked(R(B1ResearchIds.CrimsonHerb))   // 解锁条件，不写 = 开局开放
       .Item<CrimsonHerb>().Item<CrimsonSeeds>().Tile<CrimsonTile>()   // 悬停映射和"相关物品"图标
       .See("herbs.basics", "arcana.brain");                           // 页尾"相关页面"
   ```

3. 在两个 hjson 的 `Entries:` 里加同 id 的块（中文必须，英文可以短，键要齐）：

   ```hjson
   herbs.crimson: {
   	Title: 猩红亲本
   	Hint: 完成笔记“xxx”。          // 有 .Locked 就必须有
   	Lore: 一句背景。
   	What: "是什么。\n可以多段，用 \n 分段。"
   	How: 怎么用。
   	Obtain: 怎么得到（合成表里查不到的来源必写）。
   }
   ```

4. 运行 `python tools/codex_check.py`（在仓库根目录；要 `pip install hjson`）：它查标题、锁页提示、路线步骤文本、分类名、中英键是否一致、`.See` 和步骤链接是不是真有这一页。0 个 ERROR 才算过。
5. `dotnet build`。注册表在 `PostSetupContent` 里还会检查一遍链接，写错会在加载时抛异常。

### 6.2 加一条路线步骤

`E("guide.route_xxx", "guide")....Step("s10", 完成条件, "链接到的页")`，再在 hjson 的该页里加 `Step: { s10: 文字 }`。"下一步"行按登记顺序取第一个没完成的步骤。

### 6.3 加一个分类

`CodexData.cs` 的 `CategoryOrder` 加 id（决定目录顺序）；hjson 的 `Categories:` 加 `id.Name`；要让该分类接住本 mod 新目录下的物品，在 `CodexRegistry.NamespaceCategories` 加一行。

### 6.4 加实时页

`E("records.xxx", "records").Live(player => 返回 (文字, 颜色) 的序列)`，正文里 What / How 照常写。

### 6.5 文本规则

- 正文用带引号的 hjson 字符串，用 `\n` 分段；字符串里不要出现英文双引号（用 “ ”）。
- 窗口用原版聊天标签：`[c/RRGGBB:文字]` 上色，`[i:物品id]` 放物品图标。除此之外不要写 `[`。
- 数字（配方、祭品、时长）是手写的。**改平衡数值时，搜这几页**：`aspects.zones`（乘区和阶段上限）、`alchemy.recipes`、`alchemy.brass`、`rite.*`、各 `arcana.*`（签名、祭品、时长）、`world.dissonance`、`glyph.*`（耗蓝和数值）。
- 文本键只读不注册（`Language.GetTextValue`），tML 加载时不会重写这两个文件。

### 6.6 联机和存档

图录是纯客户端、个人数据，不同步。存档键 `a.codex` v1（`open`、`read`、`owned`、`last`）。

## 7. 需要集成者在别的文件挂的钩子

**没有必须挂的。** 解锁判定只读：`ArcanePlayer.IsUnlocked`、`ResearchPlayer`、世界标志、玩家背包。我没动 F1 的任何文件。

建议 / 可选：

| 项 | 内容 |
|---|---|
| 1. 合并后重新打包 | 我的每次 `dotnet build` 都把 `Mods\ArcaneResonance.tmod` 盖成了 codex 分支版本（`enabled.json` 没多条目，没有 `codex.tmod`）。合并到 main 后要重新打包 |
| 2. F1 的改动要同步文本 | F1 改了坩埚配方、秘印系统、研究桌或作物时，对应页（`alchemy.recipes`、`alchemy.crucible`、`arcana.*`、`research.table`、`herbs.*`）的数字要核一遍。F1 去掉坩埚的聊天栏配方回显后，图录里的"坩埚配方大全"就是唯一的配方清单；我已经把"聊天栏告诉你锅里有什么"一句从坩埚页拿掉了 |
| 3. 猩红亲本草药、"秘印系统" | 还没有的东西没写页。F1 加了新物品或研究 id 后，按 6.1 加页 |
| 4. 旧文本键可删 | 大 hjson 里 `Research.Codex.Title / Next / TabScans / TabResearch / TabArcana / Hint.*` 现在没人用了（`ScanCount`、`ScanRow`、`Note*`、`KnownArcana` 等记录页还在用，别删） |
| 5. 真名之书面板 | `TrueNameUISystem` 没有公开的 `IsOpen / Close`，所以图录没法和它互斥，同时开会叠在一起。要的话给它加两个公开成员，图录那边在 `CodexUISystem.Open / UpdateUI` 里各加一行 |
| 6. 图录物品提示 | 大 hjson 里 `Items.ArcaneCodex.Tooltip` 可以加一句"按图录键查看悬停的东西" |
| 7. 联机 | 没有新消息号、没有新的世界存档键 |

## 8. 验证

| 项 | 结果 |
|---|---|
| `dotnet build --no-incremental` | 0 错误 0 警告 |
| `python tools/codex_check.py` | 106 页、12 分类、625 个中文键 = 625 个英文键，0 错误 0 警告 |
| hjson 解析 | tML 自带 Hjson 3.0.0 和 Python hjson 都通过 |
| 前缀加载 | 反编译确认（第 2 节） |
| 事实核对 | 配方 / 祭品 / 天时地利 / 计数从代码逐项读过：`RiteRecipes`、各 `*Rite.cs`、`Crucible*.cs`、`Crystals.cs`、`ArcaneZones`、`ArcaneLimits`、`ScholarNPC`、`WitchNpc`、`AuraFlow`、`ManaPool`、`GlyphTable`、`SpellBalance` 等；其余（字形数值、克制效果、弹幕行为）取自各组报告 `m1-*.md`、`m2-*.md` |
| 编码 | 新文件 UTF-8 无 BOM、CRLF、裸 LF 为 0 |

## 9. 没测的和风险

- **没进游戏。** 窗口布局、滚动、搜索框输入（含输入法）、悬停取物（`Main.HoverItem` 是上一帧画出来的）、提示框附加行、"拿到过某物品"的解锁都只有编译保证。
- 小分辨率下面板可能压到左上的 Buff 行（面板最窄 600 像素，居中）。
- 文本里的数字是手写的，没有从代码里读，改数值要跟着改（见 6.5）。
- 字形链数值、各 Boss 克制效果取自各组报告，我没有再逐行对战斗代码。
- 少数页的解锁是"用行为推断"：`herbs.lingering` 靠采到过余韵植物，`research.fragment` 靠拿到过残页。
- 真名之书面板不和图录互斥（第 7 节第 5 条）。
- 没有自动化游戏内测试。

## 10. 手测清单（★ 先测）

| | 步 | 看什么 |
|---|---|---|
| ★ | 1 | 新档，合成图录，使用 | 窗口居中，不压住热键栏和小地图；顶上一行金字"下一步"；左边 12 个分类，只有少数页不带"锁" |
| ★ | 2 | 点分类标题、点页面、滚轮滚动、拖右边滚动条 | 折叠展开正常；页面文字换行、不被截断；滚动不带动背包栏 |
| ★ | 3 | 点锁住的页 | 只显示"这一页还没解锁"和一句怎么解锁 |
| ★ | 4 | 做棱镜、扫 5 种东西、做研究桌 | 路线一的步骤依次打勾；"下一步"那行换成下一项；新页出现红 `*` 并在聊天栏提示一次 |
| ★ | 5 | 背包里鼠标放在观测棱镜上按 P | 背包自动关，图录翻到"观测棱镜"；再放研究桌、字形书、粉笔各试一次 |
| ★ | 6 | 世界里鼠标放在地上掉落物 / 怪物 / 研究桌方块上按 P | 翻到对应页；放在原版物品上翻到"魔素与灵气"并提示 |
| ★ | 7 | 图录开着，鼠标放在页尾的物品图标上 | 出原版提示框；这时按 P 换到那件物品的页 |
|  | 8 | 搜索框输入"晶" | 目录变成匹配页列表；右键清空；输入时按 P 不触发 |
| ★ | 9 | 合成表看有页的物品提示 | 末尾一行"按 P 在图录中查看" |
|  | 10 | 右键研究桌 / 按 K 开拼装 | 图录自动关；开着图录再右键桌子，桌子面板打开、图录关闭 |
| ★ | 11 | 做完"镜"，看目录 | 陶锅、晶体、夜焰花、镜光帷幕等页解锁，聊天栏提示新增几页 |
| ★ | 12 | 切到英文 | 所有页有英文，没有显示成键名（`Mods.ArcaneResonance.Codex...`） |
|  | 13 | 退出重进 | 已开的页、"已读"标记、上次翻到的页还在 |
|  | 14 | "我的记录"三页 | 内容和旧版三个标签一样 |
