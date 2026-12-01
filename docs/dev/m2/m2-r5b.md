# M2-R5b：镇印 2 个（血月 朱月潮汐、哥布林军队 断途石圈）

分支 `m2/r5b`，worktree `..\ArcaneResonance-wt\r5b\ArcaneResonance`。起点 main `9a01558`，中途按通知 `git merge main` 到 `a7a3103`（快进，无冲突）。代码提交 `64c9d62`。没合并 main，没 push，没进游戏。

## 1. 改动文件

只动了 `Content/Ritual/Arcana/**`：

| 文件 | 内容 |
|---|---|
| `Content/Ritual/Arcana/CrimsonTide/CrimsonTideRite.cs` | 克制 Debuff、配方 / 签名 / 镇印登记、研究 ID、唤引（`PostAI`）、刷怪率（`EditSpawnRate`） |
| `Content/Ritual/Arcana/CrimsonTide/CrimsonTideFx.cs` | 客户端特效；图录"尝试"和"克制"记录 |
| `Content/Ritual/Arcana/CrimsonTide/CrimsonTideDebuff.png` | 占位图 |
| `Content/Ritual/Arcana/BrokenPath/BrokenPathRite.cs` | 断途立石（基座）、克制 Debuff、登记、研究 ID、拦瞬移（`PreAI`/`PostAI`）、入侵进度 +30%（`OnKill`） |
| `Content/Ritual/Arcana/BrokenPath/BrokenPathFx.cs` | 客户端特效、巫师身上的标记绘制；图录记录 |
| `Content/Ritual/Arcana/BrokenPath/BrokenPathStone{Item,Tile}.png`、`BrokenPathDebuff.png` | 占位图 |

共享文件、调试器、hjson 都没改。`CounterKit` 没改，也没调用（见 3.3）。

## 2. 规则和数值

| 项 | 朱月潮汐（血月） | 断途石圈（哥布林军队） |
|---|---|---|
| `RiteKind` | `CrimsonTide = 46` | `BrokenPath = 47` |
| 形 | 领域 `Domain` | 封锁 `Seal` |
| 基座 | M1 重岩基座（`StonePedestal`），每边 ≥ 2 | 新：断途立石（1×2，登记成 `RitePartKind.ChainStake`），每边 ≥ 2 |
| 粉笔 | ≥ 6（圆形） | ≥ 8（双环） |
| 阵核 | `CoreOk`：和本世界血月签名对上 ≥ 2 个魔素；不认就出残印 | 同左，用哥布林签名 |
| 祭品 | 血水 ×2（B1）、僵尸手臂 ×1、魂印·普通 ×1（B1） | 石块 ×100、破布 ×5、律药剂 ×1（B2） |
| 天时 / 地利 | 夜晚 / 地表 | 白天 / 地表 |
| 构建 | 40 秒 | 40 秒 |
| 研究 | `C.Diagram.Domain`＋`C.M2r.CrimsonTide` | `C.M2r.BrokenPath` |
| 签名（默认） | 生·混，挂在血腥僵尸（`NPCID.BloodZombie`）上；第 1 个"生"固定，第 2 个从 混 / 虚 / 水 / 火 随机 | 律·土，挂在哥布林巫师（`NPCID.GoblinSorcerer`）上；"律"固定，第 2 个从 土 / 风 / 水 / 火 随机 |
| 克制基础时长 | 25 秒 | 20 秒 |
| 实际时长 | 走 `TryApplyCounter`：专家 ×0.8（20 / 16 秒）、大师 ×0.65（16.25 / 13 秒）；适应后 ×0.5；全队上限按"每场事件" | 同左 |
| 镇印触发 | 血月中，任一敌怪进入阵心 80 格 | 哥布林入侵中，任一哥布林军队怪进入 80 格 |
| 镇印持续 | 180 秒（设计 5.2），之后消失 | 180 秒 |
| 通用效果（残印也有） | 阵心 20 格内的玩家：血月刷怪率 +50%（`spawnRate ÷ 1.5`） | 石圈 25 格内的施法怪（aiStyle 8）不能瞬移 |
| 克制效果 | 80 格内的血月怪被引到阵心 12 格的圈边，不去敲门 | 80 格内的哥布林巫师在哪都不能瞬移；石圈内击杀的哥布林军队怪，入侵进度多算 30% |

