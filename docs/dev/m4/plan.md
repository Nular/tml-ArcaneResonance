# M4 执行计划：到月亮领主

> 条目 it_7c3d1768。只写文档，不改代码，不建分支，不编译。
> 基线：main `a7d2aba`（M3 完成，T7 修复与合并手测清单已提交）。
> 依据：`docs/design/chosen-design.md`（第 3.1 节第 111 行、4.5、4.7、4.9、5.1–5.4、8.1、11.1 的 M4 行）；`docs/design/m3-systems.md`（所有标 M4、H4、H5 的地方）；`docs/design/m3-glyph-combo.md`；`docs/design/copy-style.md`；**`docs/design/m4-systems.md`（本计划同时写的设计补全，21 条缺口）**；`docs/dev/m3/round3-plan.md`、`round3-plan-review.md`、`t6-review.md`、`t7-fix.md`；`docs/dev/worktree-rules.md`；`Content/`、`Common/`、`tools/` 现有代码。
> 用户要求：一路做完 M3、M4、M5，中途不停，最后统一手测。所以本计划**没有用户手测环节**；拿不准的事按 `m4-systems.md` 第 13 节和本文第 5.2 节的推荐默认推进，不问用户。
> 标注：**【估算】**＝时长、张数、数值是估计；**【未核实】**＝原版机制、id、变量名凭记忆，动手前反编译 tML 1.4.4.9 的 `tModLoader.dll` 确认。本文写的原版标识符一律是"待核"的候选名，不是结论。
> 术语：代码里的"乱"＝chosen-design 的"混"。轮次用 **T0–T7**（照 M3 第三轮），分支前缀 `m4/`。H4＝教徒后，H5＝月后（m3-systems 5.1）。

目录：0 一页结论 ｜ 1 缺口表 ｜ 2 分组 ｜ 3 秘仪批次、参数与核实清单 ｜ 4 美术清单与图录 ｜ 5 风险与先定的问题 ｜ 6 预算表 ｜ 7 总工时

---

## 0. 一页结论

| 项 | 结论 |
|---|---|
| 已有的 M4 部分 | 金阶重装订已登记（`RebindRiteTiers.cs`，门槛 `BindingStage.cs:22`）；开孔·叁已登记（`OpenSocketRite.cs:108`）；第 2 印位的数据已有（`SpellBalance.SealSlots` 第 7 档＝2）；8 档书的贴图都有（`GlyphBookTier7/8.png`）；以太 id 17 和第 4 层配方预留（`AspectTree.cs:39`）；石巨人残片已有（`BossShards.cs:75`）；号段 214–254、`RiteKind` 90–95/97–127、`GlyphId` 49–62 都空着 |
| 剩下的大块 | 13 个秘仪一个都没做；洞见、幻觉、低语、禁忌字形、终极字形、吞池、星核晶、以太、贤者之釜、节点移植与创造、天穹仪式、饰品、H4/H5 阶段档全部没做；精粹阶没登记；金阶没有研究笔记和图录页 |
| 设计缺口 | **21 条**，全部在 `docs/design/m4-systems.md` 补了默认设计（D1–D21）。最要紧的一条：**现有 2 槽晶体凑不出月总的 虚·律·乱**（m4-systems 4.1），所以星核晶要给 `CrystalData` 加第 3 个槽 |
| 轮次 | T0 底座（集成者，main）→ T1 竖切（M4 的门：星核晶 → 四柱共振·星尘 → 天穹封印，1 人）→ T2 横向 6 组，两波（4＋2）→ T3 集成 → T4 秘仪第 1 批（2 人）→ T5 秘仪第 2 批（3 人）→ T6 只读评审 → T7 修复、打包、推送 |
| 先补的工具 | 阶段表拆 H4/H5；`CrystalData` v3；共用上限累加器（饰品进来之前必须有，t6-review 第 3.9 节）；学者传闻登记口（t5-b 的 shortcut）；"会选哪条配方"调试器动作（t6-review 3.5 建议）；`EventMask` 加月亮事件；`codex_check.py` 读 `TextPrefix`（t6-review 3.6） |
| 预计【估算】 | 墙钟约 **46 小时**，worker 时间约 **83 小时**（不含美术会话，第 7 节） |
| 最大风险 | 月总、四柱、光之女皇、猪龙鱼公爵的克制都要碰原版弹幕或世界计数，没有一个已反编译核过（第 3.3 节逐项列）。月总射线和四柱护盾各有后备方案（m4-systems 10.1、10.3） |

---

## 1. 缺口表

状态：**已做**＝代码里有且能走通；**部分**＝有一部分；**没做**＝代码里没有。"归哪"写第 2 节的轮次或组。

### 1.1 chosen-design 11.1 的 M4 行

| # | 内容 | 状态 | 证据 | 还缺什么 | 设计 | 归哪 |
|---|---|---|---|---|---|---|
| A1 | 洞见与本地幻觉 | 没做 | 全仓库没有 Insight/洞见 | 洞见数值、HUD 图标、幻觉绘制、低语、5 张禁忌研究笔记、清明剂接入 | m4-systems 第 1 节（D1–D3） | T0 接口桩；T2-A |
| A2 | 禁忌字形 | 没做 | `Glyph.cs` 用到 48（`Pact`），49–62 空 | 6 个禁忌字形（id 54–59）、`GlyphDef.Forbidden` 标志、洞见代价 | m4-systems 第 2 节（D4） | T0 id 预留；T2-B |
| A3 | 终极字形 | 没做 | 同上；m3-glyph-combo 2.3 预留 49–52 | 4 个终极印、冷却、触发、铸终仪式 C8 | m4-systems 第 3 节（D6） | T2-B（字形）；T2-F（铸终仪式） |
| B1 | 星核晶 | 没做 | `CrystalData.cs` 只有 `AspectA/B`；`Signatures.Match` 最多计 3 个基础魔素 | `AspectC`、星核仪式 C7、提示与外观 | m4-systems 第 4 节（D7） | T0 数据；**T1** 仪式 |
| B2 | 贤者之釜 | 没做 | 坩埚只有陶锅、黄铜、秘银（`Content/Alchemy/`） | 物品、方块、TE、5 魔素位、点金、两种新药 | m4-systems 第 6 节（D10） | T2-C |
| C1 | 节点移植 | 没做 | `AuraNodeSystem.cs` 只有 `AddNode`（`:275`），没有移除或移动 | 移脉钳、节点晶球、服务器请求 | m4-systems 7.1（D11） | T2-D |
| C2 | 创造节点 | 没做 | 同上 | 立枢仪式（RiteKind 90） | m4-systems 7.2（D12） | T2-D |
| C3 | 天穹仪式 | 没做 | `Content/Ritual/Weather/` 只有 M2 天象 | 唤陨、星雨、终月（RiteKind 91–93）、天穹盘基座 | m4-systems 第 8 节（D13） | T2-D |
| R1 | 13 个秘仪 | 没做 | `RiteKind` 没有号位；`Signatures` 没有这些目标 | 见 1.3 | chosen-design 5.3/5.4 ＋ m4-systems 第 10 节 | T1、T4、T5 |
| G1 | 门：天穹封印 | 没做 | — | 四枚共振余烬＋星核晶＋太空层大阵 | m4-systems 10.3 | **T1** |

### 1.2 m3-systems 的 M4 预留（H4、H5）

| # | 内容 | 状态 | 证据 | 还缺什么 | 归哪 |
|---|---|---|---|---|---|
| S1 | 装订 7 金阶 | 部分 | `RiteKind.Rebind7=72` 已登记，门槛 `downedAncientCultist && downedTowerSolar`（`BindingStage.cs:22`，变量名【未核实】）；`M3cResearchIds.cs:16` 写明金阶没有笔记；`CodexData.Rites.cs:73` 金阶页为 null | 研究笔记「金阶之礼」、阵型页、学者传闻；核实 `downedTowerSolar` | T2-F |
| S2 | 装订 8 精粹阶 | 没做 | `RiteRecipes.cs:52-53` 注释：精粹故意没登记，等以太 id；`BindingStage.cs:23` 门槛恒 false | `RiteKind.Rebind8`（T0 号位 95）、配方（以太晶阵核、七金属各一、夜明锭）、门槛 `downedMoonlord`、笔记、图录 | T0 号位；T2-F |
| S3 | 第 2 印位 | 部分 | `SpellBalance.SealSlots={0,0,0,1,1,1,2,2}`；`GlyphAssemblyUI` 按 `SealSlotsFor` 画格；`GlyphBook` 存 `MaxSealSlots` 个 | 没在第 7 档实测过（M3 打不到金阶）；回响＋契约同装的身体区合计要核（m3-systems 5.3.2） | T2-B 验证 |
| S4 | 终极字形 ×4 | 没做 | 见 A3 | 见 A3 | T2-B、T2-F |
| S5 | 禁忌字形（H4 起，H5 补全） | 没做 | 见 A2 | 见 A2 | T2-B |
| S6 | 吞池 | 没做 | — | 印位字形 id 53、`PoolDraw` 消息、进 35% 耗魔上限 | T2-B（字形）；T0 号段 |
| S7 | 开孔·叁（第 3 孔） | 部分 | `OpenSocketRite.cs:20,103`：已登记，门槛 `downedAncientCultist`，阵核腐晶，太空层；m3-systems 4.7 发现方式写"M4" | 图录"第三道门"页（由 `inlay` 页 `See` 引出）、学者传闻、谜语文本；核实太空层判定 | T2-E |
| S8 | 第 3 孔的以太效果 U11 | 没做 | m3-systems 4.4 U 表"以太（M4 预留，效果待定）" | U11（m4-systems 5.3） | T2-E |
| S9 | "潮"的效果 | — | 合成树里没有"潮" | 删去（m4-systems 5.4） | 不做 |
| S10 | 以太（id 17）与第 4 层 | 没做 | `AspectTree.cs:9-10,39,55-56`；`ResearchPanel.cs:320`：`Aspects.png` 只有 17 帧 | 登记、层 4 解禁读 `downedMoonlord`、图标第 18 帧、以太晶（C1 放开光＋灵）、扫描夜明锭 | T0 登记；T2-F 以太晶 |
| S11 | 星核仪式 C7 | 没做 | m3-systems 5.6.7 C7"搭配规则 M4 再定" | m4-systems 4.3 | T1 |
| S12 | 阶段档 H4 / H5 | 部分 | `ArcaneZones.cs:31-35`：教徒后与月后合一档，上限 1.50，区上限照 H3，shortcut 注释写明；`PotionCap` 是常量 0.08 | 拆成两档：H4 装备区 20%、药剂区 10%；H5 阶段上限 1.55、池旁回魔 8 | T0 |
| S13 | H4 药剂 +10% | 没做 | `Content/Potions2/` 最高是 H2 秘药 +8% | 天穹药剂（m4-systems 9.2） | T2-C |
| S14 | 本 mod 饰品 ≤ +4% | 没做 | m3-systems 5.3.2"本轮不做，预留"；t6-review 3.9 t2-f 行："M4 饰品进来之前必须做共用累加器" | 共用上限累加器（T0）；3 件饰品（m4-systems 9.1） | T0 累加器；T2-E 饰品 |
| S15 | 节点创造与移植（H4 能量链列） | 没做 | 见 C1、C2 | 见 C1、C2 | T2-D |
| S16 | 第 4 层解禁、收集完成（H5） | 没做 | 见 S10 | 图录合成树页的以太节点（`CodexSynthesisTreeView.cs:41` 已画了位置） | T2-F |
| S17 | 池间灵脉补给（H5，"M4 评估"） | — | m3-systems 5.5 | 推荐不做（m4-systems 13 #9） | 不做（M5 可选） |
| S18 | 满灵气世界（H5 能量链列） | 已做 | 灵桩、调律塔网、净化都在（M2、M3） | — | — |

