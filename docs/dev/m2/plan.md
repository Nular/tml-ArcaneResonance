# M2 开发计划（到血肉之墙）

> 条目：it_0e3373c8。只写计划，不写代码。
> 依据：`docs/design/chosen-design.md` 11.1（M2 行）、4、5.1-5.4、7、8、9、10、11.2；`docs/dev/m1/m1-review.md`（17 条建议）；M1 各组报告与 `docs/dev/conventions.md`；`docs/art/pixel-guide.md`。
> M1 的做法照搬：**接口桩先行 → 一条竖切跑通 → 横向分组并行 → 集成 → 秘仪分批 → 美术跟每轮 → 评审 → 用户一次手测**。

## 0. M2 要交付什么

| 线 | 内容（11.1 M2 行） |
|---|---|
| A 研究 | 随机笔记、字形书拖拽拼装、字形到 25 个、真名之书、签名线索系统、学者 NPC |
| B 炼金 | 黄铜坩埚（3 魔素）、杂交、各群系亲本、镶嵌 1 孔、余韵植物 3 种、产能花与魔力池、女巫 NPC |
| C 仪式 | 不谐层（不谐地＋扩散档位）、净化法阵、灵脉＋占卜叉＋灵桩、天象仪式全套、字形"阵"形态 |
| 秘仪 9 个 | 世界吞噬怪、克苏鲁之脑、蜂王、骷髅王、独眼巨鹿、血肉之墙（门）、血月、哥布林军队、通用爆发 |
| 门 | **镇渊钉**：研究的锚定法阵 ＋ 地狱节点旁培育的熔律晶 ＋ 满月地狱里的对称布置 |
| 上限 | 7.2 肉前 ×1.35、7.3 四乘区（本体 ×1.25、装备 +12%、环境 +12%、药剂 +8%）、7.4 非伤害上限 |
| 美术 | 11.2：M2 约 70 张 |

## 1. 轮次总表

| 轮 | 编号 | 内容 | 谁做 | 并行 | 预计【估算】 |
|---|---|---|---|---|---|
| R0 | M2-1 | 接口桩、共享文件改动、M1 遗留里该先做的建议 | 集成者 1 个 | 否 | 3-4 小时 |
| R1 | M2-2 | 竖切：镇渊钉最小链路（研究 → 培育 → 布阵 → 镇印 → 克制肉山） | 1 个 worker，按顺序做 | 否 | 3-4 小时 |
| R1 后 | — | 用户可选看一次竖切（不强制；用户说 M1+M2 一起手测） | — | — | — |
| R2 | M2-3 | 横向 6 组：A1、A2、B1、B2、C1、C2 | 6 个 worker，各自 worktree | 是 | 每组 2.5-4 小时 |
| R3 | M2-4 | 集成：依次合并、落实各组"需集成"、编译 | 集成者 | 否 | 2-3 小时 |
| R4 | M2-5 | 秘仪第 1 批（4 个） | 1-2 个 worker | 可 2 个 | 3-4 小时 |
| R5 | M2-6 | 秘仪第 2 批（4 个） | 1-2 个 worker | 可 2 个 | 3-4 小时 |
| 每轮后 | M2-A* | 美术：把这一轮的占位图重画 | 美术会话，只提交 png | 和下一轮并行 | 每批 1-2 小时 |
| R6 | M2-7 | 只读评审（联机、上限、特效、存档、文档） | 1 个只读 worker | 否 | 1-2 小时 |
| R7 | M2-8 | 修评审必改；汇总 M1+M2 手测清单 | 集成者 | 否 | 1-2 小时 |

每轮结束：`dotnet build` 0 错误 0 新警告，提交 main，前缀 `M2-<轮>：`，不 push，写报告 `docs/dev/m2/m2-<轮>-xxx.md`。

## 2. R0：接口桩（集成者写）

规则同 M1：

