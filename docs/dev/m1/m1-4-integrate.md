# M1-4 集成报告：合并 A1 / B / C / A2，落实需集成

> 条目：R4 集成（it_c83852b2）。main 起点 `7987941`。依据：四份组报告 `docs/dev/m1/m1-a1-research.md`、`m1-b-alchemy.md`、`m1-c-ritual.md`、`m1-a2-glyphs.md`；矛盾按 `docs/design/chosen-design.md` 定。
> tML 1.4.4.9。没进游戏，只有编译结果。没 push。新物品全是占位图，没重画。

## 0. 清理

| 项 | 做了什么 | 结果 |
|---|---|---|
| `Mods\a1.tmod` | 删掉 | 已不存在 |
| `Mods\enabled.json` | 先备份为 `Mods\enabled.json.bak-m1-4`，只去掉 `"a1"` 一项 | 31 项 → 30 项，其他项顺序不变 |
| 主仓库 4 份未跟踪报告 | 和分支里同名文件比 git blob hash（按仓库 autocrlf 规则），4 份全部一致 | 已删，合并没被挡 |
| `tools/gen_placeholders.py` | **选"不覆盖"**：`save()` 里文件已存在就跳过并打印 `exists, skipped`。B 的 `Content/Alchemy/gen_alchemy_placeholders.py` 本来就只写不存在的文件 | 提交 `7cc54a1` |

游戏没开，文件没被锁。

## 1. 合并顺序和冲突

| 顺序 | 分支 | 合并提交 | 冲突 | 合并后编译 |
|---|---|---|---|---|
| 1 | `m1/a1` | `f3351c1` | 无 | 0 错误 0 警告 |
| 2 | `m1/b` | `cfe9430` | 无 | 0 错误 0 警告 |
| 3 | `m1/c` | `327072d` | 无 | 0 错误 0 警告 |
| 4 | `m1/a2` | `eb53ee5` | 无 | 0 错误 0 警告 |

四个分支都从 `dc7074e` 拉出。M1-2 / M1-3 在 main 上改的文件（`MirrorGlare.cs`、`MirrorVeilSigil.cs`、hjson、16 张新图）没有一个分支碰过，所以没有文本冲突。

## 2. 各组报告之间的矛盾和怎么定的

| # | 矛盾 | 定了什么 | 依据 |
|---|---|---|---|
| 1 | 镜光帷幕祭品：C 写"玻璃 20＋夜焰花 3"，B 要"玻璃 20＋紫晶 3＋火·律药剂 1" | 用 B 的 | chosen-design 5.3：玻璃 ×20、晶状碎片或宝石 ×3、一瓶"火·律"药剂。宝石先固定紫晶 |
| 2 | 祭品要药剂，但 A1 的"镜"笔记不解锁陶锅（只有"草木"笔记解锁） | "镜"笔记加解锁 `B.Crucible.Clay`；"草木"笔记照旧也解锁 | 11.1 门：镜光帷幕要能从"镜"一路做到；否则主线卡住（B 报告 3.3） |
| 3 | 字形名：A1 给 `A_Glyph_*` 写"字形：投射"，A2 写"投射" | 用 A2 的短名 | 字形书把字形名拼成链名（"投射·点燃"），带前缀会变成"字形：投射·字形：点燃" |
| 4 | 书芯本体加成：A2 自己算（品质 ×10% / ×4%），B 的共享接口 `BookCore.BodyBonus` 按阶和品质给 0-8% | 统一走 `BookCore`（字形书和晶体提示行同一个数）；放书芯也改用 `BookCore.TryGet` / `CanUse`（研究门槛＋最低 2 阶） | chosen-design 9 只写"本体区小幅加成"，没定公式；`BookCore` 是 plan-review 定的跨组接口，注释写明书芯数值都放这里。耗蓝 −10% 两边本来一致 |
| 5 | A1"初阶字形"笔记解锁投射/点燃/推开，A2 拿到书就免费送这 3 个；A1"字形之形"解锁 `A.Tool.GlyphBook`，但 A2 的字形书配方不要研究 | 都保留：书是开局物品，开局字形随书送；笔记照样能研究（重复解锁无害），`A.Tool.GlyphBook` 目前不卡任何配方 | candidates A.3"开局：投射、点燃、推开"，chosen-design 11.1 没写书要研究 |
| 6 | 粉笔：A1 把 `C.Tool.Chalk` 放在"祈雨"笔记，C 的两份配方都要粉笔印 | 不改：C 的粉笔配方本来不要研究，`C.Tool.Chalk` 现在不卡配方 | 镜光帷幕不会因粉笔卡住 |