### 1.3 13 个秘仪（chosen-design 5.1、5.2、5.3、5.4、5.5）

现状：**13 个全部没做**。`RiteKind` 没有号位；`Signatures` 里没有石巨人、猪龙鱼公爵、光之女皇、拜月教徒、月总、哀木、冰雪女王、火星人、天界柱；`SigilSystem.EventMask()`（`SigilSystem.cs:151-163`）认南瓜月、霜月、入侵，**不认月亮事件**；没有唤引形的专用基座。

| # | 目标 | 秘印 / 镇印 | 签名（默认） | 形（基座） | 克制手段 | RiteKind | 批次 |
|---|---|---|---|---|---|---|---|
| 1 | 月亮领主 | 天穹封印 | 虚·律·乱（固定） | 封锁（锁链桩） | 路 A 生成时改射线转速一次 / 路 B 第一束伤害减半（m4-systems 10.3） | 108 | **T1** |
| 2 | 天界柱·星尘 | 四柱共振·星尘 | 律·虚（固定） | 唤引（唤引铃座，新） | 改护盾计数（第 6 种手段，m4-systems 10.1） | 115 | **T1** |
| 3 | 天界柱·日耀 / 星旋 / 星云 | 四柱共振 ×3 | 火·律 / 风·律 / 乱·虚 | 唤引 | 同上 | 112–114 | T5-b（登记三行） |
| 4 | 石巨人 | 古砖密令 | 土·火·律 | 封锁（锁链桩） | 拦弹幕：头部激光与火球按概率丢弃约 44%（K3） | 104 | T4-a |
| 5 | 猪龙鱼公爵 | 静风咒 | 水·风 | 领域（重岩基座） | 拦召唤或拦弹幕（看鲨鱼龙卷是 NPC 还是弹幕） | 105 | T4-a |
| 6 | 光之女皇 | 暮帘 | 律·火·风 | 领域（重岩基座） | 拦弹幕（减速 ×0.8，白天狂暴时无效，K3） | 106 | T4-b |
| 7 | 拜月教徒 | 真名点唱 | 虚·律 | 唤引（唤引铃座） | 显形（`CounterKit.Reveal`），两轮分身 | 107 | T4-b |
| 8 | 南瓜月 | 湿木咒（秘印） | 水·生 | 爆发（三角基座） | 拦弹幕：哀木火焰丢弃约 29%、余下伤害 ×0.7（K3＋K4） | 109 | T5-a |
| 9 | 霜月 | 炉心（镇印） | 火·土 | 领域（重岩基座） | 拦弹幕（冰雪女王冰弹 ×0.75）＋范围内免冻结 | 110 | T5-a |
| 10 | 火星暴乱 | 磁乱结界（镇印） | 乱·律 | 封锁（锁链桩） | 标记增伤（军官 +10%）＋减速（飞碟 ×0.8） | 111 | T5-a |
| 11–14 | 通用封锁、镜像、锚定、唤引 | 基础版 ×4 | 无签名 | 各自的形 | 只有通用效果 | 116–119 | T5-b（封锁）、T5-c（其余 3 个） |

数量核对：月总 1＋四柱 1 套＋石巨人、公爵、女皇、教徒 4＋事件 3＋通用 4＝13 ✓（四柱按 chosen-design 5.5 算 1 套）。

签名一律登记在**母体**上：石巨人本体、月总核心、火星飞碟或军官（事件代表）、南瓜月登记在哀木、霜月登记在冰雪女王、天界柱登记在各柱 NPC。部件用 K1，事件怪用 K4。

---

## 2. 分组

### 2.1 通用规则（每个 worker 的任务说明里都写上）

照 `round3-plan.md` 2.1，改了前缀和路径：

- **worktree**：`git worktree add ..\ArcaneResonance-wt\m4-<代号>\ArcaneResonance m4/<分支>`。末级目录必须叫 `ArcaneResonance`（`docs/dev/worktree-rules.md`）；目录名带 `m4-` 前缀，避免和 M3 残留的 `t1`、`t2a` 等撞名。收尾跑 `powershell -ExecutionPolicy Bypass -File tools\check_mods_folder.ps1`。合并后 `git worktree remove`，分支保留。
- **编译**：一律走 `powershell -ExecutionPolicy Bypass -File tools\build_locked.ps1`（同一时刻只有一个组编译），只看 `error CS`/`warning CS` 为 0。真正给用户的包只由集成者在 main 打。
- **只改本组的文件**。共用文件只许集成者改；本组需要的写进报告"需集成"。
- **登记式**（全部由 M3 T0 建好，M4 照用）：`RiteRecipes.Register`、`Signatures.Register`、`CounterKit.*`、`CounterLinks.Register`、`WardSystem.RegisterKind`、`SigilSystem.RegisterEventCast`、`ArcanaNet.RegisterEvent/RegisterRequest`、`ResearchData.RegisterNote/RegisterUnlock/AddNpcPoints/AddBossClue/AddItemClue`、`ArcaneDebugger.RegisterAction`；M4 T0 新加 `ScholarRumors.Register`、`InsightApi`、`LimitAccumulator`。都在本组目录的 `ModSystem.OnModLoad` 里登记。
- **文本**：每组自己的 `Localization/zh-Hans|en-US_Mods.ArcaneResonance.M4<字母>.hjson` 和 `…Codex.M4<字母>.hjson`（秘仪用 `M4Arcana<名>`）；只改自己的文件；代码照 `F1Text` 的写法读；图录页用 `CodexEntry.TextPrefix(...)`。中文照 `docs/design/copy-style.md`（学者口吻，引子两句每句 ≤ 16 字，`Brief` ≤ 24 字，第 14 节自检），原版物品用原版中文名（t7-fix M4 的教训：光明之魂、世纪之花、血肉之墙）。
- **悬停行**：新方块的 `MouseOver`、`MouseOverFar` 里调 `HoverLine.Remember()`（`Common/HoverLine.cs`）。
- **按刻推进**：计时、生成粒子、冷却、幻觉的出现与淡出只在游戏刻里推进；`Draw`/`PreDraw` 只读状态。界面计时用 `FrameClock.UiTick`，画面转动用 `FrameClock.RealDelta`，鼠标在本 mod 面板上用 `FrameClock.HoldMouse`（`Common/FrameClock.cs`，`docs/dev/m3/r4-frametime.md`）。不用绘制帧计数。
- **图录**：每样新东西有页；页写在本组的 `Content/Codex/CodexData.M4<字母>.cs`（T0 建空文件）；报告"新页清单"多一列"由哪页 `See` 引出"（三态可见性），引出页是旧页的写进"需集成"。
- **联机**：报告里每个新系统写一句"谁算数、谁同步"（m4-systems 第 12 节是期望答案）。
- **原版机制**：第一步按第 3.3 节的清单反编译核实，结论写进报告第一节。对不上就写实际做法，并照 m4-systems 的后备方案改。
- **特效**：炫，多粒子、几何法阵、贴图；大法阵画在 NPC 后面；粒子数走 `FxQuality.Particles`，亮度走 `FxSafety.Intensity`；不挡怪和敌弹；跟人走的特效用 `FxParticle.Follow`。
- **编码**：新 `.cs`/`.md`/`.hjson` 用 UTF-8 无 BOM、CRLF、0 裸 LF；改已有文件保持它原来的 BOM 状态；写文件用 `UTF8Encoding($false)`；PowerShell 变量名不要只差大小写，函数别叫 `Rd`；含中文的 `.ps1` 带 BOM。
- **提交**：在本分支提交，前缀 `M4-<代号>：`，简短中文；只 `git add` 自己的路径；不推送；不进游戏。报告写 `docs/dev/m4/t<轮>-<代号>.md`，单列 `shortcut` 清单。
- 超出预计时长 50% 就报 `question`，写清做到哪、还剩什么。