- 桩放在 `Common/`，签名写定，函数体可以是最简实现或空实现。
- 拥有组可以改自己那份桩的**函数体**，不能改签名。要改签名，在报告的"需集成"里写，由集成者改。
- 所有存档带 `ver`，消息按号段自注册（第 2.3 节）。

### 2.1 新接口

| # | 文件 | 签名（要点） | 谁用 | 函数体归谁 |
|---|---|---|---|---|
| 1 | `Common/Players/ArcaneZones.cs`（新 `ModPlayer`） | `float Body, Gear, Env, Potion`（每帧重置，各源 `AddGear(0.05f)` 这样加，区内按 7.3 规则截到区上限）；`float Final(bool mySpell)`＝四区相乘再截到 `StageCap()`；`static float StageCap()`（从 `SpellBalance` 挪来，7.2 表）；非魔法职业只吃装备区和药剂区，合计 ≤ ×1.2 | A2 本体区、B2 镶嵌和药剂、C1 环境区（`AuraSystem.SpellFactor`） | 集成者（数值表在一处） |
| 2 | `Common/Players/ArcaneLimits.cs` | 7.4 非伤害上限常量和截断：耗蓝 −35%、减伤 8%（肉前）、移速 +20%、回血 +4/秒；`ClampDefense(Player)`、`ClampMana(...)` | B 药剂、镶嵌、秘印 | 集成者 |
| 3 | `Common/Aura/AuraNodes.cs` | 从 `Content/World/AuraNodeSystem` 抽出只读：`IReadOnlyList<AuraNode> All`、`record struct AuraNode(Point Tile, int Aspect, int Strength, bool FromBoss)`、`bool TryNearest(Vector2 world, float range, out AuraNode n)`、`bool InLayer(AuraNode, Layer)`（地狱 / 地下 / 地表） | 竖切（地狱节点）、B（节点旁培育）、A（学者提示）、C2 | C2 |
| 4 | `Common/Aura/LeyLines.cs` | `IReadOnlyList<(int a, int b)> Edges`（节点最小生成树）、`float StrengthAt(Point tile)`（0-1，离灵脉越近越大）、`event Action Rebuilt` | C2 灵桩、占卜叉；B 产能花；秘仪"地利" | C2 |
| 5 | `Common/Aura/Dissonance.cs` | 只读：`ushort Get(Point cell)`（转调 `AuraSystem`）、`bool IsDiscordTile(int tileType)`、`bool Protected(Point tile)`（床、晶塔、城镇房、净化阵 25 格）；写入请求：`Pollute(Vector2 world, DissonanceSource src, int amount)`，客户端每秒合并上报、服务器夹值（10.1"客户端扣灵气每秒合并上报"同一套） | A2 施法、B 坩埚、C 仪式（设计 3.3"施法、炼金、仪式都加不谐"） | C1 |
| 6 | `Common/Data/InlayData.cs` | `readonly struct InlayData`（最多 1 孔，M3 起 2 孔：`CrystalData Gem0`）、`Save/Load/Write/Read`；`static bool TryGet(Item, out InlayData)`；`GlobalItem` 本体在 B2 | A2（字形书可镶嵌？见 6.2 待定）、B2 | B2 |
| 7 | `Common/Data/ManaNetwork.cs` | `interface IManaSource { int Available { get; } bool TryDraw(int amount); }`；`static IManaSource FindNear(Point tile, int range)`（服务器） | B2 产能花和魔力池；B1 黄铜坩埚、C 秘仪构建"持续扣魔力池或玩家魔力"（4.4） | B2 |
| 8 | `Common/Data/SeedData.cs` | 带数据的种子：`readonly struct SeedData(byte Species, byte TraitMask, byte Generation)`、`CanStack` 按数据分组的帮助函数 | B1；C 蜂王秘仪要"烟露草" | B1 |
| 9 | `Common/Research/SignatureClues.cs` | 把 A1 `ResearchPlayer.Clues` 的读写抬成接口：`Reveal(Player, int npcType, int aspect, ClueSource src)`、`IReadOnlyCollection<int> Known(Player, int npcType)`；`ShareResearchWithTeam` 开时同队共享 | A1（扫描、真名书）、C（尝试结果）、学者 NPC | A1 |
| 10 | `Common/Research/TrueNames.cs` | `int RuneCount(int npcType)`、`int RuneOf(int npcType, int i)`（按世界种子）、`void Observe(int npcType, int moveId)`（Boss 每出一招调一次）、`int Lit(Player, int npcType)`；亮满一半时调 `SignatureClues.Reveal` | A1 真名书；C 各秘仪的克制 GlobalNPC 上报"招式" | A1 |
| 11 | `Content/Ritual/Signatures.cs`（已有，改） | 每世界随机的部分（4.6：1 个固定＋1-2 个随机，`RandomSignatures` 开时）；存世界 `c.signatures` v1，进服下发；`CountMatches` 展开复合魔素（熔＝火＋土），**镇渊钉的 3 魔素匹配要它** | 所有秘仪、图录 | C（集成者在 R0 写，C 组后续维护） |
| 12 | `Common/Npcs/ArcaneTownNPCBase.cs` | 城镇 NPC 基类：入住条件、按进度的对话表 `Func<Player, string[]>`、商店、一句"传闻"提示（接 `SignatureClues`） | A1 学者、B2 女巫 | 集成者写基类，各组写子类 |
| 13 | `Content/Ritual/Counters/CounterKit.cs` | 4.9 五种手段的共用件：`SlowGlobalNPC`（M1 已有写法抽出）、`ProjectileBlock.Register(npcType, projType, Func<NPC,bool> active, float keep)`（`GlobalProjectile.OnSpawn`，只在服务器 / 单机）、`SummonBlock.Register(npcType, childType, float chance)`、`Reveal.Register(...)`（本地描边＋免疫某 debuff）、`MarkDebuff`（受伤 +≤10% 或防御 −≤15） | R4/R5 秘仪 | 集成者写桩，R4 第一个用到的人实现 |
| 14 | `Content/Ritual/WardSystem.cs` | 镇印（4.2、4.7）：世界数据列表 `WardData(RiteKind, Point core, Rectangle band, int triggerTicks, ...)`、`PostUpdateWorld` 检查触发、触发一次就散、存世界 `c.wards` v1、进服下发 | 镇渊钉（竖切）、血月、哥布林 | 竖切 worker 实现 |
| 15 | `Content/Ritual/RiteRecipes.cs`、`RiteDiagram.cs`（已有） | `RitePartKind` 追加：`ChainStake`（封锁）、`AnchorPile`（锚定）、`BurstPedestal`（爆发）；配方加 `Output = Sigil / Ward`；4.3"每个基座一件祭品"先不做（见 6.3） | 所有秘仪 | 集成者 |

