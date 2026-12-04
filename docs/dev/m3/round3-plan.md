# M3 第三轮执行计划：剩余内容缺口与分组

> 条目 it_1b59ef57（初版），it_e05a9898（按 `docs/dev/m3/round3-plan-review.md` 修订：必改 10 条、建议 12 条全部落实，按指挥裁定取舍）。只写本文件，不改代码。
> 基线：初版 main `ad4039e`；修订 main `504e79b`（含 `Common/FrameClock.cs`，见 `docs/dev/m3/r4-frametime.md`）。
> 修订标记：正文里 `[评审 Mx]`、`[评审 Sx]` 标出改动来源。
> 依据：`docs/design/chosen-design.md` 第 4、5.1、5.2、5.3、5.4、7、8、11.1（M3 行）节；`docs/design/m3-systems.md`（v4，H3 及以前）；`docs/design/m3-glyph-combo.md`；`docs/dev/m3/` 下 s1–s5、s3c、g1–g4、r3-core、r3-tree、round2-*、codex-*、r4-hover 报告；`docs/dev/worktree-rules.md`；`docs/dev/m2/plan.md`；`Content/`、`Common/` 现有代码。
> 用户要求：修完当前反馈后一路做完 M3、M4、M5，中途不停，最后统一手测。所以本计划里**没有用户手测环节**，每轮只看编译、报告和只读评审；所有拿不准的事按第 5 节的推荐默认推进，不问用户。
> 标注：**【估算】**＝时长、张数、数值是作者估计；**【未核实】**＝原版机制凭记忆，动手前要反编译确认。
> 术语：chosen-design 里的"混"就是代码里的"乱"（`AspectRegistry.Chaos`），本文统一写"乱"。轮次用 **T0–T7**，避免和 m3-systems 的规则编号 R1–R8 混淆。

目录：0 一页结论 ｜ 1 缺口表 ｜ 2 分组 ｜ 3 秘仪批次与共用工具包 ｜ 4 美术清单与图录同步 ｜ 5 风险与先定的问题 ｜ 6 预算表

---

## 0. 一页结论

| 项 | 结论 |
|---|---|
| 已做完的 M3 部分 | 装订 8 档与重装订仪式（铅到银可达）、书槽 3→6、字序（页、诵、引、配伍反应）、字形 35 个、魔素合成树 1–3 层与研究桌合成页、秘银坩埚融合、镶嵌多孔与开孔·壹贰、能量链 R1–R3、阵心悬浮显示、图录全量改写 |
| 剩下的大块 | 10 个秘仪一个都没做；调律塔网、奥术林地、不谐潮、不谐地跨格扩散、光暗杂交、二元论研究都没做；m3-systems 的 H1–H3 阶段能力（印位字形、阶 4 晶体与特性、融晶/淬晶/铸符、符文片、镶嵌效果、调谐池、深池、乘区结构）都没做 |
| 轮次 | T0 底座（集成者，main）→ T1 竖切（枯荣轮转，1 人）→ T2 横向 7 组，分两波（每波 ≤ 4 组）→ T3 集成 → T4 秘仪第 1 批（2 人）→ T5 秘仪第 2 批（2 人）→ T6 只读评审 → T7 修复、打包、推送 |
| 竖切 | **枯荣轮转（世纪之花）**：二元论第 1 张笔记 → 暗亲本草药 → 杂交出枯荣花 → 丛林与腐化交界长出生·虚晶 → 地下丛林领域法阵 → 秘印 → 克制：钩索减速、触手少放。它就是 M3 的"门"（chosen-design 11.1）。门槛按原版：任一机械 Boss 之后 |
| 分组数 | T2 横向 **7 组**，分两波：第一波 T2-A 灵气经营、T2-B 奥术林地、T2-F 镶嵌效果；第二波 T2-C 不谐、T2-D 草药与二元论、T2-E 晶体与注魔、T2-G 字形 [评审 M9、S10] |
| 共用工具包缺口 | 克制要能"连到部件"（毁灭者体节、世纪花钩索、机械骷髅王手臂）、"瞄准选目标"、"弹幕按概率减量或偏移"、"事件里的秘印也能克制并按范围施加"。这四样在 T0 先补在 main；同时补调试器和研究解锁的登记口、编译锁 [评审 M7、M9] |
| 预计【估算】 | 墙钟约 43.5 小时，worker 时间约 81.5 小时（不含美术会话；比初版多出的是 T2 分两波和 T0 的登记口、编译锁） |
| 最大风险 | 10 个克制都靠原版 Boss 的弹幕和召唤来源判断。评审已反编译核对了世纪花、日食、双子、毁灭者、机械骷髅王、海盗、史莱姆皇后的来源（`round3-plan-review.md` 第 1、3.2 节），据此改了世纪花和日食的做法；旧日军团的水晶伤害路径、史莱姆皇后召唤后 `SetDefaults` 会不会把 `active` 重置还没核实，列为动手前先核的项。双子折射走"使用者客户端生成友方副本" |
| 阶段上限 | P0–H1 不变；新增 H2（三王后）1.42；H3 1.45 不变；环境区移到截断之外。这些 m3-systems 5.3.1 已定（Q3），但代码还没改，放在 T0 |

---

## 1. 缺口表

状态：**已做**＝代码里有且能走通；**部分**＝有一部分或有简化；**没做**＝代码里没有。"证据"写文件或报告。"归哪"写第 2 节的轮次或组。

### 1.1 chosen-design 11.1 的 M3 行

| # | 内容 | 状态 | 证据 | 还缺什么 | 归哪 |
|---|---|---|---|---|---|
| A1 | 二元论研究 | 没做 | 全仓库没有 "Dualism" 或"二元论"的研究 id；`docs/design/m3-systems.md:121` 指出设计只写了名字，没有内容 | 设计本身没有展开（见 5.2 #1）：按默认做成肉后的一组笔记，主题是光与影的对立，解锁光暗杂交、光晶和灵晶的地利融晶 | T1 第 1 张；T2-D 其余 |
| A2 | 字形到 35 个 | 部分 | `Common/Casting/Glyph.cs`：id 0–27 和 32–38，共 35 个，数量已到 chosen-design 的 35 | m3-glyph-combo 2.3 计划的 id 28–31（射线、环绕、召唤、相位）、39–44（6 个新效）、45–48（4 个印位）都没做；书没有印位槽 | T2-G |
| A3 | 注魔对称祭坛 | 部分 | 对称检查在 `Content/Ritual/RiteDiagram.cs`（M1 起）；制作类仪式管道（工件槽、`RiteOutput.Craft`、`Produce`）和七曜台在 `RiteCore.cs`、`RiteRecipes.cs`、`RiteParts.cs`（S3）；重装订 6 条、开孔 3 条已登记 | 没有"注魔"类配方：融晶 C1、地利融晶 C2、淬晶 C3、铸符 C6 都没有。按默认（5.2 #2）"注魔祭坛"就是七曜台上的这几条制作类仪式，不另做一种祭坛 | T2-E |
| B1 | 秘银坩埚 | 已做 | `Content/Alchemy/MithrilCrucible.cs`（r3-tree），4 种魔素、融合、服务器校验 | shortcut：没有"选哪一对"的界面，固定取 id 最小的一对 | 不做（M5 可选） |
| B2 | 光暗杂交 | 没做 | `Content/Alchemy/Garden.cs:23-29` 杂交表只有烟露草一条；`BiomeHerbs.cs` 只有地表、雪、沙、丛林、烟露草 5 行，没有神圣、腐化、猩红亲本 | 暗亲本（腐化/猩红）、光亲本（神圣）、枯荣花（生·虚，世纪花门要）、至少 1 个光系杂交 | T1 枯荣花与 1 个暗亲本；T2-D 其余 |
| B3 | 复合晶 | 部分 | `Common/Data/CrystalData.cs`：两个魔素槽、`HasPart`、`Satisfies`；`Common/Aspects/AspectRegistry.cs` 已登记 9 个复合（id 8–16）；`Content/Alchemy/Crystals.cs` 有熔晶、霜晶两条世界规则 | `MaxTier=3`，没有阶 4、没有 `Trait`（`CrystalData.cs:17`）；融晶 C1 没做；生·虚（世纪花）、乱·虚（不谐潮）两种秘仪阵核没有自然长法；R6"倾向优先于液体"没做（`Crystals.cs:24` 仍是液体优先） | T0 数据格式；T1 生·虚；T2-E 其余 |
| B4 | 镶嵌 2 孔 | 已做 | `Common/Data/InlayData.cs` v2（最多 3 孔）、`Content/Ritual/OpenSocketRite.cs` 开孔·壹贰（叁登记但 M4 才能做） | 效果表（镶嵌 G1–G8、U1–U10）、符文片都没做，见 1.2 | T2-F |
| C1 | 调律塔网与矿石再生 | 没做 | 只有灵桩 `Content/World/LeyItems.cs:139-206`；配置 `OreRegrowth` 已有但没人读（`ArcaneServerConfig.cs:64`） | 调律塔方块与 TE、塔间光线、光线经过的格灵气上升、天然石块上矿石缓慢再生、H3 的"塔把一片区域的倾向换成指定魔素" | T2-A |
| C2 | 奥术林地 | 没做 | 没有相关文件；配置 `ArcaneGroveRadius` 已有但没人读（`ArcaneServerConfig.cs:76`） | 林地祭坛（群系小仪式）、林地方块、扩张（半径 ≤ 80）、抗腐化、灵气偏高、少量林地生物 | T2-B |
| C3 | 不谐地扩散 | 部分 | `Content/World/DiscordLand.cs:26-37`：温和档能在不谐 ≥ 800 的格内转化；注释写明"标准档在 M2 等同温和，跨格扩散留到 M3" | 标准档的跨格扩散（`GlobalTile.RandomUpdate`，速度为原版蔓延的一半）、世纪花后高阶净化 | T2-C |
| C4 | 不谐潮 | 没做 | 没有事件文件；配置 `DiscordTide` 已有但没人读（`ArcaneServerConfig.cs:61`） | 触发条件、裂隙、刷怪、进度条、走调碎片、不谐怪（M2 只有 `DiscordWisp`）、小 Boss | T2-C |

### 1.2 m3-systems 的 H1–H3 阶段能力（第 5.2 节，H4/H5 属 M4，不在本表）