### 2.2 T0 底座（集成者，main；阻塞后面所有轮）

开工条件：main 工作区干净。预计【估算】6 小时。

| # | 内容 | 文件 | T0 之后归 |
|---|---|---|---|
| 0-1 | **阶段表拆 H4/H5**（m4-systems 11.1）：`Stage()` 加索引 7（`downedMoonlord`），索引 6 只剩教徒后；`stageCaps` 加 1.55；`gearCaps` 第 6、7 档 0.20；新 `potionCaps`（P0–H3 0.08，H4–H5 0.10），`PotionCap` 常量改成 `PotionCapNow()`，调用点一起改；`poolRegens` 第 7 档 8；删掉 `ArcaneZones.cs:31` 的 shortcut 注释；`ArcaneLimits.MaxDamageReduction` 不变 | `Common/Players/ArcaneZones.cs`、`ArcaneLimits.cs` | 集成者 |
| 0-2 | **`RiteKind` 一次预留**：90 立枢；91 唤陨、92 星雨、93 终月；94 星核（C7）；95 精粹阶（Rebind8）；98–101 铸终·日耀/星旋/星云/星尘（C8）；104 古砖密令、105 静风咒、106 暮帘、107 真名点唱、108 天穹封印、109 湿木咒、110 炉心（霜月）、111 磁乱结界、112–115 四柱共振·日耀/星旋/星云/星尘、116–119 通用封锁/镜像/锚定/唤引；120–127 留给 M5。`RitePartKind` 追加 `SummonBell`（唤引铃座）、`SkyDial`（天穹盘） | `Content/Ritual/RiteRecipes.cs`、`RiteDiagram.cs`（只加枚举值） | 冻结 |
| 0-3 | **网络号段**（`ArcaneNet.LaterFirst` 214 起）：214–215 洞见与禁忌（T2-A）；216–217 终极字形与吞池 `PoolDraw`（T2-B）；218–219 贤者之釜（T2-C）；220–222 节点移植、立枢、天穹仪式（T2-D）；223 饰品（T2-E，预留）；224 星核与铸终（T2-F）；**13 个秘仪全走 M3 的 `ArcanaMsg.Event/Request`（212–213）加子类型，不另占号**；225–254 留给 M5。`ArcaneNet` 加常量和注释 | `Common/Net/ArcaneNet.cs` | 冻结 |
| 0-4 | **`CrystalData` v3**（m4-systems 4.2）：`AspectC`、`IsStarCore`、6 字节网络、存档键 `c`（只在有值时写）、`Equals`；`Signatures.Match` 对星核晶直接取三槽；`Inlayable` 拒收星核晶；提示行显示三魔素。T0 报告列出所有 `new CrystalData(` 调用点，确认默认参数让旧调用不变 | `Common/Data/CrystalData.cs`、`Content/Ritual/Signatures.cs`、`Content/Inlay/InlayGlobalItem.cs` 一处 | `CrystalData.cs`、`Signatures.cs` 冻结 |
| 0-5 | **以太登记**（m4-systems 5.1）：`AspectRegistry.EnsureBase` 登记 id 17；`AspectTree.IsLayerOpen(4)` 读 `downedMoonlord`；`Aspects.png` 加第 18 帧（脚本出占位，美术后换）；`AspectTree.cs`、`ResearchPanel.cs:320` 的注释更新 | `Common/Aspects/AspectRegistry.cs`、`AspectTree.cs`、`Content/UI/Aspects.png`、`Content/Research/ResearchPanel.cs` 注释 | 冻结 |
| 0-6 | **字形 id 预留**：`GlyphId` 追加 49 `Sunfall`（焚日）、50 `Starshatter`（碎星）、51 `NebulaFall`（星云坠）、52 `Starfall`（星陨）、53 `PoolDrain`（吞池）、54 `Rewind`（逆时）、55 `VoidStep`（虚步）、56 `Blindcrowd`（群盲）、57 `SoulEat`（噬灵）、58 `Eclipse`（星蚀）、59 `NameSeal`（名之缄）；`GlyphDef` 加 `bool Forbidden`、`bool Ultimate`（默认 false）；**只加枚举和字段，不加定义行** | `Common/Casting/Glyph.cs` | T2-B |
| 0-7 | **洞见接口桩** `Common/Players/InsightApi.cs`：`int Get(Player)`、`void Add(Player, float amount, InsightSource src)`、`int Tier(Player)`（0 静、1 闻、2 见、3 溢）、`event Action<Player,int> TierChanged`；函数体先返回 0 | 新文件 | 函数体归 T2-A |
| 0-8 | **共用上限累加器**（t6-review 3.9 t2-f 行，必须在饰品之前）：`Common/Players/LimitAccumulator.cs`（`ModPlayer`）：`AddDamageReduction`、`AddMoveSpeed`、`AddLifeRegen`、`AddManaCut`，`PostUpdateEquips` 末尾按 `ArcaneLimits` 各夹一次后写回原版字段；把镶嵌 G3/G4/G5/R5 四处"各夹各的"改成往累加器里加 | 新文件；`Content/Inlay/` 下 G3/G4/G5/R5 的调用点 | 累加器冻结；`Content/Inlay/**` 之后归 T2-E |
| 0-9 | **学者传闻登记口**（t5-b shortcut"学者传闻无登记口"）：`ScholarRumors.Register(string key, Func<bool> when, int weight = 1)`；把 M3 已写死的传闻挪成登记（行为不变） | `Content/Npcs/ScholarNPC.cs`、新 `Content/Npcs/ScholarRumors.cs` | 冻结；各组在自己目录登记 |
| 0-10 | **事件识别**：`SigilSystem.EventMask()` 加月亮事件位（`NPC.LunarApocalypseIsUp`【未核实】），四柱共振走事件秘印路径 | `Content/Ritual/SigilSystem.cs` | 冻结 |
| 0-11 | **调试器**：T0 登记 M4 通用模式：设世界进度（教徒、四柱各一、月总）、召唤 M4 Boss（石巨人、公爵、女皇、教徒、月总）、开始事件（南瓜月、霜月、火星、月亮事件）、"设洞见为 N"、"在脚下种一颗指定魔素的晶体"支持星核晶三魔素；**新动作"报告会选哪条配方"**（站在阵心，聊天栏打出 `PickRecipe` 每一步的候选与结果，t6-review 3.5 建议，比手抄桩可靠） | `Content/Debug/ArcaneDebugger.cs`、`M3DebugActions.cs` | 冻结；各组的"全套"在自己目录登记 |
| 0-12 | **图录**：建空的 `CodexData.M4A.cs`…`CodexData.M4F.cs`，13 个秘仪各一个空的 `CodexData.M4Arcana.<名>.cs`，都接进 `CodexData.Register`；`tools/codex_check.py` 改成读 `TextPrefix` 指向的组文件（t6-review 3.6），对 M3 全部页跑一遍不报错 | `Content/Codex/CodexData.cs`＋新文件；`tools/codex_check.py` | 各 `M4x` 文件归对应组 |
| 0-13 | **研究前缀**：`A.M4i.`（洞见与禁忌）、`A.M4u.`（终极与吞池）、`A.M4b.`（金阶、精粹阶笔记）、`B.M4p.`（贤者之釜）、`B.M4x.`（星核、以太晶）、`B.M4e.`（饰品）、`C.M4n.`（节点）、`C.M4s.`（天穹仪式）、`C.M4r.`（秘仪） | `Common/Research/ResearchIds.cs` | 冻结 |
| 0-14 | **"符文片"显示名改"铭片"**（m4-systems 13 #10）：只改 zh hjson 的显示文本（物品名、图录、研究标题），内部名、物品类名、研究 id 不动；列出改了哪些键 | `Localization/zh-Hans_*.hjson`（M3F、Codex.M3E、Codex.M3F 等） | — |
| 0-15 | **选配方矩阵**：`tools/rite_matrix/Program.cs` 加 M4 桩配方（第 3.2 节参数表），跑一遍；同形配方：封锁形（M2 3 条、M3 2 条＋本轮 天穹封印、古砖密令、磁乱结界、通用封锁 4 条）、领域形（M1–M3 9 条＋公爵、女皇、霜月 3 条）、唤引形（教徒、四柱 4、通用唤引，共 6 条，全新）、镜像形（＋通用镜像）、爆发形（＋湿木咒）、锚定形（镇渊钉＋立枢＋通用锚定） | `tools/rite_matrix/**` | T4/T5 每个 worker 把自己的配方加进去再跑 |
| 0-16 | 提交 `M4-T0：底座（阶段档、号段、晶体 v3、以太、累加器、登记口）`；打包；`check_mods_folder.ps1`；写 `docs/dev/m4/t0-base.md`（号段表、`RiteKind` 表、`GlyphId` 表、前缀表、接口签名、矩阵结果） | — | — |

