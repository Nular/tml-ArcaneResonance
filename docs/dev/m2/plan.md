# M2 开发计划（到血肉之墙）

> 条目：it_0e3373c8（初版 `f875dce`），it_50f0183d（按 `docs/dev/m2/plan-review.md` 修订）。只写计划，不写代码。
> 依据：`docs/design/chosen-design.md` 11.1（M2 行）、4、5.1-5.4、7、8、9、10、11.2；`docs/dev/m1/m1-review.md`（17 条建议）；M1 各组报告与 `docs/dev/conventions.md`；`docs/art/pixel-guide.md`。
> 修订对照：每条评审必改的落点见 `docs/dev/m2/plan-fixes.md`。正文里 `[评审 x.y]` 标出改动来源。
> M1 的做法照搬：**接口桩先行 → 一条竖切跑通 → 横向分组并行 → 集成 → 秘仪分批 → 美术跟每轮 → 评审 → 用户一次手测**。

## 0. M2 要交付什么

| 线 | 内容（11.1 M2 行） |
|---|---|
| A 研究 | 随机笔记、字形书拖拽拼装、字形到 25 个、真名之书、签名线索系统、学者 NPC |
| B 炼金 | 黄铜坩埚（3 魔素）、杂交、各群系亲本、镶嵌 1 孔、余韵植物 3 种、产能花与魔力池、女巫 NPC |
| C 仪式 | 不谐层（不谐地，温和档）、净化法阵、灵脉＋占卜叉＋灵桩、天象仪式全套、字形"阵"形态 |
| 秘仪 9 个 | 世界吞噬怪、克苏鲁之脑、蜂王、骷髅王、独眼巨鹿、血肉之墙（门）、血月、哥布林军队、通用爆发 |
| 门 | **镇渊钉**：研究的锚定法阵 ＋ 地狱节点旁培育的熔律晶 ＋ 满月地狱里的对称布置 |
| 上限 | 7.2 肉前 ×1.35；7.3 四乘区（本体 ×1.25、装备 +12%、环境 +12%、药剂 +8%）；7.4 非伤害上限 |
| 美术 | 11.2：M2 约 70 张（本计划排约 84 张，见第 7 节） |

不谐地的**肉后跨格扩散**按 11.1 属于 M3，M2 只做温和档（不谐 ≥ 800 的格内转化，不跨格）。[评审 1.5]

## 1. 轮次总表

| 轮 | 编号 | 内容 | 谁做 | 并行 | 预计【估算】 |
|---|---|---|---|---|---|
| R0a | M2-2 | 接口桩、登记式改造、共享文件改动（阻塞后面所有轮） | 集成者 | 否 | 3-4 小时 |
| R0b | M2-3 | M1 评审遗留修复（第 6.3 节标 R0b 的条目） | 集成者或 1 个 worker | 和 R1 并行 | 2-3 小时 |
| R1 | M2-4 | 竖切：镇渊钉最小链路 | 1 个 worker，按顺序做 | 和 R0b 并行 | 3-4 小时 |
| R2 | M2-5 | 横向 7 组：A1、A2、A3、B1、B2、C1、C2 | 7 个 worker，各自 worktree | 是 | 每组 2.5-4 小时 |
| R3 | M2-6 | 集成：依次合并、落实各组"需集成"、实现 `CounterKit`、编译打包 | 集成者 | 否 | 3-4 小时 |
| R4 | M2-7 | 秘仪第 1 批（4 个） | 2 个 worker，每人 2 个 | 是 | 5-6 小时 |
| R5 | M2-8 | 秘仪第 2 批（4 个） | 2 个 worker，每人 2 个 | 是 | 5-6 小时 |
| 每轮后 | M2-A* | 美术：把这一轮的占位图重画 | 美术会话，只提交 png | 和下一轮并行 | 每批 1-3 小时 |
| R6 | M2-9 | 只读评审（联机、上限、特效、存档、文档、`shortcut` 清单） | 1 个只读 worker | 否 | 1-2 小时 |
| R7 | M2-10 | 修评审必改；汇总 M1+M2 手测清单 | 集成者 | 否 | 1-2 小时 |

[评审 4.2：R0 拆成 R0a / R0b；4.3：A2 拆出 A3；4.5：秘仪每批 2 人、5-6 小时]

R0b 和 R1 并行时的文件分工：R0b 不碰竖切要改的文件（`RiteRecipes.cs`、`RiteParts.cs`、`AuraNodeSystem.cs`、`Crystals.cs`、`ArcaneDebugger.cs`、两个 hjson）。R0b 对 `RiteFx.cs` 的修改排在 R1 开工前做完；来不及就留到 R3。

每轮结束：`dotnet build` 0 错误 0 新警告，提交 main，前缀 `M2-<n>：`，不 push，写报告 `docs/dev/m2/m2-<n>-xxx.md`。每份报告单列一节 `shortcut` 清单，R6 评审逐条过，决定哪些留到 M3。[评审 4.7]

## 2. R0a：接口桩与登记式（集成者写）

### 2.0 开工第一步：清 main 工作区 [评审 2.13]

main 上有两个未提交的 hjson 改动：`Localization/en-US/Mods.ArcaneResonance.hjson`、`Localization/zh-Hans/Mods.ArcaneResonance.hjson`。它们是 tML 进游戏时重写的，M2-1 没有提交它们。R0a 第一步：

1. `git diff` 看清改了什么。tML 重写一般只是展开嵌套、加空 `Tooltip`。
2. 键和值都没丢就提交（`M2-2：提交 tML 重写的本地化`）。有丢失就 `git checkout` 丢弃。
3. `git status` 干净后，才能开任何 worktree。