| # | 内容 | 状态 | 证据 | 还缺什么 | 归哪 |
|---|---|---|---|---|---|
| S1 | 装订 4 铜、5 汞、6 银的重装订仪式 | 已做 | `Content/Ritual/RebindRiteTiers.cs`、`Common/Casting/BindingStage.cs`、`Content/Research/M3cResearchIds.cs` | 魔化汞液按 shortcut 用普通配方（`Content/Alchemy/EnchantedMercury.cs`，s3c 报告"已知限制"），秘银坩埚已能融出雾，可以换回坩埚配方 | T2-E 顺手 |
| S2 | 书槽 5 槽（铜）/ 6 槽（银） | 已做 | `SpellBalance.SlotsNow(tier)`（S1） | — | — |
| S3 | 印位字形：回响（H1）、超载与转魔（H2）、契约（H3） | 没做 | `Glyph.cs` 没有 `GlyphKind.Seal`；`GlyphBook.cs` 没有印位字段 | 印位槽（存档、网络、拼装界面一格）、4 个印位字形 | T2-G |
| S4 | 新形态射线、环绕（H1），召唤、相位（H3），6 个新效 | 没做 | `Glyph.cs` id 28–31、39–44 空着 | 10 个链内字形与弹幕 | T2-G |
| S5 | 复杂书芯（阶 3＋特性）、阶 4 书芯 +12%（H2） | 没做 | `Common/Data/BookCore.cs:57` 的 `tierPart` 只到阶 3 | 阶 4 一档、特性对书芯的效果 | T2-E |
| S6 | 阶 4 晶体与 6 种特性（淬晶 C3） | 没做 | `CrystalData.MaxTier=3`；美术已画好：`docs/art/m3/Tier4/`、`docs/art/m3/Traits/` | 数据 v2（T0）；淬晶仪式、特性显示与效果（T2-E） | T0、T2-E |
| S7 | 融晶 C1（H1）、光晶与灵晶的地利融晶 C2（H3） | 没做 | `RiteKind` 里没有这几条（`RiteRecipes.cs:20-62`） | 三条制作类仪式 | T2-E |
| S8 | 符文片 R1–R6 与铸符 C6 | 没做 | `InlayData.cs` 留了 `InlayPieceKind.Rune` 但没有物品（`InlayGlobalItem.cs:30`）；美术已画好 `docs/art/m3/Runes/` | Boss 残片掉落、铸符仪式、6 个符文片物品与效果 | T2-E（残片、铸符）、T2-F（符文片物品与效果） |
| S9 | 镶嵌效果：通用 镶嵌 G1–G8，独特 U1–U3、U5–U10 | 没做 | `InlayGlobalItem.cs:30` 注释："a socket today only adds gear-zone %" | 效果表、触发限流、世界类消息 `InlayWorldRequest` | T2-F |
| S10 | 调谐池 R7、魔素进上游 R8 | 没做 | `Content/Mana/ManaPool.cs` 没有调谐槽；s2 报告"已知限制"写明留给 R7 | 调谐槽、同魔素耗魔 −10%、同倾向产出 ×1.2、悬停显示 | T2-A |
| S11 | 深池（H2，容量 3000，2 个调谐槽） | 没做 | 没有相关物品 | 升级件（默认工作台合成）、池存档 v2 | T2-A |
| S12 | 池旁回魔按阶段 2/4/6 | 没做 | `Common/Players/ArcaneLimits.cs:18` `MaxManaRegen=2f` 是编译期常量；用到它的有 5 处：`ManaPool.cs:39`（`const RegenPerSecond`）、`ManaPool.cs:206`、`:389`（`ClampManaRegen(RegenPerSecond)`，付池魔和给玩家回魔，必须同值）、`ArcaneLimits.cs:40`（`ClampManaRegen`）、`GlyphPlayer.cs:30`（施法耗魔预算） | 见 T0 0-4 [评审 M4] | T0 |
| S13 | 乘区结构：`Compose`、H2 档、区上限按阶段、环境区移出截断、`Env` 下限 −10% | 没做 | `Common/Players/ArcaneZones.cs`：四区相乘后一起截断，区上限是常量，没有 H2 档 | 第 6 节整张表 | T0 |
| S14 | 药剂区 H2 起的秘药 +8% | 没做 | `Content/Potions2/Potions2.cs` 只有 M2 的护心药剂等 | 1 种秘药 | T2-D |
| S15 | R5 节点与格倾向可以是复合魔素 | 没做 | `Content/World/AuraNodeSystem.cs:125` 存档时把魔素 id 钳到 `BaseCount-1`（复合会存成基础）；`:185` 生成时 `tendency >= BaseCount` 当随机基础 | 改成支持复合，读旧档不崩；塔改倾向（T2-A）和塔旁取魔素（T2-E）都要它 [评审 M10] | T2-A 第一步 |
| S16 | 多孔选择界面（取放指定孔） | 没做 | s5 报告"已知限制"：只能放第一个空孔、取最后一个 | 默认不做（5.2 #9） | 不做 |
| S17 | 开孔·贰"钴或钯锭任选" | 部分 | s5 报告：固定成钴锭 | `Offerings` 不支持"任选一种"，默认保持（5.2 #10） | 不做 |

### 1.3 10 个秘仪（chosen-design 5.1、5.2、5.3、5.4）

现状：**10 个全部没做**。`Content/Ritual/Signatures.cs` 只登记了 M1 两个，M2 的签名在各秘仪目录里登记；M3 的 Boss 一个都没有签名，`RiteKind` 没有号位，`ResearchData.Npcs`/`BossClues` 没有这几个 Boss 的扫描条目，图录 `arcana` 分类没有这几页（`CodexData.Rites.cs`）。

| # | 目标 | 秘印 / 镇印 | 签名（默认） | 形（复用的基座） | 克制手段 | 产物类 | 状态 | 批次 |
|---|---|---|---|---|---|---|---|---|
| 1 | 世纪之花 | 枯荣轮转 | 生·虚 | 领域（重岩基座） | 减速钩索（K1）＋触手少放（拦召唤，只挡转阶段放出的一批和专家补刷） | 秘印 | 没做 | **T1 竖切** |
| 2 | 毁灭者 | 锈蚀雨 | 土·水 | 领域（重岩基座） | 标记增伤（体节护甲）＋探测器少放一些 | 秘印 | 没做 | T4-a |
| 3 | 机械骷髅王 | 齿轮卡锁 | 律·土（登记在本体 127） | 封锁（锁链桩） | 减速（只一只手臂，瞄准选） | 秘印 | 没做 | T4-a |
| 4 | 史莱姆皇后 | 碎晶音叉 | 乱·律 | 爆发（三角基座） | 拦召唤（水晶史莱姆）＋弹幕减半 | 秘印 | 没做 | T4-b |
| 5 | 通用领域 | 领域（基础版） | 无签名 | 领域（重岩基座） | 无，只通用效果 | 秘印 | 没做 | T4-b |
| 6 | 双子魔眼 | 双镜棱光 | 火·律 | 镜像（镜面基座） | 激光眼的激光被棱镜折回 | 秘印 | 没做 | T5-a |
| 7 | 日食 | 伪日轮 | 火·律（登记在蛾魔 477） | 镜像（镜面基座） | 拦召唤：蛾魔产蛋被拦（477→478，一半） | 秘印 | 没做 | T5-a |
| 8 | 海盗入侵 | 海雾帷 | 水·风（登记在飞翔荷兰人 491） | 领域（重岩基座） | 拦弹幕：炮（492）射的炮弹（240）落点偏移 | 镇印 | 没做 | T5-b |
| 9 | 旧日军团 | 守晶叠阵 | 律·土 | 封锁（锁链桩） | 护盾（第一波对水晶伤害 −50%） | 镇印 | 没做 | T5-b |
| 10 | 不谐潮 | 调律长鸣 | 乱·虚 | 领域（重岩基座） | 拦召唤（裂隙刷怪 −40%） | 镇印 | 没做 | T5-b（要 T2-C 的事件） |

全部复用 M1/M2 已有的四种基座，不加新的法阵基座（美术少、`RitePartKind` 不用改）。同一种基座对应多条配方时，`RiteDiagram.PickRecipe` 靠工件、阵核、天时地利区分，M2 的封锁形已经两条共用（`BrokenPathRite.cs:102`）。T0 要保证同形配方能分开：领域形有 M1/M2 的 4 条（重山印、炉心篝火、安眠香云、朱月潮汐）加本轮 5 条，镜像形有镜光帷幕加本轮 2 条（见 T0 0-3）。

签名一律登记在**母体**上（机械骷髅王＝127，日食＝蛾魔 477，海盗＝飞翔荷兰人 491），部件和事件怪通过 K1/K4 跟着母体走；"不叠""适应"按母体算 [评审 S3]。

---

## 2. 分组

### 2.1 通用规则（每个 worker 的任务说明里都写上）

- **worktree**：`git worktree add ..\ArcaneResonance-wt\<代号>\ArcaneResonance m3/<分支>`。末级目录必须叫 `ArcaneResonance`（`docs/dev/worktree-rules.md`）。收尾跑 `powershell -ExecutionPolicy Bypass -File tools\check_mods_folder.ps1`。
- **编译**：组内只看 `dotnet build --no-incremental` 的 `error CS`/`warning CS` 为 0，报告写编译开始时间。所有 worktree 都打包到同一个 `Mods\ArcaneResonance.tmod`，所以**编译一律走 T0 写的锁脚本** `powershell -ExecutionPolicy Bypass -File tools\build_locked.ps1`（同一时刻只有一个组在编译，拿不到锁就等），不直接调 `dotnet build`。真正给用户的包只由集成者在 main 打 [评审 M9]。
- **只改本组的文件**。共用文件只许集成者改，本组需要的写进报告"需集成"一节。
- **登记式**：秘仪配方 `RiteRecipes.Register`、签名 `Signatures.Register`、克制规则 `CounterKit.*`、研究笔记（`ResearchData.RegisterNote`）、研究解锁（`ResearchData.RegisterUnlock`）、扫描条目（`ResearchData.AddNpcPoints/AddBossClue/AddItemClue`）、调试器动作（`ArcaneDebugger.RegisterAction(name, Action<Player>)`，例如本组的"全套"）都在本组目录的 `ModSystem.OnModLoad` 里登记，不改中心表。这些登记口都由 T0 先做好，所以 T1 和每个 T2 组能在自己分支上完成验收，不用等集成者 [评审 M7]。
- **文本**：每组新建自己的语言文件 `Localization/zh-Hans_Mods.ArcaneResonance.M3<字母>.hjson` 和 `Localization/en-US_Mods.ArcaneResonance.M3<字母>.hjson`（中英同键，根键照主文件的层级写，仓库已有 `…F1.hjson` 的先例），只改自己的这两个文件，不碰主文件和 `Codex.hjson`。tML 按文件名取键前缀（`Common/F1Text.cs` 的注释），所以本组的普通文本键是 `Mods.ArcaneResonance.M3<字母>.*`，代码照 `F1Text` 的写法读。图录文案另建 `…_Mods.ArcaneResonance.Codex.M3<字母>.hjson`，键是 `Codex.M3<字母>.Entries.<id>.*`；T0 给 `CodexEntry` 加一个 `.TextPrefix(...)`，M3 组的页读自己的前缀，M2 的页照旧读 `Codex.Entries`（T0 用一个测试页确认 tML 能同时加载两份同前缀根的文件）。tML 进游戏会改写这些文件（见 `8bf48a8`），集成者合并后打一次包再看差异。中文照 `docs/design/copy-style.md` [评审 S8]。
- **悬停行**：新方块的 `MouseOver`（和 `MouseOverFar`）里调 `HoverLine.Remember()`，否则 240 Hz、帧跳过关时悬停文字会一帧有一帧没有（`docs/dev/m3/r4-hover.md`）。T6 逐类核对 [评审 M5]。
- **按刻推进**：计时、年龄、生成粒子、拖尾、平滑这些状态只在游戏刻里推进（`AI`、`PostUpdate*`、`UpdateUI`），`Draw`/`PreDraw` 里只读状态。界面计时用 `FrameClock.UiTick`；画面上随速度变化的转动用 `FrameClock.RealDelta`；鼠标在本 mod 面板上用 `FrameClock.HoldMouse`（`Common/FrameClock.cs`，规则见 `docs/dev/m3/r4-frametime.md`）。不用绘制帧计数 [评审 M5]。
- **图录**：每加一样东西都要有图录页（第 4.2 节）。本组的页写在 T0 建好的 `Content/Codex/CodexData.M3<字母>.cs` 里（每组一个文件，方法桩 T0 已接进 `CodexData.Register`）。每个新页都要写"由哪页的 `See` 引出"，否则按图录三态规则它永远不出现 [评审 S9]。
- **联机**：报告里每个新系统写一句"谁算数、谁同步"（chosen-design 10.2：弹幕客户端权威；世界数据、TE、Boss 状态服务器权威）。
- **原版机制**：动手前用 ilspycmd 反编译对照 tML 1.4.4.9 的 `tModLoader.dll`，把依据（方法名、aiStyle、弹幕/NPC id）写进报告。对不上就写实际做法。
- **特效**：炫，多粒子、几何法阵、贴图都可以；大法阵画在 NPC 后面、只画线；粒子数走 `FxQuality.Particles`；亮度走 `FxSafety.Intensity`；不挡怪和敌弹；跟人走的特效用 `FxParticle.Follow`，不在移动的东西身上生成世界粒子。
- **编码**：新 `.cs`/`.md`/`.hjson` 用 UTF-8 无 BOM、CRLF、0 裸 LF；改已有文件保持它原来的 BOM 状态；写文件用 `UTF8Encoding($false)`。PowerShell 变量名不要只差大小写，函数别叫 `Rd`；含中文的 `.ps1` 要带 BOM。
- **提交**：在本分支提交，前缀 `M3-<代号>：`，简短中文；只 `git add` 自己的路径；不推送；不进游戏。报告写 `docs/dev/m3/t<轮>-<代号>.md`，单列 `shortcut` 清单。
- 超出预计时长 50% 就报 `question`，写清做到哪、还剩什么。