T0 验收：
1. 编译 0 错误 0 警告。
2. P0–H3 的 `StageCap`、各区上限、池旁回魔与旧代码逐档相同；H4、H5 按 m4-systems 11.1；报告列表。
3. 旧存档的晶体（没有 `c` 键）读出来 `AspectC=None`，`Equals`、堆叠、网络往返不变；调试器种一颗 虚·律·乱 星核晶，`Signatures.Match` 对月总签名返回 3。
4. 镶嵌 G3/G4/G5/R5 改走累加器后数值不变（报告给一组前后对照）。
5. M3 的 10 个秘仪与 M2 的 9 个在新 `EventMask` 下行为不变；学者传闻挪成登记后，M3 的传闻条数与条件不变。
6. 选配方矩阵 0 ✗；"报告会选哪条配方"动作在重山印、镜光帷幕、通用领域三处的输出和矩阵一致。
7. `codex_check.py` 对 main 不报 M3 页"不属于任何页"。

### 2.3 T1 竖切：M4 的门（1 个 worker，按顺序）

分支 `m4/t1-slice`，worktree `..\ArcaneResonance-wt\m4-t1\ArcaneResonance`。从 T0 之后的 main 开。预计【估算】6 小时。
目标：从"刚打完拜月教徒的角色"到"月总的射线变慢（或伤害减半）"的最短链路全部能走，链上第一次出现的机制都在这里验证：星核晶、唤引形、改护盾计数、共振余烬、月总多部件。其余三根柱只登记、不做（T5-b）。

| 步 | 内容 | 只许改 | 依赖 |
|---|---|---|---|
| 1 | 第一步：按第 3.3 节反编译核实月总（核心、部件、幻影死亡射线的生成与转速）、天界柱（NPC、护盾计数变量、同步消息）、太空层判定、新月的 `moonPhase` 值 | — | — |
| 2 | 星核仪式 C7（m4-systems 4.3）：七曜台、阵核 A＋工件 B、并集正好 3 个、阵预览标红"星数不合"、研究笔记「三星同照」 | 新 `Content/Ritual/Craft/StarCore/**` | T0 0-2、0-4 |
| 3 | 唤引铃座（`RitePartKind.SummonBell`）：物品、方块、悬停行 | 新 `Content/Ritual/Arcana/Shared/SummonBell.cs`——竖切例外，T1 之后冻结 | T0 0-2 |
| 4 | 四柱共振·星尘：签名 律·虚 登记在星尘柱；唤引形每侧 ≥ 2 座铃座；祭品星尘碎片 ×10、恐惧/力量/视域之魂各 ×1；任何时间、任何地点；30 秒；通用效果"对应魔素的大爆发"；克制＝服务器改护盾计数一次（m4-systems 10.1）；**用完留下共振余烬·星尘**；配方族写成"一行登记一根柱"的形状，T5-b 只加三行 | 新 `Content/Ritual/Arcana/PillarResonance/**` | T0 0-10 |
| 5 | 天穹封印（m4-systems 10.3）：`CoreOk` 要星核晶且 `Match=3`；祭品四种碎片各 ×10、共振余烬四种、天穹药剂（T2-C 做之前用光明之魂 ×10 占位，T3 换）；新月夜；太空层；封锁形双环、左右对称；120 秒；通用效果；克制路 A 或路 B（按第 1 步的结论选，报告写依据）；K1 把月总的头、手连到核心 | 新 `Content/Ritual/Arcana/SkySeal/**` | T0 0-4 |
| 6 | 图录：`arcana.skyseal`（由 `arcana.overview` 和四柱页 `See` 引出，四柱共振全用过后才从"待解锁"变"已解锁"）、`arcana.pillar`（由 `arcana.overview` 引出）、`craft.starcore`（由 `craft.fuse` 引出）；文案写进本组 hjson | `Content/Codex/CodexData.M4Arcana.SkySeal.cs`、`…PillarResonance.cs`、本组 hjson | T0 0-12 |
| 7 | 调试器"天穹全套"：四种共振余烬、星核晶（虚·律·乱）、铃座、锁链桩、祭品、设新月夜；学者传闻两句（击破第一根柱后、四柱全破后） | 本组目录 | T0 0-9、0-11 |
| 8 | 报告 `docs/dev/m4/t1-slice.md`：反编译依据；路 A/B 的选择；护盾计数改动后联机客户端看到的护盾值是否一致 | — | — |

T1 之后：`Content/Ritual/Craft/StarCore/**`、`Content/Ritual/Arcana/SkySeal/**`、`Content/Ritual/Arcana/Shared/**` 冻结（只有集成者修 bug）；`Content/Ritual/Arcana/PillarResonance/**` 归 T5-b。

T1 验收：
1. 编译 0 错误 0 警告；集成者 `--no-ff` 合进 main。
2. 用调试器 10 分钟内走完：设教徒已击败 → 星核仪式做出 虚·律·乱 星核晶 → 开月亮事件 → 布四柱共振·星尘 → 在星尘柱旁放秘印，护盾计数少 25%，背包出现余烬 → 调试器补另外三枚余烬 → 新月夜太空层布天穹封印 → 召唤月总 → 放秘印 → 头顶浮出克制台词，下一束射线变慢（路 A）或伤害减半（路 B）。
3. 用 虚·律 双晶（只对上 2 个）布天穹封印：被拒（`CoreOk`），预览写原因。
4. 星核仪式用 熔晶＋律晶 → 火·土·律；用 虚晶＋虚晶 → 预览"星数不合"。
5. 联机：第二个客户端中途进服，看到的柱护盾值和服务器一致，克制台词可见。
6. 铃座、星核晶的悬停行在 240 Hz、帧跳过关时不闪；法阵特效 60/240 Hz 速度一样。

### 2.4 T2 横向 6 组（两波，每波 ≤ 4 组）

从 T1 合并后的 main 开分支。组间依赖全走 T0 的接口。第一波 4 组互不依赖；第二波要用第一波的产物：T2-F 的铸终产出 T2-B 的终极字形物品，T2-E 的池心坠读吞池、静谧护符读洞见。

| 波 | 组 |
|---|---|
| 第一波 | T2-A 洞见、T2-B 字形、T2-C 贤者之釜、T2-D 节点与天穹 |
| 第二波 | T2-E 镶嵌与饰品、T2-F 装订、以太晶与铸终 |

| 组 | 范围 | 只许改 | 依赖 | 预计【估算】 | 验收 |
|---|---|---|---|---|---|
| **T2-A 洞见** | m4-systems 第 1 节全部：`InsightApi` 函数体、`InsightPlayer`（存档 `a.insight` v1）、衰减（游戏小时、睡觉）、HUD 眼形图标与悬停、幻觉 4 种（本机绘制，8 格判读保护，Boss 战默认关）、低语（文案池 20 句、点数与每日上限、签名谜语特例）、5 张禁忌研究笔记（`A.M4i.`）、客户端配置 3 项；扫描月亮事件 6 种的洞见（走扫描登记口） | 新 `Content/Research/Insight/**`；`Common/Players/InsightApi.cs`；`Common/Configs/ArcaneClientConfig.cs`（只加 3 项，本组独占这一轮）；`Content/Codex/CodexData.M4A.cs`；本组 hjson | T0 0-7、0-13 | 6 h | 分支 `m4/t2-a`，前缀 `M4-T2A：`，报告 `t2-a.md`；验收加"幻觉不出现在敌人或敌弹 8 格内（调试器刷一群史莱姆站在中间看）" |
| **T2-B 字形** | 终极 ×4（定义行、冷却、蓄满松手触发、四种形状与特效、6% 走 `ArcanaBossCap`）；吞池（定义行、本地账、`PoolDraw` 消息、服务器校验、进 35% 上限）；禁忌 ×6（定义行、`Forbidden` 标志、洞见代价调 `InsightApi.Add`、溢档反噬、虚步瞬移、群盲减益、噬灵灵光、星蚀柱、名之缄耗命）；第 2 印位在第 7 档实测（回响＋契约同装，身体区合计 ≤ 33%）；符文图加 11 帧 | `Content/Glyphs/**`（含 `UI/**`）；`Common/Casting/**`；`Content/Codex/CodexData.M4B.cs`；本组 hjson | T0 0-3、0-6、0-7 | 7 h | 分支 `m4/t2-b`，前缀 `M4-T2B：`，报告 `t2-b.md`；验收加"终极在第 1 段松手不放、蓄满放；30 秒内第二次蓄满不放"，"吞池联机下池存量下降，玩家自己只扣 80%" |
| **T2-C 贤者之釜** | m4-systems 第 6 节：物品、方块、TE、5 魔素位、连锁、融合（含层 4 光＋灵）、点金（`CauldronTransmute` 请求-确认）；天穹药剂（药剂区 +10%，读 T0 的 `PotionCapNow`）、清明剂（调 `InsightApi.Add` 负值）；研究笔记「大业」 | 新 `Content/Alchemy/PhilosopherCauldron.cs`、`Content/Alchemy/Cauldron/**`；`Content/Potions2/**`；`Content/Codex/CodexData.M4C.cs`；本组 hjson | T0 0-1、0-3、0-7 | 5.5 h | 分支 `m4/t2-c`，前缀 `M4-T2C：`，报告 `t2-c.md`；验收加"点金 10 铅锭 → 9 锡锭，背包满时不吞锭" |
| **T2-D 节点与天穹** | m4-systems 第 7、8 节：移脉钳、节点晶球（掉落保护）、移植请求；节点移除/移动接口（`AuraNodeSystem` 加 `MoveNode`/`RemoveNode`，服务器侧）；立枢仪式（RiteKind 90）；天穹盘基座；唤陨、星雨、终月（RiteKind 91–93）；研究笔记 `C.M4n.`、`C.M4s.` | 新 `Content/World/Nodes/**`、`Content/Ritual/Sky/**`；`Content/World/AuraNodeSystem.cs`；`Content/Codex/CodexData.M4D.cs`；本组 hjson | T0 0-2、0-3 | 6 h | 分支 `m4/t2-d`，前缀 `M4-T2D：`，报告 `t2-d.md`；验收加"移植后灵脉重建、存读档节点位置不变；地狱节点不能移" |
| **T2-E 镶嵌与饰品** | 开孔·叁的发现（图录"第三道门"页、学者传闻、谜语）；核实太空层判定；U11 以太（m4-systems 5.3）；3 件饰品（律环、池心坠、静谧护符），全走 T0 累加器；核对 H4 装备区 18.5% ≤ 20% | `Content/Inlay/**`；`Common/Data/InlayData.cs`；新 `Content/Accessories/**`；`Content/Codex/CodexData.M4E.cs`；本组 hjson | T0 0-8；第一波合并（池心坠读吞池，静谧护符读洞见） | 4.5 h | 分支 `m4/t2-e`，前缀 `M4-T2E：`，报告 `t2-e.md`；验收加"镶嵌坚壁＋药剂＋饰品的减伤合计被 15% 截住" |
| **T2-F 装订、以太晶与铸终** | 金阶研究笔记「金阶之礼」、阵型页、学者传闻、核实 `downedTowerSolar`；精粹阶 Rebind8 配方（RiteKind 95；以太晶阵核、七金属各 ×1、魔化汞液 ×1、夜明锭 ×20；太空层；120 秒；`BindingStage` 第 7 项改读 `downedMoonlord`）、笔记、图录；以太晶（C1 放开光＋灵，月后、太空层）；扫描夜明锭给以太；图录合成树页的以太节点；铸终 C8 ×4（RiteKind 98–101，产出 T2-B 的终极字形物品，按 T0 的 `GlyphId` 找物品） | `Content/Ritual/RebindRiteTiers.cs`、`Common/Casting/BindingStage.cs`（第一波 T2-B 合并后才轮到本组）、`Content/Ritual/Craft/**`（`StarCore/**` 除外）、`Content/Research/M3cResearchIds.cs`、`Content/Codex/CodexSynthesisTreeView.cs`、`Content/Codex/CodexData.M4F.cs`；本组 hjson | T0 0-2、0-5；第一波合并（终极字形物品） | 5 h | 分支 `m4/t2-f`，前缀 `M4-T2F：`，报告 `t2-f.md`；验收加"铅阶书一路重装订到精粹阶（调试器设旗标），链、书芯、印位不变" |