### 2.1 规则

- 桩放在 `Common/`，签名写定，函数体可以是最简实现或空实现。
- 拥有组可以改自己那份桩的**函数体**，不能改签名。要改签名，在报告"需集成"里写，由集成者改。
- 所有存档带 `ver`；消息按号段自注册（第 2.4 节）。
- **中心表改成登记式**，各组在自己目录的 `ModSystem.OnModLoad` 里登记，不改中心文件。中心文件只在 R0a 改一次。[评审 2.1]

### 2.2 新接口

| # | 文件 | 签名（要点） | 谁用 | 函数体归谁 |
|---|---|---|---|---|
| 1 | `Common/Players/ArcaneZones.cs`（新 `ModPlayer`） | `float Body, Gear, Env, Potion`（每帧重置）。区内规则按 7.3：本体区、装备区、环境区各来源**相加**，截到区上限；药剂区 `AddPotion(buffType, float)` **取最高**，同时最多 3 个。`float Final(bool mySpell)` 是四区相乘再截到 `StageCap()`。`static float StageCap()` 从 `SpellBalance` 挪来（7.2 表）。非魔法职业只吃装备区和药剂区，合计 ≤ ×1.2 | A2 本体区、B2 镶嵌和药剂、C1 环境区（`SpellFactor`）、A3 增幅环 | 集成者（数值表在一处）[评审 5.5、2.2] |
| 2 | `Common/Players/ArcaneLimits.cs` | 7.4 非伤害上限，按阶段读旗标，一次写全（和 `StageCap` 同一写法）：耗蓝 −35%；减伤 肉前 8% / 肉后 12% / 月前 15%；移速 +20%；回血 +4/秒；**回蓝 +2 魔力/秒**（7.4 没写，本计划定，用户可改）。提供 `ClampDefense`、`ClampMana`、`ClampRegen` | B 药剂、镶嵌、魔力池 | 集成者 [评审 1.6、1.7] |
| 3 | `Common/Aura/AuraNodes.cs` | 把 M1 的 `Content.World.AuraNode` 结构**挪到这里**（字段不变，存档不变），旧位置删掉。只读接口：`IReadOnlyList<AuraNode> All`、`bool TryNearest(Vector2 world, float range, out AuraNode n)`、`NodeLayer LayerOf(AuraNode)`（地表 / 地下 / 地狱） | 竖切、B（节点旁培育）、A（学者提示）、C2 | C2 [评审 2.6] |
| 4 | `Common/Aura/LeyLines.cs` | `IReadOnlyList<(int a, int b)> Edges`（节点最小生成树）、`float StrengthAt(Point tile)`（0-1，用缓存的距离场，不逐次算）、`event Action Rebuilt` | C2 灵桩、占卜叉；B2 产能花；秘仪"地利" | C2 |
| 5 | `Common/Aura/Dissonance.cs` | 只读：`ushort Get(Point cell)`（转调 `AuraSystem`）、`bool IsDiscordTile(int tileType)`、`bool Protected(Point tile)`（床、晶塔、城镇房、净化阵 25 格内）。写入请求：`Pollute(Vector2 world, DissonanceSource src, int amount)`，客户端每秒合并上报一次，服务器夹值 | 见下面"调用点" | C1 |
| 6 | `Common/Data/InlayData.cs` | `readonly struct InlayData`（M2 一孔 `CrystalData Gem0`，M3 再加一孔）、`Save/Load/Write/Read`；`static bool TryGet(Item, out InlayData)`；`GlobalItem` 本体在 B2 | B2 | B2 |
| 7 | `Common/Data/ManaNetwork.cs` | `interface IManaSource { int Available { get; } bool TryDraw(int amount); }`；`static bool Draw(Point tile, int range, Player fallback, int amount)`（服务器）：先找附近池，**找不到就扣 `fallback` 玩家的魔力** | B2 产能花与池；B1 黄铜坩埚；`RiteCore` 构建扣魔力（R3 接） | B2 [评审 2.11] |
| 8 | `Common/Data/SeedData.cs` | 带数据的种子：`readonly struct SeedData(byte Species, byte TraitMask, byte Generation)`、按数据分组的 `CanStack` 帮助函数 | B1；蜂王秘仪要烟露草 | B1 |
| 9 | `Common/Research/SignatureClues.cs` | `Reveal(Player, int npcType, int aspect, ClueSource src)`、`IReadOnlyCollection<int> Known(Player, int npcType)`；`ShareResearchWithTeam` 开时同队共享。**接口用 int，存档继续用字符串**（NPC 全名和魔素名，因为 mod NPC 的 type 每次加载会变），和 M1 `ResearchPlayer.Clues` 一致 | A1、C、学者 NPC | A1 [评审 2.7] |
| 10 | `Common/Research/TrueNames.cs` | `int RuneCount(int npcType)`、`int RuneOf(int npcType, int i)`（按 `worldID`）、`void Observe(int npcType, int moveId)`、`int Lit(Player, int npcType)`；亮满一半时调 `SignatureClues.Reveal`。**A1 自带兜底观察器**：Boss 战每 10 秒点亮一个；R4/R5 的克制 GlobalNPC 再换成真招式上报。服务器发"招式"包只发给 50 格内的玩家，同一招 1 秒内只发一次 | A1 真名书；R4/R5 | A1 [评审 2.8、5.6] |
| 11 | `Content/Ritual/Signatures.cs`（已有，改） | 改成**登记式**：`Signatures.Register(int npcType, Signature)`。每世界随机部分（4.6：1 个固定＋1-2 个随机，`RandomSignatures` 开时），存世界 `c.signatures` v1，进服下发。`Match` 里把**晶体**的每个魔素按 `AspectRegistry` 拆成基础魔素再数（熔 → 火＋土），所以熔·律对火·土·律算 3 个。**`CrystalData.Has` 和 `CountMatches` 不动**，书芯"同魔素 −10%"等 M1 行为不变 | 所有秘仪、图录 | 集成者 [评审 2.1、3.2] |
| 12 | `Common/Npcs/ArcaneTownNPCBase.cs` | 城镇 NPC 基类：入住条件、按进度的对话表 `Func<Player, string[]>`、商店、一句"传闻"（接 `SignatureClues`） | A1 学者、B2 女巫 | 集成者写基类，各组写子类 |
| 13 | `Content/Ritual/Counters/CounterKit.cs` | 4.9 五种手段的共用件：`Slow`（M1 克眼、史莱姆王写法抽出）、`ProjectileBlock.Register(npcType, projType, Func<NPC,bool> active, float keep)`（`GlobalProjectile.OnSpawn`，只在服务器 / 单机）、`SummonBlock.Register(npcType, childType, float chance)`、`Reveal.Register(...)`（本地描边＋免疫某 debuff）、`MarkDebuff`（受伤 +≤10% 或防御 −≤15）。R0a 只写签名；**R3 由集成者实现完**，R4/R5 只调用 | R4/R5 | 集成者（R3）[评审 2.4] |
| 14 | `Content/Ritual/WardSystem.cs` | 镇印（4.2、4.7）：`WardData(RiteKind Kind, Point Core, Rectangle Band, CrystalData CoreCrystal, RiteForm Form, bool Residual, int TriggerTicks, int Owner)`；`PostUpdateWorld` 检查触发，触发一次就散；存世界 `c.wards` v1；`OnEnterWorld` 下发 | 竖切、血月、哥布林 | 竖切 worker [评审 2.5] |
| 15 | `Content/Ritual/SigilSystem.cs`（已有，改） | 把服务器端施加克制抽成 `SigilSystem.TryApplyCounter(NPC npc, SigilData sigil, int owner, CounterSource src)`。秘印和镇印都走它：专家 ×0.8、大师 ×0.65、3 个对上 ×1.3、不叠、适应、全队次数。`src == Ward` 时**算全队次数**，但不占任何玩家的"每人 1 枚" | 秘印、镇印 | 集成者 [评审 2.5] |
| 16 | `Content/Ritual/RiteRecipes.cs`、`RiteDiagram.cs`（已有，改） | 改成**登记式**：`RiteRecipes.Register(RiteRecipe)`、`RiteParts.RegisterPart(int tileType, RitePartKind kind)`，`ScanParts` 按登记表扫。`RitePartKind` 一次预留 M2 全部值（只追加）：`ChainStake`（封锁）、`AnchorPile`（锚定）、`BurstPedestal`（爆发）、`PurifyCore`（净化）、`WindPedestal`（唤风 / 止风）、`DuskPedestal`（晨昏）。`RiteKind` 同样按号段预留。`RiteRecipe` 加 `Func<CrystalData, bool> CoreOk`：阵核不满足时只出残印（和天时地利不满足同一处理）；加 `Output = Sigil / Ward`。"每个基座一件祭品"M2 不做（第 6.2 节 #4） | C1、C2、竖切、R4/R5 | 集成者 [评审 2.1、3.3] |