### 2.2 共享文件里 R0 一起改的

| 文件 | 改什么 |
|---|---|
| `Common/Research/ResearchIds.cs` | M2 全部研究 ID 一次加好，放进 `ResearchIds.M2`（调试器"解锁全部 M2"靠它）；只追加 |
| `Common/Configs/ArcaneServerConfig.cs` | 没人读的设置项说明里加"(M2)"/"(M3)"（评审 2.8）；`AllowWorldChanges` 在 `GlyphWorld` 三个入口判一下 |
| `Content/Debug/ArcaneDebugger.cs` | 加"解锁全部 M2 研究""给 M2 全套物品""满月 / 新月""召唤测试 Boss"四个模式；以后每组的新物品由集成者加进全套 |
| `Content/Ritual/SigilItemBase.cs` | 每人身上最多 3 枚秘印（评审 2.6，`CanPickup` 数背包） |
| `Common/Fx/FxParticles.cs` | 粒子颜色乘 `FxSafety.Intensity` 的入口；`BehindProjectiles` 层只给爆散用（评审 3.5） |
| `docs/dev/conventions.md` | M2 目录归属表、号段、存档键 |

### 2.3 号段与存档键

| 段 | M1 已用 | M2 可用 |
|---|---|---|
| 底座 0-31 | 0-4 | 5-31（集成者） |
| A 32-79 | 32-39 | A1 40-59、A2 60-79 |
| B 80-127 | 80-85 | B1 86-105、B2 106-127 |
| C 128-191 | 128-136 | C1 137-160、C2 161-180、秘仪 181-191 |