### 2.2 T0 底座（集成者，在 main 上做；阻塞后面所有轮）

开工条件：main 工作区干净（`git status` 为空），另外两个聊天的改动已经提交。预计【估算】5 小时（比初版多了编译锁、登记口、特性表、选配方矩阵）。

| # | 内容 | 文件 | T0 之后归 |
|---|---|---|---|
| 0-0 | 编译锁 `tools\build_locked.ps1`：取一个锁文件（`%TEMP%\ArcaneResonance.build.lock`，内容写持有者 worktree 与开始时间；超过 30 分钟的旧锁视为失效），拿到后在当前目录跑 `dotnet build --no-incremental`，结束删锁；含中文就带 BOM。T0 报告记一次单组编译的耗时和峰值内存 [评审 M9] | `tools/build_locked.ps1`（新） | 冻结 |
| 0-1 | 共用工具包补 4 样（第 3.2 节 K1–K4） | `Content/Ritual/Counters/CounterKit.cs`、`CounterKitRuntime.cs`、新 `CounterLinks.cs`；`Content/Ritual/SigilSystem.cs`、`SigilItemBase.cs`、`RitualMsg.cs`（`SigilCast` 加瞄准点） | 冻结，只有集成者改 |
| 0-2 | `RiteKind` 一次预留：73–79 制作类（`Fuse`=73、`GeoFuseLight`=74、`GeoFuseSpirit`=75、`Quench`=76、`ForgeRune`=77）；80–89 M3 秘仪（世纪花 80、毁灭者 81、机械骷髅王 82、史莱姆皇后 83、通用领域 84、双子 85、日食 86、海盗 87、旧日军团 88、不谐潮 89）；96 林地祭坛 | `Content/Ritual/RiteRecipes.cs`（只加枚举值） | 冻结 |
| 0-3 | `PickRecipe` 改步骤顺序（现状：`RiteDiagram.cs:183-215` 已有"祭品齐全"`HasOfferings`，但排在最后，前面的 `CoreOk` 收窄会先把没有 `CoreOk` 的 M1 配方筛掉；毁灭者的 土·水 阵核会让重山印再也布不出来，火·律阶 3 阵核会让镜光帷幕被选成双镜棱光）。新顺序：WorkFilter → **祭品齐全** → `CoreOk` 通过 → 拒绝 `CoreOk` 的去掉 → 天时 → 地利；每步收窄后为空就跳过这一步。通用领域最后注册，它的 `CoreOk` 排除"任何已登记签名的秘仪会接受的阵核"（只在没有别的配方可选时才被选中）[评审 M3] | `Content/Ritual/RiteDiagram.cs`、`Content/Ritual/RiteRecipes.cs`（注册顺序说明） | 冻结 |
| 0-4 | 乘区结构与阶段表（第 6 节）：`ArcaneZones.Compose(body, gear, potion, env, magic)`、H2 档、区上限按阶段、`Env` 下限 −0.10。回魔：`ArcaneLimits.MaxManaRegen` 改成按阶段的 `static float` 属性（P0–P2 2、H1 4、H3 6），`ManaPool.RegenPerSecond` 从 `const` 改成 `static float` 属性，5 处一起改：`ManaPool.cs:39`、`:206`、`:389`、`ArcaneLimits.cs:40`（`ClampManaRegen` 读属性）；`GlyphPlayer.cs:30`（施法耗魔预算）**保持常量 2，不跟阶段走**，改成读新常量 `ArcaneLimits.CastBudgetRegen=2f`，因为设计（m3-systems 5.3.3）只让池旁回魔分阶段 [评审 M4]。伤害调用点 `SpellCaster.DamageZone`、`InlayGlobalItem.ModifyWeaponDamage`、`CircleAmpGlobal` 改调 `Compose` | `Common/Players/ArcaneZones.cs`、`ArcaneLimits.cs`；`Content/Mana/ManaPool.cs`、`Content/Glyphs/GlyphPlayer.cs`、`Content/Glyphs/SpellCaster.cs`、`Content/Inlay/InlayGlobalItem.cs`、`Content/Glyphs/CircleAmpGlobal.cs` | 前两个归集成者；其余归各自的组 |
| 0-5 | `CrystalData` v2：`Trait`（1 字节）、阶 1–4、`MaxGrowTier=3`、网络 5 字节、`Equals` 加 `Trait`；生长仍到阶 3 结束（`Crystals.cs` 读 `MaxGrowTier`）。**冻结的特性表** `Common/Data/CrystalTrait.cs`：`enum CrystalTrait : byte { None, Resonance, Fixation, PoolDraw, Loop, Radiance, Heft }`，每个值的内部名、本地化键、图标路径（`docs/art/m3/Traits/` 复制进 `Content/`），以及 m3-systems 5.6.7 特性表三列的全部数值常量（书芯列、镶嵌列、阵核列）。T2-E 只实现书芯列和阵核列，T2-F 只实现镶嵌列，两组都只读这个文件 [评审 M6] | `Common/Data/CrystalData.cs`、新 `Common/Data/CrystalTrait.cs`、`Content/Alchemy/Crystals.cs` 一行 | `CrystalData.cs` 归 T2-E；`CrystalTrait.cs` 冻结 |
| 0-6 | 研究：`ResearchData.RegisterNote(note)`、`ResearchData.RegisterUnlock(noteId, params string[] ids)`（解锁表的登记口，取代各组改 `M2Unlocks.cs`）[评审 M7]、扫描登记函数 `ResearchData.AddNpcPoints/AddBossClue/AddItemClue`；`ResearchIds` 一次加 M3 前缀 `A.M3d.`（二元论）、`A.M3s.`（印位与新字形）、`B.M3h.`（草药）、`B.M3x.`（晶体与注魔）、`B.M3i.`（镶嵌效果）、`B.M3e.`（池）、`C.M3t.`（塔）、`C.M3g.`（林地）、`C.M3d.`（不谐）、`C.M3r.`（秘仪） | `Content/Research/ResearchData.cs`、`Common/Research/ResearchIds.cs` | `ResearchData.cs` 归集成者；各组 id 常量写在自己目录 |
| 0-7 | 网络号段：K1–K4 用 192–195；T2-A 196–199；T2-B 200–201；T2-C 202–205；T2-E 206–207；T2-F 208–209；T2-G 210–211；**M3 秘仪共用 212–213**：一条 `ArcanaMsg.Event`（服务器 → 客户端）、一条 `ArcanaMsg.Request`（客户端 → 服务器），包里第一个字节是 `RiteKind`，第二个是秘仪自己的子类型，各秘仪在自己目录登记子类型处理函数；**214–254 留给 M4/M5**（M4 还有 13 个秘仪、终极字形、天穹仪式，也走同一条秘仪消息）[评审 S7]；`ArcaneNet` 加常量和注释 | `Common/Net/ArcaneNet.cs`、新 `Content/Ritual/ArcanaNet.cs`（子类型分发） | 冻结 |
| 0-8 | 接口桩：`Common/Aura/TuningTowers.cs`（`TryNearest(Point tile, int range, out TowerInfo)`、`TendencyAt(Point cell)`）；`Common/World/DiscordTideState.cs`（`bool Active`、`float Progress`、`event Action Started/Ended`）；`Common/World/GroveQuery.cs`（`bool InGrove(Point tile)`）；符文片物品名表 `Common/Data/RuneNames.cs`（6 个内部名，T2-E 的铸符按名字找 T2-F 的物品） | 新文件 | 函数体归 T2-A、T2-C、T2-B、T2-F |
| 0-9 | 调试器：登记口 `ArcaneDebugger.RegisterAction(string name, Action<Player> act)`（登记的动作出现在调试器模式列表末尾，联机走现有 `DebugAction` 消息，只在 `DebugTools` 开时执行）[评审 M7]；T0 自己登记 M3 通用模式：设世界进度（任一机械 Boss、三机械 Boss、世纪花）、召唤 M3 Boss（史莱姆皇后、双子、毁灭者、机械骷髅王、世纪花）、开始事件（海盗、日食、旧日军团、不谐潮）、"在脚下种一颗指定魔素与阶的晶体" | `Content/Debug/ArcaneDebugger.cs` | 冻结；各组的"全套"在自己目录登记 |
| 0-10 | 图录：建 7 个空的 `CodexData.M3A.cs`…`CodexData.M3G.cs`，再给 10 个秘仪各建一个空的 `CodexData.M3Arcana.<名>.cs`（T4/T5 两个 worker 同时写图录也不撞文件），都在 `CodexData.Register` 里接上；`CodexEntry.TextPrefix(...)`（见 2.1 文本规则），用一个测试页确认能读到组文件的键 | `Content/Codex/CodexData.cs`、`CodexEntry.cs`、`CodexText.cs`＋新文件 | 每个 `M3x` 文件归对应的组；其余冻结 |
| 0-11 | 提交 `M3-T0：底座（工具包、号段、乘区、晶体 v2、登记口、编译锁）`；打包；跑 `check_mods_folder.ps1`；写 `docs/dev/m3/t0-base.md`（号段表、`RiteKind` 表、前缀表、接口签名、编译耗时与内存、选配方矩阵） | — | — |

T0 验收：
1. 编译 0 错误 0 警告。
2. M2 全部秘仪的克制规则在新工具包下行为不变（报告逐条列出 `CounterKit` 旧调用点没改签名）。
3. `ArcaneZones` 改动后 P0–H1 的 `StageCap` 和各区上限与旧代码相同；报告列第 6.1 表，含"终值最大"一列 [评审 S11]。
4. **选配方矩阵** [评审 M3]：一张"基座 × 阵核 × 天时 × 背包"的表，领域形（M1/M2 的 4 条＋本轮 5 条）和镜像形（3 条）逐格写出会选哪条。本轮的配方还没写，T0 先用各配方的参数表（第 3.1 节）登记桩配方跑一遍，桩配方不进提交；T4/T5 每个 worker 把自己的配方加进矩阵再跑一遍。至少包括：土·水阵核＋重岩基座＋晴天＋只带重山印祭品 → 重山印；同阵核＋雨夜地下＋带锈药 → 锈蚀雨；火·律阶 3＋镜面基座＋夜晚地表＋只带玻璃紫水晶 → 镜光帷幕；同上＋带光明之魂 → 双镜棱光；任意阶 2 晶体＋重岩基座＋只带石块和草药 → 通用领域。
5. `tools\build_locked.ps1` 两个终端同时跑，第二个等第一个结束才开始。

### 2.3 T1 竖切：枯荣轮转（1 个 worker，按顺序）

分支 `m3/t1-slice`，worktree `..\ArcaneResonance-wt\t1\ArcaneResonance`。从 T0 之后的 main 开。预计【估算】4–5 小时。
目标：从"刚打完任一机械 Boss 的角色"到"世纪花钩索变慢、触手少放"的最短链路全部能走，其余 M3 内容一概不做。

