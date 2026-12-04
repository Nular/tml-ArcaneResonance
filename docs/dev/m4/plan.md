# M4 执行计划：到月亮领主

> 条目 it_7c3d1768（初版 `822456f`），it_b5c7f38b（按 `docs/dev/m4/plan-review.md` 修订：必改 M1–M11 全部落实，建议 S1–S14 收 13 条、部分收 1 条；逐条见第 8 节）。只写文档，不改代码，不建分支，不编译。
> 修订标记：正文里 `[评审 Mx]`、`[评审 Sx]` 标出改动来源。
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
| 先补的工具 | 阶段表拆 H4/H5（5 个数组都加档）；`CrystalData` v3（含全部只读 A/B 的点）；共用上限累加器（含字形法阵和耗魔减免，饰品进来之前必须有）；四柱不占全队克制计数；学者传闻登记口；首次扫描与笔记完成回调；`CodexIndex.RegisterAlias`；通用秘印共用的 `GenericCoreOk`；"会选哪条配方"调试器动作；`EventMask` 加月亮事件；`codex_check.py` 读 `TextPrefix` [评审 M1、M2、M3、M4、M5、M9] |
| 预计【估算】 | 墙钟约 **55 小时**，worker 时间约 **91.5 小时**（不含美术会话约 17 小时，第 7 节）[评审 S12、S13] |
| 最大风险 | 月总、四柱、光之女皇、猪龙鱼公爵、火星的克制都要碰原版弹幕或世界计数。评审已用 T5-b 留下的反编译核了 9 项（柱护盾、月总射线、女皇狂暴、公爵龙卷、石巨人弹幕、哀木、冰雪女王、火星军官护盾、月相），据此改了四柱、公爵、火星的做法（第 3.3 节标"已核"）；还没核的是教徒分身计数、石巨人头与拳各射什么、神庙墙 id、能否重打教徒等，列为动手前先核 |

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
| S1 | 装订 7 金阶 | 部分 | `RiteKind.Rebind7=72` 已登记，门槛 `downedAncientCultist && downedTowerSolar`（`BindingStage.cs:22`，变量名【未核实】）；`M3cResearchIds.cs:16` 写明金阶没有笔记；`CodexData.Rites.cs:83` 金阶 `(7, "Light", null)`，`:71-75` 的注释写着"金阶是 M4，没有笔记"[评审 S14] | 研究笔记「金阶之礼」、阵型页、学者传闻；核实 `downedTowerSolar` | T2-F |
| S2 | 装订 8 精粹阶 | 没做 | `RiteRecipes.cs:52-53` 注释：精粹故意没登记，等以太 id；`BindingStage.cs:23` 门槛恒 false | `RiteKind.Rebind8`（T0 号位 95）、配方（以太晶阵核、七金属各一、夜明锭）、门槛 `downedMoonlord`、笔记、图录 | T0 号位；T2-F |
| S3 | 第 2 印位 | 部分 | `SpellBalance.SealSlots={0,0,0,1,1,1,2,2}`；`GlyphAssemblyUI` 按 `SealSlotsFor` 画格；`GlyphBook` 存 `MaxSealSlots` 个 | 没在第 7 档实测过（M3 打不到金阶）；回响＋契约同装的身体区合计要核（m3-systems 5.3.2） | T2-B 验证 |
| S4 | 终极字形 ×4 | 没做 | 见 A3 | 见 A3 | T2-B、T2-F |
| S5 | 禁忌字形（H4 起，H5 补全） | 没做 | 见 A2 | 见 A2 | T2-B |
| S6 | 吞池 | 没做 | — | 印位字形 id 53（`PoolSwallow`）、`PoolPay` 消息、进 35% 耗魔上限 | T2-B（字形）；T0 号段 |
| S7 | 开孔·叁（第 3 孔） | 部分 | `OpenSocketRite.cs:20,103`：已登记，门槛 `downedAncientCultist`，阵核腐晶，太空层；m3-systems 4.7 发现方式写"M4" | 图录"第三道门"页（由 `inlay` 页 `See` 引出）、学者传闻、谜语文本；核实太空层判定 | T2-E |
| S8 | 第 3 孔的以太效果 U11 | 没做 | m3-systems 4.4 U 表"以太（M4 预留，效果待定）" | U11（m4-systems 5.3） | T2-E |
| S9 | "潮"的效果 | — | 合成树里没有"潮" | 删去（m4-systems 5.4） | 不做 |
| S10 | 以太（id 17）与第 4 层 | 没做 | `AspectTree.cs:9-10,39,55-56`；`ResearchPanel.cs:321`（`GemFrames = 17`）：`Aspects.png` 只有 17 帧 [评审 S14] | 登记、层 4 解禁读 `downedMoonlord`、图标第 18 帧、以太晶（C1 放开光＋灵）、扫描夜明锭 | T0 登记；T2-F 以太晶 |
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
- **登记式**（全部由 M3 T0 建好，M4 照用）：`RiteRecipes.Register`、`Signatures.Register`、`CounterKit.*`、`CounterLinks.Register`、`WardSystem.RegisterKind`、`SigilSystem.RegisterEventCast`、`ArcanaNet.RegisterEvent/RegisterRequest`、`ResearchData.RegisterNote/RegisterUnlock/AddNpcPoints/AddBossClue/AddItemClue`、`ArcaneDebugger.RegisterAction`；M4 T0 新加 `ScholarRumors.Register`、`InsightApi`、`LimitAccumulator`、`ResearchData.OnFirstScan/OnNoteComplete`、`CodexIndex.RegisterAlias`、`GenericCoreOk` [评审 M5、M9]。都在本组目录的 `ModSystem.OnModLoad` 里登记。
- **文本**：每组自己的 `Localization/zh-Hans|en-US_Mods.ArcaneResonance.M4<字母>.hjson` 和 `…Codex.M4<字母>.hjson`（秘仪用 `M4Arcana<名>`）；只改自己的文件；代码照 `F1Text` 的写法读；图录页用 `CodexEntry.TextPrefix(...)`。中文照 `docs/design/copy-style.md`（学者口吻，引子两句每句 ≤ 16 字，`Brief` ≤ 24 字，第 14 节自检），原版物品用原版中文名（t7-fix M4 的教训：光明之魂、世纪之花、血肉之墙）。
- **悬停行**：新方块的 `MouseOver`、`MouseOverFar` 里调 `HoverLine.Remember()`（`Common/HoverLine.cs`）。
- **按刻推进**：计时、生成粒子、冷却、幻觉的出现与淡出只在游戏刻里推进；`Draw`/`PreDraw` 只读状态。界面计时用 `FrameClock.UiTick`，画面转动用 `FrameClock.RealDelta`，鼠标在本 mod 面板上用 `FrameClock.HoldMouse`（`Common/FrameClock.cs`，`docs/dev/m3/r4-frametime.md`）。不用绘制帧计数。
- **图录**：每样新东西有页；页写在本组的 `Content/Codex/CodexData.M4<字母>.cs`（T0 建空文件）；报告"新页清单"多一列"由哪页 `See` 引出"（三态可见性），引出页是旧页的写进"需集成"。新魔素、物品、秘仪名的图录别名用 T0 加的 `CodexIndex.RegisterAlias(id, zh[])` 在本组的 `CodexData.M4x.cs` 里登记，不改 `CodexIndex.cs` [评审 M9]。
- **联机**：报告里每个新系统写一句"谁算数、谁同步"（m4-systems 第 12 节是期望答案）。
- **原版机制**：第一步按第 3.3 节的清单反编译核实，结论写进报告第一节。对不上就写实际做法，并照 m4-systems 的后备方案改。
- **特效**：炫，多粒子、几何法阵、贴图；大法阵画在 NPC 后面；粒子数走 `FxQuality.Particles`，亮度走 `FxSafety.Intensity`；不挡怪和敌弹；跟人走的特效用 `FxParticle.Follow`。
- **编码**：新 `.cs`/`.md`/`.hjson` 用 UTF-8 无 BOM、CRLF、0 裸 LF；改已有文件保持它原来的 BOM 状态；写文件用 `UTF8Encoding($false)`；PowerShell 变量名不要只差大小写，函数别叫 `Rd`；含中文的 `.ps1` 带 BOM。
- **提交**：在本分支提交，前缀 `M4-<代号>：`，简短中文；只 `git add` 自己的路径；不推送；不进游戏。报告写 `docs/dev/m4/t<轮>-<代号>.md`，单列 `shortcut` 清单。
- 超出预计时长 50% 就报 `question`，写清做到哪、还剩什么。

### 2.2 T0 底座（集成者，main；阻塞后面所有轮）

开工条件：main 工作区干净。预计【估算】8.5 小时（初版 6 小时；`CrystalData` 读点清单、累加器多两处、3 个新登记口，评审 S13）。