**`Pollute` 调用点**（谁插）：A2 在 `SpellCaster.Cast` 成功后；B1 在黄铜坩埚出药和炸锅时；仪式由集成者在 R3 里 `RiteCore` 完成 / 失败时调。[评审 2.10]

**`SpellLanded` 事件**：R0a 在 `Common/Casting` 加 `static event Action<Vector2, int aspect> SpellLanded`。A2 在基类 `GlyphSpellProj.OnKill` 里触发一次（M1 只有 `GlyphBoltProj` 自己重写了 `OnKill`，要并到基类），只在 `Main.netMode != NetmodeID.MultiplayerClient` 时触发。B1 在服务器放余韵植物方块，避免每个客户端各长一株。[评审 2.9]

### 2.3 共享文件里 R0a 一起改的

| 文件 | 改什么 |
|---|---|
| `Common/Research/ResearchIds.cs` | 不一次写全。每组**预留一段研究 ID**：A1 `A.M2a.*`、A2 `A.M2g.*`、A3 `A.M2u.*`、B1 `B.M2a.*`、B2 `B.M2b.*`、C1 `C.M2a.*`、C2 `C.M2b.*`、秘仪 `C.M2r.*`。组内在自己段里追加常量（放在本组目录的 `XxxResearchIds.cs`）。`ResearchIds.M2` 按前缀收集，调试器"解锁全部 M2"靠它 [评审 2.12] |
| `Common/Configs/ArcaneServerConfig.cs` | 没人读的设置项说明里加"(M2)"/"(M3)"（M1 评审 2.8）；`AllowWorldChanges` 在 `GlyphWorld` 三个入口判一下 |
| `Content/Debug/ArcaneDebugger.cs` | 加"解锁全部 M2 研究""给 M2 全套物品""满月 / 新月""召唤测试 Boss""在脚下放一个节点"5 个模式。以后各组的新物品由集成者在 R3 加进全套 [评审 3.1] |
| `Content/Ritual/SigilItemBase.cs` | **已取消（M3）**：携带上限已去掉。（原：每人身上最多 3 枚秘印：`CanPickup` 拦，`UpdateInventory` 里再数一次，多出来的在提示里标红、不能用（M1 评审 2.6）[评审 5.7]） |
| `Common/Fx/FxParticles.cs` | 粒子颜色乘 `FxSafety.Intensity` 的入口；`BehindProjectiles` 层只给爆散用（M1 评审 3.5） |
| `docs/dev/conventions.md` | M2 目录归属表、号段、研究 ID 段、存档键、登记式写法 |