| 步 | 内容 | 只许改 | 依赖 |
|---|---|---|---|
| 1 | 二元论第 1 张笔记"晨昏二分"（固定棋盘，锚点生、虚、光），出现条件按原版世纪花球茎的条件：任一机械 Boss 之后（`NPC.downedMechBossAny`，变量名动手前核）；完成后解锁枯荣花杂交说明、生·虚晶提示、枯荣轮转秘仪（领域法阵图 M1 已有） | 新 `Content/Research/Dualism/**`（id 常量、笔记登记） | T0 0-6 |
| 2 | 暗亲本"蚀心苔"（腐化草、猩红草上野生；虚 2 乱 1）；杂交 藤心 × 蚀心苔 → 枯荣花（生 2 虚 1，只能杂交得到） | `Content/Alchemy/BiomeHerbs.cs`（加 2 行）、`Content/Alchemy/Garden.cs`（`Cross` 加 1 条）——竖切例外 | — |
| 3 | 生·虚晶：地下层、晶种在丛林草或泥上、6 格内有腐化或猩红方块 → 主魔素生、第二魔素虚；放在熔晶规则之后、液体规则之前判。报告写清这条规则在 `ReadMainAspect` 里的位置，T2-E 照搬 [评审 M8] | `Content/Alchemy/Crystals.cs`——竖切例外 | T0 0-5 |
| 4 | 秘仪"枯荣轮转"：领域形，重岩基座每侧 ≥ 2；阵核要 `Signatures.Match` ≥ 2；祭品枯荣花 ×3、叶绿锭 ×5、骨头 ×30（骸骨药剂占位，T2-D 做好后 T3 换）；任何时间；地利＝地下丛林（阵心在 `ZoneJungle` 且低于 `worldSurface`）；60 秒；产出秘印 | 新 `Content/Ritual/Arcana/Withering/**` | T0 0-2、0-3 |
| 5 | 通用效果：20 秒枯荣领域，半径 25 格；玩家一侧每秒回血（秘印短时效果，不进 7.4 回血上限）、敌人一侧枯萎掉血；对植物类敌人加倍（名单写在本目录）；对 Boss 总伤害 ≤ 最大生命 6%（`ArcanaBossCap`） | 同上 | — |
| 6 | 克制：世纪花签名生·虚（生固定，随机池 2 个），领域形，15 秒。按评审反编译结果（`round3-plan-review.md` M1：钩索 263 开战第一刻生成 3 只；触手 264 在进二阶段那一刻一次生成 8 只，之后只有专家模式在少于 8 只时每刻 1/60 补；两者来源都是世纪花本体的 `GetSource_FromAI`）[评审 M1]：① **钩索**：`Slow(263, buff, 0.65)`，K1 把世纪花的克制连到钩索，`isPart` 判法写成"生成来源是这只世纪花"（`realLife` 对钩索不成立）；② **触手**：`SummonBlock(Plantera, buff, 264, 0.5f)` 直接挂在世纪花本体上，**不带 `When`**，不用 K1。图录和克制台词写"只挡转阶段时放出的那一批和专家模式的补刷"——所以玩家要在快进二阶段时放秘印 | 同上 | T0 0-1（K1） |
| 7 | 图录：`arcana.plantera` 新页（由 `arcana.overview` 和 `herbs.biome` 的 `See` 引出），`herbs.biome` 和晶体页各加一句；文案写进本组的 `…Codex.M3Arcana.hjson`（中英） | `Content/Codex/CodexData.M3Arcana.Withering.cs`、`Localization/*_Mods.ArcaneResonance.Codex.M3ArcanaWithering.hjson`、`Localization/*_Mods.ArcaneResonance.M3ArcanaWithering.hjson` | T0 0-10 |
| 8 | 调试器"枯荣全套"（两株亲本种子、枯荣花、生·虚晶、重岩基座 4、祭品）用 `ArcaneDebugger.RegisterAction` 在本目录登记；笔记解锁用 `ResearchData.RegisterUnlock` 在本目录登记 [评审 M7] | `Content/Ritual/Arcana/Withering/**`、`Content/Research/Dualism/**` | T0 0-6、0-9 |
| 9 | 报告 `docs/dev/m3/t1-slice.md`：反编译依据；**实测减钩索速度会不会同时拖慢世纪花本体**（本体移动读的是钩索的质心，评审 M1 ③），会拖慢就把钩索系数调到 0.8 并写进报告；最短手测路径 | — | — |

T1 之后的归属：`BiomeHerbs.cs`、`Garden.cs`、`Content/Research/Dualism/**` 归 T2-D；`Crystals.cs` 归 T2-E；`Content/Ritual/Arcana/Withering/**` 冻结（只有集成者修 bug）。

T1 验收：
1. 编译 0 错误 0 警告，提交 `m3/t1-slice`，集成者 `--no-ff` 合进 main。
2. 报告写明三个原版 NPC 的反编译依据（AI 方法、召唤时的 `IEntitySource`）。
3. 用本分支自己的调试器动作 10 分钟内能走完（不等集成者）：设"任一机械 Boss" → 种两株亲本得枯荣花种子 → 交界处长生·虚晶（或用"在脚下种晶体"） → 地下丛林布阵 → 召唤世纪花 → 快进二阶段前放秘印 → 头顶浮出克制台词，钩索变慢，转阶段放出的触手少一半。
4. 用别的阵核（例如 M1 火·律晶）做一次：只出残印，没有克制。
5. 联机检查点：第二个客户端中途进服，能看到领域和克制台词。
6. 新方块和秘印的悬停行在 240 Hz、帧跳过关时不闪（调了 `HoverLine.Remember()`），领域特效在 60/240 Hz 下速度一样。

### 2.4 T2 横向 7 组（分两波，每组一个 worktree）

从 T1 合并后的 main 开分支。组间依赖全部走 T0 的接口桩，没有组要等另一组的代码。

**两波** [评审 M9]：所有 worktree 打包到同一个 `Mods\ArcaneResonance.tmod`，编译要排队（`tools\build_locked.ps1`），本机七组并行编译的内存也没测过，所以每波最多 4 组。

| 波 | 组 | 为什么这样排 |
|---|---|---|
| 第一波 | T2-A 灵气经营、T2-B 奥术林地、T2-F 镶嵌效果 | 三组互不依赖；T2-A 的调律塔和 T2-B 的林地是第二波 T2-E、T2-C 要读的接口，先做出真实实现，第二波能实测；T2-F 的符文片物品先有，T2-E 的铸符能在分支上测 |
| 第二波 | T2-C 不谐、T2-D 草药与二元论、T2-E 晶体与注魔、T2-G 字形 | 第一波合进 main 后从新的 main 开分支 |

第一波合并（T3 前半）后再开第二波；T0 报告里的单组编译耗时和内存如果显示 4 组也吃紧，第二波拆成 2＋2。

| 组 | 范围 | 只许改 | 依赖 | 预计【估算】 | 验收（分支、提交） |
|---|---|---|---|---|---|
| **T2-A 灵气经营** | 第一步：`AuraNodeSystem.cs` 改成节点和格倾向可以是复合魔素（`:125` 存档不再钳到基础、`:185` 生成时认复合），读旧档不崩 [评审 M10]；调律塔（2×4 方块＋TE，立在节点 8 格内）；塔间光线（两塔 ≤ 60 格且同在一条灵脉上才连）；光线经过的格灵气 +150 上限、每 5 秒 +2（走 `AuraSystem.RaiseBase` 等公开接口，不改 `Common/Aura/**`）；矿石再生（只在天然石块上、每塔每游戏日 ≤ 20 格、只长本阶段及以下的矿，读 `OreRegrowth`）；H3 起塔可放一颗晶体，把半径 3 格（灵气格）的倾向换成晶体魔素；调谐池 R7、R8；深池升级件（工作台）；池存档 v2；`TuningTowers` 桩的函数体；HUD 显示塔光线与调谐 | 新 `Content/World/Tuning/**`；`Content/World/AuraNodeSystem.cs`；`Common/Aura/TuningTowers.cs`；`Content/Mana/**`；`Content/Ritual/AuraHud.cs`；`Content/Codex/CodexData.M3A.cs`；本组两份 hjson | T0 0-4、0-7、0-8 | 5.5 小时 | 分支 `m3/t2-a`，前缀 `M3-T2A：`，报告 `docs/dev/m3/t2-a.md`；验收加"复合倾向的节点存读档后不变" |
| **T2-B 奥术林地** | 林地祭坛（群系小仪式，`RiteKind` 96，登记式；祭品用原版材料＋魔力，默认"生"阵核）；林地草、林地石、林地叶块、林地墙 4 种方块；从祭坛向外逐步转化天然方块，半径 ≤ `ArcaneGroveRadius`（默认 80）；林地格灵气自然值 +200（走 `AuraSystem` 公开接口）；`ModBiome`（音乐用原版森林）；2 种林地生物（1 种小动物、1 种不攻击人的灵光）；可逆（拆祭坛后停止扩张，已转化的方块保留，净化法阵可转回）；`GroveQuery` 桩的函数体。"林地内原版腐化、猩红、神圣不蔓延"：先反编译原版蔓延有没有可拦的钩子，有就做，没有就记 shortcut；**本 mod 不谐地不进林地由 T2-C 自己读 `GroveQuery` 判断，本组不碰** | 新 `Content/World/Grove/**`；`Common/World/GroveQuery.cs`；`Content/Codex/CodexData.M3B.cs`；本组两份 hjson | T0 0-2、0-7、0-8 | 5.5 小时 | 分支 `m3/t2-b`，前缀 `M3-T2B：`，报告 `t2-b.md` |
| **T2-C 不谐** | 第一步：`DiscordProtection.cs` 把调律塔和林地祭坛的周围加进保护范围；不谐地标准档跨格扩散（`GlobalTile.RandomUpdate`，先查白名单 `bool[]`，速度为原版蔓延一半，肉前不扩散，保护范围照旧；林地内不扩散，读 `GroveQuery`）；世纪花后的高阶净化（净化法阵半径 ×2）；**不谐潮事件**：触发＝肉后、全世界不谐 ≥ 300 的格占已探索格 ≥ 8%（或调试器）、每 5 游戏日最多一次、读 `DiscordTide`；裂隙（NPC，3–5 个，在不谐地上开），4 种不谐怪＋1 个小 Boss"走调者"，进度条（击杀数），奖励走调碎片；`DiscordTideState` 桩的函数体 | `Content/World/Discord*.cs`（6 个已有文件）；新 `Content/World/DiscordTide/**`；`Common/World/DiscordTideState.cs`；`Content/Codex/CodexData.M3C.cs`；本组两份 hjson | T0 0-7、0-8；第一波合并 | 6 小时 | 分支 `m3/t2-c`，前缀 `M3-T2C：`，报告 `t2-c.md` |
| **T2-D 草药与二元论** | 二元论其余笔记（共 3 张：晨昏二分已在 T1，加"光之律""影之腐"，解锁光暗杂交全部、光晶与灵晶的地利融晶、秘药）；光亲本"圣辉兰"（神圣草，光系；魔素火 1 律 2，光晶要用）、猩红亲本"赤脉藤"；光系杂交 1 种"晨星花"（圣辉兰 × 风铃草）；**净化类草药"净心草"**（不谐潮秘仪的祭品，先查 M2 有没有同类物品，有就复用、不新做）[评审 S12]；M3 秘仪要的 4 种药剂：锈药（毁灭者）、雾气药剂（海盗）、护卫药剂（旧日军团）、骸骨药剂（世纪花，换掉 T1 的骨头占位）；秘药（药剂区 +8%，H2 起，取最高）；药剂的坩埚配方用登记口写在本组目录（没有登记口的写进报告，集成者加） | `Content/Alchemy/BiomeHerbs.cs`、`Garden.cs`、`Herbs.cs`、`HerbTileBase.cs`；`Content/Potions2/**`；`Content/Research/Dualism/**`；`Content/Codex/CodexData.M3D.cs`；本组两份 hjson | T0 0-6；T1 合并 | 5 小时 | 分支 `m3/t2-d`，前缀 `M3-T2D：`，报告 `t2-d.md` |
| **T2-E 晶体与注魔** | R6 倾向优先，`ReadMainAspect` 新顺序：① 熔晶规则 → ② **生·虚（丛林土＋6 格内腐化/猩红，T1 加的，照搬位置）** → ③ 4 格内有节点或调律塔取其魔素 → ④ 液体 → ⑤ 格倾向 → ⑥ 土壤；第二魔素"浓灵气→律"保留；读 `TuningTowers` [评审 M8]；乱·虚晶（只在不谐地方块上长，`Dissonance.IsDiscordTile`）；制作类仪式 C1 融晶、C2 地利融晶（光、灵）、C3 淬晶（阶 4＋6 种特性）、C6 铸符；Boss 残片 5 种（史莱姆皇后、双子、毁灭者、机械骷髅王、世纪花）＋石巨人 1 种，`GlobalNPC.ModifyNPCLoot` 掉落；特性的提示与图标、阶 4 贴图（`docs/art/m3/Tier4/`）；复杂书芯与阶 4 书芯 +12%（`BookCore.tierPart`）；特性的**书芯列和阵核列**（数值读 T0 冻结的 `CrystalTrait.cs`）；魔化汞液换回秘银坩埚配方 | `Content/Alchemy/Crystals.cs`、`ArcaneCrystal.cs`、`EnchantedMercury.cs`；`Common/Data/CrystalData.cs`、`BookCore.cs`；新 `Content/Ritual/Craft/**`；`Content/Codex/CodexData.M3E.cs`；本组两份 hjson | T0 0-2、0-5、0-8；T1 合并；第一波合并（调律塔、符文片物品） | 6 小时 | 分支 `m3/t2-e`，前缀 `M3-T2E：`，报告 `t2-e.md`；验收加"调试器在丛林交界处种一颗，长出生·虚晶" |
| **T2-F 镶嵌效果** | 效果表：通用 镶嵌 G1–G8，独特 U1–U3、U5–U10（U4 搁置）；"同效果不叠""每秒 ≤ 6 次触发"（客户端自限＋服务器再限）；世界类 U3、U7 的 `InlayWorldRequest`；6 个符文片物品（`docs/art/m3/Runes/`，内部名照 `RuneNames.cs`）与效果 R1–R6；镶嵌提示逐孔写效果；特性的**镶嵌列**（数值读 `CrystalTrait.cs`） | `Content/Inlay/**`；`Common/Data/InlayData.cs`；`Content/Codex/CodexData.M3F.cs`；本组两份 hjson | T0 0-5、0-7、0-8 | 5 小时 | 分支 `m3/t2-f`，前缀 `M3-T2F：`，报告 `t2-f.md` |
| **T2-G 字形** | 印位槽（书存档 v5、网络、拼装界面行首一格，`GlyphKind.Seal`）；4 个印位：回响（H1）、超载、转魔（H2）、契约（H3）；4 个形与增：射线、环绕（H1）、召唤、相位（H3）；6 个新效：霜凝、雾隐、晶刺、腐朽、雷殛、灵缚（对应新复合魔素，具体效果本组定，伤害中性，只做控制和配伍）；符文图加 14 帧；研究门槛按阶段 | `Content/Glyphs/**`（含 `UI/**`）；`Common/Casting/**`；`Content/Codex/CodexData.M3G.cs`；本组两份 hjson | T0 0-4、0-6 | 6 小时 | 分支 `m3/t2-g`，前缀 `M3-T2G：`，报告 `t2-g.md` |

