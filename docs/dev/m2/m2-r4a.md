# M2-R4a：世界吞噬怪 脉锁链、骷髅王 安魂钟

> 条目 it_6b0781ff。分支 `m2/r4a`（worktree `..\ArcaneResonance-wt\r4a\ArcaneResonance`），起点 main `9a01558`，中途 `git merge main` 到 `a7a3103`（快进，含 CounterKit 执行端、PickRecipe 决胜、`BossFight.Counts`）。
> 依据：`docs/dev/m2/plan.md` 第 5、8 节；`docs/design/chosen-design.md` 4.5、4.7、4.9、5.3；`docs/dev/m2/m2-5b-counterkit.md`。
> 没进游戏，没联机测，只有编译结果。没合并 main，没 push。

## 1. 改动文件

全部在 `Content/Ritual/Arcana/` 下，共享文件一个没改。

| 文件 | 内容 |
|---|---|
| `VeinChain/VeinChainRite.cs` | 本批研究 ID 登记；锁链桩（方块＋物品）；脉锁链配方、基座、世吞签名、CounterKit 规则；`ArcanaAspects`（拆复合魔素判断、按本世界签名造"完美阵核"） |
| `VeinChain/VeinChainCounter.cs` | `VeinLockDebuff`；`EowChainSync`（把克制 Debuff 和适应同步到所有体节）；`EowChainLook`（体节间的锁链画面） |
| `VeinChain/VeinChainSigil.cs` | 脉锁链秘印；通用效果弹幕 `VeinChainProj`；`VeinChainPlayer`（15% 伤害沿链传递） |
| `VeinChain/ArcanaBossCap.cs` | 通用效果对 Boss 的 6% 封顶（两种秘印共用；世吞所有体节共用一份额度） |
| `Requiem/RequiemRite.cs` | 安魂钟配方、骷髅王签名、CounterKit 规则；`RequiemDebuff`；`RequiemHandSync`（头的 Debuff 抄给手）；`SkeletronHandCounter`（挥击间隔 +40%）；头上的画面 |
| `Requiem/RequiemSigil.cs` | 安魂钟秘印；通用效果弹幕 `RequiemBellProj`；`RequiemAuraNPC`（钟声范围里亡灵增伤、其他减速） |
| `VeinChain/*.png`、`Requiem/*.png` | 8 张占位图（第 8 节） |

占位图脚本放在仓库外：`..\ArcaneResonance-wt\r4a\gen_r4a_placeholders.py`（本条只许改 `Arcana/**`），只写不存在的文件。

## 2. 克制依据（反编译 tML 1.4.4.9 `Terraria.NPC`，ilspycmd 8.2）

### 2.1 世界吞噬怪（`AI_006_Worms`、`SetDefaults`、`DropEoWLoot`）

- 头 13、身 14、尾 15 是各自独立的 NPC：`SetDefaults` 里三种都**没有** `boss = true`；AI 里 `if (type >= 13 && type <= 15) realLife = -1;`，每节自己的血。
- `boss = true` 只在 `DropEoWLoot` 里最后一节死时临时设。原版只有 `NPCID.Sets.ShouldBeCountedAsBoss = {517, 422, 507, 493, 13, 664}` 里有头 13。→ 已由 M2-5b 的 `BossFight.Counts` 处理（我提过的问题，见 work_report）。
- 分裂：身体前面那节死了（`!Main.npc[(int)ai[1]].active`），它就 `type = 13; SetDefaultsKeepPlayerInteraction(type)` 变成头；后面那节没了就变成尾 15。`SetDefaults` 第 3583 行把 `buffTime` / `buffType` 全清零，GlobalNPC 状态也重建。
- 头的速度：`num50 = 10f; num51 = 0.07f`（专家 12 / 0.15），身体跟着 `ai[1]` 那节走。

**做法**：