| # | 内容 | 文件 | T0 之后归 |
|---|---|---|---|
| 0-1 | **阶段表拆 H4/H5**（m4-systems 11.1）：`Stage()` 加索引 7（`downedMoonlord`），索引 6 只剩教徒后。**5 个按阶段的数组全部列齐、各 8 项** [评审 M2]：`stageCaps` 追加 1.55；`bodyCaps` 追加 0.33（漏了它，月后每次伤害结算 `BodyCapNow()` 会越界）；`gearCaps` 第 6、7 档 0.20；`poolRegens` 追加 8；新 `potionCaps`（P0–H3 0.08，H4–H5 0.10），`PotionCap` 常量改成 `PotionCapNow()`，调用点一起改。其余读 `Stage()` 的地方都是 `>=` 比较（`OreRegrowth.cs:38-48`、`InlayEffects.cs:80`、`CraftRites.cs:196`），不用改；删掉 `ArcaneZones.cs:31` 的 shortcut 注释；`ArcaneLimits.MaxDamageReduction` 不变 | `Common/Players/ArcaneZones.cs`、`ArcaneLimits.cs` | 集成者 |
| 0-2 | **`RiteKind` 一次预留**：90 立枢；91 唤陨、92 星雨、93 终月；94 星核（C7）；95 精粹阶（Rebind8）；98–101 铸终·日耀/星旋/星云/星尘（C8）；104 古砖密令、105 静风咒、106 暮帘、107 真名点唱、108 天穹封印、109 湿木咒、110 炉心（霜月）、111 磁乱结界、112–115 四柱共振·日耀/星旋/星云/星尘、116–119 通用封锁/镜像/锚定/唤引；120–127 留给 M5。`RitePartKind` 追加 `SummonBell`（唤引铃座）、`SkyDial`（天穹盘） | `Content/Ritual/RiteRecipes.cs`、`RiteDiagram.cs`（只加枚举值） | 冻结 |
| 0-3 | **网络号段**（`ArcaneNet.LaterFirst` 214 起）：214–215 洞见与禁忌（T2-A）；216–217 终极字形与吞池 `PoolPay`（T2-B；不叫 `PoolDraw`，那是汲池特性的名字 [评审 S9]）；218–219 贤者之釜（T2-C）；220–222 节点移植、立枢、天穹仪式（T2-D）；223 饰品（T2-E，预留）；224 星核与铸终（T2-F）；**13 个秘仪全走 M3 的 `ArcanaMsg.Event/Request`（212–213）加子类型，不另占号**；225–254 留给 M5。`ArcaneNet` 加常量和注释 | `Common/Net/ArcaneNet.cs` | 冻结 |
| 0-4 | **`CrystalData` v3**（m4-systems 4.2）：`AspectC`、`IsStarCore`、6 字节网络、存档键 `c`（只在有值时写）、`Equals`；`WithTier`、`WithTrait` 带上 C；`Signatures.Match` 对星核晶直接取三槽；`Inlayable` 拒收星核晶；提示行显示三魔素。**所有只读 A/B 的点逐个定处理** [评审 M3]：`CrystalData.cs` 的 `Has`、`CountMatches`、`HasPart`、`Satisfies`（三槽都查）、`Color`、`AspectText`（三色、三名）；`CrystalCraft.IsPlain3`（星核晶返回 false，于是融晶 C1、地利融晶、淬晶 C3、铸符都不收它，`CrystalCraft.cs:22,47-80,87-99`、`CraftRites.cs:198` 不用再改）；`TuningTowers.cs:64`（塔的晶体槽拒收星核晶）；`InlayEffects.cs:206`（镶嵌已拒收，不会走到）；`SleepCloudRite.cs:117`、`TrueSightRite.cs:86`、`VeinChainRite.cs:28`、`DomainRite.cs:169` 的 `CoreOk`（星核晶照 `Has` 三槽判，行为对两槽晶体不变）；`tools/rite_matrix/Program.cs:33`（桩加 C）。T0 报告逐点写"星核晶怎么处理"，再列所有 `new CrystalData(` 调用点，确认默认参数让旧调用不变 | `Common/Data/CrystalData.cs`、`Content/Ritual/Signatures.cs`、`Content/Ritual/Craft/CrystalCraft.cs`、`Common/Aura/TuningTowers.cs` 一处、`Content/Inlay/InlayGlobalItem.cs` 一处、`tools/rite_matrix/Program.cs` | `CrystalData.cs`、`Signatures.cs` 冻结；`CrystalCraft.cs` 之后归 T2-F（不许去掉 `IsPlain3` 对星核晶的拒收） |
| 0-5 | **以太登记**（m4-systems 5.1）：`AspectRegistry.EnsureBase` 登记 id 17；`AspectTree.IsLayerOpen(4)` 读 `downedMoonlord`；`Aspects.png` 加第 18 帧（脚本出占位，美术后换）；`AspectTree.cs`、`ResearchPanel.cs:320-321` 的注释与 `GemFrames` 更新 | `Common/Aspects/AspectRegistry.cs`、`AspectTree.cs`、`Content/UI/Aspects.png`、`Content/Research/ResearchPanel.cs` 注释 | 冻结 |
| 0-6 | **字形 id 预留**：`GlyphId` 追加 49 `Sunfall`（焚日）、50 `Starshatter`（碎星）、51 `NebulaFall`（星云坠）、52 `Starfall`（星陨）、53 `PoolSwallow`（吞池）、54 `Rewind`（逆时）、55 `VoidStep`（虚步）、56 `Blindcrowd`（群盲）、57 `SoulEat`（噬灵）、58 `Eclipse`（星蚀）、59 `NameSeal`（名之缄）；`GlyphDef` 加 `bool Forbidden`、`bool Ultimate`（默认 false）；**只加枚举和字段，不加定义行** | `Common/Casting/Glyph.cs` | T2-B |
| 0-7 | **洞见接口桩** `Common/Players/InsightApi.cs`：`int Get(Player)`、`void Add(Player, float amount, InsightSource src)`、`int Tier(Player)`（0 静、1 闻、2 见、3 溢）、`event Action<Player,int> TierChanged`；函数体先返回 0 | 新文件 | 函数体归 T2-A |
| 0-8 | **共用上限累加器**（t6-review 3.9 t2-f 行，必须在饰品之前）：`Common/Players/LimitAccumulator.cs`（`ModPlayer`）：`AddDamageReduction`、`AddMoveSpeed`、`AddLifeRegen`：`PostUpdateEquips` 末尾按 `ArcaneLimits` 各夹一次后写回原版字段（`endurance`、`moveSpeed`、`lifeRegen`）。**耗魔减免不是玩家字段，是施法时算的**，所以累加器只给 `AddManaCut` 和只读属性 `ManaCutNow`（按 m4-systems 2.4 相乘合成后夹 35%），`SpellCaster.cs:107` 读它，不写回任何字段；书芯（`BookCore.ManaCut`，`BookCore.cs:55-63`）、深池（`DeepPool.cs:84`）、以后的吞池、池心坠都往里加 [评审 M4]。**迁移清单**：镶嵌 G3/G4/G5/R5（`InlayPlayer.cs:107,110,159`）、**字形法阵的减伤与回血（`CirclePlayer.cs:42,49`，现在各自夹到上限后直接加，和坚壁相加可到 2 倍上限）**、`SpellCaster.cs:40,94,107` 的耗魔减免 | 新文件；`Content/Inlay/InlayPlayer.cs`、`Content/Glyphs/CirclePlayer.cs`、`Content/Glyphs/SpellCaster.cs`、`Common/Data/BookCore.cs`、`Content/Mana/DeepPool.cs` 的调用点 | 累加器冻结；这些文件之后各归原组（`Content/Inlay/**` 归 T2-E，`Content/Glyphs/**` 归 T2-B） |
| 0-9 | **学者传闻登记口**（t5-b shortcut"学者传闻无登记口"）：`ScholarRumors.Register(string key, Func<bool> when, int weight = 1)`；把 M3 已写死的传闻挪成登记（行为不变） | `Content/Npcs/ScholarNPC.cs`、新 `Content/Npcs/ScholarRumors.cs` | 冻结；各组在自己目录登记 |
| 0-10 | **事件识别与四柱的克制计数**：`SigilSystem.EventMask()` 加月亮事件位（`NPC.LunarApocalypseIsUp`，评审已核）。**四柱共振不占全队克制计数** [评审 M1]：现在全队上限是整场一个计数（`SigilSystem.cs:63` `min(3, 1+人数/2)`，单人＝1；`:125-129` 场次键不变就不清零；`:194` 超上限直接丢），月亮事件期间场次键不变，照现状单人只有第一根柱能被克制。加一条专用路径 `TryApplyPillar(NPC tower, SigilData, owner)`：只查"这根柱本次事件是否已被克制"（按柱 NPC 记，复用 `Adapted` 的按 NPC 记法），不读也不加 `teamCounters`；事件结束（`LunarApocalypseIsUp` 变 false）时清表。四根柱＝四个独立的克制目标，每根每次事件 1 次，与人数无关；秘印仍然没有每人上限（理由见 m4-systems 10.1）。Boss 战照旧走全队上限 | `Content/Ritual/SigilSystem.cs` | 冻结 |
| 0-11 | **调试器**：T0 登记 M4 通用模式：设世界进度（教徒、四柱各一、月总）、召唤 M4 Boss（石巨人、公爵、女皇、教徒、月总）、开始事件（南瓜月、霜月、火星、月亮事件）、"设洞见为 N"、"在脚下种一颗指定魔素的晶体"支持星核晶三魔素；**新动作"报告会选哪条配方"**（站在阵心，聊天栏打出 `PickRecipe` 每一步的候选与结果，t6-review 3.5 建议，比手抄桩可靠） | `Content/Debug/ArcaneDebugger.cs`、`M3DebugActions.cs` | 冻结；各组的"全套"在自己目录登记 |
| 0-12 | **图录**：建空的 `CodexData.M4A.cs`…`CodexData.M4F.cs`，13 个秘仪各一个空的 `CodexData.M4Arcana.<名>.cs`，都接进 `CodexData.Register`；`tools/codex_check.py` 改成读 `TextPrefix` 指向的组文件（t6-review 3.6），对 M3 全部页跑一遍不报错 | `Content/Codex/CodexData.cs`＋新文件；`tools/codex_check.py` | 各 `M4x` 文件归对应组 |
| 0-13 | **研究前缀**：`A.M4i.`（洞见与禁忌）、`A.M4u.`（终极与吞池）、`A.M4b.`（金阶、精粹阶笔记）、`B.M4p.`（贤者之釜）、`B.M4x.`（星核、以太晶）、`B.M4e.`（饰品）、`C.M4n.`（节点）、`C.M4s.`（天穹仪式）、`C.M4r.`（秘仪）。**跨组要用的具体 id 一次冻结**在新 `Common/Research/M4Ids.cs` [评审 M5]：5 张禁忌笔记 id（`A.M4i.Note.Veil/Blind/SoulEat/Eclipse/NameSeal`）、6 个禁忌字形和吞池、4 个终极字形的研究 id、清明剂与天穹药剂的配方 id、星核笔记 id | `Common/Research/ResearchIds.cs`、新 `Common/Research/M4Ids.cs` | 冻结 |
| 0-14 | **"符文片"显示名改"铭片"**（m4-systems 13 #10）：只改 zh hjson 的显示文本（物品名、图录、研究标题），内部名、物品类名、研究 id 不动；列出改了哪些键 | `Localization/zh-Hans_*.hjson`（M3F、Codex.M3E、Codex.M3F 等） | — |
| 0-15 | **选配方矩阵**：`tools/rite_matrix/Program.cs` 加 M4 桩配方（第 3.2 节参数表），跑一遍；同形配方：封锁形（M2 3 条、M3 2 条＋本轮 天穹封印、古砖密令、磁乱结界、通用封锁 4 条）、领域形（M1–M3 9 条＋公爵、女皇、霜月 3 条）、唤引形（教徒、四柱 4、通用唤引，共 6 条，全新）、镜像形（＋通用镜像）、爆发形（＋湿木咒）、锚定形（镇渊钉＋立枢＋通用锚定）。**必须有这一格** [评审 S6]：阵核 水·风、重岩基座、两边祭品都不带——静风咒和海雾帷（`SeaVeilRite.cs:102-107`）同基座同签名，只靠祭品分，都不带时落到注册顺序，结果取决于 `OnModLoad` 先后；矩阵要显示这一格的结果，静风咒把"无风"设成必须满足的天时（见 3.2）后再跑一次 | `tools/rite_matrix/**` | T4/T5 每个 worker 把自己的配方加进去再跑 |
| 0-16 | **两个回调口与别名登记** [评审 M9]：`ResearchData.OnFirstScan(Action<Player, int npcOrItemType, bool isNpc>)`（首次扫描某物时在本人客户端回调，T2-A 订阅去加洞见）、`ResearchData.OnNoteComplete(Action<Player, string noteId>)`（T2-A 订阅禁忌笔记加洞见）；`CodexIndex.RegisterAlias(string entryId, params string[] zh)`（各组在自己的 `CodexData.M4x.cs` 里登记别名，不再改 `CodexIndex.cs:35,115` 的静态字典） | `Content/Research/ResearchData.cs`、`Content/Codex/CodexIndex.cs` | 冻结 |
| 0-17 | **通用秘印共用的阵核判定** [评审 M5]：`Content/Ritual/Arcana/Shared/GenericCore.cs` 的 `GenericCoreOk(RiteCoreTE te, RiteForm form)`＝阶 ≥ 2，且没有任何已登记签名的同形秘仪会接受这颗阵核（从 `DomainRite.cs:169` 的写法抽出来，`DomainBasic` 改调它，行为不变）。T5-b、T5-c 各自调用，不用等对方 | 新 `Content/Ritual/Arcana/Shared/GenericCore.cs`、`Content/Ritual/Arcana/DomainBasic/DomainRite.cs` 一处 | 冻结（T1 在同目录另加 `SummonBell.cs`） |
| 0-18 | 提交 `M4-T0：底座（阶段档、号段、晶体 v3、以太、累加器、登记口）`；打包；`check_mods_folder.ps1`；写 `docs/dev/m4/t0-base.md`（号段表、`RiteKind` 表、`GlyphId` 表、前缀表、接口签名、矩阵结果） | — | — |