### 2.4 号段与存档键

| 段 | M1 已用 | M2 可用 |
|---|---|---|
| 底座 0-31 | 0-4 | 5-31（集成者） |
| A 32-79 | 32-39 | A1 40-55、A2 56-67、A3 68-79 |
| B 80-127 | 80-85 | B1 86-105、B2 106-127 |
| C 128-191 | 128-136 | C1 137-160、C2 161-180、秘仪与镇印 181-191 |

存档键前缀照旧：`a.` / `b.` / `c.` / `core.`，每组在报告里列出新键。

## 3. R1：竖切 —— 镇渊钉（1 个 worker，按顺序）

目标：从新角色到"肉山被钉住"的最短链路全部能走，其余 M2 内容一概不做。

| 步 | 内容 | 文件（只许改这些） | 依赖 |
|---|---|---|---|
| 1 | A：固定笔记"锚"（`A.Note.Anchor`），前置＝打过克眼或世吞 / 克脑任一（`downedBoss1/2`），解锁锚定法阵图、镇渊铁桩、镇渊钉秘仪 | `Content/Research/ResearchData.cs`（追加一张笔记）、`ResearchText.cs` | R0a 研究 ID 段 |
| 2a | C：**地狱节点**。M1 的节点只在 `yMin .. maxTilesY - 220` 生成（`Content/World/AuraNodeSystem.cs:117`），地狱从 `maxTilesY - 200` 起，所以地狱没有节点。改为：世界生成时单独在地狱层（`maxTilesY - 200 .. maxTilesY - 40`）放至少 2 个节点；旧世界补生成同样处理（已有节点数据但地狱层 0 个时补 2 个） | `Content/World/AuraNodeSystem.cs`（竖切例外） | R0a 桩 #3 |
| 2b | B：**熔律晶**。新规则放在 M1"4 格内有岩浆＝火"之前判：地狱层（`y > maxTilesY - 200`）且脚下是狱石或灰烬 → 主魔素＝`Magma`；8 格内有节点且格灵气 ≥ 600 → 第二魔素＝律（地表仍是 ≥ 400）。地狱格基础灵气约 380＋岩浆最多 300（`AuraSeeder.cs:13`），加节点 150-300，能到 600 | `Content/Alchemy/Crystals.cs` | 2a [评审 3.4] |
| 3 | C：镇渊铁桩（锚定形基座，1×3，登记为 `AnchorPile`）；配方"镇渊钉"（**`CoreOk`＝阵核含 `Magma`**，不满足只出残印；祭品狱石锭 10＋骨头 30＋火·律药剂 1【占位，R4 换成"亡灵魂印"】；满月；地狱；构建 45 秒；`Output = Ward`） | `Content/Ritual/Anchor/**`（新目录，配方和基座在这里登记） | R0a 桩 #16 [评审 3.3] |
| 4 | C：镇印＋镇渊带：成功后在阵心左右各 150 格生成一段镇渊带（不产出物品，`WardData` 存阵核、形、残印）。任何 Boss 进入带内触发：带内敌人移动 −15%、玩家 +10%，持续 25 秒，触发一次就散。玩家 +10% 算"秘印短时效果"，**不进 7.4 移速上限** | `Content/Ritual/WardSystem.cs`（实现桩 #14）、`Content/Ritual/Anchor/WardFx.cs` | R0a 桩 #14 #15 [评审 3.7] |
| 5 | C：克制肉山（签名火·土·律，锚定，25 秒），`Signatures.Register` 在 `Content/Ritual/Anchor/` 里登记。触发时走 `SigilSystem.TryApplyCounter(npc, sigil, owner, Ward)`。效果：记下嘴（`NPCID.WallofFlesh`）当时的速度大小，之后 `PostAI` 把速度大小钳在这个值。只读 `ai[]`、不写；眼（`WallofFleshEye`）跟嘴走，不处理。先对照反编译的 aiStyle 27 确认"血越少越快"是怎么算的，写进报告 | `Content/Ritual/Anchor/WallAnchor.cs` | R0a 桩 #11 #15 [评审 2.5、3.5] |
| 6 | 调试器"镇渊钉全套材料"（含熔·律晶、铁桩、祭品）。"召唤测试 Boss"选肉山时，在玩家**面朝方向的反侧**召唤，让它朝镇渊带走 | `ArcaneDebugger.cs`（竖切例外） | R0a 调试器模式 [评审 3.6] |
| 7 | 文本走 `GetLocalization(key, () => "English")` 默认值；报告里列出新键和中文。占位图、报告和手测 | `docs/dev/m2/m2-4-slice.md` | — |

图录"下一步"补一行留到 R3。[评审 3.7]

最短手测路径（报告里照写）：

| 步 | 动作 |
|---|---|
| 1 | 调试器"解锁全部 M2 研究"（或只解锁"锚"） |
| 2 | 下到地狱，"在脚下放一个节点"，"灵气设为 600" |
| 3 | 狱石上放晶种，长出熔·律晶（或用全套材料里的） |
| 4 | "满月"，地狱通道里阵心左右各 1 根镇渊铁桩，放入熔·律晶，开始构建 |
| 5 | 45 秒后地上出现镇渊带。**带要布在你逃跑的方向** |
| 6 | "召唤测试 Boss → 肉山"，肉山进带，加速被锁 25 秒 |
| 7 | 用 M1 的火·律晶做一次：只出残印，镇印触发时没有克制 |