克制只在 80 格内第一只血腥僵尸 / 哥布林巫师出现时问一次 `SigilSystem.TryApplyCounter(npc, ward.AsSigil, owner, CounterSource.Ward)`。上了以后，服务器每 20 帧把同一个 Debuff 给范围内其他该管的怪（血月最多 40 只），时长是剩下的克制时间，所以整场克制窗口就是 `TryApplyCounter` 给出的那段。Debuff 由原版同步。

## 3. 克制依据（反编译 tML 1.4.4.9 `Terraria.NPC`，`ilspycmd`）

### 3.1 哥布林巫师瞬移（aiStyle 8）

- `ai[0]` 每帧 +1；到 650 时，**只在服务器**（`netMode != 1`）调 `AI_AttemptToFindTeleportSpot` 选点，写进 `ai[2]` / `ai[3]`，`ai[1] = 20`，`netUpdate = true`。
- 下一帧 AI 开头：**各端**只要 `ai[2] != 0 && ai[3] != 0`，就放瞬移粉尘和声音，`position` 设成 `ai[2]*16 - width/2 + 8, ai[3]*16 - height`，速度清零，`ai[2] = ai[3] = 0`。
- 原版**没有瞬移记号弹幕**。混沌球（`ai[1] == 25` 时）是 NPC 30，不是弹幕，和瞬移无关。
- 做法（不写 `ai[]`）：`PreAI` 只读 `ai[2]`、`ai[3]`，记下"要瞬移了"和当前位置；`PostAI` 里如果位置真的变了，并且这只怪有克制 Debuff 或站在激活的石圈内，就把 `position` 放回原处、速度清零。
- 各端一致：每端都按同样的同步数据判断（`ai[]` 由服务器 netUpdate 下发、Buff 原版同步、镇印列表随 WorldData 下发），所以每端撤销的是同一次跳。服务器撤销后再设 `netUpdate`，没跟上的客户端会被拉回。
- 巫师的计时、混沌球照旧；它站在原地继续施法。原版瞬移粉尘照样出（客户端装饰），我们在"本该落点"补一个碎六边形表示"被拦下"。

### 3.2 入侵进度

- `NPC.checkDead` 的死亡流程：先 `NPCLoot()`（tML 在里面调 `OnKill`），然后 `active = false`，再按 `NPCID.Sets.InvasionSlotCount[type]` 减 `Main.invasionSize`，调 `Main.ReportInvasionProgress`，服务器发消息 78。
- 做法：服务器 `OnKill` 里，哥布林入侵中、这只是哥布林军队怪、死在开着克制窗口的石圈内，就多减 `0.3 × slot` 格（小数部分累加到下一只，`invasionSize` 不低于 0）。原版紧接着自己的减法会把进度报告并同步出去，所以不用另发消息。进度只在服务器改。

### 3.3 血月唤引

- 血月怪多是普通战士（aiStyle 3，如血腥僵尸）和漂浮怪（滴滴怪等）。每帧 `TargetClosest` 朝最近的玩家走；战士被关着的门挡住时会去开门。原版没有"去某个点"的状态可设。
- 做法（不写 `ai[]`）：`PostAI`（各端，按同步的位置和 Buff）给有克制 Debuff、离阵心超过 12 格的怪把速度拉向阵心：走地的只拉水平速度（每帧向目标速度插值 25%，速度在 1.2-3 px/帧），飞的向阵心插值 8%（2-5 px/帧）。到了圈边就不管，让它照原版打附近的人，这就是刷怪场。离开房子就不会去敲门。
- 刷怪率：`GlobalNPC.EditSpawnRate` 在服务器按每个玩家调，`spawnRate` 越小刷得越快。

### 3.4 用到的 CounterKit 执行端