T0 验收：
1. 编译 0 错误 0 警告。
2. P0–H3 的 `StageCap`、各区上限、池旁回魔与旧代码逐档相同；H4、H5 按 m4-systems 11.1；报告列表。
3. 旧存档的晶体（没有 `c` 键）读出来 `AspectC=None`，`Equals`、堆叠、网络往返不变；调试器种一颗 虚·律·乱 星核晶，`Signatures.Match` 对月总签名返回 3。
4. 镶嵌 G3/G4/G5/R5 改走累加器后数值不变（报告给一组前后对照）。
5. M3 的 10 个秘仪与 M2 的 9 个在新 `EventMask` 下行为不变；学者传闻挪成登记后，M3 的传闻条数与条件不变。
6. 选配方矩阵 0 ✗；"报告会选哪条配方"动作在重山印、镜光帷幕、通用领域三处的输出和矩阵一致。
7. `codex_check.py` 对 main 不报 M3 页"不属于任何页"。
8. 调试器设"月总已击败"后施法、用原版魔法武器各一次，伤害结算不抛异常；`StageCap/BodyCapNow/GearCapNow/PotionCapNow/PoolRegenNow` 在索引 7 都有值 [评审 M2]。
9. 星核晶（虚·律·乱）经存读档、堆叠、网络往返、放进七曜台阵心后仍是三魔素；放进融晶、淬晶、地利融晶、铸符的工件槽和调律塔晶体槽都被拒 [评审 M3]。
10. 字形法阵减伤＋镶嵌坚壁同时生效时，总减伤被 `MaxDamageReduction` 截住（前后对照）；耗魔减免只有 `SpellCaster` 一处读 `ManaCutNow` [评审 M4]。
11. 单人用调试器开月亮事件，对四根柱各放一枚共振秘印（桩配方即可），四次都进入 `TryApplyPillar` 并生效；同时对一个 Boss 的全队计数不受影响 [评审 M1]。
12. `GenericCoreOk` 接入后通用领域在矩阵里的结果不变。

### 2.3 T1 竖切：M4 的门（1 个 worker，按顺序）

分支 `m4/t1-slice`，worktree `..\ArcaneResonance-wt\m4-t1\ArcaneResonance`。从 T0 之后的 main 开。预计【估算】9.5 小时（初版 6 小时：两个秘仪加星核仪式、铃座、改柱护盾、月总克制和反编译核实，评审 S13）。
目标：从"刚打完拜月教徒的角色"到"月总的射线变慢（或伤害减半）"的最短链路全部能走，链上第一次出现的机制都在这里验证：星核晶、唤引形、改护盾计数、共振余烬、月总多部件。其余三根柱只登记、不做（T5-b）。

| 步 | 内容 | 只许改 | 依赖 |
|---|---|---|---|
| 1 | 第一步：按第 3.3 节反编译核实评审还没核的部分：射线的两处生成点（反编译 `NPC.cs:38662`、`:39412`）各属于月总哪个部件、自由之眼的生成时机；`BossFight.Counts` 是否把天界柱算 Boss；太空层判定。评审已核的（柱护盾变量与 `SendData(101)`、射线 `ai[0]` 转角、新月 `moonPhase==4`）直接用，报告只抄依据 [评审 S1、S3] | — | — |
| 2 | 星核仪式 C7（m4-systems 4.3）：七曜台、阵核 A＋工件 B、并集正好 3 个、阵预览标红"星数不合"、研究笔记「三星同照」 | 新 `Content/Ritual/Craft/StarCore/**` | T0 0-2、0-4 |
| 3 | 唤引铃座（`RitePartKind.SummonBell`）：物品、方块、悬停行 | 新 `Content/Ritual/Arcana/Shared/SummonBell.cs`——竖切例外，T1 之后冻结 | T0 0-2 |
| 4 | 四柱共振·星尘：签名 律·虚 登记在星尘柱；唤引形每侧 ≥ 2 座铃座；祭品星尘碎片 ×10、恐惧/力量/视域之魂各 ×1；任何时间、任何地点；30 秒；通用效果"对应魔素的大爆发"；克制＝服务器把 `ShieldStrengthTowerStardust` 减去 `ShieldStrengthTowerMax` 的 25%（下限 1）后 `NetMessage.SendData(101)`（m4-systems 10.1）；施加走 T0 的 `TryApplyPillar`，**不占全队克制计数** [评审 M1、S1]；**用完留下共振余烬·星尘**；配方族写成"一行登记一根柱"的形状，T5-b 只加三行 | 新 `Content/Ritual/Arcana/PillarResonance/**` | T0 0-10 |
| 5 | 天穹封印（m4-systems 10.3）：`CoreOk` 要星核晶且 `Match=3`；祭品四种碎片各 ×10、共振余烬四种、天穹药剂（T2-C 做之前用光明之魂 ×10 占位，T3 换）；新月夜；太空层；封锁形双环、左右对称；120 秒；通用效果；克制默认路 A：K3 `ProjectileTweak` 对弹幕 455 在生成时把 `ai[0]` ×0.7，**命中一次就把该部件和核心上的克制减益 `DelBuff` 掉**，只改一束（`TweakRule` 本身没有次数，`CounterKit.cs:29,65`）；实测不行才走路 B [评审 S3]；K1 把月总的头、手、自由之眼连到核心。**时序**：最后一根柱倒下 60 秒后月总自然降临，所以封印要在最后一根柱倒下前做好，报告和图录照 m4-systems 10.3 写 [评审 S2] | 新 `Content/Ritual/Arcana/SkySeal/**` | T0 0-4 |
| 6 | 图录：`arcana.skyseal`（由 `arcana.overview` 和四柱页 `See` 引出，四柱共振全用过后才从"待解锁"变"已解锁"）、`arcana.pillar`（由 `arcana.overview` 引出）、`craft.starcore`（由 `craft.fuse` 引出）；文案写进本组 hjson | `Content/Codex/CodexData.M4Arcana.SkySeal.cs`、`…PillarResonance.cs`、本组 hjson | T0 0-12 |
| 7 | 调试器"天穹全套"：四种共振余烬、星核晶（虚·律·乱）、铃座、锁链桩、祭品、设新月夜；学者传闻两句（击破第一根柱后、四柱全破后） | 本组目录 | T0 0-9、0-11 |
| 8 | 报告 `docs/dev/m4/t1-slice.md`：反编译依据；路 A/B 的选择；护盾计数改动后联机客户端看到的护盾值是否一致 | — | — |

T1 之后：`Content/Ritual/Craft/StarCore/**`、`Content/Ritual/Arcana/SkySeal/**`、`Content/Ritual/Arcana/Shared/**` 冻结（只有集成者修 bug）；`Content/Ritual/Arcana/PillarResonance/**` 归 T5-b。