存档键前缀照旧：`a.` / `b.` / `c.` / `core.`，每组在报告里列出新键。

## 3. R1：竖切 —— 镇渊钉（1 个 worker，按顺序）

目标：从新角色到"肉山被钉住"的最短链路全部能走，其余 M2 内容一概不做。

| 步 | 内容 | 文件（只许改这些） | 依赖 |
|---|---|---|---|
| 1 | A：固定笔记"锚"（`A.Note.Anchor`），前置＝打过克眼或世吞 / 克脑任一（`downedBoss1/2`），解锁锚定法阵图、镇渊铁桩、镇渊钉秘仪 | `Content/Research/ResearchData.cs`（追加一张笔记）、`ResearchText.cs` | R0 的 `ResearchIds` |
| 2 | B：熔律晶：地狱层、8 格内有节点、格灵气 ≥ 600 时第二魔素＝律，主魔素按岩浆＋狱石 / 灰烬给"熔"。只加这一条生长规则 | `Content/Alchemy/Crystals.cs` | R0 的 `AuraNodes` |
| 3 | C：镇渊铁桩（锚定形基座，1×3）、配方"镇渊钉"（阵核熔·律、祭品狱石锭 10＋骨头 30＋火·律药剂 1【占位，见 6.2】、满月、地狱、构建 45 秒） | `Content/Ritual/RiteParts.cs`、`RiteRecipes.cs`、`RiteFx.cs` | R0 的 `RitePartKind.AnchorPile` |
| 4 | C：镇印系统＋镇渊带：成功后在阵心左右各 150 格生成一段镇渊带（不产出物品）；任何 Boss 进入带内触发：带内敌人移动 −15%、玩家 +10%，持续 25 秒，触发一次就散 | `Content/Ritual/WardSystem.cs`（新）、`WardFx.cs`（新） | R0 桩 #14 |
| 5 | C：克制肉山（签名火·土·律，锚定，25 秒）：触发时记下肉山当时的速度，之后 `PostAI` 把速度大小钳在这个值（只读 `ai[]`、不写）。先对照反编译的 aiStyle 27 确认"血越少越快"是怎么算的 | `Content/Ritual/Counters/WallAnchor.cs`（新）、`Signatures.cs` | R0 桩 #11、#13 |
| 6 | 调试器"镇渊钉全套材料"；图录"下一步"补一行 | `ArcaneDebugger.cs`（由 worker 改，竖切例外）、`Codex.cs` | — |
| 7 | 中英文本、占位图、报告和手测 | 两个 hjson（竖切例外）、`docs/dev/m2/m2-2-slice.md` | — |

验收：编译 0 错误；报告里列出 aiStyle 27 的依据；手测步骤能用调试器 10 分钟内走完。

特效：镇渊带是地面上一条长长的锁链纹（只画线，在 NPC 后面），触发时整条带亮一次、铁桩钉下去。肉山被钉住时画在它身上的是几根锁链线，不生成跟着它走的世界粒子（M1-2 的坑）。

## 4. R2：横向分组（6 组并行）

通用规则：

- 每组一个 worktree：`..\ArcaneResonance-wt\<组>\ArcaneResonance`。末级目录必须叫 `ArcaneResonance`，否则 tML 会生成 `a1.tmod` 这类文件（M1 踩过）。分支 `m2/<组>`。
- 只改下表的目录和文件。共享文件（第 2 节、`conventions.md` 第 2 节）只许集成者改，需要的写进报告"需集成"。
- 本组 worktree 编译 0 错误，提交本分支；写 `docs/dev/m2/m2-<组>.md`：改动文件、规则、需集成、编译、手测（★）、新占位图。
- 不自动进游戏测试。