**没有。** 五种工具都盖不到这两个机制：拦瞬移不是弹幕、不是召唤、也不是减速；唤引和入侵进度是事件自己的。所以按通知只在本目录写了这三样，没写任何重复的执行端，也没登记 CounterKit 规则。用到的共享入口：`SigilSystem.TryApplyCounter`（M2-5b 起事件里可用 Ward）、`RiteDiagram.PickRecipe` 的 `CoreOk` 决胜、`CounterGlobalNPC` 的适应（因为两个签名都登记了，它自动挂在血腥僵尸和哥布林巫师上）。

## 4. 特效

都只在客户端，画在 NPC 后面，只画线和贴图。亮度乘 `FxSafety.Intensity`（敌人在里面时最多 60%），粒子数走 `FxQuality.Particles`，圆周分段走 `FxQuality.Segments`（`FxShapes` / `MagicCircle`）。只画屏幕内的部分。

| | 朱月潮汐 | 断途石圈 |
|---|---|---|
| 等待 | 地面血色法阵（圈、八芒星 {8/3}、刻度、八边形、12 符文、中心六芒星），暗 | 双环（外环石色、内环金色）、8 根立石标记、16 符文、八边形套方形锁，暗 |
| 激活 | 法阵发光旋转；外圈反转，带两轮追逐的新月弧；"潮汐波"细椭圆每 1.5 秒从 80 格边缘向圈边收拢；圈上血珠螺旋上升；圈上打光 | 两环反向转；8 根立石变成光柱并起伏，立石间有链弧；立石上尘点螺旋上升；立石打光 |
| 触发 | 圈上 8 道光柱＋爆散，一次 | 8 道高光柱＋爆散，一次 |
| 克制 | 每只被引的怪到圈边一条细红线（最多 40 条，画在 NPC 后面；不在移动的怪身上生成粒子） | 被标记的巫师脚下一圈转动的金色光点，随 NPC 一起画（不是世界粒子） |
| 拦下瞬移 | — | 本该落点：碎六边形 0.5 秒向内收拢＋小爆散（固定世界点） |
| 构建中 | 血月字形：圈、六芒星，两弯新月随进度合拢，一道血光落进阵心 | 两个错开 45° 的方框随进度收拢＋符文环 |

粒子跟随：圈上的粒子锚在静止的阵上；拦下的爆散是固定点；跟着怪的东西都在 `GlobalNPC.PreDraw` 或 NPC 后面的线里画。

## 5. 图录

- **尝试**：镇印醒来时，80 格内的本地玩家调 `CodexSystem.RecordAttempt(签名 NPC, 研究 ID, Match)`。
- **克制**：`CodexSystem.PostUpdateNPCs` 只看 `BossFight.Counts(npc)` 的 NPC，事件怪不会被记。所以本目录的 Fx 里照它的写法补了一份（同一个键 `(NpcKey, Buff 全名)`，每个镇印记一次，同时用 `SignatureClues.Reveal(..., ClueSource.Attempt)` 揭示签名）。标了 shortcut：如果图录以后看所有登记了签名的 NPC，删掉这两段。

## 6. 需集成

1. **研究入口**：没有笔记解锁 `C.M2r.CrimsonTide`、`C.M2r.BrokenPath`（只能靠调试器"解锁全部 M2"，两个 ID 已经 `RegisterM2`）。建议挂在 R4 封锁 / 领域相关的 2 级笔记上。断途石圈如果有 R4 的"封锁法阵图"研究 ID，加进 `Research`。
2. **PickRecipe**：血月和重山印、巨鹿、蜂王同用重岩基座；断途石圈和 R4 两个封锁秘仪同用 `ChainStake`。已照新规则写好 `CoreOk` 和 `Time`（main `a7a3103` 的决胜：CoreOk → 拒核 → Time → Site → 祭品）。
3. **基座**：断途立石是本组为了能编译、能单独测而做的封锁基座，登记成 `ChainStake`。R4 的锁链桩合进来后两种都能用（同一个部件种类，镜像也按种类配对）。如果只想留一种，删掉 `BrokenPathStone*` 和它的 `RegisterPart` 一行，`PedestalTile` / `PedestalItem` 改指锁链桩。
4. **调试器"给 M2 全套物品"**补：重岩基座 ×4、粉笔 ×20、血水 ×2、僵尸手臂 ×1、魂印·普通 ×1、生·混阵核；断途立石 ×4、粉笔 ×20、石块 ×100、破布 ×5、律药剂 ×1、律·土阵核。随机签名开着时阵核按本世界的签名给（读 `Signatures.Get(NPCID.BloodZombie / GoblinSorcerer)`）。
5. **扫描线索**：设计 5.4 的"扫描血月怪得'生'""扫描哥布林巫师得'混'"要 A1 的 `ScanTargets` 加条目（`ClueBoss` = 血腥僵尸 / 哥布林巫师）。注意设计原文"扫巫师得混"和签名律·土对不上，建议改成得"律"。
6. **图录**：见第 5 节，可选把 `CodexSystem` 的克制记录放宽到所有登记签名的 NPC。
7. **hjson**：见第 7 节。
8. **打包**：本 worktree 的 `dotnet build` 会把分支版打进 `Mods\ArcaneResonance.tmod`，集成后在 main 重新打包。