T1 验收：
1. 编译 0 错误 0 警告；集成者 `--no-ff` 合进 main。
2. 用调试器 15 分钟内走完：设教徒已击败 → 星核仪式做出 虚·律·乱 星核晶 → 开月亮事件 → 布四柱共振·星尘 → 在星尘柱旁放秘印，护盾计数少 25%，背包出现余烬 → 调试器补另外三枚余烬 → **留一根柱不打** → 新月夜太空层布好天穹封印 → 再打掉最后一根柱，等月总降临 → 放秘印 → 头顶浮出克制台词，下一束射线变慢、再下一束恢复（路 A）或第一束伤害减半（路 B）[评审 S2、S3]。
2a. **单人连续对四根柱各放一枚**（另外三根用调试器桩配方的共振秘印），四次都生效、四根柱护盾各少 25%；之后对月总放天穹封印，全队计数仍是 0 → 1，能生效 [评审 M1]。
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
| **T2-A 洞见** | m4-systems 第 1 节全部：`InsightApi` 函数体、`InsightPlayer`（存档 `a.insight` v1）、衰减（游戏小时、睡觉）、HUD 眼形图标与悬停、幻觉 4 种（本机绘制，8 格判读保护，Boss 战默认关）、低语（文案池 20 句、点数与每日上限、签名谜语特例）、客户端配置 3 项；订阅 T0 的 `OnNoteComplete`（禁忌笔记 +10）和 `OnFirstScan`（月亮事件 6 种各 +1）；洞见数值以 m4-systems 1.2 和 2.2 表为准。**5 张禁忌笔记的登记不归本组**，归 T2-B [评审 M5、M8、M9] | 新 `Content/Research/Insight/**`；`Common/Players/InsightApi.cs`；`Common/Configs/ArcaneClientConfig.cs`（只加 3 项，本组独占这一轮）；`Content/Codex/CodexData.M4A.cs`；本组 hjson | T0 0-7、0-13、0-16 | 5.5 h | 分支 `m4/t2-a`，前缀 `M4-T2A：`，报告 `t2-a.md`；验收加"幻觉不出现在敌人或敌弹 8 格内（调试器刷一群史莱姆站在中间看）" |
| **T2-B 字形** | 终极 ×4（定义行、冷却、蓄满松手触发、四种形状与特效；伤害**同时**进同次松手的 10% 账本和 `ArcanaBossCap` 的 6%，取更小 [评审 M10]）；吞池（定义行、本地账、`PoolPay` 消息、服务器校验、往 T0 累加器 `AddManaCut` 里加 [评审 M4、S9]）；禁忌 ×6（定义行、`Forbidden` 标志、洞见代价按 m4-systems 2.2 逐字形值调 `InsightApi.Add`、溢档反噬、虚步瞬移、群盲减益、噬灵灵光、星蚀柱、名之缄耗命）；**5 张禁忌研究笔记的 `RegisterNote` 和解锁字形的 `RegisterUnlock`**（id 读 T0 的 `M4Ids.cs`，照 `M3GResearch.cs:29-49`）[评审 M5]；第 2 印位在第 7 档实测（回响＋契约同装，身体区合计 ≤ 33%）；符文图加 11 帧 | `Content/Glyphs/**`（含 `UI/**`）；`Common/Casting/**`；`Content/Codex/CodexData.M4B.cs`；本组 hjson | T0 0-3、0-6、0-7、0-8、0-13 | 7.5 h | 分支 `m4/t2-b`，前缀 `M4-T2B：`，报告 `t2-b.md`；验收加"终极在第 1 段松手不放、蓄满放；30 秒内第二次蓄满不放"，"吞池联机下池存量下降，玩家自己只扣 80%"，"一次蓄满松手（本发＋终极）对木人 Boss 总伤 ≤ 最大生命 10%" |
| **T2-C 贤者之釜** | m4-systems 第 6 节：物品、方块、TE、5 魔素位、连锁、融合（含层 4 光＋灵）、点金（`CauldronTransmute` 请求-确认）；天穹药剂（药剂区 +10%，读 T0 的 `PotionCapNow`）、清明剂（调 `InsightApi.Add` 负值；配方解锁用 `M4Ids` 里的禁·一笔记 id 在本组登记 `RegisterUnlock` [评审 M5]）；研究笔记「大业」 | 新 `Content/Alchemy/PhilosopherCauldron.cs`、`Content/Alchemy/Cauldron/**`；`Content/Potions2/**`；`Content/Codex/CodexData.M4C.cs`；本组 hjson | T0 0-1、0-3、0-7 | 5.5 h | 分支 `m4/t2-c`，前缀 `M4-T2C：`，报告 `t2-c.md`；验收加"点金 10 铅锭 → 9 锡锭，背包满时不吞锭" |
| **T2-D 节点与天穹** | m4-systems 第 7、8 节：移脉钳、节点晶球（**令牌制**：服务器发令牌写进晶球，世界数据存"待放回表"并随世界存档，放下时校验并作废，超时作废并把节点放回原位 [评审 M7]）、移植请求；星雨直接用"服务器生成落星弹幕"（原版没有 `starfallBoost`，评审已核）；节点移除/移动接口（`AuraNodeSystem` 加 `MoveNode`/`RemoveNode`，服务器侧）；立枢仪式（RiteKind 90）；天穹盘基座；唤陨、星雨、终月（RiteKind 91–93）；研究笔记 `C.M4n.`、`C.M4s.` | 新 `Content/World/Nodes/**`、`Content/Ritual/Sky/**`；`Content/World/AuraNodeSystem.cs`；`Content/Codex/CodexData.M4D.cs`；本组 hjson | T0 0-2、0-3 | 6 h | 分支 `m4/t2-d`，前缀 `M4-T2D：`，报告 `t2-d.md`；验收加"移植后灵脉重建、存读档节点位置不变；地狱节点不能移"，"带着晶球退出、超时后重进，节点已回原位，旧晶球放不下" [评审 M7] |
| **T2-E 镶嵌与饰品** | 开孔·叁的发现（图录"第三道门"页、学者传闻、谜语）；核实太空层判定；U11 以太（m4-systems 5.3）；3 件饰品（律环、池心坠、静谧护符），全走 T0 累加器；核对 H4 装备区 18.5% ≤ 20% | `Content/Inlay/**`；`Common/Data/InlayData.cs`；新 `Content/Accessories/**`；`Content/Codex/CodexData.M4E.cs`；本组 hjson | T0 0-8；第一波合并（池心坠读吞池，静谧护符读洞见） | 4.5 h | 分支 `m4/t2-e`，前缀 `M4-T2E：`，报告 `t2-e.md`；验收加"镶嵌坚壁＋药剂＋饰品的减伤合计被 15% 截住" |
| **T2-F 装订、以太晶与铸终** | 金阶研究笔记「金阶之礼」、阵型页、学者传闻、核实 `downedTowerSolar`；精粹阶 Rebind8 配方（RiteKind 95；以太晶阵核、七金属各 ×1、魔化汞液 ×1、夜明锭 ×20；太空层；120 秒；`BindingStage` 第 7 项改读 `downedMoonlord`）、笔记、图录。**Rebind8 不走 `Build` 的号公式**：`RebindRiteTiers.cs:78` 用 `(RiteKind)(68 + newTier - 3)`，第 8 档会算出 73，正是融晶 `Fuse`；给 `Build` 加可选参数 `kind`，第 8 档显式传 95；第 8 档每侧七曜台 4 座、粉笔 20 枚（`:88` 注释的 1/1/2/2/3/3/4），`Build` 现在默认 `_ => 3`、`_ => 18`，第 8 档单列 [评审 M6]。做完删掉 `CodexData.Rites.cs:71-75` 那段"金阶是 M4，没有笔记"的注释 [评审 S14]；以太晶（C1 放开光＋灵，月后、太空层）；扫描夜明锭给以太；图录合成树页的以太节点；铸终 C8 ×4（RiteKind 98–101，产出 T2-B 的终极字形物品，按 T0 的 `GlyphId` 找物品） | `Content/Ritual/RebindRiteTiers.cs`、`Common/Casting/BindingStage.cs`（第一波 T2-B 合并后才轮到本组）、`Content/Ritual/Craft/**`（`StarCore/**` 除外）、`Content/Research/M3cResearchIds.cs`、`Content/Codex/CodexSynthesisTreeView.cs`、`Content/Codex/CodexData.M4F.cs`；本组 hjson | T0 0-2、0-5；第一波合并（终极字形物品） | 5 h | 分支 `m4/t2-f`，前缀 `M4-T2F：`，报告 `t2-f.md`；验收加"铅阶书一路重装订到精粹阶（调试器设旗标），链、书芯、印位不变"，"`RiteRecipes` 里没有两个配方同 `Kind`（启动时登记表无重复报错）" [评审 M6] |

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
| `Common/Data/CrystalData.cs`、`Content/Ritual/Signatures.cs`、`Common/Players/LimitAccumulator.cs`、`Content/Npcs/ScholarRumors.cs`、`Common/Research/M4Ids.cs`、`Content/Codex/CodexIndex.cs`（只通过 `RegisterAlias` 加别名）[评审 M5、M9]、`Common/Aspects/**`、`Content/Ritual/Craft/StarCore/**`、`Content/Ritual/Arcana/SkySeal/**`、`Content/Ritual/Arcana/Shared/**` | 冻结 |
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

**T4、T5 每个 worker 的通用验收** [评审 S10]（照 T1、T2，逐条写进报告）：
1. `tools\build_locked.ps1` 编译 0 错误 0 警告；`check_mods_folder.ps1` 通过。
2. 新方块、新秘印的悬停行在 240 Hz、帧跳过关时不闪；特效 60/240 Hz 同速，`Draw` 里不推进状态。
3. 选配方矩阵 0 ✗，含本批新增的格；调试器"报告会选哪条配方"在本批每个秘仪的阵心各对一次。
4. 每个克制：单人看到一次生效；第二个客户端中途进服看到克制台词（或镇印的范围）。
5. 用别的阵核布阵：只出残印、没有克制。
6. 报告有"反编译依据""联机一句话""新页清单（含由哪页 `See` 引出）""shortcut 清单"四节。
7. 本批原版中文名与 T6 名单一致。

### 2.7 T6 只读评审、T7 修复与推送