| 部分 | 谁做 | 怎么做 |
|---|---|---|
| 克制落在哪 | `SigilSystem.TryApplyCounter`（共享） | 签名登记在头 13。秘印释放时服务器找最近的头 |
| 移动 −20% | CounterKit `Slow`（执行端 `CounterKitNPC.PostAI`） | 13 / 14 / 15 各登记一条 `Slow(type, buff, 0.8)` |
| 受伤 +8% | CounterKit `Mark`（执行端 `ModifyIncomingHit`） | 13 / 14 / 15 各登记一条 `Mark(type, buff, 0.08)`，在 4.5 的 ≤ +10% 以内 |
| 全身都吃到 | 本目录 `EowChainSync`（服务器 / 单机） | 克制进行中每 10 帧检查一次，没有 Debuff 的体节补上剩余时间（`AddBuff` 原版同步）。分裂出来的新头（Buff 被 `SetDefaults` 清了）10 帧内补回 |
| 适应 | 本目录 `EowChainSync` | 克制结束后，每个头的 `CounterGlobalNPC.Adapted` 都加上这个 Debuff。分裂出来的新头也不能再吃同一个克制（4.7）。世吞全部消失后清零 |
| `ai[]` | — | 只读 `ai[1]`（画链子用），不写 |

### 2.2 骷髅王（aiStyle 11 头、aiStyle 12 手）

- 手：`ai[1]` = 头的索引；`ai[0]` = 左右（±1）。
- 头 `ai[1]`：0 普通，1 旋转（`ai[2] >= 800` 时进入），2 白天狂暴，3 消失。
- 手在头 `ai[1] == 0` 时处于 `ai[2] == 0`（或拍完回位的 3），每帧 `ai[3] += 1`（专家再 +0.5）。到 300 时 `ai[2]++`（0→1 抬手下拍，3→4 横扫），`netUpdate = true`。这段计数每一端都跑，服务器同步纠正。
- 头 35 是 `boss = true`；手 36 不是。

**做法**：

| 部分 | 谁做 | 怎么做 |
|---|---|---|
| 克制落在哪 | `TryApplyCounter` | 签名登记在头 35 |
| 挥击间隔 +40% | 本目录 `SkeletronHandCounter.PreAI`（每一端） | 手有 Debuff、`ai[2]` 是 0 或 3、头 `ai[1] == 0` 时，每 1.4 帧跳过 0.4 帧 AI（`PreAI` 返回 false）。计数速度变成 1/1.4，间隔 300→420 帧（专家 200→280）。跳过的那帧手只按惯性滑一帧，不会定身。已经开始的挥击、旋转、白天狂暴都不动 |
| 手受伤 +10% | CounterKit `Mark(SkeletronHand, buff, 0.10)` | 本目录 `RequiemHandSync`（服务器）每 10 帧把头的 Debuff 按剩余时间抄给 `ai[1]` 指向它的手 |
| 适应 | 共享 `CounterGlobalNPC`（头有签名） | 不用另做 |
| `ai[]` | — | 只读，不写 |

**依赖 CounterKit 的执行端**：`Slow`（世吞）、`Mark`（世吞、骷髅手）。没用 `ProjectileBlock` / `SummonBlock` / `Reveal`。本目录只写 CounterKit 盖不到的：世吞 Debuff 和适应同步到体节、骷髅手挥击间隔、头→手抄 Debuff、画面。

## 3. 数值

### 3.1 配方

| | 脉锁链（`RiteKind.VeinChain` 40） | 安魂钟（`RiteKind.Requiem` 41） |
|---|---|---|
| 形 | 封锁 `RiteForm.Seal` | 封锁 |
| 基座 | 锁链桩，每边 ≥ 2（双环），粉笔 ≥ 6 | 同左 |
| 研究 | `C.M2r.DiagramSeal` ＋ `C.M2r.VeinChain` | `C.M2r.DiagramSeal` ＋ `C.M2r.Requiem` |
| 阵核（`CoreOk`） | 含**虚**（复合晶拆开算） | 含**生** |
| 祭品 | 腐肉 ×10、魔矿 ×15、魂印·碎魂 ×1（B1） | 骨头 ×50、治疗药水 ×3 |
| 天时 | 新月夜（`!dayTime && moonPhase == 4`） | 黄昏 18:00-21:00（白天 `time ≥ 48600` 或夜里 `time < 5400`） |
| 地利 | 阵心周围 25 格内腐化方块（`TileID.Sets.Corrupt`）≥ 80 | 地牢入口左右 80 格、上下 50 格内，且阵里有 4 个稳定烛台、成 2 对镜像 |
| 构建 | 40 秒 | 40 秒 |
| 产出 | 脉锁链秘印 | 安魂钟秘印 |