验收：

1. 编译 0 错误。
2. 报告里写 aiStyle 27 的依据。
3. 用调试器 10 分钟内走完上表。
4. **联机检查点**：开服务器，第二个客户端中途进服，能看到镇渊带（`c.wards` 下发）。[评审 3.8]

特效：镇渊带是地面上一条长长的锁链纹，只画线，在 NPC 后面；触发时整条带亮一次，铁桩钉下去。肉山被钉住时，锁链线画在它身上（`GlobalNPC.PreDraw`），不生成跟着它走的世界粒子（M1-2 的坑）。

## 4. R2：横向分组（7 组并行）

### 4.1 通用规则

- 每组一个 worktree：`..\ArcaneResonance-wt\<组>\ArcaneResonance`，分支 `m2/<组>`。末级目录必须叫 `ArcaneResonance`，否则 tML 会生成 `a1.tmod` 这类文件（M1 踩过）。
- **编译与打包** [评审 4.1]：
  - 所有 worktree 的 `dotnet build` 都会打包到同一个 `Documents\My Games\Terraria\tModLoader\Mods\ArcaneResonance.tmod`。同时编会因文件被占报错；先后编会让最后编的那组半成品盖掉用户的 mod。
  - 组内验收**只看 `error CS` / `warning CS` 为 0**。`TML003` 和打包失败不算组的错。
  - 组内编译一律加 `--no-incremental`，报告里写编译开始时间。
  - 组内编译前后不要开游戏。
  - 真正给用户用的 `.tmod` 只由集成者在 main 上打包（R3、R7）。
- 只改下表的目录和文件。共享文件（第 2 节、`conventions.md` 第 2 节）只许集成者改，需要的写进报告"需集成"。
- 中心表一律用登记式：配方、基座、签名在本组目录的 `ModSystem.OnModLoad` 里登记（第 2.1 节）。
- **文本**：hjson 只许集成者改。组内新文本用 `GetLocalization(key, () => "English")` 注册英文默认值（`conventions.md` 6.3 已有做法）。报告里列出新键和中文译文，集成者照抄。[评审 2.14]
- 本组 worktree 编译 0 错误，提交本分支。写 `docs/dev/m2/m2-<组>.md`：改动文件、规则、需集成、编译、手测（★）、新占位图、`shortcut` 清单。
- 不自动进游戏测试。

### 4.2 分组

| 组 | 范围 | 只许改 | 依赖 | 预计【估算】 |
|---|---|---|---|---|
| **A1 研究** | 随机笔记（种子＝世界种子＋笔记 ID；只用于 M2 新增笔记）、签名线索（扫描、真名书、尝试三路汇总到 `SignatureClues`）、真名之书（物品＋UI，一个 Boss 一页，带兜底观察器）、学者 NPC（入住、按进度的传闻、卖笔记残页）、研究桌 2 级。顺手修 M1 评审 1.10（研究完成竞态） | `Content/Research/**`、`Content/Npcs/Scholar*`、桩 #9 #10 的函数体 | R0a #9 #10 #12 | 4 小时 |
| **A2 字形** | 字形到 25 个：新增 17 个（形态"脚下"，效果"治疗""干扰"……，增强"范围""分裂""追踪""延时""连锁"，按 candidates A.4 选；每个有战斗和世界两种用法）；本体区挪进 `ArcaneZones`；`SpellLanded` 并到基类 `OnKill`；`Pollute` 调用；顺手修 M1 评审 1.9（冰冻水面不同步，改用 `NetMessage.sendWater`） | `Content/Glyphs/**`（除 `UI/`、`Circle*`）、`Common/Casting/**` | R0a #1 #5 | 4 小时 |
| **A3 拼装与"阵"** | 拖拽拼装 UI（链长 4，4 槽，A.3 肉前）；字形"阵"形态（最多 3 个：陷阱 / 增幅环 / 增益区，增幅环加进 `ArcaneZones.Env`）。只读字形表，不改字形文件 | `Content/Glyphs/UI/**`、`Content/Glyphs/Circle*` | R0a #1；A2 的字形表只读（按 M1 的 `GlyphTable` 写，新字形 R3 合并后自动出现） | 3.5 小时 [评审 4.3] |
| **B1 培育** | 黄铜坩埚（3 魔素、同阶嬗变 3 进 1 出）；杂交（相邻开花＋随机更新、性状遗传到 `SeedData`）；群系亲本（统一一个按表生成的函数；先做地表、雪、沙漠、丛林 4 种，腐化 / 猩红留到 R4 世吞 / 克脑时补）；余韵植物 3 种（`SpellLanded` 触发，计数存在 32×32 灵气格里，不扫图）；烟露草；**空魂瓶与魂印**（第 6.2 节 #1）；**药剂**：热汤药剂、血水（第 4.3 节） | `Content/Alchemy/**`、桩 #8 | R0a #7 #8、`SpellLanded` | 4 小时（超时就报 question）[评审 4.4、5.3] |
| **B2 器物** | 镶嵌 1 孔（`GlobalItem`，只给原版和其他 mod 的魔法武器，**字形书不可镶**，宝石＝晶体，给装备区）；产能花与魔力池（TE，给坩埚、晶体培育架、秘仪供魔力；站池边回蓝 ≤ `ArcaneLimits` 回蓝上限）；女巫 NPC；**药剂**：明眸药剂、律药剂、护心药剂（第 4.3 节） | `Content/Inlay/**`、`Content/Mana/**`、`Content/Potions2/**`、`Content/Npcs/Witch*`、桩 #6 #7 的函数体 | R0a #1 #2 #6 #7 #12 | 3.5 小时 [评审 2.2、6-#2] |
| **C1 不谐** | 不谐地（温和档，不跨格；白名单方块一一对应不谐方块，M2 先做石、土、沙、雪 4 种，净化时直接换回，不另存原类型；保护 25 格；档位读 `DiscordLand`）；服务器每帧最多转 8 格，合并 `SendTileSquare`；净化法阵（小仪式，登记 `PurifyCore` 基座）；`Pollute` 落地；环境区接入 `AuraSystem.SpellFactor`（M1 评审 2.4） | `Content/World/Discord*`、`Content/Ritual/Purify/**`、桩 #5 的函数体 | R0a #1 #5 #16 | 3.5 小时 [评审 1.5、5.1、5.2] |
| **C2 灵脉与天象** | 灵脉（节点最小生成树，世界生成＋补生成）；占卜叉（找节点）；灵视饰品（看灵脉）；灵桩（节点上立桩，灵气上升）；天象仪式全套（止雨、唤风、止风、跳黎明 / 黄昏、提前结束血月、锁月相 ≤ 3 天，每游戏日一次），登记 `WindPedestal`、`DuskPedestal`；权限接现有 `HostOnlyRituals`（`RiteBlock.HostOnly`）和 `WeatherRituals`；节点结构挪到 `Common/Aura/AuraNodes.cs` | `Content/World/AuraNode*`、`Content/World/Ley*`、`Content/Ritual/Weather/**`、`Content/Ritual/RainRiteSystem.cs`、桩 #3 #4 的函数体 | R0a #3 #4 #16 | 4 小时 [评审 5.4] |