| 轮 | 内容 | 预计【估算】 |
|---|---|---|
| T6 | 1 个只读 worker：联机（m4-systems 第 12 节逐行对代码）；阶段档与区合计（m4-systems 11.1、11.2）；禁忌字形与终极的单体上限（T＝1.61、6%、10% 账本），**单列"一次松手（本发＋终极）对一个 Boss 总和 ≤ 10%"** [评审 M10]；吞池进 35% 上限（相乘合成）；累加器**按减伤、移速、回血、耗魔四项逐个列出全部读写点**，确认没有"各夹各的"（至少含 `InlayPlayer.cs`、`CirclePlayer.cs`、`SpellCaster.cs`、`BookCore.cs`、`DeepPool.cs` 和三件饰品）[评审 M4]；四柱共振不占全队计数、单人四柱都生效 [评审 M1]；星核晶没有被任何 A/B 重建路径收下 [评审 M3]；幻觉判读保护；240 Hz（新方块悬停行、`Draw` 里不推进状态）；选配方矩阵与调试器动作一致；图录孤儿页（新页都有 `See` 引出）；存档版本（晶体 v3、洞见 v1、节点、书）；原版叫法（月亮领主、拜月教邪教徒、天界柱、日耀/星旋/星云/星尘、光之女皇、猪龙鱼公爵、石巨人、哀木、冰雪女王、火星飞碟）；`shortcut` 清单分"现在改/M5"；编码。报告 `docs/dev/m4/t6-review.md`，分"必改"和"建议" | 3 h |
| T7 | 集成者修必改；把"第 6 种手段：改柱护盾计数"写进 chosen-design 4.9；更新手测清单（并进 `docs/dev/m3/m3-handtest.md` 的同一套，带 ★，先写调试器捷径，留到 M5 结束统一手测）；打包；`git push origin main:dev`（快进） | 3 h |

### 2.8 时间线【估算】

| 轮 | 并行 | 墙钟 | worker 时间 |
|---|---|---|---|
| T0 | 否 | 8.5 h | 8.5 h |
| T1 | 否 | 9.5 h | 9.5 h |
| T2 第一波 | 4 组 | 7.5 h | 24.5 h |
| T3 前半 | 否 | 2 h | 2 h |
| T2 第二波 | 2 组 | 5 h | 9.5 h |
| T3 后半 | 否 | 1.5 h | 1.5 h |
| T4 | 2 人 | 6.5 h | 12.5 h |
| T5 | 3 人 | 8.5 h | 17.5 h（T5-a 8.5、T5-b 4.5、T5-c 4.5） |
| T6 | 否 | 3 h | 3 h |
| T7 | 否 | 3 h | 3 h |
| 合计 | | **约 55 h** | **约 91.5 h** |

评审 S13：T0 6 → 8.5、T1 6 → 9.5、T5-a 约 6 → 8.5；T2-B 7 → 7.5（多了禁忌笔记登记），T2-A 6 → 5.5（少了笔记）。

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
| T5-b | 1 人 | 四柱共振 日耀/星旋/星云（登记三行）、通用封锁 | 四柱配方族 T1 已做，三行只是数据；通用封锁调 `GenericCoreOk` | T4 合并 |
| T5-c | 1 人 | 通用镜像、通用锚定、通用唤引 | 三个都照 `DomainBasic` 写，最后注册；阵核判定调 T0 的 `GenericCoreOk`，**不用等 T5-b** [评审 M5] | T4 合并 |

每个秘仪交付（照 chosen-design 4.5、4.7，round3-plan 3.1）：签名（登记在母体）、配方、秘印或镇印、通用效果、克制规则；通用效果对 Boss ≤ 6%；克制时长专家 ×0.8、大师 ×0.65；适应、全队上限都走 `TryApplyCounter`/`TryApplyArea`（**秘印没有每场每人上限**，M3 已取消，chosen-design 4.7 已改；四柱另走 `TryApplyPillar`）[评审 M11、M1]；扫描条目、研究暗示、学者传闻；图录页（挂物品和 NPC，P 键能跳）；加进选配方矩阵；反编译依据写进报告。

### 3.2 配方参数表（默认；chosen-design 原文不好落地的按 m4-systems 改）

| 秘仪 | 阵核（CoreOk） | 祭品（默认） | 天时 / 地利 | 时长 | 通用效果 | 克制 | 难点：谁写、怎么验 |
|---|---|---|---|---|---|---|---|
| 天穹封印 | 星核晶，`Match=3` | 四种碎片各 ×10、共振余烬 ×4、天穹药剂 ×1 | 新月夜（`moonPhase==4`）/ 太空层，封锁双环对称 | 120 秒 | 封印光柱，10 秒敌弹 ×0.85 | 弹幕 455 生成时 `ai[0]` ×0.7，命中一次后撤掉克制减益，只改一束（路 A）；后备路 B 伤害 ×0.5 [评审 S3] | T1；验：下一束慢、再下一束恢复；封印要在最后一根柱倒下前布好 [评审 S2] |
| 四柱共振 ×4 | 含该柱魔素，`Match ≥ 2` | 该柱碎片 ×10、三种机械魂各 ×1 | 无 / 无（月亮事件进行中才有柱） | 30 秒 | 该魔素的大爆发 | `ShieldStrengthTower*` 减 `ShieldStrengthTowerMax` 的 25%（下限 1）后 `SendData(101)`；走 `TryApplyPillar`，每柱每次事件 1 次，**不占全队计数** [评审 M1、S1] | T1 做族，T5-b 三行；验：联机护盾值一致；单人四柱都生效 |
| 古砖密令 | `Match ≥ 2`（熔＋律可满 3） | 丛林蜥蜴砖 ×30、太阳盘块 ×10（原写太阳石，但太阳石是石巨人战利品，T4-a 改）、蜥蜴能量电池 ×1 | 白天 / 丛林神庙内（阵心后面是神庙墙【未核实：墙 id】） | 60 秒 | 15 秒本人免疫陷阱伤害，周围非 Boss 机关停（只停本 mod 能判定的飞镖、尖刺球陷阱弹幕） | 头部激光与火球按 44% 丢弃（≈ 间隔 ×1.8），K1 连头部 | T4-a；"神庙钥匙拓印"改成研究门槛"扫描过蜥蜴祭坛" |
| 静风咒 | `Match ≥ 2` | 松露虫（物品）×1、海水药剂 ×1（T2-C 没做就用水桶 ×2）、飞翔之魂 ×5 | **无风必须满足**（`|Main.windSpeedTarget| < 0.1`【估算】，放进 `Time` 且不满足就不能开始，可先做止风）/ 海洋 | 60 秒 | 20 秒静风领域：敌弹不受风影响 | 鲨鱼龙卷是弹幕（**385 龙卷箭、384 龙卷**，T4-a 反编译更正；另有 386 大龙卷）：K3 `ProjectileTweak` 把 385 的 `timeLeft` 减半，箭生出的 384/386 也减半（T4-a 实做） [评审 S4] | T4-a；"松露虫拓印"改成直接用松露虫物品；**和海雾帷（水·风，同重岩基座）靠"无风必须满足"分开，矩阵验那一格** [评审 S6] |
| 暮帘 | `Match ≥ 2`（光＋风可满 3） | 七彩草蛉 ×1、光明之魂 ×10、月光草 ×3 | 午夜前后（`Main.time` 的夜间中段【未核实】） / 神圣之地 | 60 秒 | 15 秒暮帘：变暗，敌弹 ×0.9 | 女皇彩虹类弹幕速度 ×0.8；**白天狂暴时整条克制不生效**（`when` 判狂暴【未核实】） | T4-b；验：白天召唤，克制台词改成"日光太盛，暮帘无用" |
| 真名点唱 | `Match ≥ 2` | 地牢砖 ×30、恐惧/力量/视域之魂各 ×1；**起阵人真名书教徒页亮到一半** | 无 / 地牢入口 60 格内 | 60 秒 | 15 秒屏幕内隐身/分身类敌人被标记 | 之后两轮分身阶段真身描金边（显形），60 秒保底 | T4-b；扫描地牢信徒点亮 2、弓手 1、学者传闻 1，战前能凑够一半（m4-systems 10.4）[评审 S11]；验：不到一半时预览标红，不能开始 |
| 湿木咒 | `Match ≥ 2` | 南瓜 ×30、乌木或暗影木 ×20、水药剂（瓶装水 ×5 代） | 雨夜 / 地表，三角 | 45 秒 | 湿雨爆发，敌人"湿溶"10 秒（原版湿润减益【未核实】） | K4 范围施加到哀木：火焰弹幕丢 29%、余下伤害 ×0.7，20 秒 | T5-a |
| 炉心（霜月） | `Match ≥ 2` | 狱石 ×20、鱼菇汤 ×1（原写"热汤"，原版无此物，T5-a 改）、魂印 ×1 | 任何夜晚 / 基地边（地表），圆 | 60 秒 | 事件开始时点燃，180 秒内半径 60 格保暖回血（≤ 4/秒） | 冰雪女王冰弹在范围内 ×0.75；范围内玩家免冻结 | T5-a；"圣诞礼物拓印"改成研究门槛"扫描过冰雪女王" |
| 磁乱结界 | `Match ≥ 2` | 电线 ×50、陨石锭 ×10（代替原文的"磁石"，原版没有这种材料）、律药剂（原写"乱·律药剂"，仓库没有，T5-a 改） | 任何时间 / 地表高处（阵心高于 `Main.worldSurface×0.5`） | 60 秒 | 事件开始时 150 秒结界，机械类敌人 ×0.85 移速 | 军官护盾是独立 NPC 384：`SummonBlock(MartianOfficer, buff, 384, 0.5f)`，再生的一半不出；飞碟 `Slow(MartianSaucerCore, 0.8)`（m4-systems 10.5）[评审 S5] | T5-a；"探测器拓印"改成研究门槛"扫描过火星探测器"；验：护盾打掉后 180 刻内约一半不回来 |
| 通用 ×4 | `GenericCoreOk`（T0 0-17）：阶 ≥ 2，排除已登记签名会接受的阵核，最后注册 | m4-systems 10.2 | 无 / 无 | 30 秒 | m4-systems 10.2 | 无 | T5-b、T5-c；验：矩阵里只在没有别的配方时被选中 |

### 3.3 动手前要反编译核实的项（各 worker 第一步，结论写进报告第一节）