每组都要：本分支自己的调试器"全套"动作能走完报告里的手测路径；新方块悬停行在 240 Hz 不闪。

**文件不重叠核对**（T2 期间）：

| 文件或目录 | 唯一拥有者 |
|---|---|
| `Content/Research/Insight/**`、`Common/Players/InsightApi.cs`、`Common/Configs/ArcaneClientConfig.cs` | T2-A |
| `Content/Glyphs/**`、`Common/Casting/**`（第一波） | T2-B |
| `Content/Alchemy/PhilosopherCauldron.cs`、`Content/Alchemy/Cauldron/**`、`Content/Potions2/**` | T2-C |
| `Content/World/Nodes/**`、`Content/Ritual/Sky/**`、`Content/World/AuraNodeSystem.cs` | T2-D |
| `Content/Inlay/**`、`Common/Data/InlayData.cs`、`Content/Accessories/**` | T2-E |
| `Content/Ritual/RebindRiteTiers.cs`、`Common/Casting/BindingStage.cs`（第二波）、`Content/Ritual/Craft/**`（`StarCore/**` 除外）、`Content/Research/M3cResearchIds.cs`、`Content/Codex/CodexSynthesisTreeView.cs` | T2-F |
| `Content/Codex/CodexData.M4<字母>.cs`、本组 hjson | 对应的组 |
| `Common/Data/CrystalData.cs`、`Content/Ritual/Signatures.cs`、`Common/Players/LimitAccumulator.cs`、`Content/Npcs/ScholarRumors.cs`、`Common/Aspects/**`、`Content/Ritual/Craft/StarCore/**`、`Content/Ritual/Arcana/SkySeal/**`、`Content/Ritual/Arcana/Shared/**` | 冻结 |
| 主 hjson 和 `Codex.hjson`、`Content/Debug/**`、`Content/Research/ResearchData.cs`、`Content/Codex/CodexData.cs` 及 M2/M3 的 `CodexData.*.cs`、`CodexEntry.cs`、`Content/Ritual/Counters/**`、`SigilSystem.cs`、`RiteRecipes.cs`、`RiteDiagram.cs`、`RiteCore.cs`、`RitualNet.cs`、`ArcanaNet.cs`、`Common/Players/ArcaneZones.cs`、`ArcaneLimits.cs`、`Common/Net/**`、`Common/Configs/ArcaneServerConfig.cs` | 集成者 |

`Common/Casting/BindingStage.cs` 两波换手：第一波归 T2-B（不改它，只读），第二波归 T2-F。读接口不算"改"。

### 2.5 T3 集成（集成者，main；分两段）

预计【估算】3.5 小时（第一波后 2，第二波后 1.5）。

| 步 | 内容 |
|---|---|
| 1 | 第一波：T2-C → T2-A → T2-B → T2-D `--no-ff` 合并（T2-C 先进，因为天穹药剂、清明剂别组要读）；第二波：T2-F → T2-E。每合一个用锁脚本编译一次 |
| 2 | 语言文件：每份 hjson 中英键集合比对；打包进游戏加载一次后，tML 若改写了 hjson，单独提交（照 `8bf48a8`） |
| 3 | 落实各组"需集成" |
| 4 | T1 天穹封印的光明之魂占位换成 T2-C 的天穹药剂 |
| 5 | 缺图清单：对照第 4.1 表和代码里的贴图路径，列出还是占位图的文件，交美术会话；美术提交后核对文件名 |
| 6 | 打包，核对 `Mods\ArcaneResonance.tmod` 时间戳；`check_mods_folder.ps1`；移除已合并的 worktree；写 `docs/dev/m4/t3-integrate.md`（含号段占用表） |

验收：编译 0 错误 0 警告；每份语言文件中英键一致；每组的手测路径在合并后的调试器里都有入口；身体、装备、药剂区在 H4/H5 下用调试器"满投入"装备实测一次，不超 m4-systems 11.2 的合计。

### 2.6 T4、T5 秘仪两批（见第 3 节）

每个秘仪一个目录 `Content/Ritual/Arcana/<名>/**`；图录页 `CodexData.M4Arcana.<名>.cs`；文本 `…M4Arcana<名>.hjson`、`…Codex.M4Arcana<名>.hjson`；学者传闻用 `ScholarRumors.Register`；每个 worker 把自己的配方加进选配方矩阵再跑，并用调试器"报告会选哪条配方"在游戏里对一次。批末集成者合并、打包。

### 2.7 T6 只读评审、T7 修复与推送

| 轮 | 内容 | 预计【估算】 |
|---|---|---|
| T6 | 1 个只读 worker：联机（m4-systems 第 12 节逐行对代码）；阶段档与区合计（m4-systems 11.1、11.2）；禁忌字形与终极的单体上限（T＝1.61、6%、10% 账本）；吞池进 35% 上限；累加器（减伤、移速、回血、耗魔）没有"各夹各的"；幻觉判读保护；240 Hz（新方块悬停行、`Draw` 里不推进状态）；选配方矩阵与调试器动作一致；图录孤儿页（新页都有 `See` 引出）；存档版本（晶体 v3、洞见 v1、节点、书）；原版叫法（月亮领主、拜月教邪教徒、天界柱、日耀/星旋/星云/星尘、光之女皇、猪龙鱼公爵、石巨人、哀木、冰雪女王、火星飞碟）；`shortcut` 清单分"现在改/M5"；编码。报告 `docs/dev/m4/t6-review.md`，分"必改"和"建议" | 3 h |
| T7 | 集成者修必改；更新手测清单（并进 `docs/dev/m3/m3-handtest.md` 的同一套，带 ★，先写调试器捷径，留到 M5 结束统一手测）；打包；`git push origin main:dev`（快进） | 3 h |

### 2.8 时间线【估算】

| 轮 | 并行 | 墙钟 | worker 时间 |
|---|---|---|---|
| T0 | 否 | 6 h | 6 h |
| T1 | 否 | 6 h | 6 h |
| T2 第一波 | 4 组 | 7 h | 24.5 h |
| T3 前半 | 否 | 2 h | 2 h |
| T2 第二波 | 2 组 | 5 h | 9.5 h |
| T3 后半 | 否 | 1.5 h | 1.5 h |
| T4 | 2 人 | 6.5 h | 12.5 h |
| T5 | 3 人 | 6 h | 15 h |
| T6 | 否 | 3 h | 3 h |
| T7 | 否 | 3 h | 3 h |
| 合计 | | **约 46 h** | **约 83 h** |

可以压缩的地方：T2 第二波（2 组）和 T4（2 人）互不碰文件，并行时同时在跑的仍是 4 个，墙钟能省约 5 小时；T0 报告的编译内存若显示 4 组吃紧，就不并。美术会话和 T2–T5 并行，不占上表。

---

## 3. 秘仪批次、参数与核实清单

### 3.1 批次