C2 改 `AuraNodeSystem.cs`，竖切 R1 也改它（地狱节点）。R1 先合到 main，C2 从 R1 之后的 main 开分支，不会冲突。

组间依赖都走桩，没有组要等另一组的代码。

### 4.3 秘仪要用的药剂和材料（谁做）[评审 1.3、1.4]

| 秘仪 | 材料 | 来源 | 组 |
|---|---|---|---|
| 克苏鲁之脑 | 明眸药剂（设计叫"灵视药剂"，改名避开 C2 的灵视饰品） | 本 mod 药剂 | B2 |
| 独眼巨鹿 | 热汤药剂 | 本 mod 药剂 | B1 |
| 哥布林军队 | 律药剂 | 本 mod 药剂 | B2 |
| 血月 | 血水 | 余韵植物"血苔"的产物，或陶锅（生·混） | B1 |
| 骷髅王 | 生命药剂 | **原版治疗药水**（`ItemID.HealingPotion`） | — |
| 世界吞噬怪 | 魂印·碎魂 | 空魂瓶（腐化类怪） | B1 |
| 血肉之墙 | 亡灵魂印 | 空魂瓶（亡灵类怪），竖切先用火·律药剂占位 | B1 |
| 血月 | 魂印 | 空魂瓶（普通类怪） | B1 |
| 蜂王 | 烟露草 | 杂交产物 | B1 |
| 通用 | 护心药剂（药剂区的样板，伤害 +5%） | 本 mod 药剂 | B2 |

M1 的 `FireOrderDraught` 等是不是进药剂区，由集成者在 R3 接。

## 5. 秘仪分批

| 批 | 轮 | 秘仪 | 形（基座） | 手段 | 依赖 |
|---|---|---|---|---|---|
| 门 | R1 | **血肉之墙 镇渊钉**（镇印） | 锚定（镇渊铁桩） | 减速（锁加速） | R0a；建起镇印系统 |
| 第 1 批 | R4 | 世界吞噬怪 脉锁链 | 封锁（锁链桩） | 标记增伤＋减速 | `CounterKit.MarkDebuff`；B1 魂印·碎魂、腐化亲本 |
| | | 骷髅王 安魂钟 | 封锁 | 减速（手臂挥击间隔）＋标记增伤 | M1 稳定烛台当蜡烛；原版治疗药水 |
| | | 独眼巨鹿 炉心篝火 | 领域（M1 重岩基座复用） | 拦弹幕（暗影之手、冰刺） | `CounterKit.ProjectileBlock`；先实测巨鹿弹幕的 `IEntitySource`；B1 热汤药剂 |
| | | 通用爆发 | 爆发（三角基座） | 无签名，只通用效果 | `BurstPedestal` |
| 第 2 批 | R5 | 克苏鲁之脑 真视之眼 | 镜像（M1 镜面基座） | 显形 | `CounterKit.Reveal`；B2 明眸药剂；猩红亲本 |
| | | 蜂王 安眠香云 | 领域 | 拦召唤＋冲刺前摇 | `CounterKit.SummonBlock`；B1 烟露草 |
| | | 血月 朱月潮汐（镇印） | 领域 | 唤引（把怪引到阵边） | 镇印系统；B1 血水、魂印 |
| | | 哥布林军队 断途石圈（镇印） | 封锁 | 拦弹幕（巫师瞬移记号）＋进度 +30% | 镇印系统；B2 律药剂 |

分工（每批 2 个 worker，每人 2 个）：

- 第 1 批："封锁 2 个"（世吞、骷髅王）和"领域＋爆发 2 个"（巨鹿、通用爆发）。
- 第 2 批："Boss 2 个"（克脑、蜂王）和"镇印 2 个"（血月、哥布林）。