## 3. 需集成清单

### A1（`m1-a1-research.md` 第 3 节）

- [x] 3.1 本地化：`Research.Names / Scan / Table / Codex / Notes` 中英两份；旧键 `Table.MirrorNote.Body`、`Table.Research`、`Items.ObservationPrism.ScanGain/ScanKnown/ScanNothing` 删掉；`ObservationPrism`、`ResearchTableItem` 提示改新；加 `ArcaneCodex`
- [x] 3.2 调试器"全套物品"加图录
- [x] 3.3 镜光帷幕秘印放出时调 `CodexSystem.RecordAttempt`（`Content/Ritual/MirrorVeilSigil.cs`）
- [x] 3.4 共享文件不用改：确认 A 组消息 32-39 自注册，无冲突
- [x] 额外：图录"下一步"的 `Codex.Hint.Rite` 文本改成带粉笔、陶锅药剂、玻璃、紫晶（祭品变了）

### B（`m1-b-alchemy.md` 第 3 节）

- [x] 3.1 本地化：苔铃、雨百合（种子/草药/地块）、陶锅、三种药剂、晶种新提示、`Alchemy.*` 段
- [x] 3.2 镜光帷幕祭品换成玻璃 20、紫晶 3、火·律药剂 1。C 已把祭品挪到 `Content/Ritual/RiteRecipes.cs`，改在那里，类注释同改。祭品缺少的提示走 C 的 `Rite.Block.NoOfferingsList`（按配方自动列），旧 `Rite.Block.NoOfferings` 改成通用句兜底
- [x] 3.3 "镜"笔记加解锁陶锅（`Content/Research/ResearchData.cs`）。苔铃、雨百合、书芯已由 A1 的"草木""晶体"笔记解锁
- [x] 3.4 调试器全套加：苔铃种子 5、雨百合种子 5、陶锅、水桶、玻璃瓶 5、火把 5、紫晶 3；另加 1 瓶火·律药剂（让全套能直接开镜光帷幕）
- [x] 3.5 `conventions.md` 补"A 读书芯用 `BookCore.TryGet`"；B 消息 80-85 写进已用编号表

### C（`m1-c-ritual.md` 第 3 节）

- [x] 3.1 专用不谐开关：`ArcaneServerConfig.Dissonance`（默认开），`AuraSystem.DissonanceEnabled` 改读它，删掉借用"不谐地"的 shortcut 注释；中英标签和说明
- [x] 3.2 调试器全套加粉笔 20、烛台 2、雨盆 2、瓶装水 5、幌菊 2；新模式"当前格不谐 +400"（`Mode.Dissonance400`，`ModeCount` 9，服务器侧 `DebugNet.Apply`）
- [x] 3.3 祈雨研究：A1 的"祈雨"笔记已解锁 `C.Rite.Rain`
- [x] 3.4 `conventions.md`：`Content/World/` 归 C；已用消息 136、存档键 `c.nodes` / `c.weather`、阵心 TE v2、`core.aura` v2；`SetAura` 只给调试器、正常用 `AddAura`
- [x] 3.5 本地化：`Ritual.Node / Hud / Recipes / Rite.*`、粉笔/烛台/雨盆、`DiscordWisp`、`RiteFlareProj`；`RiteCoreItem` 提示改新；不再用的 `Ritual.Rite.Unstable`、`Ritual.Rite.NeedPedestals` 删掉

### A2（`m1-a2-glyphs.md` 第 6 节）