每组的"本组两份 hjson"是 `Localization/zh-Hans|en-US_Mods.ArcaneResonance.M3<字母>.hjson` 加 `…Codex.M3<字母>.hjson`（2.1 文本规则）。每组的验收都包括：本分支自己的调试器"全套"动作能走完报告里的手测路径；新方块悬停行在 240 Hz 不闪。

**文件不重叠核对**（T2 期间）：

| 文件或目录 | 唯一拥有者 |
|---|---|
| `Content/World/Tuning/**`、`Content/World/AuraNodeSystem.cs`、`Content/Mana/**`、`Content/Ritual/AuraHud.cs`、`Common/Aura/TuningTowers.cs` | T2-A |
| `Content/World/Grove/**`、`Common/World/GroveQuery.cs` | T2-B |
| `Content/World/Discord*.cs`（含 `DiscordProtection.cs`）、`Content/World/DiscordTide/**`、`Common/World/DiscordTideState.cs` | T2-C |
| `Content/Alchemy/BiomeHerbs.cs`、`Garden.cs`、`Herbs.cs`、`HerbTileBase.cs`、`Content/Potions2/**`、`Content/Research/Dualism/**` | T2-D |
| `Content/Alchemy/Crystals.cs`、`ArcaneCrystal.cs`、`EnchantedMercury.cs`、`Common/Data/CrystalData.cs`、`Common/Data/BookCore.cs`、`Content/Ritual/Craft/**` | T2-E |
| `Content/Inlay/**`、`Common/Data/InlayData.cs` | T2-F |
| `Content/Glyphs/**`、`Common/Casting/**` | T2-G |
| `Content/Codex/CodexData.M3<字母>.cs`、`Localization/*_Mods.ArcaneResonance.M3<字母>.hjson`、`Localization/*_Mods.ArcaneResonance.Codex.M3<字母>.hjson` | 对应的组 |
| `Common/Aura/**`（`TuningTowers.cs` 除外） | **只读**：T2-A、T2-B 一律走 `AuraSystem.RaiseBase`、`SetTendency` 等公开接口 [评审 M10] |
| `Common/Data/CrystalTrait.cs`、`Common/Data/RuneNames.cs`、`tools/build_locked.ps1` | 冻结（T0 写好） |
| 主 hjson 和 `Codex.hjson`、`Content/Debug/ArcaneDebugger.cs`、`Content/Research/ResearchData.cs`、`Content/Research/M2Unlocks.cs`、坩埚中心配方表、`Content/Codex/CodexData.cs` 及 M2 的 `CodexData.*.cs`、`CodexEntry.cs`、`Content/Ritual/Counters/**`、`SigilSystem.cs`、`RiteRecipes.cs`、`RiteDiagram.cs`、`RiteCore.cs`、`RitualNet.cs`、`Signatures.cs`、`ArcanaNet.cs`、`Common/Players/**`、`Common/Net/**`、`Common/Configs/**` | 集成者 |

读接口不算"改"：T2-E 读 `TuningTowers`、`Dissonance.IsDiscordTile`、`CrystalTrait`；T2-C 读 `GroveQuery`；T2-G 读 `BookCore`；T2-F 读 `CrystalData`、`CrystalTrait`。这些接口签名在 T0 定死，组内只能改自己那份桩的函数体。

### 2.5 T3 集成（集成者，main；分两段，跟着两波走）

预计【估算】3.5 小时（第一波后 1.5，第二波后 2）。

| 步 | 内容 |
|---|---|
| 1 | 第一波：T2-A → T2-B → T2-F `--no-ff` 合并；第二波：T2-D → T2-E → T2-C → T2-G（T2-D、T2-E 先进，因为秘仪的材料依赖它们）；每合一个用锁脚本编译一次 |
| 2 | 语言文件：各组的 hjson 是自己的文件，不用抄；合完对每份文件做中英键集合比对，键数一致；打一次包进游戏加载后，看 tML 有没有改写这些文件，有就把改写结果单独提交（照 `8bf48a8`） |
| 3 | 落实各组"需集成"（登记口覆盖不到的才会有）：坩埚中心配方表等 |
| 4 | 把 T1 枯荣轮转的骨头占位换成 T2-D 的骸骨药剂 |
| 5 | **缺图清单**：对照 4.1 表和代码里引用的贴图路径，列出还是占位图的文件，交美术会话；美术提交后核对文件名与代码引用一致 |
| 6 | 打包，核对 `Mods\ArcaneResonance.tmod` 的时间戳是集成者这次打的包；`check_mods_folder.ps1`；移除已合并的 worktree（保留分支）；写 `docs/dev/m3/t3-integrate.md`（含合并后的号段占用表） |

验收：编译 0 错误 0 警告；每份语言文件中英键集合一致；每组报告里的手测路径在合并后的调试器里都有入口。

### 2.6 T4、T5 秘仪两批（见第 3 节）

每批 2 个 worker，每人 2–3 个秘仪，每个秘仪一个目录 `Content/Ritual/Arcana/<名>/**`，两人不碰同一文件。工具包在 T0 已补齐，T4/T5 只调用。调试器全套、研究解锁、扫描条目在各秘仪自己的目录里登记；图录页写在 `CodexData.M3Arcana.<名>.cs`；文本写在自己的 `…M3Arcana<名>.hjson` 和 `…Codex.M3Arcana<名>.hjson`。每个 worker 把自己的配方加进 T0 的选配方矩阵再跑一遍。批末集成者合并、打包。

### 2.7 T6 只读评审、T7 修复与推送

| 轮 | 内容 | 预计【估算】 |
|---|---|---|
| T6 | 1 个只读 worker：联机（每个新系统的权威与同步）、乘区与阶段上限（第 6 节逐行对代码）、特效判读、**240 Hz 检查（新方块悬停行不闪，`HoverLine.Remember()` 逐类核对；特效和计时 60/240 Hz 速度一样，`Draw` 里不推进状态）**[评审 M5]、选配方矩阵、图录孤儿页（没有被任何 `See` 引出的新页）[评审 S9]、存档版本、文案规范、`shortcut` 清单、编码；报告 `docs/dev/m3/t6-review.md`，分"必改"和"建议" | 2.5 小时 |
| T7 | 集成者修必改；更新 M3 手测清单（并进 M1+M2 的清单，带 ★，先写调试器捷径，留到 M5 结束统一手测）；打包；`git push origin main:dev`（快进） | 2.5 小时 |

### 2.8 时间线【估算】

| 轮 | 并行 | 墙钟 | worker 时间 |
|---|---|---|---|
| T0 | 否 | 5 h | 5 h |
| T1 | 否 | 5 h | 5 h |
| T2 第一波 | 3 组 | 6 h | 16 h |
| T3 前半 | 否 | 1.5 h | 1.5 h |
| T2 第二波 | 4 组 | 6.5 h | 23 h |
| T3 后半 | 否 | 2 h | 2 h |
| T4 | 2 人 | 6 h | 11 h |
| T5 | 2 人 | 6.5 h | 13 h |
| T6 | 否 | 2.5 h | 2.5 h |
| T7 | 否 | 2.5 h | 2.5 h |
| 合计 | | **约 43.5 h** | **约 81.5 h** |

美术会话和 T2–T5 并行，不占上面的时间（第 4 节）。

---

## 3. 秘仪批次与共用工具包

### 3.1 批次

| 批 | worker | 秘仪 | 为什么这样分 | 依赖 |
|---|---|---|---|---|
| T1 竖切 | 1 人 | 世纪之花 枯荣轮转 | M3 的门；同时验证 K1（克制连到钩索） | T0 |
| T4-a | 1 人 | 毁灭者 锈蚀雨、机械骷髅王 齿轮卡锁 | 都是机械 Boss，都要 K1（体节、手臂），后者还要 K2（瞄准）。用 T1 刚验证过的 K1 | T3；T2-D 锈药；T2-E 土·水、律·土晶照 M1 长法 |
| T4-b | 1 人 | 史莱姆皇后 碎晶音叉、通用领域 | 只用现有手段（拦召唤）和 K3（弹幕减量）；通用领域没有签名，照 M2 通用爆发写，**最后注册** | T3；乱·律晶（神圣地珍珠石上、灵气 ≥ 400，现有规则就能长） |
| T5-a | 1 人 | 双子魔眼 双镜棱光、日食 伪日轮 | 都是镜像形、火·律阵核（M1 的晶）；双子要新机制"折射"，日食要 K4（事件里的秘印） | T4 合并 |
| T5-b | 1 人 | 海盗 海雾帷、旧日军团 守晶叠阵、不谐潮 调律长鸣 | 三个都是事件镇印，照 M2 朱月潮汐、断途石圈的写法；不谐潮要 T2-C 的事件 | T4 合并；T2-C；T2-D 雾气、护卫药剂、净心草；T2-E 乱·虚晶 |