| 批 | worker | 秘仪 | 为什么这样分 | 依赖 |
|---|---|---|---|---|
| T1 竖切 | 1 人 | 天穹封印、四柱共振·星尘 | M4 的门；同时验证星核晶、唤引形、改护盾计数、余烬、月总部件 | T0 |
| T4-a | 1 人 | 石巨人 古砖密令、猪龙鱼公爵 静风咒 | 都是世纪花后 Boss，用 K1（石巨人头）、K3（弹幕）、拦召唤，全是已有手段 | T3 |
| T4-b | 1 人 | 光之女皇 暮帘、拜月教徒 真名点唱 | 女皇要"白天狂暴不生效"的判断；教徒要真名之书和唤引铃座（T1 做好） | T3 |
| T5-a | 1 人 | 南瓜月 湿木咒、霜月 炉心、火星 磁乱结界 | 三个事件，照 M3 伪日轮（事件秘印）、海雾帷（镇印）的写法，K4 范围施加 | T4 合并 |
| T5-b | 1 人 | 四柱共振 日耀/星旋/星云（登记三行）、通用封锁 | 四柱配方族 T1 已做，三行只是数据；通用封锁照 `DomainBasic` | T4 合并 |
| T5-c | 1 人 | 通用镜像、通用锚定、通用唤引 | 三个都照 `DomainBasic` 写，最后注册 | T4 合并；T5-b 通用封锁先合（同一个"排除已有签名阵核"规则） |

每个秘仪交付（照 chosen-design 4.5、4.7，round3-plan 3.1）：签名（登记在母体）、配方、秘印或镇印、通用效果、克制规则；通用效果对 Boss ≤ 6%；克制时长专家 ×0.8、大师 ×0.65；适应、每场每人一枚、全队上限都走 `TryApplyCounter`/`TryApplyArea`；扫描条目、研究暗示、学者传闻；图录页（挂物品和 NPC，P 键能跳）；加进选配方矩阵；反编译依据写进报告。

### 3.2 配方参数表（默认；chosen-design 原文不好落地的按 m4-systems 改）

| 秘仪 | 阵核（CoreOk） | 祭品（默认） | 天时 / 地利 | 时长 | 通用效果 | 克制 | 难点：谁写、怎么验 |
|---|---|---|---|---|---|---|---|
| 天穹封印 | 星核晶，`Match=3` | 四种碎片各 ×10、共振余烬 ×4、天穹药剂 ×1 | 新月夜 / 太空层，封锁双环对称 | 120 秒 | 封印光柱，10 秒敌弹 ×0.85 | 下一束射线转速 ×0.7（路 A）或伤害 ×0.5（路 B），1 束 | T1；验：两条路各在报告写依据 |
| 四柱共振 ×4 | 含该柱魔素，`Match ≥ 2` | 该柱碎片 ×10、三种机械魂各 ×1 | 无 / 无（月亮事件进行中才有柱） | 30 秒 | 该魔素的大爆发 | 护盾计数 −25%（下限 1），每柱每次事件 1 次 | T1 做族，T5-b 三行；验：联机护盾值一致 |
| 古砖密令 | `Match ≥ 2`（熔＋律可满 3） | 丛林蜥蜴砖 ×30、太阳石 ×1、蜥蜴能量电池 ×1 | 白天 / 丛林神庙内（阵心后面是神庙墙【未核实：墙 id】） | 60 秒 | 15 秒本人免疫陷阱伤害，周围非 Boss 机关停（只停本 mod 能判定的飞镖、尖刺球陷阱弹幕） | 头部激光与火球按 44% 丢弃（≈ 间隔 ×1.8），K1 连头部 | T4-a；"神庙钥匙拓印"改成研究门槛"扫描过蜥蜴祭坛" |
| 静风咒 | `Match ≥ 2` | 松露虫（物品）×1、海水药剂 ×1（T2-C 没做就用水桶 ×2）、飞翔之魂 ×5 | 无风（`|Main.windSpeedTarget|` 小于某值【未核实】，可先做止风） / 海洋 | 60 秒 | 20 秒静风领域：敌弹不受风影响 | 鲨鱼龙卷寿命 −50%（是 NPC 就拦召唤 0.5；是弹幕就 K3 丢弃 0.5） | T4-a；"松露虫拓印"改成直接用松露虫物品 |
| 暮帘 | `Match ≥ 2`（光＋风可满 3） | 七彩草蛉 ×1、光明之魂 ×10、月光草 ×3 | 午夜前后（`Main.time` 的夜间中段【未核实】） / 神圣之地 | 60 秒 | 15 秒暮帘：变暗，敌弹 ×0.9 | 女皇彩虹类弹幕速度 ×0.8；**白天狂暴时整条克制不生效**（`when` 判狂暴【未核实】） | T4-b；验：白天召唤，克制台词改成"日光太盛，暮帘无用" |
| 真名点唱 | `Match ≥ 2` | 地牢砖 ×30、恐惧/力量/视域之魂各 ×1；**起阵人真名书教徒页亮满** | 无 / 地牢入口 60 格内 | 60 秒 | 15 秒屏幕内隐身/分身类敌人被标记 | 之后两轮分身阶段真身描金边（显形），60 秒保底 | T4-b；验：真名页没满时预览标红，不能开始 |
| 湿木咒 | `Match ≥ 2` | 南瓜 ×30、乌木或暗影木 ×20、水药剂（瓶装水 ×5 代） | 雨夜 / 地表，三角 | 45 秒 | 湿雨爆发，敌人"湿溶"10 秒（原版湿润减益【未核实】） | K4 范围施加到哀木：火焰弹幕丢 29%、余下伤害 ×0.7，20 秒 | T5-a |
| 炉心（霜月） | `Match ≥ 2` | 狱石 ×20、热汤（原版食物）×1、魂印 ×1 | 任何夜晚 / 基地边（地表），圆 | 60 秒 | 事件开始时点燃，180 秒内半径 60 格保暖回血（≤ 4/秒） | 冰雪女王冰弹在范围内 ×0.75；范围内玩家免冻结 | T5-a；"圣诞礼物拓印"改成研究门槛"扫描过冰雪女王" |
| 磁乱结界 | `Match ≥ 2` | 电线 ×50、陨石锭 ×10（代替原文的"磁石"，原版没有这种材料）、乱·律药剂 | 任何时间 / 地表高处（阵心高于 `Main.worldSurface×0.5`） | 60 秒 | 事件开始时 150 秒结界，机械类敌人 ×0.85 移速 | 军官受伤 +10%；飞碟 ×0.8 移速（"瞄准速度"做不了就用移速代） | T5-a；"探测器拓印"改成研究门槛"扫描过火星探测器" |
| 通用 ×4 | 阶 ≥ 2，排除已登记签名会接受的阵核，最后注册 | m4-systems 10.2 | 无 / 无 | 30 秒 | m4-systems 10.2 | 无 | T5-b、T5-c；验：矩阵里只在没有别的配方时被选中 |

### 3.3 动手前要反编译核实的项（各 worker 第一步，结论写进报告第一节）

所有 id 和变量名都写成候选，**不准凭本表写死**。核的方法：`ilspycmd` 反编译 tML 1.4.4.9 的 `tModLoader.dll`，看 `NPCID`、`ProjectileID`、`NPC.AI_*`、`Projectile.AI_*`、`NetMessage`。

| 秘仪或系统 | 谁 | 要核的事 | 候选（未核实） |
|---|---|---|---|
| 月总 | T1 | 核心与部件的 NPC 类型和关系（`realLife`、`ai[]` 指向）；幻影死亡射线的弹幕类型、谁生成（来源是眼还是核心）、转速是生成参数还是每刻由 AI 算；月总真正的"死亡"判定在哪个部件 | `NPCID.MoonLordCore/MoonLordHead/MoonLordHand/MoonLordFreeEye`；`ProjectileID.PhantasmalDeathray` |
| 天界柱 | T1 | 四柱 NPC 类型；护盾计数的变量名、最大值、谁减它、怎么同步（世界数据还是专用消息）；改它会不会被下一次击杀"重算"回去 | `NPCID.LunarTowerSolar/Vortex/Nebula/Stardust`；`NPC.ShieldStrengthTowerSolar` 等；`NPC.LunarShieldPowerMax` |
| 月亮事件 | T0 | 怎么判断事件进行中 | `NPC.LunarApocalypseIsUp`、`NPC.TowerActiveSolar` 等 |
| 柱已击破 | T2-F、T2-B | 金阶门槛与铸终门槛用的旗标 | `NPC.downedTowerSolar/Vortex/Nebula/Stardust` |
| 太空层、新月 | T1 | 太空层的判定（`ZoneSkyHeight` 的界线）；新月是 `moonPhase` 的哪个值 | `Player.ZoneSkyHeight`；`Main.moonPhase == 4` |
| 石巨人 | T4-a | 本体、头（两种：连着与飞出的）、拳的类型；头部激光、火球的弹幕类型与来源（头还是本体）；神庙墙 id | `NPCID.Golem/GolemHead/GolemHeadFree/GolemFistLeft/GolemFistRight`；`ProjectileID.EyeBeam`、`Fireball`；`WallID.LihzahrdBrickUnsafe` |
| 猪龙鱼公爵 | T4-a | 鲨鱼龙卷是 NPC 还是弹幕、谁生成、寿命字段；"无风"的阈值 | `NPCID.DukeFishron`、`NPCID.Sharkron`；`ProjectileID.Sharknado`、`SharknadoBolt`；`Main.windSpeedTarget` |
| 光之女皇 | T4-b | "彩虹弹幕"包括哪些弹幕类型、哪些靠 `velocity` 移动；白天狂暴怎么判 | `NPCID.HallowBoss`；`ProjectileID.HallowBossRainbowStreak`、`HallowBossLastingRainbow`、`FairyQueenLance`、`FairyQueenSunDance`；`NPC.AI_120_HallowBoss_IsGenuinelyEnraged` |
| 拜月教徒 | T4-b | 本体、分身类型；进入分身阶段的条件与次数怎么数；地牢入口坐标 | `NPCID.CultistBoss`、`CultistBossClone`；`Main.dungeonX/dungeonY` |
| 南瓜月 | T5-a | 哀木的类型与火焰弹幕类型、来源；事件旗标 | `NPCID.MourningWood`；`ProjectileID.FlamingWood`、`GreekFire1–3`；`Main.pumpkinMoon` |
| 霜月 | T5-a | 冰雪女王与冰弹类型；冻结减益 | `NPCID.IceQueen`；`ProjectileID.FrostWave`、`FrostShard`；`BuffID.Frozen`；`Main.snowMoon` |
| 火星暴乱 | T5-a | 军官护盾是什么（NPC 字段还是单独弹幕/NPC）；飞碟本体与炮塔的类型；"瞄准速度"在哪里；事件判定 | `NPCID.MartianOfficer`、`MartianSaucerCore/MartianSaucerTurret/MartianSaucerCannon`；`Main.invasionType == InvasionID.MartianMadness` |
| 唤陨、星雨 | T2-D | 陨石生成函数与服务器同步；落星有没有可调的倍率 | `WorldGen.dropMeteor()`；`Main.starfallBoost`（存在与否） |
| 群盲、虚步 | T2-B | 困惑、混沌状态的减益 id；Boss 对困惑是否天然免疫 | `BuffID.Confused`、`BuffID.ChaosState` |
| U11 以太 | T2-E | 免死钩子 | `ModPlayer.PreKill` |
| 夜明锭 | T2-F | 物品 id | `ItemID.LunarBar` |