天时、地利、阵核没对上都出残印（`ResidualAllowed = true`）。两个配方同用锁链桩，PickRecipe（M2-5b）按 CoreOk（虚 / 生）→ Time（新月 / 黄昏）→ Site（腐化 / 地牢）区分。

锁链桩：铁链 ×3、石块 ×10、铁锭（或铅锭）×2，铁砧，需研究"封锁法阵图"。

### 3.2 签名和克制

| Boss | 签名（默认） | 随机池 | 时长（经典 / 专家 / 大师） | 效果 |
|---|---|---|---|---|
| 世界吞噬怪（头 13） | 虚·土，虚固定 | 土、混、水 | 15 / 12 / 9.75 秒；3 个魔素对上 ×1.3 | 全部体节移动 −20%、受伤 +8% |
| 骷髅王（头 35） | 生·律，生固定 | 律、虚、风 | 同上 | 双手挥击间隔 +40%、手受伤 +10% |

签名只有 2 个魔素，正常玩法对上就是 2 个；×1.3 不会出现。

### 3.3 通用效果（秘印）

| | 脉锁链 | 安魂钟 |
|---|---|---|
| 物品伤害 | 24 | 40 |
| 做什么 | 锁链头朝光标飞 40 帧，碰到第一个敌人就链上，之后每 3 帧跳到最近的敌人（22 格内）。最多 6 个敌人；世吞体节不限（shortcut：80 节），先沿虫身找 10 格内的下一节 | 钟挂在施法者头上 96 px，跟人走 12 秒，半径 30 格 |
| 伤害 | 链上每个敌人每 0.5 秒受一次 24，共 8 秒（16 次）；施法者自己打链上敌人时，15% 传给链上相邻两个 | 0、4、8 秒各敲一次，范围内每个敌人受 40，亡灵 ×1.5 |
| 其他 | — | 钟响期间：范围内亡灵受伤 +15%，其他敌人移动 −30%（Boss 和 Boss 部件不吃，所以不和克制叠） |
| Boss 封顶 | 6% 最大血量。世吞所有体节共用一份：第一次命中时所有体节最大血量之和 × 6% | 6%（骷髅王头；手不是 Boss，不封顶） |

亡灵：`NPCID.Sets.Skeletons`、`NPCID.Sets.Zombies`，加幽灵、怨灵、诅咒骷髅头、地牢幽魂、木乃伊类、吸血鬼、死神、暗黑法师类等 23 种（`RequiemAuraNPC.extraUndead`）。

## 4. 特效

| | 内容 | 规则 |
|---|---|---|
| 脉锁链·释放 | 施法者手上 70 px 的法阵（双方形、刻度、6 个符文）展开 50 帧；36 个粒子绕着收进手里 | 粒子 `Follow` 施法者；数量 `FxQuality.Particles(36)` × 队友 0.5 |
| 脉锁链·链子 | 施法者 → 每个敌人：外晕＋亮芯两条线、每段 3 颗流动光珠（随档位）、贴图铁链环（受光）＋虚紫微光；每个被链的敌人身上一个六边形小法阵，脉冲时一圈冲击环 | 弹幕 `hide`＋`behindNPCs`，只画线不填色；亮度 `FxSafety.Intensity`，各层加起来 ≤ 1；敌人身上不生世界粒子 |
| 脉锁链·落空 | 锁链头碎成 18 个粒子 | 固定点，可以用世界粒子 |
| 脉锁链·克制 | 世吞每节之间画一串虚紫锁链环，头上 3 个转动符文 | 跟 NPC 一起画、画在本体下面，亮度 ≤ `MaxGlowOnEnemy × 0.5` |
| 安魂钟 | 30 格大法阵（外环、96 刻度、16 符文、八边形、八角星、内环双方形）跟人走；钟周围小法阵；8 条钟到外圈的细线；每次敲钟 3 道声波环从钟扩到外圈，72 个光点向外冲；钟按敲击摆动，受光青铜＋金色背光 | 法阵中心是施法者，每帧按位置画，跟人走；粒子 `Follow`；只画线；亮度同上 |
| 安魂钟·克制 | 每只手一团淡金光＋生之符文；头上 4 个绕转符文 | 同脉锁链克制 |