## 7. 新文本键（en-US 已在代码里注册默认值）

| 键 | 英文 | 中文 |
|---|---|---|
| `Ritual.Recipes.CrimsonTide.Name` | Crimson Tide | 朱月潮汐 |
| `Ritual.Recipes.CrimsonTide.Success` | The crimson circle is drawn. It waits for the blood moon. | 朱月法阵已成，静候血月。 |
| `Ritual.CrimsonTide.Triggered` | The crimson circle wakes: the blood moon's tide gathers here! | 朱月法阵苏醒：血月的潮水向这里汇聚！ |
| `Ritual.CrimsonTide.CounterLine` | The tide of blood turns - to the circle! | 血潮转向——去法阵！ |
| `Ritual.Recipes.BrokenPath.Name` | Broken Path Ring | 断途石圈 |
| `Ritual.Recipes.BrokenPath.Success` | The stone ring is set. It waits for the goblins. | 石圈已立，静候哥布林。 |
| `Ritual.BrokenPath.Triggered` | The stone ring rises: the ground is locked! | 石圈升起：大地被锁住了！ |
| `Ritual.BrokenPath.CounterLine` | The ground holds - no more blinking away! | 大地定住了——别想再闪！ |

tML 自动补的（集成照填）：

| 键 | 英文 | 中文 |
|---|---|---|
| `Buffs.CrimsonTideDebuff.DisplayName` / `Description` | Crimson Tide / Drawn to the crimson circle | 朱月潮汐 / 被朱月法阵吸引 |
| `Buffs.BrokenPathDebuff.DisplayName` / `Description` | Broken Path / Cannot teleport | 断途 / 无法瞬移 |
| `Items.BrokenPathStoneItem.DisplayName` / `Tooltip` | Broken Path Stone / Pedestal of the seal-form ring | 断途立石 / 封锁形法阵的基座 |
| `Tiles.BrokenPathStoneTile.MapEntry` | Broken Path Stone | 断途立石 |

## 8. 编译

- `git merge main`（`a7a3103`）之后编译。编译前查过没有 tModLoader / Terraria 进程。
- 开始时间 2026-12-02 00:06:35，`dotnet build --no-incremental`：**0 个警告，0 个错误**（`error CS` / `warning CS` 都是 0），打包也成功。
- 4 个 `.cs` 都是 UTF-8 无 BOM、CRLF，裸 LF = 0。

## 9. 提交

| sha | 内容 |
|---|---|
| `64c9d62` | 代码和 4 张占位图 |
| 本报告 | 单独一个提交（sha 见 work_report） |

## 10. 手测（★ 先测）

调试器捷径：服务器设置"调试工具"；"解锁全部 M2 研究"；"切换白天 / 夜晚"。材料先用 `/give` 或作弊物品拿（调试器全套待集成，第 6 节 #4）。血月用血腥之眼召唤，哥布林用哥布林战旗。