所有 id 和变量名都写成候选，**不准凭本表写死**。核的方法：`ilspycmd` 反编译 tML 1.4.4.9 的 `tModLoader.dll`，看 `NPCID`、`ProjectileID`、`NPC.AI_*`、`Projectile.AI_*`、`NetMessage`。评审用 T5-b 留下的反编译（不在仓库：`C:\Users\yuanu\.kiro\crew\scratch\078eb1cd\ar_t5b_decomp\`）核了一部分，标"**已核**"的直接用，报告抄依据即可；标"待核"的仍是第一步 [评审 S1、S3、S4、S5]。

| 秘仪或系统 | 谁 | 要核的事 | 状态与依据 |
|---|---|---|---|
| 月总 | T1 | 核心与部件；射线谁生成；转速怎么来 | **已核**：射线弹幕 455，生成时 `ai[0]=±2π/540`（每刻转角）、`ai[1]=NPC 下标`，弹幕 AI 每刻累加（反编译 Projectile.cs:36062-36121；NPC.cs:38662、:39412）。**待核**：这两处生成点各属于头、手还是自由之眼；自由之眼的生成时机；`MoonLordCore` 是否就是签名该登记的母体 |
| 天界柱 | T1 | 护盾计数、上限、同步 | **已核**：`NPC.ShieldStrengthTowerSolar/Vortex/Nebula/Stardust`；上限是属性 `NPC.ShieldStrengthTowerMax`（100，月总后 50；`LunarShieldPowerMax` 只是读包夹值，不是上限）；弹幕 629 命中柱时减 1，然后 `SendData(101)`；只在开事件时设满（NPC.cs:975-985、:1583-1594；Projectile.cs:86074-86108；WorldGen.cs:81296；NetMessage.cs:1405）。**待核**：`BossFight.Counts` 是否把柱算 Boss |
| 月亮事件、时序 | T0、T1 | 事件进行中怎么判；最后一柱倒下后发生什么 | **已核**：`NPC.LunarApocalypseIsUp`；最后一柱倒下 `StartImpendingDoom(3600)`，60 秒后月总降临，同时 `LunarApocalypseIsUp` 变 false（WorldGen.cs:81352-81364；NPC.cs:465-471） |
| 柱已击破 | T2-F、T2-B | 金阶门槛与铸终门槛的旗标 | **已核**：`NPC.downedTowerSolar/Vortex/Nebula/Stardust`（NPC.cs:943-958） |
| 太空层、新月 | T1 | 太空层判定；新月值 | 新月 **基本已核** `Main.moonPhase == 4`（满月 0）。**待核**：`Player.ZoneSkyHeight` 的界线 |
| 石巨人 | T4-a | 各部件类型；谁射哪种弹幕；神庙墙 | **已核**：火球、激光是弹幕 258、259，由石巨人系 NPC 的 AI 生成（NPC.cs:31889、:31973、:32152、:32221）。**待核**：头（连着／飞出）和身体各射哪个；拳的类型；神庙墙 id（`WallID.LihzahrdBrickUnsafe` 候选） |
| 猪龙鱼公爵 | T4-a | 龙卷是什么 | **已核**：龙卷是**弹幕**，385（`SharknadoBolt` 龙卷箭，公爵生出的）、384（`Sharknado` 龙卷，箭死后生出；T4-a 更正了此处原写的 384 箭、385 龙卷），公爵 AI 用 `NewProjectile` 生成（NPC.cs:52285-52286、:52513）；鲨鱼龙 372/373 是冲刺怪，不是龙卷；`Main.windSpeedTarget` 存在（Main.cs:1577）。**待核**："无风"阈值用 0.1 是否合适（自定） |
| 光之女皇 | T4-b | 彩虹类弹幕；白天狂暴 | **已核**：狂暴判断 `AI_120_HallowBoss_IsGenuinelyEnraged()`（`ai[3]` 为 2 或 3，NPC.cs:46948-46955）；弹幕 873、872、919、923（NPC.cs:48055、:48248、:48169、:48289）。**待核**：哪几种靠 `velocity` 移动（只对这些 ×0.8） |
| 拜月教徒 | T4-b | 分身计数；地牢入口；**能否重打** | **待核**：`CultistBoss`、`CultistBossClone`；分身阶段怎么进、怎么数；`Main.dungeonX/dungeonY`；击败后能否再召唤（决定"亮一半"是否够，m4-systems 10.4）；地牢信徒、弓手的 NPC 类型（`CultistDevote`、`CultistArcherBlue` 候选） |
| 南瓜月 | T5-a | 哀木火焰 | **已核**：弹幕 325（NPC.cs:33630、:33721）；`Main.pumpkinMoon` |
| 霜月 | T5-a | 冰雪女王冰弹；冻结 | **已核**：弹幕 348、349（NPC.cs:34294、:34407、:34457）；`Main.snowMoon`。**待核**：`BuffID.Frozen` |
| 火星暴乱 | T5-a | 军官护盾；飞碟弹幕 | **已核**：军官第一刻生成独立 NPC 384（力场球），护盾在时 `dontTakeDamage=true`，打掉 180 刻后再生（NPC.cs:60928-60950）；飞碟射线 447（`ai[0]=whoAmI+1`）、导弹 448、激光 449（NPC.cs:36751、:36795、:36818）。**待核**：384 的生成来源是不是 `EntitySource_Parent`（`SummonBlock` 靠它） |
| 唤陨、星雨 | T2-D | 陨石；落星倍率 | **已核**：`WorldGen.dropMeteor()` 存在（WorldGen.cs:3069）；**`Main.starfallBoost` 不存在**，星雨直接生成落星弹幕。**待核**：陨石在服务器上的方块同步 |
| 群盲、虚步 | T2-B | 减益 id；Boss 免疫 | **待核**：`BuffID.Confused`、`BuffID.ChaosState` |
| U11 以太 | T2-E | 免死钩子 | **待核**：`ModPlayer.PreKill` |
| 夜明锭等物品 | T2-F、T4-a | 物品 id | **已核**：`ItemID.LunarBar`（3467）、`TruffleWorm`（2673）、`FragmentSolar` 等、`CelestialSigil`（3601） |

### 3.4 工具包缺口（T0 补，或已在 T1 补）

M3 的 K1–K4 已经覆盖大部分。M4 新出现的：

| # | 缺口 | 谁要 | 补法 | 在哪补 |
|---|---|---|---|---|
| K5 | 改世界计数（柱护盾） | 四柱共振 | 一个只在服务器调用的 `PillarShield.Reduce(int towerType, float fraction)`：减 `ShieldStrengthTowerMax × fraction`，下限 1，再 `NetMessage.SendData(101)` [评审 S1] | T1（放在 `PillarResonance/**`，只有它用，不进工具包） |
| K9 | 四柱不占全队克制计数 | 四柱共振 | `SigilSystem.TryApplyPillar`（见 T0 0-10） [评审 M1] | T0 |
| K10 | 克制"只作用一次" | 月总 | 在 tweak 里命中一次就 `DelBuff` 掉该部件与核心上的克制减益 [评审 S3] | T1（`SkySeal/**`） |
| K6 | "两轮分身"计数 | 拜月教徒 | 留在教徒目录 | T4-b |
| K7 | 克制带"白天无效"条件 | 光之女皇 | 已有：`CounterKit.Slow/ProjectileBlock` 都有 `when` 参数（`CounterKit.cs:57,61`）；K3 `ProjectileTweak` 没有 `when`，T4-b 若需要就写进"需集成"，由集成者给 `ProjectileTweak` 加可选 `when`（默认 null，不改旧调用） | T4-b 提，集成者加 |
| K8 | 事件秘印认月亮事件 | 四柱 | `EventMask` 加位 | T0 0-10 |

---

## 4. 美术清单与图录

### 4.1 美术清单【估算】

规则沿用 `docs/art/pixel-guide.md`（原版 2 倍像素、物块 16 px＋2 px 间隔、alpha 只用 0/255、光从左上、描边用材质最暗色）。worker 只出占位图（脚本只写不存在的文件），报告列文件、尺寸、帧布局；美术会话在 main 只提交 png，放 `docs/art/m4/<类>/` 再复制进 `Content/`；先出 2 张小样（星核晶、贤者之釜），**按 `docs/art/pixel-guide.md` 逐条自检**（尺寸、2 倍像素、alpha 0/255、光向、描边、和原版同类物品并排看），自检过了存档后直接铺开，不等用户审（m4-systems 13 #21，评审保留后的默认）[评审 S12]。特效贴图、终极特效和预览 GIF **降级为"代码生成＋1 张参考图"**：几何、粒子、光柱由代码画，美术只给一张配色与笔触参考。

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
| 预览 | 天穹封印、四柱共振、终极 ×4 的特效预览 GIF（chosen-design 6.5"大效果先做预览"）各 1，**由 worker 用代码录帧导出**，美术不画 | 6 |
| 合计 | | **约 68 张**（chosen-design 11.2 估 M4 约 70 张），其中美术手画约 50 张 |

美术工时【估算】[评审 S12]：初版写 7 小时（约 6 分钟一张）太低。用户对像素图要求高（M1、M2 都返工过）。手画物品、图标按约 15 分钟一张、方块与多帧图约 30 分钟一张、小样自检和返工另留 3 小时：约 50 张手画 ≈ **17 小时**。M3 美术会话的实际"张/小时"没有记录（M3 第三轮出了 80 张，耗时没写进报告），M4 美术会话要在报告里记下实际耗时，供 M5 校准。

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
| `glyphs.poolswallow` 吞池 | 字形 | `glyphs.seal`、`mana.pool` | 教徒已击败 | T2-B |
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
| `arcana.cultist` 真名点唱 | 秘仪 | `arcana.overview`、`research.truename` | 真名书教徒页亮到一半 | T4-b |
| `arcana.pumpkin` 湿木咒 | 秘仪 | `arcana.overview` | 扫描哀木 | T5-a |
| `arcana.frost` 炉心 | 秘仪 | `arcana.hearth`（独眼巨鹿 炉心篝火页，chosen-design"更冷的夜里，篝火要变成炉心"） | 炉心篝火用过一次 | T5-a |
| `arcana.martian` 磁乱结界 | 秘仪 | `arcana.overview` | 扫描火星探测器 | T5-a |
| `arcana.basics` 五形之余（4 个通用合一页） | 秘仪 | `arcana.burst`、`arcana.domain` | 笔记「五形之余」 | T5-b |
| 合计 | | | | **33 页** |

页 id 是建议名，动手时以 `CodexIndex` 里已有的同类命名为准（例如 `arcana.hearth`、`rebind.order` 的真实 id 要查 `CodexData.Rites.cs`、`CodexData.Craft.cs`），报告写实际用的 id。`arcana.skyseal` 页要写清时序：余烬只能在柱还在时得到，封印要在最后一根柱倒下前布好（m4-systems 10.3）[评审 S2]；`glyphs.ultimate` 页写清"冷却一好，下一次蓄满就会放出"。

每页照 `CodexEntry` 字段：`Lore`、`What`、`How`、`Obtain`、`Brief`、`Hint`；挂 `.Item<T>()`、`.Npc(id)`、`.Tile<T>()`，P 键能跳；新魔素、新物品、新秘仪名用 `CodexIndex.RegisterAlias` 登记别名，正文里能点 [评审 M9]；和进度有关的行（冷却、余烬收集、节点移植次数）用 `.Live()`。

---

## 5. 风险与先定的问题

### 5.1 风险

| # | 风险 | 影响 | 对策 |
|---|---|---|---|
| 1 | **原版机制只核了一部分**：评审已核柱护盾、月总射线、女皇狂暴、公爵龙卷、石巨人弹幕、哀木、冰雪女王、火星军官护盾、月相；教徒分身计数、能否重打教徒、射线生成点归属、神庙墙等还没核 | 克制无声失效，或要改原版 AI 才做得到 | 第 3.3 节"待核"项由各 worker 第一步做；月总有路 B 后备；报告写"单人、联机各看到一次生效" |
| 2 | 改柱护盾计数是 4.9 五种手段之外的第 6 种 | 和"不改原版状态"的约定冲突；联机不同步 | 只在服务器、只在释放那一刻改一次，下限 1；T1 验收第 5 条专测联机；写进 chosen-design 4.9 的同步清单（T7） |
| 3 | `CrystalData` v3 改了冻结的数据结构 | 晶体堆叠、网络、存档全受影响 | T0 只加字段、默认 None；验收第 3 条逐项测往返；用户已同意开发期重建角色，只保证读旧档不崩 |
| 4 | 终极字形和禁忌字形碰编排上限 T、Boss 10% 账本、6% 账本三套上限 | 叠出秒杀 | 禁忌全进 M（受 T）；**终极同时进同次松手的 10% 账本和自己的 6%，取更小**，一次松手对一个 Boss 总和仍 ≤ 10% [评审 M10]；回响、逆时重放算原发的账（m3-glyph-combo 6.1 必改 3）；T6 单列核对 |
| 5 | 吞池的客户端先扣 | 网络差时多占约 1 秒池魔 | 接受（m4-systems 14）；服务器夹到池存量，不会负 |
| 6 | 幻觉被当成 bug 或挡视线 | 体验差、看错敌人 | 8 格判读保护、Boss 战默认关、配置 0–100%；图录 `research.whisper` 页写清"只有你看得见" |
| 7 | 饰品进来后"各夹各的"绕过上限 | 减伤、移速超 15%/20%；耗魔减免超 35% | T0 0-8 先做累加器，镶嵌 G3/G4/G5/R5、**字形法阵 `CirclePlayer.cs:42,49`**、耗魔减免（只读属性 `ManaCutNow`）一起迁移；T6 按四项列读写点核 [评审 M4] |
| 8 | 同形配方继续变多（封锁 9 条、领域 12 条、唤引 6 条）；**静风咒与海雾帷同基座同签名** | 布阵做出别的秘仪 | T0 矩阵＋调试器"报告会选哪条配方"；每批都跑；预览界面"将要构建：X"；静风咒把"无风"设成必须满足的天时，矩阵专列那一格 [评审 S6] |
| 9 | 节点移植和立枢改了世界节点表；晶球可能丢失或被复制 | 灵脉、晶体倾向、调律塔连线全跟着变；节点永远丢失或重复 | 都走 `Version++` 和现有重建；地狱节点不能移；晶球用令牌，超时自动归位、旧晶球作废 [评审 M7]；验收存读档 |
| 10 | 月总秘仪的门链很长（星核 → 四柱 ×4 → 余烬 → 新月 → 太空层），且最后一柱倒下 60 秒后月总就来 | 准备时间超 chosen-design 4.7 的"月前 45–60 分钟"；玩家来不及布封印 | 共振余烬残印也给（不卡死）；四柱共振没有天时地利；**图录写清"留一根柱，布好封印再打"** [评审 S2]；手测清单里记一次真实耗时（★） |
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
| 9 | 天穹封印"月亮事件期间或之后的新月夜" | **只要新月夜＋教徒已击败**，不要求事件正在进行；**但要在最后一根柱倒下前布好** | 最后一柱倒下 60 秒后月总自然降临，同时月亮事件结束（评审 S2 已核） |
| 10 | 月总以外的 Boss 秘印能不能用星核晶 | **能**，`Match=3` 时克制时长 +30%（chosen-design 4.5） | 石巨人、女皇正好是三魔素签名 |

---

## 6. 预算表

完整的阶段档、区合计、新来源表在 `docs/design/m4-systems.md` 第 11 节。摘要：

| 阶段 | 阶段上限 | 身体区 | 装备区 | 药剂区 | 池旁回魔 | 减伤 | 满投入终值（×1.08） | 变化 |
|---|---|---|---|---|---|---|---|---|
| H3（M3 末，现状） | 1.45 | 33% | 16% | 8% | 6 | 12% | 1.57 | — |
| **H4** 教徒后 | 1.50 | 33% | **20%** | **10%** | 6 | 15% | 1.62 | 区放宽**只改变到顶的难度**：满配玩家在 H3 已被阶段上限封住（1.33×1.16×1.08＝1.67 > 1.45），H4 区放宽后 1.76 > 1.50，仍是阶段上限在封顶；第 3 孔、律环、天穹药剂对满配玩家不加伤害，只让没满配的人更容易到顶 [评审 S7] |
| **H5** 月后 | **1.55** | 33% | 20% | 10% | **8** | 15% | 1.67 | 阶段上限 +0.05，这是满配玩家唯一的伤害提高 |

| 新来源 | 区 | 份额 |
|---|---|---|
| 第 3 孔数值＋A 类 | 装备 | +2% ＋ ≤ 3% |
| 律环 | 装备 | +4% |
| 天穹药剂 | 药剂 | +10%（取最高） |
| 终极字形 | 独立 | 平均 +10%，Boss 每次 ≤ 6% |
| 禁忌字形 ×6 | 编排 M | 0（被 T＝1.61 截） |
| 吞池 | 耗魔减免 | 20%，和书芯减免相乘合成后进 35% 总上限 |
| 13 个秘印、镇印 | 不计入 | Boss ≤ 6% |
| 洞见 | 不计入 | 0 |

阶段上限只升不降，P0–H3 不变。m3-systems 5.4 的强度对照表一格不改。M5 调数时，"满投入在 H4 没涨"是预期，不是 bug [评审 S7]。

---

## 7. 总工时

| 项 | 墙钟【估算】 | worker 时间【估算】 |
|---|---|---|
| T0 底座 | 8.5 h | 8.5 h |
| T1 竖切 | 9.5 h | 9.5 h |
| T2 两波 6 组＋T3 两段 | 16 h | 37.5 h |
| T4、T5 秘仪 5 人 | 15 h | 30 h |
| T6、T7 | 6 h | 6 h |
| **合计** | **约 55 h** | **约 91.5 h** |
| 美术会话（约 68 张，手画约 50 张，和 T2–T5 并行） | 不占墙钟 | 约 17 h（第 4.1 节）[评审 S12] |

对照 chosen-design 11.1 的"M4 16 周"（按每周 15–20 小时人工算约 240–320 小时）：AI worker 加并行后，墙钟约为它的五分之一【估算】；手测、平衡调数都留在 M5。

---

没做或没查：没编译、没进游戏、自己没反编译（第 3.3 节"已核"项来自评审用 T5-b 留下的反编译，"待核"项仍是候选）；图录页 id 是建议名，要对照 `CodexIndex` 实际命名；工时按 M3 第三轮类推，没有 M3 的实际耗时数据。

---

## 8. 评审修订记录

依据 `docs/dev/m4/plan-review.md`（main `d55367b`）。必改 11 条全部落实；建议 14 条收 13 条、部分收 1 条（S9 的中文改名没收）。同时改了 `docs/design/m4-systems.md` 和 `docs/design/chosen-design.md`。

### 8.1 必改

| # | 问题 | 怎么改的 | 改在哪 |
|---|---|---|---|
| M1 | 四柱共振被全队克制上限卡死，单人只能克制一根柱 | 选评审的改法 ①：**四根柱是同一事件里四个独立的克制目标，各自计数**，走专用路径 `TryApplyPillar`，只查"这根柱本次事件是否已被克制"，不读也不加全队计数。理由：全队上限防的是接力锁死一个 Boss，四柱各只能减一次护盾，锁不住什么；上限按目标计、不按人计，不违背"秘印没有每人上限"；改法 ②（场次键加柱）结果相同，但要动所有 Boss 战共用的 `fightKey`，改动面大。T0 验收 11、T1 验收 2a 专测"单人四柱都生效" | plan 0、T0 0-10、T0 验收 11、T1 第 4 步、T1 验收 2a、3.1、3.2 四柱行、3.4 K9、2.7 T6；m4-systems 10.1、13 #12 |
| M2 | T0 0-1 漏了 `bodyCaps`，月后伤害结算会越界 | 0-1 列齐 5 个按阶段的数组（`stageCaps`、`bodyCaps` 追加 0.33、`gearCaps`、`poolRegens`、新 `potionCaps`），写明其余 `Stage()` 读点都是 `>=` 比较不受影响；T0 验收 8 测月后伤害结算不抛 | plan T0 0-1、T0 验收 8 |
| M3 | `CrystalData` v3 的下游读点没列，星核晶会悄悄丢第三槽 | 0-4 逐个列出读 A/B 的点和处理方式；`WithTier`/`WithTrait` 带 C；**星核晶不是 `IsPlain3`**，融晶、地利融晶、淬晶、铸符、调律塔都不收；删掉 m4-systems 4.2"可以淬晶到阶 4"；T0 验收 9 测往返与拒收 | plan T0 0-4、T0 验收 9、2.7 T6；m4-systems 4.2 |
| M4 | 累加器漏了字形法阵和耗魔减免 | 0-8 迁移清单加 `CirclePlayer.cs:42,49`；耗魔减免改成只读属性 `ManaCutNow`（相乘合成后夹 35%），`SpellCaster.cs:107` 读它，书芯、深池、吞池、池心坠往里加，不写回字段；T6 按四项列读写点 | plan T0 0-8、T0 验收 10、2.7 T6、风险 7；m4-systems 2.4 |
| M5 | (a) 禁忌笔记与字形研究 id 两组互等；(b) T5-c 等 T5-b | (a) 5 张禁忌笔记的登记和解锁归 T2-B（照 `M3GResearch.cs`），清明剂解锁归 T2-C，T2-A 只做洞见本体并订阅回调；跨组 id 冻结在 T0 的 `Common/Research/M4Ids.cs`。(b) "排除已有签名阵核"做成 T0 的 `GenericCoreOk`（`Content/Ritual/Arcana/Shared/GenericCore.cs`），T5-b、T5-c 各自调用，不再互等 | plan T0 0-13、0-17、T2-A/B/C 行、3.1 T5-b/c 行、3.2 通用行、文件归属表；m4-systems 1.6 |
| M6 | Rebind8 照 `Build` 公式会算出 73，和融晶撞号 | T2-F 写明 Rebind8 不走号公式，给 `Build` 加可选 `kind` 参数显式传 95；第 8 档每侧 4 座七曜台、20 枚粉笔单列；验收加"登记表无同 `Kind`" | plan T2-F 行 |
| M7 | 节点晶球的"掉落保护"服务器做不到 | 改成令牌：服务器发令牌写进晶球、世界数据存"待放回表"并随世界存档，放下时校验并作废，超时作废并放回原位，旧晶球再放被拒；T2-D 验收加"带球退出、超时重进" | plan T2-D 行、风险 9；m4-systems 7.1、13 #17 |
| M8 | 洞见数值两处说法矛盾；溢档只能靠字形没写 | 以 m4-systems 2.2 的逐字形值为准，1.2 来源 2 改成"按 2.2 表，每分钟总计最多 +6"；写明"笔记和扫描最多 56，见档和溢档都只能靠施放禁忌字形"（和 S8 一起改了笔记、扫描的值） | m4-systems 1.2、1.3；plan T2-A、T2-B 行 |
| M9 | 首次扫描回调和图录别名表没人管 | T0 新增 `ResearchData.OnFirstScan`、`OnNoteComplete` 两个回调口，T2-A 在自己目录订阅；`CodexIndex.RegisterAlias(id, zh[])`，各组在自己的 `CodexData.M4x.cs` 里登记 | plan T0 0-16、2.1 登记式与图录两条、4.2 末段、文件归属表 |
| M10 | 终极字形与"一发 ≤ 10%"账本关系没定 | 写死：终极同时计入同次松手的 10% 账本和自己的 6%，取更小；一次松手对一个 Boss 总和 ≤ 10%；T2-B 验收、T6 单列核对 | m4-systems 3.2、13 #5；plan T2-B 行、2.7 T6、风险 4 |
| M11 | 把已取消的"每场每人一枚"写回去了 | plan 3.1 删掉，改写"秘印没有每场每人上限"；m4-systems 10.1 那句删掉；**chosen-design 4.7 第 210 行的旧表标"已取消（M3）"**，与第 209 行的携带上限一致；同一规则的另两处旧写法也一起标了：第 9 节施法表的秘印行、第 12 节第 4 问 | plan 3.1；m4-systems 10.1；chosen-design 4.7、9、12 |

### 8.2 建议

| # | 收不收 | 怎么改的 / 不收的理由 | 改在哪 |
|---|---|---|---|
| S1 | 收 | 柱护盾上限改成 `ShieldStrengthTowerMax`，同步 `SendData(101)`；这几项标"已核" | plan 3.3、3.4 K5、T1 第 4 步、3.2；m4-systems 10.1 |
| S2 | 收 | 月总时序（最后一柱倒下 60 秒后降临、事件位清零、余烬只能柱在时得）写进设计、图录要求和 T1 验收（"留一根柱，布好封印再打"） | m4-systems 10.3；plan T1 第 5 步、T1 验收 2、4.2 末段、风险 10、5.2 #9 |
| S3 | 收 | 路 A 按已核的 `ai[0]` 转角做；"只改一束"由 T1 在 tweak 里命中一次就 `DelBuff`；生成者是头、手、自由之眼，K1 连到核心 | m4-systems 10.3；plan T1 第 5 步、3.2、3.3、3.4 K10 |
| S4 | 收 | 公爵龙卷是弹幕 384/385，只走 K3 把 385 的 `timeLeft` 减半；删掉"是 NPC 就拦召唤"那一支 | m4-systems 10.5；plan 3.2、3.3 |
| S5 | 收 | 磁乱结界改成 `SummonBlock(MartianOfficer, buff, 384, 0.5f)`（只管再生的护盾）＋飞碟减速；chosen-design 5.2 表和 5.4 正文一并改 | m4-systems 10.5；plan 3.2、3.3；chosen-design 5.2、5.4 |
| S6 | 收 | 矩阵必须有"阵核 水·风、祭品都不带"那一格；静风咒把"无风"设成必须满足的天时，与海雾帷分开 | plan T0 0-15、3.2 静风咒行、风险 8 |
| S7 | 收 | 第 6 节"变化"列改成"区放宽只改变到顶的难度，上限由阶段上限决定"，并写明 M5 调数时"满投入在 H4 没涨"是预期 | plan 第 6 节 |
| S8 | 收（选后者） | 禁忌笔记每张 +10（共 50），扫描每种 +1（共 6），合计 56 停在"闻"档；"见"和"溢"只能靠施放禁忌字形 | m4-systems 1.2、1.3、1.6 |
| S9 | 部分收 | 收：网络消息改名 `PoolPay`，字形枚举改名 `PoolSwallow`；35% 算式改成"书芯最多 15% 与吞池 20% 相乘合成"并写明乘法，删掉不存在的药剂减免。**不收**：字形中文名"吞池"不改。理由：它和"汲池"首字不同，是 m3-systems 5.2 起就定的名字，图录和设计都这样叫；撞名风险在代码标识符，已经改了 | m4-systems 2.4、13 #4；plan T0 0-3、0-6、T2-B 行、第 6 节 |
| S10 | 收 | 2.6 加 T4/T5 通用验收 7 条 | plan 2.6 |
| S11 | 收 | 真名点唱阈值从"亮满"降到"亮一半"（现成的 `SetOnHalfLit` 阈值），再加战前来路：扫描地牢信徒、弓手和学者传闻共点亮 4 枚，不打教徒也能凑够；"能否重打教徒"列进待核 | m4-systems 10.4、13 #14；plan 3.2 真名点唱行、3.3 |
| S12 | 收 | 两张小样先按 `pixel-guide.md` 自检再铺开；特效贴图、终极特效、预览 GIF 降级为"代码生成＋1 张参考图"；美术工时 7 → 约 17 小时，并要求美术会话记实际耗时 | plan 4.1、第 7 节；m4-systems 13 #21 |
| S13 | 收 | T0 6 → 8.5 h、T1 6 → 9.5 h、T5-a → 8.5 h；总墙钟 46 → 约 55 h，worker 83 → 约 91.5 h | plan 0、T0、T1、2.8、第 7 节 |
| S14 | 收 | 行号改成 `ResearchPanel.cs:321`、`CodexData.Rites.cs:83`；chosen-design 的"霏月"全部改成"霜月"（3 处）；`CodexData.Rites.cs:71-75` 的旧注释交给 T2-F 做完后删 | plan 1.2、T0 0-5、T2-F 行；chosen-design 5.2、5.4、11.1 |

### 8.3 评审有保留的 4 个开放问题（m4-systems 第 13 节）

| # | 评审的保留 | 定的默认 |
|---|---|---|
| 5 终极自动放 | 有条件同意：要写明进 10% 账本；玩家不能选"这次不放" | 照评审条件：进同次松手的 10% 账本、取更小；接受"不能挑时机"，图录写"想留就先取下"（m4-systems 3.2） |
| 12 柱护盾 −25% | 先解决全队上限；上限变量名错 | 四柱不占全队计数（M1 的改法 ①）；变量改 `ShieldStrengthTowerMax`、同步 `SendData(101)` |
| 14 真名页 | "亮满"可能永远凑不满 | 照评审替代默认：阈值改"亮一半"，并补了战前点亮的来路；就算核出来能重打教徒，也不改回"亮满"（一半已经够用，少一个卡点） |
| 21 美术不等审 | 小样要先自检；工时偏低 | 照评审替代默认：星核晶、贤者之釜两张先按 `pixel-guide.md` 自检，过了再铺开；工时重估为约 17 小时 |

### 8.4 仍未定的事

没有需要用户或指挥拍板的事。下面几项是"动手前核实"，由对应 worker 写进报告，按本文的后备方案走，不阻塞：

- 能否重打拜月教徒、教徒分身阶段怎么数（T4-b）。
- 月总射线两处生成点各属于哪个部件、自由之眼的生成时机（T1）。
- `BossFight.Counts` 是否把天界柱算 Boss（T1；无论哪种，四柱都走 `TryApplyPillar`）。
- 火星力场球 384 的生成来源是否带 `EntitySource_Parent`（T5-a；不带就改成 `Mark` 加在 384 上，打球更快，是评审给的另一条路）。
- 石巨人头与身体各射哪种弹幕、神庙墙 id、`BuffID.ChaosState`、`ModPlayer.PreKill`（各组第一步）。