圆周段数走 `MagicCircle`（内部用 `FxQuality.Segments`）。没加新着色器。

## 5. 需集成

| # | 项 | 说明 |
|---|---|---|
| 1 | hjson 中英文本 | 见第 6 节 |
| 2 | 研究入口 | `C.M2r.DiagramSeal`、`C.M2r.VeinChain`、`C.M2r.Requiem` 已 `RegisterM2`，调试器"解锁全部 M2"能拿到。正常玩法要在 `Content/Research/M2Unlocks.cs` 挂到笔记上（建议：一张"封锁"2 级笔记给三项；或 `DiagramSeal` 给一张、两个秘仪各一张，前置分别是打过世吞 / 克脑、骷髅王前） |
| 3 | 阵心配方 | `RiteCore.cs` 第 534 行阵心的研究条件加上 `R4aResearchIds.DiagramSeal`（同 R1 的 `DiagramAnchor`），否则只研究了封锁的玩家做不出阵心 |
| 4 | 调试器"给 M2 全套" | 锁链桩 ×4、粉笔 ×6、稳定烛台 ×4、腐肉 ×10、魔矿 ×15、魂印·碎魂 ×1、骨头 ×50、治疗药水 ×3、`VeinChainSigil.Perfect`、`RequiemSigil.Perfect`（两个 `Perfect` 按本世界签名造阵核，随机签名也对得上）。秘印用 `SetData(XxxSigil.Perfect)`，同 M1 |
| 5 | 调试器"召唤测试 Boss" | 已有世吞、骷髅王，不用改 |
| 6 | 同基座配方 | 脉锁链、安魂钟同用锁链桩，靠 CoreOk / Time / Site 区分（M2-5b 的 PickRecipe）。R5 的断途石圈也是封锁形：请复用 `ArcaneResonance.Content.Ritual.Arcana.VeinChain.ChainStakeTile` 和 `R4aResearchIds.DiagramSeal`，不要再登记同名研究 ID（`RegisterM2` 重复会抛异常） |
| 7 | 世吞算 Boss 战 | 已在 M2-5b 落地（`BossFight.Counts`），本条按它写。`AuraNodeSystem` 世吞每个头死都生节点那条，M2-5b 报告已列 |
| 8 | 打包 | `dotnet build` 会顺手打包到 `Mods\ArcaneResonance.tmod`，覆盖了 main 的版本。集成者合并后在 main 重打一次 |

## 6. 本地化键（代码里都用 `GetLocalization(key, () => "English")` 注册了英文默认值）

| 键（`Mods.ArcaneResonance.` 后） | 英文 | 中文 |
|---|---|---|
| `Ritual.VeinChain.CounterLine` | Threaded on one vein - the pieces cannot scatter! | 一脉穿成——碎身再也散不开！ |
| `Ritual.Requiem.CounterLine` | The requiem tolls - rest, restless hands! | 安魂钟响——不安的手，歇下吧！ |
| `Ritual.Recipes.VeinChain.Name` | Vein Chain | 脉锁链 |
| `Ritual.Recipes.VeinChain.Success` | The vein chain is forged. A Vein Chain sigil appears. | 脉锁链铸成，出现了一枚脉锁链秘印。 |
| `Ritual.Recipes.Requiem.Name` | Requiem Bell | 安魂钟 |
| `Ritual.Recipes.Requiem.Success` | The bell is cast. A Requiem Bell sigil appears. | 钟已铸成，出现了一枚安魂钟秘印。 |
| `Research.Names.C_M2r_DiagramSeal` | Seal Diagram | 封锁法阵图 |
| `Research.Names.C_M2r_VeinChain` | Arcanum: Vein Chain | 秘仪：脉锁链 |
| `Research.Names.C_M2r_Requiem` | Arcanum: Requiem Bell | 秘仪：安魂钟 |
| `Items.VeinChainSigil.CoreLine` / `Items.RequiemSigil.CoreLine` | Core: {0} | 阵核：{0} |
| `Items.VeinChainSigil.ResidualLine` / `Items.RequiemSigil.ResidualLine` | Residual sigil: no counter effect | 残印：没有克制效果 |