| 组 | 范围 | 只许改 | 依赖 | 预计【估算】 |
|---|---|---|---|---|
| **A1 研究** | 随机笔记（按世界种子从笔记池抽，锚点 / 禁格随机，固定笔记保留）、签名线索系统（扫描、真名书、尝试三路汇总到 `SignatureClues`）、真名之书（物品＋UI，一个 Boss 一页）、学者 NPC（入住、按进度的传闻、卖笔记残页）、研究桌 2 级 | `Content/Research/**`、`Content/Npcs/Scholar*`、桩 #9 #10 的函数体 | R0 #9 #10 #12 | 4 小时 |
| **A2 字形** | 字形到 25 个（新增 17 个：形态"脚下""阵"，效果"治疗""干扰"……，增强"范围""分裂""追踪""延时""连锁"，按 candidates A.4 选）、拖拽拼装 UI（链长 4，4 槽，A.3 肉前）、"阵"形态（最多 3 个：陷阱 / 增幅环 / 增益区，增幅环算环境区）、本体区挪进 `ArcaneZones` | `Content/Glyphs/**`、`Common/Casting/**` | R0 #1；"阵"的增幅环读 `ArcaneZones.Env` | 4 小时 |
| **B1 培育** | 黄铜坩埚（3 魔素、同阶嬗变 3 进 1 出）、杂交（相邻开花＋随机更新、性状遗传到 `SeedData`）、各群系亲本（每群系 1 种野生草药，世界生成＋补生成）、余韵植物 3 种（本 mod 法术打空落地小概率长，32×32 区域上限 8 株）、烟露草（蜂王秘仪要）、魂印（6.2 待定） | `Content/Alchemy/**`（除 B2 的文件）、桩 #8 | R0 #8；余韵植物要 A2 的法术命中回调（用 `GlyphSpellProj` 现有 `OnKill`，由 A2 在报告里给入口） | 4 小时 |
| **B2 器物** | 镶嵌 1 孔（`GlobalItem`，魔法武器和字形书可镶，宝石＝晶体，给装备区）、产能花与魔力池（TE，给坩埚、晶体培育架、秘仪供魔力，站池边回蓝 ≤ 7.4）、女巫 NPC、药剂区（同时最多 3 个、伤害取最高） | `Content/Inlay/**`、`Content/Mana/**`、`Content/Npcs/Witch*`、桩 #6 #7 的函数体 | R0 #1 #2 #6 #7 #12 | 3.5 小时 |
| **C1 不谐** | 不谐地（白名单方块转化、记原类型可逆、保护 25 格、档位 关/温和/标准，肉前不扩散、肉后 `GlobalTile.RandomUpdate`）、净化法阵（小仪式，逆转不谐地）、`Pollute` 落地（施法 / 坩埚 / 仪式加不谐）、环境区接入 `SpellFactor`（评审 2.4） | `Content/World/Discord*`、`Content/Ritual/Purify*`、桩 #5 的函数体 | R0 #1 #5 | 3.5 小时 |
| **C2 灵脉与天象** | 灵脉（节点最小生成树，世界生成＋补生成）、占卜叉（找节点）、灵视（看灵脉，饰品）、灵桩（节点上立桩，灵气上升）、天象仪式全套（止雨、唤风、止风、跳黎明 / 黄昏、提前结束血月、锁月相 ≤ 3 天，每游戏日一次，配置开关）、节点 API 抽到 `Common/Aura/AuraNodes.cs` | `Content/World/AuraNode*`、`Content/World/Ley*`、`Content/Ritual/Weather*`、`Content/Ritual/RainRiteSystem.cs`、桩 #3 #4 的函数体 | R0 #3 #4 | 4 小时 |