### 3.4 工具包缺口（T0 补，或已在 T1 补）

M3 的 K1–K4 已经覆盖大部分。M4 新出现的：

| # | 缺口 | 谁要 | 补法 | 在哪补 |
|---|---|---|---|---|
| K5 | 改世界计数（柱护盾） | 四柱共振 | 一个只在服务器调用的 `PillarShield.Reduce(int towerType, float fraction)`，写计数后按原版方式同步 | T1（放在 `PillarResonance/**`，只有它用，不进工具包） |
| K6 | "两轮分身"计数 | 拜月教徒 | 留在教徒目录 | T4-b |
| K7 | 克制带"白天无效"条件 | 光之女皇 | 已有：`CounterKit.Slow/ProjectileBlock` 都有 `when` 参数（`CounterKit.cs:57,61`）；K3 `ProjectileTweak` 没有 `when`，T4-b 若需要就写进"需集成"，由集成者给 `ProjectileTweak` 加可选 `when`（默认 null，不改旧调用） | T4-b 提，集成者加 |
| K8 | 事件秘印认月亮事件 | 四柱 | `EventMask` 加位 | T0 0-10 |

---

## 4. 美术清单与图录

### 4.1 美术清单【估算】

规则沿用 `docs/art/pixel-guide.md`（原版 2 倍像素、物块 16 px＋2 px 间隔、alpha 只用 0/255、光从左上、描边用材质最暗色）。worker 只出占位图（脚本只写不存在的文件），报告列文件、尺寸、帧布局；美术会话在 main 只提交 png，放 `docs/art/m4/<类>/` 再复制进 `Content/`；先出 1 张小样（星核晶＋贤者之釜），存档后直接铺开（不等审，m4-systems 13 #21）。

| 来源 | 新图 | 张数 |
|---|---|---|
| 秘印物品 | 天穹封印、四柱共振 ×4、古砖密令、静风咒、暮帘、真名点唱、湿木咒、通用 ×4 | 14 |
| 镇印图标 | 炉心（霜月）、磁乱结界 | 2 |
| 共振余烬 | 日耀、星旋、星云、星尘 | 4 |
| 克制减益图标 | 天穹封印、四柱（共用 1）、古砖、静风、暮帘、点唱、湿木、炉心、磁乱 | 9 |
| 秘仪特效贴图 | 天穹光柱、暮帘幕布、古砖密令符文、静风圈、湿雨帘 | 5 |
| 唤引铃座、天穹盘 | 各物品＋方块 | 4 |
| 洞见 | HUD 眼形图标（3 档 1 张表）、幻觉人影 2、流动符文 1、清明剂 1 | 5 |
| 字形 | 符文图加 11 帧（1 张表）、终极特效 4（小日、星屑、星云团、陨星）、禁忌特效 2（虚点、星蚀柱） | 7 |
| 星核晶与以太 | 星核晶物品 1（代码三色着色）、以太魔素图标（`Aspects.png` 第 18 帧）1、以太晶配色帧 1 | 3 |
| 贤者之釜 | 物品、方块（含动画帧）、天穹药剂 | 3 |
| 节点 | 移脉钳、节点晶球 | 2 |
| 饰品 | 律环、池心坠、静谧护符 | 3 |
| 铸终、精粹阶 | 无新图（终极字形物品就是符文帧；精粹阶书已有 `GlyphBookTier8.png`） | 0 |
| 图录 | 四柱合页底图 1（只有纸和边框，圆圈与连线代码画，同 M3 合成树页的规矩） | 1 |
| 预览 | 天穹封印、四柱共振、终极 ×4 的特效预览 GIF（chosen-design 6.5"大效果先做预览"）各 1 | 6 |
| 合计 | | **约 68 张**（chosen-design 11.2 估 M4 约 70 张） |

### 4.2 图录新页清单（三态可见性）

三态规则（M3 已实现，`CodexPlayer.IsVisible`，见 `docs/dev/m3/t6-review.md` 第 3.6 节）：隐藏＝不进索引、不能搜；待解锁＝被已解锁页的 `See` 提到，或是同类的"下一步"，打开显示怎么解锁；已解锁＝正常。下表"由哪页引出"就是放 `See` 的那一页；引出页是 M2/M3 旧页的，写进各组"需集成"。

| 新页 id | 分类 | 由哪页 `See` 引出 | 解锁条件 | 组 |
|---|---|---|---|---|
| `research.insight` 洞见 | 研究 | `research.overview`、`glyphs.seal` | 禁·一完成 | T2-A |
| `research.whisper` 低语与幻觉 | 研究 | `research.insight` | 洞见首次 ≥ 30 | T2-A |
| `research.forbidden` 禁忌研究 | 研究 | `research.insight` | 教徒已击败 | T2-A |
| `alchemy.clarity` 清明剂 | 炼成 | `research.whisper`、`alchemy.cauldron` | 禁·一完成 | T2-C |
| `glyphs.forbidden` 禁忌字形 | 字形 | `research.forbidden` | 禁·一完成 | T2-B |
| `glyphs.ultimate` 终极字形 | 字形 | `glyphs.seal`、`arcana.pillar` | 击破任一柱 | T2-B |
| `glyphs.pooldrain` 吞池 | 字形 | `glyphs.seal`、`mana.pool` | 教徒已击败 | T2-B |
| `glyphs.seal2` 第二印位 | 字形 | `glyphs.seal` | 装订到金阶 | T2-B |
| `alchemy.cauldron` 贤者之釜 | 炼成 | `alchemy.mithril` | 笔记「大业」 | T2-C |
| `alchemy.transmute` 点金 | 炼成 | `alchemy.cauldron`、`rebind.order`（七曜之序） | 有贤者之釜 | T2-C |
| `potions.celestial` 天穹药剂 | 药剂 | `alchemy.cauldron`、`arcana.skyseal` | 有贤者之釜 | T2-C |
| `world.nodemove` 节点移植 | 灵脉 | `world.nodes` | 教徒已击败 | T2-D |
| `world.nodecreate` 立枢 | 灵脉 | `world.nodemove` | 月总已击败 | T2-D |
| `rites.sky` 天穹仪式（3 条合一页） | 仪式 | `rites.weather` | 教徒已击败 | T2-D |
| `inlay.gate3` 第三道门 | 镶嵌 | `inlay.gate2` | 教徒已击败 | T2-E |
| `inlay.aether` 以太之镶 | 镶嵌 | `inlay.gate3`、`aspects.aether` | 月总已击败 | T2-E |
| `gear.accessories` 器饰（3 件合一页） | 装备 | `inlay.overview` | 世纪之花已击败 | T2-E |
| `rebind.gold` 金阶 | 重装订 | `rebind.order` | 教徒已击败且日耀柱已击破 | T2-F |
| `rebind.quint` 精粹阶 | 重装订 | `rebind.gold` | 月总已击败 | T2-F |
| `aspects.aether` 以太 | 魔素 | `aspects.tree`（合成树页） | 层 4 解禁 | T2-F |
| `craft.aethercrystal` 以太晶 | 制作 | `craft.fuse`、`aspects.aether` | 层 4 解禁 | T2-F |
| `craft.ultimate` 铸终 | 制作 | `glyphs.ultimate` | 击破任一柱 | T2-F |
| `craft.starcore` 星核 | 制作 | `craft.fuse` | 教徒已击败 | T1 |
| `arcana.pillar` 四柱共振 | 秘仪 | `arcana.overview` | 首次扫描任一柱 | T1（T5-b 补三柱的行） |
| `arcana.skyseal` 天穹封印 | 秘仪 | `arcana.overview`、`arcana.pillar` | 四种余烬都得到过 | T1 |
| `arcana.golem` 古砖密令 | 秘仪 | `arcana.overview`、`arcana.plantera` | 扫描蜥蜴祭坛 | T4-a |
| `arcana.duke` 静风咒 | 秘仪 | `arcana.overview`、`rites.weather` | 做过一次止风 | T4-a |
| `arcana.empress` 暮帘 | 秘仪 | `arcana.overview` | 扫描七彩草蛉 | T4-b |
| `arcana.cultist` 真名点唱 | 秘仪 | `arcana.overview`、`research.truename` | 真名书教徒页亮满 | T4-b |
| `arcana.pumpkin` 湿木咒 | 秘仪 | `arcana.overview` | 扫描哀木 | T5-a |
| `arcana.frost` 炉心 | 秘仪 | `arcana.hearth`（独眼巨鹿 炉心篝火页，chosen-design"更冷的夜里，篝火要变成炉心"） | 炉心篝火用过一次 | T5-a |
| `arcana.martian` 磁乱结界 | 秘仪 | `arcana.overview` | 扫描火星探测器 | T5-a |
| `arcana.basics` 五形之余（4 个通用合一页） | 秘仪 | `arcana.burst`、`arcana.domain` | 笔记「五形之余」 | T5-b |
| 合计 | | | | **33 页** |