- [x] 6.1 本地化：字形书、5 个字形弹幕、`GlyphChill`、`Glyphs.Book.*`、字形名（见矛盾 #3）
- [x] 6.2 研究：A1 笔记已解锁触碰/自身/落雷（"字形之形"）、冰冻/挖掘（"世界字形"）、书芯（"晶体"）。字形书配方保持不要研究（矛盾 #5）
- [x] 6.3 调试器全套加字形书
- [x] 6.4 特效扩展并入 `Common/Fx`：`DrawEllipse` / `DrawArc` / `Lightning` 移到新文件 `Common/Fx/FxShapes.cs`（`Ellipse` / `Arc` / `Lightning`），字形弹幕改调它；`MagicCircle` 类注释加"按真实像素半径建圆，scale = 半径 / 参考半径"；`conventions.md` 第 7 节写明
- [ ] 6.4 世界印记池做成通用 `FxMarks`：**没做**，见第 4 节
- [ ] 6.4 `SpellLook` 移进库：**没做**，见第 4 节
- [ ] 6.5 乘区统一截断：**没做**，见第 4 节

### 共享文件

- [x] `ArcaneResonance.cs`、`Common/Net`、`Common/Players`、`Common/Save`：四份报告都不需要改，核对过
- [x] 消息号：底座 0-4、A 32-39、B 80-85、C 128-136，各在自己号段，`ArcaneNet.Register` 撞号会在加载时抛异常
- [x] `Common/Configs`：加 `Dissonance`
- [x] `Common/Fx`：加 `FxShapes`、改 `MagicCircle` 注释

## 4. 没落实的和原因

| 项 | 原因 |
|---|---|
| A2 6.4 通用 `FxMarks` 印记池 | 现在的池按 `SpellCode` 画（颜色、字形链），做通用要加回调接口。秘仪和秘印还没要用它，先不抽（YAGNI）。要用时从 `Content/Glyphs/GlyphFx.cs` 抽 |
| A2 6.4 `SpellLook` 进库 | 它依赖 `SpellCode` 和 `GlyphTable`（`Common/Casting`），放进 `Common/Fx` 会让特效库反过来依赖施法。留在 `Content/Glyphs/GlyphFx.cs` |
| A2 6.5 乘区统一截断 | 只有本体区一个乘区，没有装备区、环境区、药剂区，现在合并没有对象。阶段上限仍在 `SpellBalance.StageCap()` |
| C 的 `AuraSystem.SpellFactor`（灵气/不谐 ±%）没接进字形伤害 | 四份报告的"需集成"都没列这项；数值没测过。接法是 `SpellCaster.CastDamage` 乘 `AuraSystem.SpellFactor(cell)`，等平衡轮再接 |
| 史莱姆王签名、重山印秘仪 | 不在本条目（A1、C 报告都写了没做） |
| `A.Tool.GlyphBook`、`C.Tool.Chalk` 两个研究 ID | 现在不卡任何配方，只是笔记里的"解锁"条目（矛盾 #5、#6） |
| 字形书拿出书芯仍直接引用 `ArcaneCrystal` | 退回晶体要生成这个物品类型；放入已改走 `BookCore` |

## 5. 编译结果

每次合并后、落实需集成后都在主目录 `dotnet build`。最后一次 `dotnet build --no-incremental`（提交 `0b8a70b` 的内容）：

```
  Loading pre-compiled ArcaneResonance.dll from ArcaneResonance.dll
  Packaging: ArcaneResonance

已成功生成。
    0 个警告
    0 个错误
```

- 游戏没开，打包成功，写出 `Mods\ArcaneResonance.tmod`。
- 两个 hjson 用 tML 自带的 Hjson 3.0.0 解析通过；中英键集合一致（只差英文档里 tML 写的 13 个空 `Tooltip`，中文档里是注释）。
- 本次改过和新建的 18 个文件：UTF-8 无 BOM、CRLF、裸 LF 为 0。

## 6. 提交