组间依赖都走桩，没有组要等另一组的代码。B1 的余韵植物要一个"法术落地"的回调：R0 在 `Common/Casting` 里加 `static event Action<Vector2, int aspect> SpellLanded`，A2 在弹幕 `OnKill` 里触发。

## 5. 秘仪分批

| 批 | 轮 | 秘仪 | 形（新基座） | 手段 | 依赖 |
|---|---|---|---|---|---|
| 门 | R1 | **血肉之墙 镇渊钉**（镇印） | 锚定（镇渊铁桩） | 减速（锁加速） | R0；建起镇印系统 |
| 第 1 批 | R4 | 世界吞噬怪 脉锁链 | 封锁（锁链桩） | 标记增伤＋减速 | R3；`CounterKit` 的 `MarkDebuff`；B1 魂印"碎魂" |
| | | 骷髅王 安魂钟 | 封锁 | 减速（手臂挥击间隔）＋标记增伤 | 蜡烛＝M1 稳定烛台；B 生命药剂 |
| | | 独眼巨鹿 炉心篝火 | 领域（M1 重岩基座复用） | 拦弹幕（暗影之手、冰刺） | `CounterKit.ProjectileBlock`；先实测巨鹿弹幕的 `IEntitySource` |
| | | 通用爆发 | 爆发（三角基座） | 无签名，只通用效果 | 爆发形基座 |
| 第 2 批 | R5 | 克苏鲁之脑 真视之眼 | 镜像（M1 镜面基座） | 显形 | `CounterKit.Reveal`；B"灵视药剂" |
| | | 蜂王 安眠香云 | 领域 | 拦召唤＋冲刺前摇 | `CounterKit.SummonBlock`；B1 烟露草（杂交产物） |
| | | 血月 朱月潮汐（镇印） | 领域 | 唤引（把怪引到阵边） | 镇印系统（R1）；B1 余韵植物或"血水" |
| | | 哥布林军队 断途石圈（镇印） | 封锁 | 拦弹幕（巫师瞬移记号）＋进度 +30% | 镇印系统；B"律药剂" |

分两个 worker 时：第 1 批按"封锁 2 个"和"领域＋爆发 2 个"分；第 2 批按"Boss 2 个"和"镇印 2 个"分。共享的 `Signatures.cs`、`CounterKit.cs`、两个 hjson、调试器由集成者在批末合并时改。每个秘仪的克制都要先对照反编译的原版 AI 写依据（M1 的克眼、史莱姆王都这样做了），写进报告。

每个秘仪都按 4.5 / 4.7 交付：通用效果对 Boss ≤ 6% 最大血量、克制 10-25 秒、专家 ×0.8 / 大师 ×0.65、适应、每场一枚、全队上限；调试器给秘印和全套材料；图录记录克制和尝试。

## 6. 风险与待定

### 6.1 风险

| 风险 | 说明 | 对策 |
|---|---|---|
| 联机：不谐地转方块 | 大面积方块改动要分帧 `SendTileSquare`，否则卡服 | C1 每帧最多转 N 格，服务器单点执行 |
| 联机：镇印触发 | 只在服务器判，进服玩家要拿到镇印列表 | 镇印存世界、`OnEnterWorld` 下发（M1 评审 1.8 同类问题：进服时把秘印"已用"表也补发） |
| 联机：真名书观察 | "看到 Boss 一招"是各客户端本地看到的，可能不一致 | 招式事件由服务器的克制 GlobalNPC 发包，客户端只累计 |
| 联机：客户端先付后退 | 评审 1.5、1.6：陶锅、阵心的退款可以被假包刷 | R0 改成服务器校验通过才扣、或服务器只退"已登记扣过的"；M2 新坩埚、产能花照新写法 |
| 联机：灵气区请求不限频 | 评审 1.7 | R0 给 `AuraRegionRequest` 加每玩家冷却 |
| 联机：冰冻水面不同步 | 评审 1.9 | A2 顺手改成 `NetMessage.sendWater` |
| 联机：研究完成竞态 | 评审 1.10 | A1 顺手改：客户端先确认点数再让服务器清盘 |
| 性能：大世界扫描 | `AuraFlow` 每 5 秒全图、不谐地 `RandomUpdate`、灵脉距离查询 | C1 / C2 报告里给大世界一次运算的耗时；灵脉 `StrengthAt` 用缓存的距离场 |
| 性能：绘制分配 | 评审 3.4、5.3、5.4、5.5（每帧 `new List`、闭包、遍历全部 TE） | R0 修 `RiteFx`；以后新特效照"静态缓冲、不建闭包、阵心列表缓存"写 |
| 平衡：四乘区 | 本体区以外第一次出现，容易超 | 全部走 `ArcaneZones.Final`，阶段上限一处截；R6 评审逐项核 |
| 原版 AI 未核实 | 第 5 节写着"按记忆写" | 每个克制先反编译确认，再动手；对不上就在报告里写实际做法 |
| 范围 | M2 设计估 18 周，内容量是 M1 的约 2 倍 | 严格按轮做，竖切先过；每组超时就报 question，不扩范围 |