每个 worker 的配方、基座、签名都在自己目录（`Content/Ritual/Arcana/<秘仪>/**`）里登记，两人不碰同一文件。`CounterKit` 在 R3 已实现，R4/R5 只调用，不改它。[评审 2.1、2.4]

两个 hjson 和调试器全套由集成者在批末改。每个克制都先对照反编译的原版 AI 写依据，写进报告（M1 的克眼、史莱姆王都这样做了）。

每个秘仪按 4.5 / 4.7 交付：

- 通用效果对 Boss ≤ 6% 最大血量。
- 克制 10-25 秒，专家 ×0.8，大师 ×0.65。
- 适应、每场一枚、全队上限都走 `TryApplyCounter`。
- 调试器给秘印和全套材料。
- 图录记录克制和尝试。

## 6. 风险与待定

### 6.1 风险

| 风险 | 说明 | 对策 |
|---|---|---|
| 并行打包互相覆盖 | 7 个 worktree 都打包成同一个 `ArcaneResonance.tmod` | 第 4.1 节：组内只看 `error CS` / `warning CS`；`.tmod` 只由集成者在 main 打包 |
| 联机：不谐地转方块 | 大面积改方块要分帧同步 | C1：服务器每帧 ≤ 8 格，合并 `SendTileSquare`，单点执行 |
| 联机：镇印触发 | 只在服务器判，进服玩家要拿到镇印列表 | 镇印存世界、`OnEnterWorld` 下发；同时补发秘印"已用"表（M1 评审 1.8） |
| 联机：真名书观察 | 各客户端看到的招式不一致 | 招式事件由服务器发，只发 50 格内，同招 1 秒一次 |
| 联机：客户端先付后退 | M1 评审 1.5、1.6：陶锅、阵心的退款可以被假包刷 | R0b 改成服务器校验通过才扣，或服务器只退登记过的；M2 新坩埚、魔力池照新写法 |
| 联机：灵气区请求不限频 | M1 评审 1.7 | R0b 给 `AuraRegionRequest` 加每玩家冷却 |
| 性能：大世界扫描 | `AuraFlow` 每 5 秒全图、不谐地、灵脉距离 | C1 / C2 报告里给大世界一次运算的耗时；灵脉用缓存距离场；余韵计数存格里 |
| 性能：绘制分配 | M1 评审 3.4、5.3、5.4、5.5 | R0b 修 `RiteFx` / `MountainSeal`；新特效照"静态缓冲、不建闭包、阵心列表缓存"写 |
| 平衡：四乘区 | 本体区以外第一次出现，容易超 | 全部走 `ArcaneZones.Final`，阶段上限一处截；R6 评审逐项核 |
| 门被绕过 | M1 火·律晶也能对上肉山 2 个魔素 | 镇渊钉 `CoreOk` 要求含熔，`Match` 拆复合魔素（第 3 节步 3、桩 #11） |
| 原版 AI 未核实 | 第 5 节设计"按记忆写" | 每个克制先反编译确认再动手，对不上就在报告里写实际做法 |
| 范围 | M2 设计估 18 周，计划合计约 35 小时（不含美术） | 严格按轮做，竖切先过；超时报 question，不扩范围；每份报告列 `shortcut` 清单 |

### 6.2 待定（默认，用户可改）

| # | 问题 | 默认（用户可改） | 理由 |
|---|---|---|---|
| 1 | 魂印怎么得到 | **默认，用户可改**：B1 做"空魂瓶"物品。放在背包里，附近 20 格内击杀的怪按类别（亡灵 / 腐化 / 猩红 / 普通）存魂，满 20 只变成"魂印·X"。全在 `Content/Alchemy/**`，不走仪式。竖切先用火·律药剂占位，R4 换成亡灵魂印 | 不碰 `RiteCore` / `RiteRecipes`，B1 能独立测；打怪攒魂和原版灵魂类材料的习惯一致 |
| 2 | 字形书能不能镶嵌 | **默认，用户可改**：不能。只给原版和其他 mod 的魔法武器（`DamageClass.Magic`）。B2 范围已按此写 | 字形书有书芯管本体区；再镶嵌就是一件物品同时吃两个区 |
| 3 | 随机笔记会不会让 M1 固定笔记失效 | **默认，用户可改**：不会。M1 的 8 张固定笔记和"锚"保持固定；随机只用于 M2 新增笔记。种子＝世界种子＋笔记 ID，同一世界每人看到的一样 | 老存档不坏；"锚"是门，固定才能写手测；同世界一致让队伍共享有意义 |
| 4 | 每个基座一件祭品（4.3） | **默认，用户可改**：M2 不做，保持背包扣，但先按 M1 评审 1.5、1.6 改成服务器校验后才扣（R0b）。M3 和注魔祭坛一起做 | 放祭品要改阵心扫描、TE 存档和每个基座的交互，是一整轮的工作 |

### 6.3 M1 评审 17 条建议怎么处理