| sha | 内容 |
|---|---|
| `7cc54a1` | gen_placeholders 不再覆盖已存在的 png |
| `f3351c1` | 合并 m1/a1 |
| `cfe9430` | 合并 m1/b |
| `327072d` | 合并 m1/c |
| `eb53ee5` | 合并 m1/a2 |
| `0b8a70b` | 落实各组需集成 |
| 本报告 | `0b8a70b` 之后的下一个提交 |

- 分支 `m1/a1`、`m1/b`、`m1/c`、`m1/a2` 保留。
- 4 个 worktree 已 `git worktree remove`。`ArcaneResonance-wt\a2\` 里还有 A2 放在 worktree 外的 `gen_a2_placeholders.py` 和 `out\`（分支版 tmod 和打包前备份），`ArcaneResonance-wt\b\` 是空目录。这些不是 git 的东西，没删。

## 7. 手测步骤

前提：关掉游戏重开，确认 Mods 列表里只有 `ArcaneResonance`、没有 `a1` / `c`。设置 → 模组配置 → "奥术共鸣 - 世界与平衡"打开"调试工具"。徒手（泥土块 1）合成奥术调试器。右键切模式，左键用。

### 7.0 调试器

1. ★ 依次切模式：共 9 个，最后一个是"当前格不谐 +400"。界面全是中文，没有显示键名。
2. 用"给 M1 全套物品"：背包里有棱镜、研究桌、图录、字形书、夜焰花/苔铃/雨百合种子、陶锅、水桶、玻璃瓶、晶种、阵心、镜面基座 4、玻璃 20、紫晶 3、火·律药剂 1、粉笔 20、烛台 2、雨盆 2、瓶装水 5、幌菊 2。

### 7.1 A1 扫描、研究桌、图录（新角色、新世界，先不用"解锁全部"）

1. 合成观测棱镜和图录（木材 5＋火把 1）。用图录：★ 顶部"下一步：再扫 5 种东西"。
2. 手持棱镜按住左键对准草块 1 秒：★ 目标周围转一圈光点，聊天栏"扫描 草块：……"。
3. 松开再扫同一种：★ "再次扫描"，点数减半；第 4 次："能教你的你都学会了"。两种颜色的史莱姆共用次数。
4. 放研究桌右键：左边 8 张笔记，"字形之形""世界字形"灰（要先研究"初阶字形"）。
5. 选"镜"：3 个金边锚点、几个黑格。选色板放格连线：★ 连上的线变金；点数不够时放不下并提示。
6. 全连通后"完成研究"：★ 扣点，"研究完成：镜"；合成栏出现夜焰花种子、晶种、**陶锅**、阵心、镜面基座。
7. 选"山"点"辅助完成"：不用连线，扣 2 倍基础花费。
8. 盘上放几格，存档退出重进：盘面还在。
9. ★ 双人开服：A 开着研究桌时 B 右键同一张，提示"A 正在使用这张研究桌"；A 走开 12 格后 B 能开。

### 7.2 B 草药、陶锅、晶体

用调试器"解锁全部 M1 研究"。

1. 地表种苔铃、雨百合、夜焰花，悬停：★ "第 1/3 阶，生长 ×…"。夜里夜焰花、雨天雨百合、地下苔铃倍率翻倍。
2. 放陶锅，水桶右键装水（还空桶）。夜焰花右键 3 次、火把 1 次：悬停"清水：火 7 律 4"，冒橙色泡。
3. ★ 玻璃瓶右键：得到火·律药剂。再扔一个苔铃：★ 炸锅，灰烟，"锅炸了"。
4. 苔铃 2＋蘑菇 2 → 苔铃滋补剂（铁皮）；雨百合 2＋凝胶 2 → 雨露药剂（回 70 血）。
5. 晶种放水边石块 → 水·土；岩浆边＋"灵气 600" → 火·律。悬停看魔素。
6. ★ 2 阶以上晶体悬停：有"作书芯：……系字形耗蓝 −10%，本体 +x%"。
7. ★ 存档重进：锅里的水和魔素、草药阶段都还在。双人：一人投料，另一人悬停看到变化；20 格外投料被拒、退回。

### 7.3 C 灵气、节点、粉笔、失衡、祈雨

1. 手持粉笔：★ 屏幕上方一行"灵气 … | 不谐 … | 倾向 … | 节点 …"。四处走能看到节点（竖立小法阵＋光核）。
2. "灵气设为 600"：HUD 600，过几分钟还是 600。
3. ★ 地表夜晚：阵心左右各 2 个镜面基座，放入火·律晶体，**先不画粉笔**，背包放玻璃 20、紫晶 3、火·律药剂 1。右键阵心：先出一行预览，再提示"先用粉笔画好法阵：0/4"。
4. 左右镜像各画 2 个粉笔印再右键：★ 仪式开始，扣掉玻璃 20、紫晶 3、药剂 1（**不扣夜焰花**）。HUD 灵气 −100、不谐 +20。
5. 缺祭品时右键：★ 提示"背包里要有祭品：玻璃 20, 紫晶 3, 火·律药剂 1。"
6. ★ 再做一次，一侧多画 2-3 个不对称粉笔印：会出基座闪红（10 秒内右键它，扣 20 魔力，"法阵稳住了"）、冒不谐小怪、跳火红圈。事件特效都在怪和敌弹后面。
7. 3 档失衡：失败，返还一半祭品，阵核保留，不谐 +150。
8. 左右镜像各放 1 个烛台：预览不稳定 −1。白天做：得到残印（灰色光柱）。
9. ★ 祈雨：地表没下雨，阵心左右各 1 个雨盆、4 个粉笔印，背包瓶装水 5、幌菊 2。20 秒后开始下雨。马上再做：提示"天象还没平息"。
10. ★ 仪式进行到一半存档退出重进：祭品掉在阵心旁，阵核还在。
11. ★ 新开关：服务器设置"不谐"关掉，再开秘仪：HUD 不谐不上升，不刷不谐小怪。"不谐地"的选项不再影响这件事。
12. 调试器"当前格不谐 +400"：HUD 不谐变大，附近开始刷不谐小怪；开秘仪不稳定 +1。
13. 打完任意 Boss：聊天栏"Boss 倒下的地方，灵气汇聚成了一个新节点"。

### 7.4 A2 字形书

1. 新角色合成字形书（木材 8、落星 2、火把 3）：★ 聊天栏"你学会了最初的字形：投射、点燃、推开"。
2. 悬停书：3 行槽位（"▶ 槽 1：投射·点燃"），耗蓝行、书芯行、操作说明，全中文。
3. 点按左键：飞弹带拖尾，打怪着火，命中处闪小法阵。
4. ★ 按住左键：脚下法阵 1→2→3 圈，飘字"蓄力 2 段""蓄力 3 段"，走路变慢；松开 3 发扇形。蓄力时挨打：★ "蓄力被打断！"。
5. 右键：换槽"槽 2：投射·推开"。"解锁全部"后背包里右键书：换链。
6. ★ 触碰·点燃（贴脸也中、细弧线不填色）；自身·冰冻（脚下大法阵、怪变慢、水面结冰）；落雷·点燃（地面预警后劈雷，雷和法阵在怪后面）；挖掘链（铜矿连挖，铜镐挖不动陨石）。
7. ★ 书芯：调试器"给一颗火·律晶体"，鼠标拿起右键书："书芯已放入：火·律"；投射·点燃更省蓝。**书的"本体区"倍率和晶体提示行的"本体 +x%"要对得上**（3 阶品质 80 = +7.2%，加已研究字形数 ×1%，最多 ×1.25）。没研究书芯时提示"你还没研究书芯"。
8. ★ 服务器设置"每玩家弹幕上限"调到 3，连点落雷：出现"你放出的法术太多了"。（M1-8 改：原来写"放到 60 个"，正常玩法到不了 60，而且这项设置当时没人读。）调回 60 后不再出现。"每次施法弹幕上限"调到 1：3 段投射只出 1 发，伤害和原来 3 发里的一发一样。
9. ★ 存档重进：3 个槽、当前槽、书芯都在。双人：对方看得到蓄力法阵、飞弹、雷；冰桥和挖掉的方块两边一致。

### 7.5 A1 × C 跨组

1. ★ 召唤克眼前扫可疑眼球：图录"秘仪"页"克苏鲁之眼：律 ?"。
2. ★ 对克眼放镜光帷幕：图录"秘仪"页出现"尝试记录：克苏鲁之眼：秘仪：镜光帷幕 - 生效"（或"有微弱共鸣"），并有"镜光眩目 生效（×1）"。
3. 克眼二阶段冲锋变慢、冲锋间多停一下（M1-2 的修复还在）。

## 8. 新物品清单（给美术）

全是占位图，尺寸和帧布局要保持（方块图每帧 16×16，间隔 2 px）。

| 组 | 文件 | 尺寸 | 是什么 | 备注 |
|---|---|---|---|---|
| A1 | `Content/Research/ArcaneCodex.png` | 28×30 | 奥术图录（物品） | |
| A1 | `Content/Research/HexCell.png` | 40×46 | 研究桌面板的六角格 | UI 用，白色，代码着色 |
| A2 | `Content/Glyphs/GlyphBook.png` | 28×30 | 字形书（物品） | |
| A2 | `Content/Glyphs/GlyphBoltProj.png` | 16×16 | 字形飞弹弹体 | 代码按魔素着色、发光 |
| A2 | `Content/Glyphs/GlyphChill.png` | 32×32 | 字形霜冻（Buff 图标） | |
| B | `Content/Alchemy/MossbellSeeds.png` | 20×20 | 苔铃种子 | |
| B | `Content/Alchemy/Mossbell.png` | 24×26 | 苔铃（草药） | |
| B | `Content/Alchemy/MossbellTile.png` | 54×18 | 苔铃地块，3 阶 | 3 帧横排 |
| B | `Content/Alchemy/RainlilySeeds.png` | 20×20 | 雨百合种子 | |
| B | `Content/Alchemy/Rainlily.png` | 24×26 | 雨百合（草药） | |
| B | `Content/Alchemy/RainlilyTile.png` | 54×18 | 雨百合地块，3 阶 | 3 帧横排 |
| B | `Content/Alchemy/ClayCrucibleItem.png` | 28×24 | 陶锅（物品） | |
| B | `Content/Alchemy/ClayCrucibleTile.png` | 36×36 | 陶锅（2×2 方块） | 泡泡是代码画的 |
| B | `Content/Alchemy/FireOrderDraught.png` | 20×26 | 火·律药剂 | 掉地上发微光 |
| B | `Content/Alchemy/MossTonic.png` | 20×26 | 苔铃滋补剂 | |
| B | `Content/Alchemy/RainDraught.png` | 20×26 | 雨露药剂 | |
| C | `Content/Ritual/ChalkItem.png` | 20×20 | 粉笔（物品） | |
| C | `Content/Ritual/ChalkTile.png` | 54×18 | 粉笔印，3 个样式 | 3 帧横排 |
| C | `Content/Ritual/RiteCandleItem.png` | 16×20 | 稳定烛台（物品） | |
| C | `Content/Ritual/RiteCandleTile.png` | 18×18 | 稳定烛台（1×1 方块） | |
| C | `Content/Ritual/RainBasinItem.png` | 16×30 | 雨盆基座（物品） | |
| C | `Content/Ritual/RainBasinTile.png` | 18×36 | 雨盆基座（1×2 方块） | 和镜面基座同规格 |
| C | `Content/Ritual/RiteFlareProj.png` | 16×16 | 失衡"跳火"敌弹 | |
| C | `Content/World/DiscordWisp.png` | 24×24 | 不谐小怪（NPC） | |

M1-3 重画过的 16 张和 icon 没被任何分支改动，`tools/gen_placeholders.py` 也不会再覆盖它们。

---

没做或没查：没进游戏、没联机测，所有玩法只有编译保证；A2 的世界印记池、`SpellLook`、乘区统一截断、`SpellFactor` 接入没做（第 4 节）。风险：书芯本体加成改用 B 的公式后，字形书伤害和 A2 原估算略有不同（3 阶品质 80 同魔素：A2 +8%，现在 +7.2%）。