### 6.2 待定（需要指挥或用户定）

| # | 问题 | 我的建议 |
|---|---|---|
| 1 | **魂印**（4.3 祭品"魂印"，世吞"碎魂"、肉山"亡灵类魂印"、血月"魂印"）设计没写怎么得到 | B1 做：在 M1 的阵心里用"封锁"小仪式把附近击杀的怪的魂收进空瓶，出"魂印·X"；竖切先用火·律药剂占位 |
| 2 | 字形书能不能镶嵌 | 不能。字形书已有书芯；镶嵌只给原版和其他 mod 的魔法武器，避免本体区和装备区来源重叠 |
| 3 | 随机笔记会不会让 M1 的固定笔记失效 | 不会。M1 的 8 张固定笔记保留，随机笔记只用在 M2 新增研究上 |
| 4 | 4.3"每个基座一件祭品"（祭品放在基座上而不是从背包扣） | M2 不做，保持背包扣；放到 M3 和注魔祭坛一起做 |

### 6.3 M1 评审 17 条建议怎么处理

| 条 | 内容 | M2 什么时候做 |
|---|---|---|
| 1.5、1.6 | 陶锅、阵心的先付后退能刷物品 | R0（集成者） |
| 1.7 | 灵气区请求不限频 | R0 |
| 1.8 | 中途进服拿不到秘印"已用"表 | R0（`OnEnterWorld` 补发） |
| 1.9 | 冰冻水面不同步 | R2 A2 |
| 1.10 | 研究完成竞态 | R2 A1 |
| 2.4 | `SpellFactor` 没接 | R2 C1（环境区） |
| 2.6 | 身上最多 3 枚秘印 | R0 |
| 2.8 | 10 个设置项没人读 | R0 写"(M2)"标记；C1 接 `DiscordLand` / `DiscordTide`、C2 接天象、A1 接 `ShareResearchWithTeam`、R0 接 `RandomSignatures` |
| 3.4 | 基座闪红粒子不随档位 | R0 |
| 3.5 | 粒子不乘亮度、`BehindProjectiles` 盖 NPC | R0 |
| 4.4 | 物品读档不看 `ver` | R0（`SigilData`、`CrystalData` 加迁移入口） |
| 5.3、5.4、5.5 | 绘制每帧分配、闭包、遍历全部 TE | R0 修 `RiteFx` / `MountainSeal`；R4 写新秘仪时照新写法 |
| 6.2 | 旧设计文档是 LF | 不做（git 存的一样是 LF，不影响） |
| 7.2 | 签名不随世界随机 | R0（桩 #11） |
| 7.4、7.5 | M1 手测文字错误 | R7 汇总手测清单时一起改 |

## 7. 美术清单（每轮新增图交美术会话）