| | 步 | 看什么 |
|---|---|---|
| ★ | 1 | 夜晚地表：阵心放生·混阵核，左右各 2 个重岩基座、6 个粉笔对称；背包有祭品；右键阵心 | 预览选到"朱月潮汐"（不是重山印）；40 秒构建，地上出现血色法阵（构建时有新月合拢） |
| ★ | 2 | 同阵放水·土阵核 | 选到重山印（M1 不变） |
| ★ | 3 | 召唤血月，站在阵心旁 | 怪进 80 格时聊天栏"朱月法阵苏醒"，圈上 8 道光柱；潮汐波开始向内收 |
| ★ | 4 | 等第一只血腥僵尸进 80 格 | 它头顶出克制台词；80 格内的怪身上出现到圈边的红线，并往阵心 12 格处走 / 飞，不去敲门；约 25 秒（经典）后停 |
| ★ | 5 | 站在阵心 20 格内 vs 外 | 圈内刷怪明显多（+50%） |
|  | 6 | 专家 / 大师各做一次 | 唤引约 20 / 16 秒 |
|  | 7 | 打开图录 | "尝试"里有血腥僵尸＋朱月潮汐；"克制"有一次；签名魔素被点亮 |
| ★ | 8 | 白天：律·土阵核，左右各 2 个断途立石、8 个粉笔；祭品；构建 | 选到"断途石圈"；双环出现 |
| ★ | 9 | 开哥布林入侵，等哥布林进 80 格 | "石圈升起"，8 根光柱；立石发光 |
| ★ | 10 | 等哥布林巫师出现，看它 10 秒左右一次的瞬移 | 第一只巫师出克制台词，脚下金色光点；80 格内巫师到时间不会瞬移（原地冒粉尘，落点出现碎六边形） |
| ★ | 11 | 克制期间在石圈 25 格内杀哥布林，看入侵进度条 | 每杀 10 只普通哥布林进度多走 3 格 |
|  | 12 | 克制结束后（经典 20 秒），石圈内的巫师 | 圈内仍不能瞬移（通用效果，到 180 秒）；圈外的又能瞬移 |
|  | 13 | 残印：用错核或错时间做一次 | 法阵灰色；只有通用效果，没有台词 |
| ★ | 14 | 联机：服务器＋2 客户端，重复 4、10、11 | 两个客户端看到的巫师位置一样、不会闪一下又回来太多；进度条一致；第二个客户端中途进服能看到法阵 |

## 11. 新占位图（给美术）

| 文件 | 尺寸 | 布局 / 说明 |
|---|---|---|
| `Content/Ritual/Arcana/CrimsonTide/CrimsonTideDebuff.png` | 32×32 | Buff 图标：血色新月＋波纹 |
| `Content/Ritual/Arcana/BrokenPath/BrokenPathDebuff.png` | 32×32 | Buff 图标：立石＋红叉＋金环 |
| `Content/Ritual/Arcana/BrokenPath/BrokenPathStoneItem.png` | 16×30 | 断途立石物品 |
| `Content/Ritual/Arcana/BrokenPath/BrokenPathStoneTile.png` | 18×36 | 1×2，16 px 帧＋2 px 间隔；立石上刻律纹 |

占位图脚本放在 worktree 外面（`..\gen_r5b_placeholders.py`），没提交；只写不存在的文件。plan.md 第 7 节的"2 个镇印图标"代码没用到（镇印没有物品），没做。

## 12. shortcut 和风险

- 图录"克制"在本目录补记（第 5 节）。图录看全部签名 NPC 后删掉。
- 签名只挂一种怪（血腥僵尸 / 哥布林巫师）：随机签名一个世界一份；克制要等这种怪进 80 格才会问。血月里血腥僵尸很常见；哥布林巫师在入侵前期才来，等它来之前只有通用效果。
- 唤引是在原版 AI 之后拉速度，个别 AI 特殊的血月怪（比如会跳的、钻地的）可能走不过去；手测第 4 步看一眼。
- 联机拦瞬移：客户端如果比服务器先瞬移（拿到了 `ai[2]/[3]` 却还没拿到 Buff），会闪一下再被服务器拉回。
- 入侵进度 +30% 只在克制窗口（20 秒）内的石圈击杀算；数值上是设计 4.7 的上限。
- 没进游戏、没联机测。没有单元测试工程，逻辑只编译通过。