页 id 是建议名，动手时以 `CodexIndex` 里已有的同类命名为准（例如 `arcana.hearth`、`rebind.order` 的真实 id 要查 `CodexData.Rites.cs`、`CodexData.Craft.cs`），报告写实际用的 id。

每页照 `CodexEntry` 字段：`Lore`、`What`、`How`、`Obtain`、`Brief`、`Hint`；挂 `.Item<T>()`、`.Npc(id)`、`.Tile<T>()`，P 键能跳；新魔素、新物品、新秘仪名进 `CodexIndex` 别名表，正文里能点；和进度有关的行（冷却、余烬收集、节点移植次数）用 `.Live()`。

---

## 5. 风险与先定的问题

### 5.1 风险

| # | 风险 | 影响 | 对策 |
|---|---|---|---|
| 1 | **原版机制没核**：月总射线、柱护盾计数、女皇弹幕、公爵龙卷、教徒分身、火星军官护盾都凭记忆 | 克制无声失效，或要改原版 AI 才做得到 | 第 3.3 节清单由各 worker 第一步做；月总和柱各有后备方案（m4-systems 10.1、10.3）；报告写"单人、联机各看到一次生效" |
| 2 | 改柱护盾计数是 4.9 五种手段之外的第 6 种 | 和"不改原版状态"的约定冲突；联机不同步 | 只在服务器、只在释放那一刻改一次，下限 1；T1 验收第 5 条专测联机；写进 chosen-design 4.9 的同步清单（T7） |
| 3 | `CrystalData` v3 改了冻结的数据结构 | 晶体堆叠、网络、存档全受影响 | T0 只加字段、默认 None；验收第 3 条逐项测往返；用户已同意开发期重建角色，只保证读旧档不崩 |
| 4 | 终极字形和禁忌字形碰编排上限 T、Boss 10% 账本、6% 账本三套上限 | 叠出秒杀 | 禁忌全进 M（受 T）；终极走 6%，不进 M；回响、逆时重放算原发的账（m3-glyph-combo 6.1 必改 3）；T6 单列核对 |
| 5 | 吞池的客户端先扣 | 网络差时多占约 1 秒池魔 | 接受（m4-systems 14）；服务器夹到池存量，不会负 |
| 6 | 幻觉被当成 bug 或挡视线 | 体验差、看错敌人 | 8 格判读保护、Boss 战默认关、配置 0–100%；图录 `research.whisper` 页写清"只有你看得见" |
| 7 | 饰品进来后"各夹各的"绕过上限 | 减伤、移速超 15%/20% | T0 0-8 先做累加器，镶嵌四处同时迁移；T6 核 |
| 8 | 同形配方继续变多（封锁 9 条、领域 12 条、唤引 6 条） | 布阵做出别的秘仪 | T0 矩阵＋调试器"报告会选哪条配方"；每批都跑；预览界面"将要构建：X" |
| 9 | 节点移植和立枢改了世界节点表 | 灵脉、晶体倾向、调律塔连线全跟着变 | 都走 `Version++` 和现有重建；地狱节点不能移；验收存读档 |
| 10 | 月总秘仪的门链很长（星核 → 四柱 ×4 → 余烬 → 新月 → 太空层） | 准备时间超 chosen-design 4.7 的"月前 45–60 分钟" | 共振余烬残印也给（不卡死）；四柱共振没有天时地利；手测清单里记一次真实耗时（★） |
| 11 | 范围大：chosen-design 估 M4 16 周 | 超时 | 严格按轮；竖切先过；超时报 question，不扩范围；`shortcut` 清单交 T6 判 |
| 12 | 240 Hz、帧跳过关 | 新方块悬停闪、特效和幻觉变快 | 2.1 两条规则；T1、T2 验收各一条；T6 核 |
| 13 | 所有 worktree 打包到同一个 tmod | 编译互撞、半成品盖掉包 | `build_locked.ps1`；每波 ≤ 4 组；T3 核时间戳 |
| 14 | 原版中文叫法写错（M3 已出过 3 次） | 图录说错 | 2.1 文本规则点名；T6 逐个核（2.7 列了名单） |

### 5.2 要先定的问题（全部按推荐默认推进，不问用户）

设计层面的 21 条见 `docs/design/m4-systems.md` 第 13 节。这里只列执行层面的：

| # | 问题 | 推荐默认 | 理由 |
|---|---|---|---|
| 1 | M4 的竖切选哪条 | **天穹封印（月总）＋四柱共振·星尘** | 是 M4 的门（chosen-design 11.1），链上的新机制最多，先暴露风险 |
| 2 | 四柱共振是 1 条还是 4 条配方 | **4 条（RiteKind 112–115），一个配方族** | `PickRecipe` 按祭品（碎片种类）分得开；T5-b 只加三行 |
| 3 | 唤引铃座谁做 | **T1 做，之后冻结** | 教徒、四柱、通用唤引三批都要 |
| 4 | 各种"拓印"（神庙钥匙、松露虫、圣诞礼物、火星探测器） | **不做物品**：改研究门槛"扫描过某物"，松露虫直接用原版物品 | 同 M3 round3-plan 5.2 #4 |
| 5 | 精粹阶门槛 | **`downedMoonlord`**，`BindingStage` 第 7 项由 T2-F 改 | m3-systems 5.7.4 |
| 6 | T2 第二波和 T4 要不要并行 | **默认不并**；T0 报告的编译内存允许时可并（同时 4 个） | 先稳 |
| 7 | M3 留到 M5 的 shortcut 要不要在 M4 顺手做 | **只做 M4 会碰到的 3 条**：累加器（t2-f）、学者传闻登记口（t5-b）、`codex_check.py` 读组文件；其余照 t7-fix 第 3 节留 M5 | 不扩范围 |
| 8 | `ArcanaBossCap` 不计 K1 部件（t6-review S13） | **M4 照旧接受**：月总、石巨人的 6% 按母体算，部件不另开账；M5 统一处理 | t7-fix 已判 |
| 9 | 天穹封印"月亮事件期间或之后的新月夜" | **只要新月夜＋教徒已击败**，不要求事件正在进行 | 事件期间月总马上就来，没时间布 120 秒的阵 |
| 10 | 月总以外的 Boss 秘印能不能用星核晶 | **能**，`Match=3` 时克制时长 +30%（chosen-design 4.5） | 石巨人、女皇正好是三魔素签名 |

---

## 6. 预算表

完整的阶段档、区合计、新来源表在 `docs/design/m4-systems.md` 第 11 节。摘要：

| 阶段 | 阶段上限 | 身体区 | 装备区 | 药剂区 | 池旁回魔 | 减伤 | 满投入终值（×1.08） | 变化 |
|---|---|---|---|---|---|---|---|---|
| H3（M3 末，现状） | 1.45 | 33% | 16% | 8% | 6 | 12% | 1.57 | — |
| **H4** 教徒后 | 1.50 | 33% | **20%** | **10%** | 6 | 15% | 1.62 | 区放宽，装下第 3 孔、律环、天穹药剂 |
| **H5** 月后 | **1.55** | 33% | 20% | 10% | **8** | 15% | 1.67 | 阶段上限 +0.05 |

| 新来源 | 区 | 份额 |
|---|---|---|
| 第 3 孔数值＋A 类 | 装备 | +2% ＋ ≤ 3% |
| 律环 | 装备 | +4% |
| 天穹药剂 | 药剂 | +10%（取最高） |
| 终极字形 | 独立 | 平均 +10%，Boss 每次 ≤ 6% |
| 禁忌字形 ×6 | 编排 M | 0（被 T＝1.61 截） |
| 吞池 | 耗魔减免 | 20%，进 35% 总上限 |
| 13 个秘印、镇印 | 不计入 | Boss ≤ 6% |
| 洞见 | 不计入 | 0 |

阶段上限只升不降，P0–H3 不变。m3-systems 5.4 的强度对照表一格不改。

---

## 7. 总工时

| 项 | 墙钟【估算】 | worker 时间【估算】 |
|---|---|---|
| T0 底座 | 6 h | 6 h |
| T1 竖切 | 6 h | 6 h |
| T2 两波 6 组＋T3 两段 | 15.5 h | 37.5 h |
| T4、T5 秘仪 5 人 | 12.5 h | 27.5 h |
| T6、T7 | 6 h | 6 h |
| **合计** | **约 46 h** | **约 83 h** |
| 美术会话（约 68 张，和 T2–T5 并行） | 不占墙钟 | 约 7 h |

对照 chosen-design 11.1 的"M4 16 周"（按每周 15–20 小时人工算约 240–320 小时）：AI worker 加并行后，墙钟约为它的六分之一【估算】；手测、平衡调数都留在 M5。

---

没做或没查：没反编译、没编译、没进游戏；第 3.3 节的原版标识符全是候选；图录页 id 是建议名，要对照 `CodexIndex` 实际命名；工时按 M3 第三轮的实际耗时类推。