规则：按 `docs/art/pixel-guide.md`（2x 美术像素、物块 16 px＋2 px 间隔、alpha 只用 0/255、光从左上、描边用材质最暗色）。各轮 worker 只出占位图（脚本只写不存在的文件），在报告里列文件、尺寸、帧布局。美术会话在 main 只提交 png，worker 和集成者不碰它的 png，提交时只写自己的路径。

| 轮 | 新图【估算张数】 | 内容 |
|---|---|---|
| R1 竖切 | 6 | 镇渊铁桩物品＋1×3 方块、镇渊钉镇印图标（图录用）、镇渊带 Buff 图标、肉山被钉 Buff、笔记"锚"图标（若研究桌用图） |
| R2 A1 | 8 | 真名之书、笔记残页、学者 NPC（行走 / 坐下 / 头像，按原版城镇 NPC 帧表）、研究桌 2 级 物品＋物块 |
| R2 A2 | 10 | 17 个新字形共用一张符文表（16×16 × 17，接 `FxTextures.Runes` 的格式）、"阵"形态 3 种地面标记、字形书 4 槽的 UI 槽位 |
| R2 B1 | 18 | 黄铜坩埚 物品＋2×2 方块、6 种群系亲本（种子＋草药＋3 阶方块，按 M1 苔铃格式）、余韵植物 3 种（方块）、烟露草、魂印空瓶＋魂印 |
| R2 B2 | 9 | 产能花（方块 3 阶）、魔力池 物品＋方块、女巫 NPC 帧表、镶嵌孔 UI 小图标、3 种新药剂 |
| R2 C1 | 7 | 不谐地方块 4 种（石、土、沙、雪，按原版物块帧表）、净化法阵核心 物品＋方块、净化粉笔 |
| R2 C2 | 8 | 占卜叉、灵视饰品、灵桩 物品＋方块、天象仪式基座 2 种（唤风、晨昏） |
| R4 秘仪 1 | 8 | 锁链桩 物品＋方块、三角基座 物品＋方块、4 枚秘印 |
| R5 秘仪 2 | 6 | 2 枚秘印、2 个镇印图标、2 个克制 Buff |
| 合计 | 约 80 | 11.2 估 M2 约 70 张；多出的是 NPC 帧表和符文表 |

## 8. 用户偏好（每个 worker 的任务说明里都写上）

- 特效要炫：多粒子、几何法阵、贴图都可以，但**不能挡住怪和敌弹**：大法阵画在 NPC 后面，只画线不填色，亮度走 `FxSafety.Intensity`；跟着人走的特效要用 `FxParticle.Follow`（M1-8），不要在移动的东西身上生成世界粒子（M1-2）。
- 设置里的特效档位要能缩放：粒子数走 `FxQuality.Particles`，圆周分段走 `FxQuality.Segments`。
- 近战判定不缩：触碰类、近身类字形的判定覆盖身前整块，贴脸也打得中，不要求站在特定距离。
- 先竖切再铺开，试通一步锁一步，每轮只改一处。
- **不做自动进游戏测试**：交编译通过的版本和手测步骤，用户最后一次手测（M1+M2 一起）。
- 新 `.cs` / `.md` / `.hjson`：UTF-8 无 BOM、CRLF、无裸 LF。PowerShell 变量名不要只差大小写，函数别叫 `Rd`。
- `CanUseItem` 被拒时的提示一次按下只出一条（M1-2）。
- 提交 main，前缀 `M2-<轮>：`，简短中文，不 push。

## 9. 验收门（M2 整体）

1. 镇渊钉：研究"锚" → 地狱节点旁培育熔律晶 → 满月在地狱通道布阵 → 打肉山时镇渊带触发、肉山加速被锁 25 秒。
2. 9 个秘仪都能用调试器在 10 分钟内拿到全套材料并做出来，克制有反编译依据。
3. 7.2 / 7.3 / 7.4 的上限都能在调试器或提示行里看到当前值，超不过。
4. 编译 0 错误 0 警告；只读评审没有未处理的必改。
5. 一份 M1+M2 合并手测清单（带 ★，先写调试器捷径）。