tML 自动补、要集成者填的：

| 键 | 英文 | 中文 |
|---|---|---|
| `Items.VeinChainSigil.DisplayName` | Vein Chain | 脉锁链 |
| `Items.VeinChainSigil.Tooltip` | Throws a vein chain that links up to 6 enemies for 8 seconds<br>Linked enemies are hurt every half second, and 15% of your hits pass along the chain<br>A worm's segments can all be threaded<br>One per boss fight | 掷出一条灵脉链，最多链住 6 个敌人，持续 8 秒<br>链上的敌人每半秒受伤，你打中其中一个时 15% 的伤害沿链传给相邻的<br>蠕虫的体节可以全部穿上<br>每场 Boss 战只能放一枚 |
| `Items.RequiemSigil.DisplayName` | Requiem Bell | 安魂钟 |
| `Items.RequiemSigil.Tooltip` | Hangs a requiem bell over you for 12 seconds; it tolls three times within 30 tiles<br>Undead within take 15% more damage, other enemies move slower<br>Some great foes may fear it<br>One per boss fight | 在头顶挂起一口安魂钟，持续 12 秒，在 30 格内敲响三次<br>范围内的亡灵受伤 +15%，其他敌人移动变慢<br>某些强敌也许怕它<br>每场 Boss 战只能放一枚 |
| `Items.ChainStakeItem.DisplayName` | Chain Stake | 锁链桩 |
| `Items.ChainStakeItem.Tooltip` | A pedestal for seal-form arcana | 封锁形秘仪的基座 |
| `Tiles.ChainStakeTile.MapEntry` | Chain Stake | 锁链桩 |
| `Buffs.VeinLockDebuff.DisplayName` / `.Description` | Vein Lock / Threaded on one chain: slower, takes more damage | 脉锁 / 被一条链穿起：变慢、受伤增加 |
| `Buffs.RequiemDebuff.DisplayName` / `.Description` | Requiem / Its hands grow weary | 安魂 / 双手渐渐倦怠 |
| `Projectiles.VeinChainProj.DisplayName` | Vein Chain | 脉锁链 |
| `Projectiles.RequiemBellProj.DisplayName` | Requiem Bell | 安魂钟 |

（表里 `<br>` 是换行，hjson 里写成多行 `'''` 块，同 M1 秘印。）

## 7. 编译

| 次 | 时间 | 命令 | 结果 |
|---|---|---|---|
| 1 | 2026-12-02 00:08 | `dotnet build --no-incremental`（已 merge main `a7a3103`） | 0 个警告，0 个错误 |
| 2 | 2026-12-02 00:09 | 同上（改完弹幕的存活时间后） | 0 个警告，0 个错误；`bin\Debug\net8.0\ArcaneResonance.dll` 时间 00:09:42，里面有 `VeinChainProj`、`RequiemBellProj`、`SkeletronHandCounter`、`EowChainSync` |

打包也成功了（游戏没开），见需集成 #8。

编码：6 个 `.cs` 和本报告 UTF-8 无 BOM、CRLF、裸 LF 0。

## 8. 新占位图（交美术）

| 文件（`Content/Ritual/Arcana/` 下） | 尺寸 | 说明 |
|---|---|---|
| `VeinChain/ChainStakeItem.png` | 16×30 | 锁链桩物品：石座、铁柱、顶上一个铁环 |
| `VeinChain/ChainStakeTile.png` | 18×36 | 1×2，16 px 帧＋2 px 间隔，同 M1 基座 |
| `VeinChain/VeinChainLink.png` | 8×12 | 一节链环，浅灰白，代码按位置受光再叠虚紫光；竖向（沿链方向） |
| `VeinChain/VeinChainSigil.png` | 30×30 | 脉锁链秘印 |
| `VeinChain/VeinLockDebuff.png` | 32×32 | 脉锁 Debuff 图标（图录、Buff 栏） |
| `Requiem/RequiemSigil.png` | 30×30 | 安魂钟秘印 |
| `Requiem/RequiemDebuff.png` | 32×32 | 安魂 Debuff 图标 |
| `Requiem/RequiemBellProj.png` | 32×36 | 钟本体，挂点在顶部中间（代码按 (宽/2, 2) 旋转摆动）；受光青铜 |