先做 T4 的理由：这四个只用到已有手段和 K1–K3，风险低；T5 的"折射激光"和"事件秘印"是新机制，放后面，前面的经验能用上。

每个秘仪交付（照 chosen-design 4.5、4.7 和 M2 plan 第 5 节）：

- 签名（第 1 个魔素固定，随机池 2 个，登记在母体上）、配方（基座、阵核 `CoreOk`、祭品、天时地利、时长）、秘印或镇印、通用效果、克制规则。
- 通用效果对 Boss ≤ 最大生命 6%；克制 10–25 秒，专家 ×0.8，大师 ×0.65；适应、每场每人一枚、全队上限都走 `TryApplyCounter`。
- 发现线索：扫描条目（召唤物或 Boss 本体给第 1 个魔素）、研究笔记里一句暗示、学者传闻一句，都用 T0 的登记口在本目录登记。
- 图录页 `arcana.<名>`（第 4.2 节），挂上物品和 NPC，让 P 键能从 Boss 或秘印跳过来；写清由哪页 `See` 引出。
- 把本秘仪加进选配方矩阵再跑一遍。
- 反编译依据写进报告。

各克制的具体做法（按评审对原版的反编译，`round3-plan-review.md` 第 1、2、3.2 节）：

| 秘仪 | 原版事实 | 克制规则 | 图录与台词怎么写 |
|---|---|---|---|
| 世纪之花 | 钩索 263 开战生成 3 只；触手 264 进二阶段一次生成 8 只，专家少于 8 只时补；来源都是世纪花本体 | `Slow(263)`＋K1（来源是世纪花）；`SummonBlock(Plantera, buff, 264, 0.5f)`，无 `When` | "藤蔓长得慢；转阶段放出的触手少一半" |
| 毁灭者 | 探测器 139 由**体节 135** 被打中时生成（1/25），来源是体节，生成前把该体节 `ai[2]=1`，被挡后那节以后不再放 [评审 S1] | `Mark` 挂在全部体节（K1，`realLife`）；`SummonBlock(135, buff, 139, 0.5f)` | "探测器少放出一些"；平衡记一笔：被挡的那节体节整场不再放探测器，这部分收益记在 6% 之外，T6 评审单独核（第 6.2 节） |
| 机械骷髅王 | 四只手臂 128–131 是独立 NPC，来源是本体 127 [评审 S3] | 签名登记在 127；K1 把 128–131 定义成 127 的部件；K2 瞄准选中一只手臂，只给那一只加减速（`ExtraPauseTicks` 让攻击间隔约 ×2）；"不叠""适应"按 127 整组算 | "卡住一颗齿轮，就停一只手" |
| 史莱姆皇后 | 水晶史莱姆 658–660 失血 2% 时生成 1–2 只；晶刺 926 二阶段一圈 6–10 发；来源 `GetSource_FromAI` | `SummonBlock` ×3 种；K3 晶刺丢弃 50% | "晶体碎在出生那一刻；晶刺少一半" |
| 双子魔眼 | 激光眼 125 射 83（一阶段）、100（二阶段）；魔焰眼 126 射 96 | 秘印的两面棱镜碰到 83/100：服务器删掉敌弹，向秘印使用者的客户端发 `ArcanaMsg.Event`，由它在同一位置生成一发友方副本（伤害＝激光 ×0.5，计入 `ArcanaBossCap`，双子是两个独立 Boss，各自 6%）；单人直接生成 [评审 S2]。`MirrorVeilProj.cs:18-19` 那条"服务器生成友方副本"的 shortcut 注释改成指向这里（T5-a 的文件单里加这一个文件，只改注释） | "激光撞上棱镜，折回去烧它自己"；魔焰眼的火不受影响 |
| 日食 | 蛾魔 477 用 `NewNPC` 生蛋 478；蛋孵化是 `Transform(479)`，不是 `NewNPC`，拦不到 [评审 M2] | 改成**蛾魔产蛋被拦**：`SummonBlock(477, buff, 478, 0.5f)`；K4 范围施加的目标是伪日轮照到的蛾魔 477，不再是蛋；**不写 `ai[]`** | "伪日之下，蛾魔不肯产卵"——只写"产蛋少一半"，不写"蛋不孵化" |
| 海盗入侵 | 炮弹 240 由**炮 492** 射，炮由飞翔荷兰人 491 生成；荷兰人在事件后段才出现【出现时间未核实】[评审 S4] | 签名登记在 491；K4 范围施加的目标是 492；K3 改落点的规则写 `NpcType=492`；镇印的 120 秒窗口**从荷兰人出现起算**，窗口内**每 10 刻重扫一次**新出现的炮 | "雾里的炮打不准" |
| 旧日军团 | 埃特尼亚水晶 548 `friendly=true`，生命 1000/3000/5000；敌人打它走哪条路径**未核实** [评审 S5] | `GlobalNPC.ModifyIncomingHit` 判目标是 548 且在第一波；**动手前先反编译 `DD2Event` 和敌人对 548 的伤害调用**，进不了 `ModifyIncomingHit` 就改成"第一波期间水晶得到一层护盾弹幕/回血" | "第一波打在水晶上的伤害减半" |
| 不谐潮 | 本 mod 事件（T2-C） | 镇印触发后读 `DiscordTideState`，裂隙刷怪间隔 ×1/0.6 | "调准一次，裂隙就慢下来" |

动手前先核实的项（各 worker 第一步，结论写进报告第一节）[评审 S5、S6]：

| 项 | 谁 | 怎么核 |
|---|---|---|
| 旧日军团敌人打水晶的伤害路径 | T5-b | 反编译 `DD2Event` 和 DD2 敌人 AI 里对 548 的伤害调用 |
| 史莱姆皇后 `NewNPC` 之后又 `SetDefaults(num30)`（反编译 NPC.cs:46928），`OnSpawn` 里设的 `active=false` 会不会被重置 | T4-b | 调试器里挡 100% 召唤，单人和联机各一次，确认没有残留的水晶史莱姆 |
| 荷兰人在海盗入侵里什么时候出现 | T5-b | 反编译 `Main.invasionType == 3` 的刷怪表 |
| 世纪花本体移动是否随钩索变慢 | T1 | 见 T1 第 9 步 |

各秘仪的材料（chosen-design 5.3/5.4 原文里不好落地的，按默认改，见 5.2 节）。"难点"一列写约束谁写、怎么验 [评审 S12]：

| 秘仪 | 阵核 | 祭品（默认） | 天时 / 地利 | 难点：谁写、怎么验 |
|---|---|---|---|---|
| 毁灭者 | 土·水（M1 长法） | 铁锭或铅锭 ×20、锈药 ×1、力量之魂 ×5 | 雨夜 / 地下层 | — |
| 机械骷髅王 | 律·土 | 齿轮（原版 `ItemID.Cog`）×10、恐惧之魂 ×5、电线 ×30 | 夜晚 / 阵两侧基座之间有电线相连 | T4-a 在配方的 `Site(te)` 里扫阵心左右基座之间的电线；构建中每 60 刻再扫一次，电线被拆就按"失衡 3 档"失败。验：拆一段电线，构建中途失败、祭品退一半 |
| 史莱姆皇后 | 乱·律，阶 3（"调好音的晶体"＝阵核本身要阶 3） | 粉凝胶 ×20、水晶碎块 ×10 | 白天 / 神圣之地 | — |
| 通用领域 | 任意阶 2 以上，排除已登记签名的秘仪会接受的阵核（T0 0-3） | 石块 ×50、任一魔法草药 ×2 | 无 / 无 | T4-b 在矩阵里验证它只在没有别的配方可选时被选中 |
| 双子魔眼 | 火·律，阶 3（只放一颗，见 5.2 #3） | 光明之魂 ×5、水晶碎块 ×5、玻璃 ×20 | 夜晚 / 地表 | 靠"祭品齐全"和镜光帷幕分开（T0 0-3） |
| 日食 | 火·律 | 金锭 ×5、火焰花 ×3、火·律药剂 ×1 | 白天 / 地表 | 同上 |
| 海盗 | 水·风 | 海水（水桶）×2、雾气药剂 ×1、飞翔之魂 ×5 | 雨天 / 基地边（地表） | — |
| 旧日军团 | 律·土 | 护卫药剂 ×1、石块 ×100 | 无 / 阵心 30 格内有埃特尼亚水晶座 | T5-b 在 `Site(te)` 里查 30 格内有没有水晶座方块（原版方块，不依赖事件在进行）。验：搬开水晶座后布阵被拒 |
| 不谐潮 | 乱·虚（只在不谐地长） | 走调碎片 ×10、净心草 ×3（T2-D） | 无 / 调律塔 20 格内 | T5-b 读 `TuningTowers.TryNearest`（T2-A 的真实实现）。验：调试器放一座塔，20 格外布阵被拒 |

"拓印"（海盗地图拓印、火星探测器拓印）不做成物品，改成研究门槛"扫描过该物品或敌人"（见 5.2 #4）。

### 3.2 克制要用的共用工具包：缺什么，先在 main 补（T0 0-1）

现有：`CounterKit`（减速、拦弹幕、拦召唤、显形、标记增伤，`Content/Ritual/Counters/CounterKit.cs`）；`CounterKitRuntime`（`OnSpawn` 按 `EntitySource_Parent` 认母体，`CounterKitRuntime.cs:190-232`）；`SigilSystem.TryApplyCounter`（不叠、适应、全队上限、难度缩放）；`ArcanaBossCap`（6% 上限）；`EowChainSync`（只给世吞，把克制扩到全部体节）；`WardSystem`（镇印触发）。

| # | 缺口 | 谁要 | 现在为什么不行 | 补法 |
|---|---|---|---|---|
| **K1** | **克制连到部件**：一个克制落在母体上，同时给它的部件同样的减益和剩余时间；结束时所有部件一起"适应"；"同一 Boss 同时只有 1 个克制"按整组算 | 世纪花（钩索 263；触手不用，`SummonBlock` 直接挂本体）、毁灭者（体节 135）、机械骷髅王（手臂 128–131） | 克制只加在 `TryApplyCounter` 拿到的那一个 NPC 上；`CounterKitRuntime` 的规则按"母体身上有没有减益"判断，部件没有就不生效。世吞的做法 `EowChainSync` 写死在世吞目录里 | 新 `CounterLinks.cs`：`CounterLinks.Register(int bossType, int[] partTypes, Func<NPC, NPC, bool> isPart)`。判法：毁灭者用 `realLife == boss.whoAmI`；钩索和手臂不设 `realLife`，所以在 `GlobalNPC.OnSpawn` 里记下"来源是哪只母体"（`EntitySource_Parent`），`isPart` 查这张表。服务器每 10 刻给缺减益的部件补上（只发缺的）；`TryApply` 的"不叠""适应"、签名查找都用母体。M2 世吞改用它是建议项，不在 T0 做（不动已验收的代码） |
| **K2** | **瞄准选目标**：秘印带上使用者的光标世界坐标，服务器在范围内挑离光标最近的可克制目标 | 机械骷髅王（选哪只手臂）、双子（选激光眼） | `SigilCast` 包只有形、晶体、残印（`RitualMsg.cs`）；`ServerCast` 按 NPC 数组顺序取第一个（`SigilSystem.cs:156-162`）；手臂不是 Boss，`BossFight.Counts` 不认 | `SigilCast` 加 8 字节瞄准点（同版本两端一致）；候选＝`BossFight.Counts` 或 K1 登记过的部件；按到瞄准点距离排序；签名和适应按候选的母体查；镇印不受影响 |
| **K3** | **弹幕按概率减量、改落点**：`ProjectileTweak(npcType, buff, projType, float dropChance, Action<Projectile> tweak)` | 史莱姆皇后（晶刺 926 −50%）、海盗（炮 492 射的 240 偏移 3–6 格） | `ProjectileRule` 只有"全清"或"伤害 ×Keep"（`CounterKit.cs:21`） | 在 `CounterKitProjectiles.OnSpawn` 里加一个分支：按概率走"全清"路径，否则调 `tweak`（改速度方向）；只在服务器 / 单人做，弹幕生成包自带新速度 |
| **K4** | **事件里的秘印也能克制，并能按范围施加** | 日食（伪日轮照到的蛾魔 477）；海盗（炮 492）、旧日军团的镇印也用"范围施加" | `ServerCast` 在没有 Boss 时直接返回（`SigilSystem.cs:152-153`）；事件怪不是 Boss | `ServerCast`：`EventMask()` 不为 0 时也进入；新 `SigilSystem.TryApplyArea(Vector2 center, float radius, int[] npcTypes, SigilData, owner, src, int ticks, int rescanEvery)`：对范围内这些类型的 NPC 加减益，窗口内每 `rescanEvery` 刻（默认 10）重扫新出现的同类，**整次只占 1 个全队名额**；签名登记在事件的代表母体上（日食＝蛾魔 477，海盗＝飞翔荷兰人 491，旧日军团＝埃特尼亚水晶 548，不谐潮＝裂隙） |