| 条 | 内容 | M2 什么时候做 |
|---|---|---|
| 1.5、1.6 | 陶锅、阵心的先付后退能刷物品 | R0b |
| 1.7 | 灵气区请求不限频 | R0b |
| 1.8 | 中途进服拿不到秘印"已用"表 | R0b（`OnEnterWorld` 补发） |
| 1.9 | 冰冻水面不同步 | R2 A2 |
| 1.10 | 研究完成竞态 | R2 A1 |
| 2.4 | `SpellFactor` 没接 | R2 C1（环境区） |
| 2.6 | 身上最多 3 枚秘印（**已取消（M3）**） | R0a（`SigilItemBase`） |
| 2.8 | 10 个设置项没人读 | R0a 写"(M2)"标记；C1 接 `DiscordLand`、C2 接天象、A1 接 `ShareResearchWithTeam`、R0a 接 `RandomSignatures` |
| 3.4 | 基座闪红粒子不随档位 | R0b |
| 3.5 | 粒子不乘亮度、`BehindProjectiles` 盖 NPC | R0a（`FxParticles` 入口） |
| 4.4 | 物品读档不看 `ver` | R0b（`SigilData`、`CrystalData` 加迁移入口） |
| 5.3、5.4、5.5 | 绘制每帧分配、闭包、遍历全部 TE | R0b 修 `RiteFx` / `MountainSeal`；R4 起新秘仪照新写法 |
| 6.2 | 旧设计文档是 LF | 不做（git 存的一样是 LF） |
| 7.2 | 签名不随世界随机 | R0a（桩 #11） |
| 7.4、7.5 | M1 手测文字错误 | R7 汇总手测清单时一起改 |

## 7. 美术清单（每轮新增图交美术会话）

规则：按 `docs/art/pixel-guide.md`（2x 美术像素、物块 16 px＋2 px 间隔、alpha 只用 0/255、光从左上、描边用材质最暗色）。各轮 worker 只出占位图（脚本只写不存在的文件），报告里列文件、尺寸、帧布局。美术会话在 main 只提交 png；worker 和集成者不碰它的 png，提交时只写自己的路径。

城镇 NPC 先只画行走帧＋头像，坐下、攻击帧标成占位，留到 M5。[评审 4.6]

| 轮 | 新图【估算张数】 | 内容 |
|---|---|---|
| R1 竖切 | 6 | 镇渊铁桩物品＋1×3 方块、镇渊钉镇印图标（图录用）、镇渊带 Buff 图标、肉山被钉 Buff、笔记"锚"图标 |
| R2 A1 | 7 | 真名之书、笔记残页、学者 NPC（行走帧＋头像）、研究桌 2 级物品＋物块 |
| R2 A2 | 2 | 17 个新字形共用一张符文表（16×16 × 17，接 `FxTextures.Runes` 的格式）、新增效果 Buff 图标 1 张 |
| R2 A3 | 5 | "阵"形态 3 种地面标记、拖拽 UI 槽位、链连接线 |
| R2 B1 | 22 | 黄铜坩埚物品＋2×2 方块、4 种群系亲本（种子＋草药＋3 阶方块）、余韵植物 3 种、烟露草、空魂瓶、魂印 4 种、热汤药剂、血水 |
| R2 B2 | 11 | 产能花（3 阶方块）、魔力池物品＋方块、女巫 NPC（行走帧＋头像）、镶嵌孔 UI 小图标、明眸药剂、律药剂、护心药剂、护心 Buff |
| R2 C1 | 7 | 不谐地方块 4 种（石、土、沙、雪）、净化法阵核心物品＋方块、净化粉笔 |
| R2 C2 | 8 | 占卜叉、灵视饰品、灵桩物品＋方块、天象基座 2 种（唤风、晨昏）物品＋方块 |
| R4 秘仪 1 | 8 | 锁链桩物品＋方块、三角基座物品＋方块、4 枚秘印 |
| R5 秘仪 2 | 8 | 2 枚秘印、2 个镇印图标、2 个克制 Buff、腐化 / 猩红亲本各 1 张（由 R4/R5 的 B1 补做） |
| 合计 | 约 84 | 11.2 估 M2 约 70 张；多出的是 NPC、魂印和药剂 |

## 8. 用户偏好（每个 worker 的任务说明里都写上）

- 特效要炫：多粒子、几何法阵、贴图都可以，但**不能挡住怪和敌弹**。
  - 大法阵画在 NPC 后面，只画线不填色，亮度走 `FxSafety.Intensity`。
  - 跟着人走的特效用 `FxParticle.Follow`（M1-8）。
  - 不在移动的东西身上生成世界粒子（M1-2）。
- 设置里的特效档位要能缩放：粒子数走 `FxQuality.Particles`，圆周分段走 `FxQuality.Segments`。
- 近战判定不缩：触碰类、近身类字形的判定覆盖身前整块，贴脸也打得中，不要求站在特定距离。
- 先竖切再铺开，试通一步锁一步，每轮只改一处。
- **不做自动进游戏测试**：交编译通过的版本和手测步骤，用户最后一次手测（M1+M2 一起）。
- 新 `.cs` / `.md` / `.hjson`：UTF-8 无 BOM、CRLF、无裸 LF。PowerShell 变量名不要只差大小写，函数别叫 `Rd`。
- `CanUseItem` 被拒时的提示一次按下只出一条（M1-2）。
- 提交 main，前缀 `M2-<n>：`，简短中文，不 push。不要顺手提交 tML 重写的 hjson（第 2.0 节由集成者单独处理）。

## 9. 验收门（M2 整体）

1. 镇渊钉：研究"锚" → 地狱节点旁培育熔律晶 → 满月在地狱通道布阵 → 打肉山时镇渊带触发、肉山加速被锁 25 秒。用 M1 火·律晶做只出残印。
2. 9 个秘仪都能用调试器在 10 分钟内拿到全套材料并做出来，克制有反编译依据。
3. 7.2 / 7.3 / 7.4 的上限都能在调试器或提示行里看到当前值，超不过。
4. 编译 0 错误 0 警告；只读评审没有未处理的必改。
5. 一份 M1+M2 合并手测清单（带 ★，先写调试器捷径）。