plan.md 第 7 节 R4 估的"三角基座"属于通用爆发，不在本条。

## 9. 手测（★ 先测）

调试器捷径要等需集成 #4；之前可以用"解锁全部 M2 研究"＋手动拿材料。

| | 步 | 看什么 |
|---|---|---|
| ★ | 1 | 解锁全部 M2，在铁砧做锁链桩 | 配方出现；放下是 1×2 |
| ★ | 2 | 腐化地表：阵心两边各 2 根锁链桩、6 块粉笔、放虚·土阵核，新月夜（调试器切月相），背包放腐肉 10、魔矿 15、魂印·碎魂 1，右键阵心 | 预览选的是"脉锁链"，天时地利都是勾；40 秒后得到脉锁链秘印，提示行"阵核：虚·土" |
| | 3 | 同一个阵，白天做 | 仍选脉锁链（阵核含虚），出残印 |
| ★ | 4 | 地牢门口：同样的锁链桩阵，再左右对称放 4 个稳定烛台，放生·律阵核，黄昏（调试器切昼夜后等，或 C2 黄昏仪式），背包骨头 50、治疗药水 3 | 预览选"安魂钟"；得到安魂钟秘印 |
|  | 5 | 安魂钟的阵少放一对烛台 | 地利是叉，出残印 |
| ★ | 6 | 召唤世吞，等它分成几段后放脉锁链（完美秘印） | 头上冒"一脉穿成"那句；**每一段**之间出现紫色锁链环；全部体节明显变慢；打体节伤害数字比之前高一点 |
| ★ | 7 | 克制期间打断一节让它再分裂 | 新分出来的头 1 秒内也带上锁链（Debuff 补上） |
| ★ | 8 | 克制结束后，队友（或换一个人）再放一枚脉锁链 | 不生效（适应） |
| ★ | 9 | 脉锁链秘印对一群普通怪放 | 链从手到第一个怪，再跳到最多 6 个；每半秒一起掉血；用别的武器打链上一个，相邻的也掉一点血 |
|  | 10 | 对世吞放（不管克制） | 链能沿着虫身穿很多节；世吞总共掉的血不超过总血量 6% |
| ★ | 11 | 召唤骷髅王，放安魂钟（完美秘印） | 头上"安魂钟响"；两只手有淡金光；手下拍 / 横扫明显变稀（约 7 秒一次，原来 5 秒）；打手伤害高约 10% |
|  | 12 | 克制期间等骷髅王转圈 | 转圈不受影响 |
| ★ | 13 | 地牢里对骷髅、诅咒骷髅头放安魂钟；地表对史莱姆放 | 钟跟着人走；敲 3 次，每次声波扩到 30 格；骷髅受伤更高；史莱姆变慢；法阵不挡怪和弹幕 |
| ★ | 14 | 设置里特效档位改低 / 关 | 粒子、光珠变少；法阵仍是线 |
|  | 15 | 联机两人：A 放脉锁链，B 看 | B 能看到同样的链和被链的怪；A 放骷髅王克制，B 看到手变慢 |

## 10. sha

| sha | 内容 |
|---|---|
| `a0782af` | 代码、占位图 |
| 本报告 | 单独提交（sha 见 work_report） |

## 11. shortcut 和风险

- shortcut：世吞链接上限 80 节（满虫约 50-65 节），超大世吞 mod 改过的话再调。
- 跳 AI 帧做挥击间隔：手在跳过的那帧只按惯性走，悬停位置会比原版略飘；客户端和服务器各自跳，靠服务器同步纠正。
- 世吞 Debuff 补发每 10 帧最多发一批 `AddBuff` 包（分裂越多包越多，一次克制只在开头和每次分裂时发）。
- `PickRecipe` 第 5 步按背包祭品决胜，但两个配方前 4 步已经能分开，不会走到。
- 没进游戏、没联机测；骷髅手间隔、世吞同步都只按反编译代码推。
- 没写单元测试（仓库没有测试工程）。