秘仪自己的网络消息不再各占一个号：都走 `ArcanaMsg.Event`/`ArcanaMsg.Request`，第一个字节是 `RiteKind`，第二个是子类型（T0 0-7）[评审 S7]。

不进工具包、留在各秘仪目录里的：

| 机制 | 谁 | 为什么不进工具包 |
|---|---|---|
| 折射（敌弹碰到玩家的棱镜，由使用者客户端生成友方副本） | 双子 | 只有一个秘仪用 |
| 守护目标（对埃特尼亚水晶的伤害 −50%） | 旧日军团 | 只有一个秘仪用；做法要等伤害路径核实 |
| 裂隙刷怪速度 | 不谐潮 | 刷怪逻辑是 T2-C 自己的，直接读镇印状态 |

---

## 4. 美术清单与图录同步

### 4.1 美术清单【估算】

规则沿用 `docs/art/pixel-guide.md`（原版 2 倍像素、物块 16 px＋2 px 间隔、alpha 只用 0/255、光从左上、描边用材质最暗色）；草药照原版：细双色茎、不描黑边、花朵带颜色。worker 只出占位图（脚本只写不存在的文件），报告列文件、尺寸、帧布局；美术会话在 main 只提交 png，先出 1 张小样（调律塔＋林地方块各 1），其余直接铺开。

已画好、还没接进代码的：阶 4 晶体 2 张（`docs/art/m3/Tier4/`）、特性图标 6 张（`Traits/`）、符文片 6 张（`Runes/`），共 14 张，T2-E、T2-F 直接用。

| 来源 | 新图 | 张数 |
|---|---|---|
| 秘仪 10 个 | 秘印物品 7（世纪花、毁灭者、机械骷髅王、史莱姆皇后、通用领域、双子、日食）、镇印图标 3（海盗、旧日军团、不谐潮）、克制减益图标 10、双子棱镜弹幕 1、伪日轮弹幕 1 | 22 |
| T2-A 灵气经营 | 调律塔物品＋方块（多帧）、塔光线条带贴图、深池升级件、深池方块 | 5 |
| T2-B 奥术林地 | 林地草、林地石、林地叶块、林地墙、林地祭坛物品＋方块、林地生物 2（NPC 帧图） | 8 |
| T2-C 不谐 | 不谐怪 4、小 Boss"走调者" 1（含头像）、裂隙 1、走调碎片 1、进度条图标 1 | 8 |
| T2-D 草药与二元论 | 亲本 3（蚀心苔、圣辉兰、赤脉藤）与杂交 2（枯荣花、晨星花），每种种子＋草药＋3 阶方块 3 张＝15；药剂 5（锈药、雾气、护卫、骸骨、秘药） | 20 |
| T2-E 晶体与注魔 | Boss 残片 6、光晶与灵晶的晶簇配色帧 1 | 7 |
| T2-F 镶嵌效果 | 效果减益图标 4（标记、熔池、雷引、魂火）、熔池地面贴图 1 | 5 |
| T2-G 字形 | 符文图加 14 帧（1 张表）、射线条带、环绕符文、使灵 | 4 |
| 合计 | | **约 79 张**（chosen-design 11.2 估 M3 约 75 张） |

### 4.2 图录同步要求

用户的规矩：**每加一样内容都写进图录**，图录有背景、是什么、怎么用、逐步解锁，悬停物品、敌人、方块按 P 跳到对应页。

| 要求 | 怎么落实 |
|---|---|
| 每样新东西都有页 | 每组报告列"新页清单"（id、分类、挂的物品/NPC/方块、解锁条件）；T6 评审逐条对代码 |
| 页结构 | 按 `CodexEntry` 现有字段：`Lore`（引子）、`What`（笔录）、`How`（手法）、`Obtain`（来路）、`Brief`（悬停小卡）、`Hint`（锁定页）。小标题只从 `UI.*` 键来，代码里不写死；键空就不画 |
| 口吻与句式 | 照 `docs/design/copy-style.md`：学者口吻；引子两句，每句 ≤ 16 字，不放数字；笔录用"·"清单写条件、结果、代价；数字写准（第 9 节）；`Brief` ≤ 24 字（第 11 节）；禁用写法（第 8 节）；写完按第 14 节自检。中文先写好，英文按附录 A 随中文改写 |
| 关键词链接 | 新魔素、新方块、新秘仪名要进图录关键词表（`CodexIndex` 的别名），正文里出现能点 |
| P 键跳转 | 页上挂 `.Item<T>()`、`.Npc(id)`、`.Tile<T>()`；没有专页的物品至少挂到所属分类页 |
| 逐步解锁 | 页的 `Locked(...)` 用本组的研究 id 或世界旗标；秘仪页用秘仪的研究 id，克制记录用 `CounterOn(npcType)` |
| 动态内容 | 和进度有关的行（如塔网状态、不谐潮冷却）用 `.Live()`，不写进 hjson |
| 可见性（图录三态） | 新页只有被一个已解锁页的 `See(...)` 提到、或是同类的"下一步"时才出现。每组"新页清单"多一列"由哪页 `See` 引出"，并在那一页的 `See` 里加上（那一页若是 M2 的旧页，写进报告"需集成"，由集成者加）；T6 检查孤儿页 [评审 S9] |
| 文案放哪 | 本组自己的 `…Codex.M3<字母>.hjson`，键前缀由 `CodexEntry.TextPrefix` 指定（2.1） |
| 预计新页【估算】 | 秘仪 10、二元论 1、草药 3、晶体与注魔 4、符文片 1、镶嵌效果 2、塔网 2、调谐池 1、林地 2、不谐潮 2、字形 3，共约 31 页 |

---

## 5. 风险与先定的问题

### 5.1 风险

| # | 风险 | 影响 | 对策 |
|---|---|---|---|
| 1 | **原版 Boss 机制**：评审已反编译核对世纪花、毁灭者、机械骷髅王、史莱姆皇后、双子、日食、海盗的 NPC/弹幕 id 和来源（第 3.1 节"各克制的具体做法"已按它改）；还没核实的是旧日军团的水晶伤害路径、史莱姆皇后召唤后 `SetDefaults` 的影响、荷兰人出现时间 | 克制可能无声失效（不报错，只是没效果） | 第 3.1 节"动手前先核实的项"由各 worker 第一步做；每个克制在报告里写"单人、联机各看到一次生效"的记录 |
| 2 | 双子"折射"：敌弹由服务器拥有，改成友方后谁结算伤害 | 联机下可能打不到 Boss，或重复伤害 | 已定：服务器删掉激光，发 `ArcanaMsg.Event` 让秘印使用者的客户端在同一位置生成一发友方副本（玩家弹幕客户端权威；伤害取激光 ×0.5，计入 `ArcanaBossCap`）；单人直接生成。`MirrorVeilProj.cs:18-19` 的旧注释（写的是服务器生成）同步改，避免两处说法冲突 [评审 S2] |
| 3 | K2 改了 `SigilCast` 包格式 | 新旧版本客户端不兼容 | mod 本来要求同版本；T0 报告写明 |
| 4 | 另外两个聊天正在改 main 和分支 | T0 开工时 main 不干净 | T0 第一步查 `git status`，不干净就等；T3 合并前再查一次 |
| 5 | 图录 hjson 很大且有人在改；tML 会改写 hjson | 合并冲突 | 每组只写自己的语言文件（2.1），不碰主文件和 `Codex.hjson`；T3 只做键集合比对，进游戏后把 tML 的改写单独提交 [评审 S8] |
| 6 | 性能：矿石再生、林地扩张、不谐地扩散都挂在随机更新或定时扫描上 | 大世界掉帧 | 三处都用白名单 `bool[]` 先判；每帧处理上限（转化 ≤ 8 格、合并 `SendTileSquare`）；报告给大世界一次运算的耗时 |
| 7 | 世界改造三处（塔、林地、不谐地）同时碰方块 | 互相覆盖 | 优先级写死：林地内不谐地不蔓延（T2-C 读 `GroveQuery` 自己判，T2-B 不拦）；矿石再生只在天然石块，不碰林地石和不谐方块；不谐地不转化林地方块；塔和林地祭坛周围进不谐地保护范围（T2-C 第一步） |
| 8 | 不谐潮事件框架是新东西（进度条、裂隙、小 Boss） | T2-C 超时 | T2-C 预计 6 小时，超 50% 报 question；可以先砍到 3 种怪、无小 Boss，小 Boss 记 shortcut |
| 9 | 乘区结构改动（环境区移出截断）影响所有已有加成 | 已验收的 M1/M2 数值变化 | T0 验收要求 P0–H1 数值对照表；变化只出现在"满额时环境区还有正向空间"这一处，是设计要的 |
| 10 | 存档：`CrystalData` v2、书 v5、池 v2、塔与林地的世界数据 | 旧档读坏 | 都带 `ver`；用户已同意开发期重建角色，所以只保证"读旧档不崩"，不做数据迁移 |
| 11 | `PickRecipe` 同形配方变多（领域形 9 条、镜像形 3 条；镜光帷幕和双镜棱光的基座、阵核、天时、地利全同） | 布阵会做出别的秘仪 | T0 0-3 把"祭品齐全"提到 `CoreOk` 之前，通用领域最后注册并排除已有签名的阵核；T0 和每批秘仪都跑选配方矩阵 [评审 M3]；预览界面写出"将要构建：X"，玩家开始前能看到 |
| 12 | 范围大：M3 设计估 18 周 | 时间不够 | 严格按轮做，竖切先过；超时报 question，不扩范围；每份报告列 `shortcut` 清单，T6 决定留到 M5 的项 |
| 13 | 用户机器 240 Hz、帧跳过关：没有游戏刻的绘制帧会清掉悬停行，`Draw` 里推进的状态会快 4 倍 | 新方块悬停文字闪烁、特效和计时变快 | 2.1 两条规则（`HoverLine.Remember()`、按刻推进，用 `Common/FrameClock.cs`）；T1、T2 验收各加一条；T6 逐类核对 [评审 M5] |
| 14 | 所有 worktree 打包到同一个 `Mods\ArcaneResonance.tmod`；多组并行编译的内存没测过 | 编译撞文件占用；半成品盖掉别组或用户的包 | T0 写 `tools\build_locked.ps1`，一次只有一个组编译；T2 分两波、每波 ≤ 4 组；T3 打包后核对 tmod 时间戳 [评审 M9] |

### 5.2 要先定的问题（全部按推荐默认推进，不问用户）

| # | 问题 | 推荐默认 | 理由 |
|---|---|---|---|
| 1 | "二元论研究"是什么 | 肉后的 3 张笔记（晨昏二分、光之律、影之腐），主题是光与影的对立；解锁光暗杂交、光晶与灵晶的地利融晶、秘药、枯荣轮转 | 设计只有名字（m3-systems 1.3 #5）；合成树里已经有光（火＋律）、腐（生＋虚），二元论正好作这两支的入口 |
| 2 | "注魔对称祭坛"要不要另做一种祭坛 | 不另做：注魔＝七曜台上的制作类仪式（融晶、地利融晶、淬晶、铸符），对称检查沿用秘仪的 | 管道 S3 已通，再做一种祭坛只多一套重复代码；"每个基座一件祭品"（M2 plan 6.2 #4 推到 M3）也**不做**，继续从背包扣 |
| 3 | 双子要"两颗阵核左右各一" | 只放一颗火·律阶 3 阵核，镜像对称照常检查 | `RiteCoreTE` 只有一个阵核槽，加第二个要改存档和界面；"成对"由镜像对称体现 |
| 4 | 各种"拓印"做不做成物品 | 不做物品，改成研究门槛"扫描过该物品或敌人" | 少一套物品和美术；扫描已经是线索来源 |
| 5 | 林地生物做几种 | M3 做 2 种，其余 3 种记 M5 可选 | chosen-design 11.2 估 5 种；先保林地本体 |
| 6 | 不谐潮怎么触发 | 肉后；不谐 ≥ 300 的格占已探索格 ≥ 8%；每 5 游戏日最多一次；配置 `DiscordTide` 可关 | chosen-design 8.1 只写"全局均值过高"，均值会被大片未开发区拉低，用占比更稳 |
| 7 | 不谐地默认档 | 保持"温和"，跨格扩散只在"标准"档出现 | 用户在 chosen-design 12 #7 选了温和 |
| 8 | 调律塔光线的连接条件 | 两塔 ≤ 60 格且在同一条灵脉上；光线经过的格灵气上限 +150、每 5 秒 +2 | 让塔和 M2 的灵脉、节点有关联；数值【估算】，进环境区，区外 ≤ +12% |
| 9 | 多孔选择界面 | 不做，保持"放第一个空孔、取最后一个" | 3 孔最多，体验可以接受；M5 可选 |
| 10 | 开孔·贰"钴或钯任选" | 保持钴锭 | `Offerings` 不支持任选，改它要动共用结构 |
| 11 | 6 个新效的具体效果 | 由 T2-G 定，约束：伤害中性，只做控制、减益或配伍反应的新组合 | 单体输出已由编排上限 T＝1.61 封顶（m3-glyph-combo 核心决定 4） |
| 12 | 石巨人的符文片 R6 做不做 | 做（物品和残片掉落），石巨人的秘仪"古砖密令"留在 M4 | m3-systems 把 R6 放在 H3，石巨人在世纪花后就能打 |
| 13 | M3 秘印在别的 mod 的 Boss 上 | 只吃通用效果，不克制 | chosen-design 5.5 |
| 14 | 新加的东西要不要等用户审美术小样 | 不等，美术会话先出小样存档，直接铺开 | 用户要求一路做完、最后统一看；M3 第一轮美术也是"不再二次审阅" |
| 15 | 二元论第 1 张笔记和枯荣轮转的门槛 | **按原版：任一机械 Boss 之后**（原版世纪花球茎就是这个条件）；H2 阶段上限仍要三机械 Boss 都打完 | 指挥裁定；只打过一个机械 Boss 的玩家也能准备世纪花 |
| 16 | 世纪花触手怎么克制 | `SummonBlock` 直接挂世纪花，不带 `When`；文案写"只挡转阶段放出的一批和专家补刷" | 原版触手在转阶段那一刻一次生成（评审 M1） |
| 17 | 日食怎么克制 | 改成"蛾魔产蛋被拦"（477→478，一半），不写 `ai[]` | 蛋孵化是 `Transform`，拦不到（评审 M2）；克制规则不写原版 `ai[]` 的约定不破 |
| 18 | 毁灭者被挡的探测器让那节体节整场不再放 | 接受，文案写"探测器少放出一些"，平衡里单列 | 不为它破"不写 `ai[]`"的约定（评审 S1） |
| 19 | 池旁回魔分阶段时，施法耗魔预算（`GlyphPlayer.cs:30`）跟不跟着变 | 不跟，保持常量 2 | 设计只让池旁回魔分阶段（评审 M4） |
| 20 | 特性的数值放哪 | T0 冻结在 `Common/Data/CrystalTrait.cs`，T2-E、T2-F 只读 | 两组都要用，各写一份会不一致（评审 M6） |

---

## 6. 预算表：新加成进哪个乘区，阶段上限变不变

### 6.1 阶段上限与区上限（m3-systems 5.3.1 已定，T0 实现）

公式改成：`魔法终值 = min((1+身体)(1+装备)(1+药剂), 阶段上限) × (1+环境)`，环境 ∈ [−10%, +12%]；非魔法 `min((1+装备)(1+药剂), 1.20)` 不变。

| 阶段 | 旗标 | 阶段上限 | 现代码 | 变不变 | 身体区 | 装备区 | 药剂区 | 终值最大（环境 +12%） |
|---|---|---|---|---|---|---|---|---|
| P0 开局 | 无 Boss | 1.25 | 1.25 | 不变 | 25% | 12% | 8% | 1.40 |
| P1 | `downedSlimeKing` | 1.30 | 1.30 | 不变 | 25% | 12% | 8% | 1.46 |
| P2 | `downedBoss1/2/3` | 1.35 | 1.35 | 不变 | 25% | 12% | 8% | 1.51 |
| H1 肉后 | `Main.hardMode` | 1.40 | 1.40 | 不变 | **26%**（+1） | 12% | 8% | 1.57 |
| H2 三王后 | `downedMechBoss1&2&3` | **1.42** | 无此档（1.40） | **新增** | **30%** | 12% | 8% | 1.59 |
| H3 世纪花后 | `downedPlantBoss` | 1.45 | 1.45 | 不变 | **33%** | **16%** | 8% | 1.62 |

结论：**阶段上限只升不降**，H1 及以前的上限不变，只新增 H2 一档；身体区和装备区按阶段放宽，是为了装下本轮的新来源；环境区移到截断之外，灵气在满额时仍有正向空间。

"终值最大"＝阶段上限 ×1.12，只在灵气 1000 的格里出现（节点＋灵桩的典型格约 ×1.08）。这是 m3-systems 5.3.1 已定的结构（用户 Q3 同意），不是新的提高；T0 验收和 T6 评审都用这一列对数 [评审 S11]。

### 6.2 本轮新来源落在哪

伤害类：

| 来源 | 组 | 区 | 阶段 | 最大份额 | 说明 |
|---|---|---|---|---|---|
| 印位·回响 | T2-G | 身体 | H1 | +3%（6% 概率重放 50%） | 折合 |
| 印位·契约 | T2-G | 身体 | H3 | +3% | 耗 3% 最大生命，生命 < 50% 不能放 |
| 印位·超载、转魔 | T2-G | — | H2 | 0 | DPS 中性 |
| 复杂书芯阶 3 | T2-E | 身体 | H1 | +8%（同普通书芯） | 取代，不叠 |
| 阶 4 书芯 | T2-E | 身体 | H2 | **+12%** | 取代，不叠 |
| 新形态与新效（射线、环绕、召唤、相位、6 个效） | T2-G | — | H1–H3 | 0（单体被编排上限 T＝1.61 封顶） | 多目标、控制不算单体 |
| 镶嵌数值部分 | T2-F | 装备 | 开孔后 | 每孔 +2% | 旧晶体保留 +8%，被区上限截 |
| 镶嵌 A 类：镶嵌 G6 蚀骨 1.5%、U1 熔心 2.5%、U6 雷引 2%、U8 夜凛 3%、U9 圣辉 3% | T2-F | 装备 | 按表 | 每件 ≤ 3% | 同效果不叠；最坏 3 孔 ×(2＋3)＝15% < H3 区上限 16% |
| 符文片 R1 晶泪 1%、R2 双瞳 2%、R3 锈蚀 2% | T2-F | 装备 | H1–H2 | 同上 | R4–R6 是非伤害 |
| 秘药 | T2-D | 药剂 | H2 | +8% | 药剂区取最高，不叠 |
| 调律塔光线、奥术林地的灵气 | T2-A、T2-B | 环境（区外） | H1 | ≤ +12%（灵气 1000 时） | `SpellFactor` 不变 |
| 秘印、镇印（10 个） | T1、T4、T5 | 不计入 | — | 对 Boss ≤ 最大生命 6% | chosen-design 4.7 |
| 配伍反应、镶嵌熔池、雷引 | T2-F、T2-G | 独立伤害实例 | — | 按表保证 | 不进区，不做运行时缩放（m3-systems 5.3.4） |
| 锈蚀雨的"探测器少放" | T4-a | 不计入（6% 之外的收益） | H1 | 克制期间被挡的探测器，那节体节整场不再放（原版生成前已置 `ai[2]=1`） | 比设计的"概率 −50%"强；T6 评审单列，必要时把概率降到 0.3 [评审 S1] |

区内合计核对（最大来源之和 ≤ 区上限）：

| 区 | 阶段 | 合计 | 上限 | 结果 |
|---|---|---|---|---|
| 身体 | H1 | 研究 15＋书芯 8＋回响 3＝26 | 26 | 够 |
| 身体 | H2 | 15＋阶 4 书芯 12＋回响 3＝30 | 30 | 够 |
| 身体 | H3 | 15＋12＋回响 3＋契约 3＝33 | 33 | 够（印位 H3 仍只有 1 个，回响和契约二选一时实际 ≤ 30） |
| 装备 | H1–H2 | 2 孔：U1 2.5＋镶嵌 G6 1.5＋数值 4＝8（H2 加 U6 约 8.5） | 12 | 够 |
| 装备 | H3 | 2 孔：U8 3＋U9 3＋数值 4＝10 | 16 | 够（预留 4% 给 M4 饰品） |
| 药剂 | 全部 | 取最高：秘药 8 | 8 | 够 |

非伤害类（`ArcaneLimits`）：

| 来源 | 组 | 上限项 | 上限 | 说明 |
|---|---|---|---|---|
| 调谐池同魔素 −10% | T2-A | 耗魔减免 | 35%（不变） | 与书芯同魔素 −10% 取较大，不叠 |
| 特性·共鸣 −15%、汲池 −5% | T2-E | 耗魔减免 | 35% | 同上 |
| 特性·回环 6% 免耗 | T2-E | 不算百分比 | — | 次数类 |
| 池旁回魔 | T2-A | 回魔 | P0–P2 2/秒，**H1 4/秒，H3 6/秒** | 只在池旁；原版回魔不受影响 |
| 镶嵌 G3 坚壁 −3% | T2-F | 减伤 | 肉后 12%（不变） | — |
| 镶嵌 G4 轻足 +6% | T2-F | 移速 | +20%（不变） | — |
| 镶嵌 G5 汲命、R5 荆刺 +2/秒 | T2-F | 回血 | 4/秒（不变） | — |
| 枯荣领域回血等秘印效果 | T1 等 | 不计入 | — | chosen-design 4.7："秘印短时效果" |

---

skipped / 没核的：`TrueNames` 是否需要给 M3 Boss 单独登记（看代码是按 NPC 通用的 `DefaultRuneCount`，T4/T5 各自确认）；机械 Boss 旗标名（`downedMechBossAny`、`downedMechBoss1/2/3`）没对照源码；tML 能否同时加载两份根前缀相同的图录 hjson（T0 0-10 用测试页确认）；第 3.1 节"动手前先核实的项"四条。原版 NPC/弹幕 id 与召唤来源以评审的反编译（`round3-plan-review.md`）为准，本文没有再反编译。
