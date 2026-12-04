# M4 T5-a：湿木咒、炉心、磁乱结界（三个事件秘仪）

> 条目 it_17ea4a74，分支 `m4/t5-a`，基线 main `9fad5bb`，worktree `..\ArcaneResonance-m4-t5a`。依据 `docs/dev/m4/plan.md` 2.6、第 3 节，`docs/design/m4-systems.md` 10.5，参照 `docs/dev/m4/t4-integrate.md`、`t4-matrix.md`。
> 编译：`dotnet build --no-incremental`（`tools\build_locked.ps1`、`check_mods_folder.ps1` 被执行策略拦，没有绕过；开编前用 `Get-CimInstance` 查过没有别的 `dotnet build` 在跑，只有一个空闲的编译器服务器）：**0 error CS / 0 warning CS**。编完 `dotnet build-server shutdown`。
> 未进游戏、未推送、未合并。**所有行为结论来自读反编译代码和读代码、游戏外矩阵，没有实机验证**，见第 11 节。

## 0. 验收对照

| 项 | 结论 |
|---|---|
| 目录 | `Content/Ritual/Arcana/Pumpkin/**`、`Frost/**`、`Martian/**`（名字照 T0 留的空桩 `CodexData.M4Arcana.Pumpkin/Frost/Martian.cs` 和 `TextPrefix`）；图录页写在三个桩里；文本 `…M4ArcanaPumpkin/Frost/Martian.hjson`、`…Codex.M4Arcana….hjson`，各中英两份 |
| 碰到的别的文件 | 只有 `tools/rite_matrix/Program.cs`（三个桩换真条件、加格 133–152、加一块规则检查）。共用文件一个没改；`Shared/**`、`StarCore/**`、`SkySeal/**`、`PillarResonance/**` 一个没碰 |
| 学者传闻 | `ScholarRumors.Register` 各 1 句，`RegisterBoss` 各 1 条（哀木、冰雪女王、火星军官的固定魔素提示） |
| 暂存图 | `WetWoodSigil.png`、`WetWoodDebuff.png`、`HearthWard.png`、`HearthDebuff.png`、`MagnetWard.png`、`MagnetDebuff.png` 从 `docs/art/m4/` 复制进各自目录，类名与图名一致，没有占位图 |
| 选配方矩阵 | `docs/dev/m4/t5a-matrix.md`（`tools/rite_matrix` 生成）。我加的 133–152 共 20 格全部 ✓（正序、反序一样）；整张表 0 个 ✗、0 个 ⚠；游戏外检查全过（含 4 项新的签名规则检查） |
| 图录 | `python tools/codex_check.py`：187 页（184 + 3）、12 类、1303 个 zh 键 = 1303 个 en 键，0 ERROR 0 WARN |
| 编码 | 新 `.cs`、`.hjson`、`.md` 都是 UTF-8 无 BOM、CRLF，裸 LF 为 0；改过的 4 个旧文件（3 个图录桩、`Program.cs`）也是无 BOM、CRLF、裸 LF 为 0（HEAD 里它们本来就无 BOM） |
| Mods 目录 | 见第 9 节：本 worktree 的目录名不是 `ArcaneResonance`，编译会生成 `ArcaneResonance-m4-t5a.tmod` 并改 `enabled.json`；我每次编完手动删掉。**最终 `Mods\` 里只有 `ArcaneResonance.tmod`（03:12:58，没被改过），`enabled.json` 里只有 `ArcaneResonance`** |

## 1. 反编译依据（tML 1.4.4.9；`Terraria.NPC` / `Terraria.Projectile` 的行号是 `C:\Users\yuanu\.kiro\crew\scratch\t5a\` 里的反编译文件，`NPCIDSets`、`Player` 的是 `scratch\tmlsrc\`）

3.3 表里南瓜月、霜月、火星暴乱三行的"待核"项，结论如下。

### 1.1 南瓜月

| 项 | 结论 | 位置 |
|---|---|---|
| 哀木 | `NPC 325`（`NPCID.MourningWood`），aiStyle 57，和常绿尖叫怪 344 共用一段 AI；**`boss` 不是 true**，也不在 `ShouldBeCountedAsBoss` 里，所以 `BossFight.Counts` 为假、克制走 K4 的事件路径，不走 Boss 路径 | NPC.cs SetDefaults 8268–8281；`NPCIDSets` |
| 火焰弹幕 | `ProjectileID.FlamingWood` = **325**。哀木的 AI（`ai[0]==1` 时每 15 刻、`ai[0]==3` 时另一段）用 `Projectile.NewProjectile(GetSpawnSource_ForProjectile(), …, 325, 50 或 75, …)` 放出，来源是 `EntitySource_Parent(哀木)`，所以 `CounterKit.ProjectileTweak` 认得 | NPC.cs 33605–33721 |
| 南瓜月 | `Main.pumpkinMoon`；开始用 `Main.startPumpkinMoon()`（小写 s，调试器用）。`SigilSystem.EventMask()` 已把它算成事件（位 8），所以镇印和事件施放都能用 | Main.cs 10936；`SigilSystem.cs` |
| 湿润 | `BuffID.Wet` = 103；NPC 的 `UpdateNPC_BuffSetFlags` 认它（`dripping = true`），所以能挂在敌人身上。**它本身不是伤害，也不保证浇灭灼烧**，所以我没在图录里写"火被浇灭" | NPC.cs 109488 |
| 免疫 | 哀木、军官、飞碟核心、女王都不在 `NPCDebuffImmunityData` 里（查过 7000–7700 行的表），所以克制的 NPC 减益能挂上 | NPCIDSets |

### 1.2 霜月

| 项 | 结论 | 位置 |
|---|---|---|
| 冰雪女王 | `NPC 345`（`NPCID.IceQueen`），aiStyle 60，不是 Boss（和哀木一样）。她扔两种冰：`ai[0]==0` 扔 **348**（`FrostWave` 冰浪，伤害 42），`ai[0]==1` 和 `ai[0]==2` 扔 **349**（`FrostShard` 冰片，伤害 37 / 35），都用 `GetSpawnSource_ForProjectile()` = `EntitySource_Parent(女王)` | NPC.cs 34294、34407、34457 |
| 冰弹怎么飞 | 348、349 都是 aiStyle 1（直飞，敌对，`coldDamage`），起始速度就是飞行速度。所以 K3 的 `p.velocity *= 0.75f` 就是"冰弹 ×0.75"；348 另有 `extraUpdates = 1`，不影响比例 | Projectile.cs 4677–4698 |
| 冻结 | `BuffID.Frozen` = 47、`Chilled` = 46；冰浪命中玩家给冻伤 46（300–600 刻）和冰冻 47（20–60 刻），冰片给 46、47（Projectile.StatusPlayer）。`Player.buffImmune` 在 `UpdateBuffs` 之前每刻清零，`ModPlayer.PostUpdateBuffs` 在它之后、弹幕命中之前，所以在那里设免疫有效 | Projectile.cs 11392–11430；Player.cs 24575–24582 |
| 霜月 | `Main.snowMoon`；开始用 `Main.startSnowMoon()`；事件位 16。女王只在最后几波来（原版第 11 波起），所以克制窗口不能从事件开始算（第 2.2 节 shortcut 1） | Main.cs 10963 |
| 食物 | plan 的"热汤（原版食物）"在原版没有这个名字；最接近的是 `ItemID.BowlofSoup`（357，中文**鱼菇汤**，烹饪锅用蘑菇和金鱼煮，已核 terraria.wiki.gg/zh） | wiki |

### 1.3 火星暴乱

| 项 | 结论 | 位置 |
|---|---|---|
| NPC 号 | 军官 `NPCID.MartianOfficer` = **383**（plan 写的"384"是它的护盾）；护盾 `NPCID.ForceBubble` = **384**；飞碟核心 `NPCID.MartianSaucerCore` = **395**（`boss = true`、`noGravity`、aiStyle 76，是会飞的那个部件，炮塔 393/394 跟着它）；探测器 `NPCID.MartianProbe` = 399；`NPCID.Sets.BelongsToInvasionMartianMadness` 里有 381–383、385–391、395、520 | NPC.cs 9021–9210；NPCIDSets |
| 护盾怎么来 | 军官在第一刻（`type == 383 && ai[2] == 0 && localAI[0] == 0`）用 `NewNPC(GetSpawnSourceForNPCFromNPCAI(), …, 384, whoAmI)` 造护盾，来源是 `EntitySource_Parent(军官)`，`CounterKit.SummonBlock` 认得（待核项：384 的来源是不是 `EntitySource_Parent` —— **是**）。护盾活着时 `dontTakeDamage = true`；护盾没了就 `ai[2] = 0`、`localAI[0]` 从 180 数到 0，到 0 再造一个 | NPC.cs 60928–60956 |
| 拦下护盾的后果 | `SummonBlock` 把新生的 384 `active = false` 并发 `SyncNPC`。军官的 AI 里 `ai[2] = 刚造的下标 + 1`，下一刻 `Main.npc[下标].active == false`，于是 `dontTakeDamage = false`、`ai[2] = 0`，3 秒后再造；每次再造又有一半被拦。所以"护盾打掉以后，一半不再回来"在代码上成立：被拦的那次，军官露着身子再等 3 秒 | NPC.cs 60937–60956 |
| 飞碟弹幕 | 447 `SaucerDeathray`、448 `SaucerMissile`、449 `SaucerLaser`，本批不动它们（plan 把射线瞄准改成 `Slow(核心, 0.8)`） | ProjectileID.cs |

## 2. 三个秘仪

### 2.1 湿木咒（`RiteKind.WetWoodCurse` = 109，`Content/Ritual/Arcana/Pumpkin/`，秘印）

| 项 | 内容 |
|---|---|
| 形与基座 | 爆发形，三角基座（M2 的，只读）每边 ≥ 1，粉笔 ≥ 3（三角） |
| 阵核 | `CoreOk`：对哀木签名（水·生，固定）对上 2 个，也就是两个都要 |
| 祭品 | 南瓜 ×30、乌木 ×20（猩红世界是暗影木，`WorldGen.crimson`）、瓶装水 ×5 |
| 天时 / 地利 | 夜里下雨 / 地表；45 秒；不对成残印 |
| 签名 | 登记在哀木 325，爆发形，水·生，20 秒（专家 16、大师 13；签名只有 2 个魔素，所以没有"三种全对 ×1.3"） |
| 研究 | `C.M4r.WetWood`；本机玩家扫描过哀木就设上（`EventScanGate`，每秒看一次，`ArcanePlayer.Unlock` 镜像到服务器）；另需三角阵图 |
| 发现线索 | `AddBossClue(哀木, 生)`、`AddItemClue(南瓜月勋章, 哀木, -1)`、`AddNpcPoints(哀木, 生 3、火 1)`；各条先查有没有人登记过 |
| 通用效果 | `WetRainProj`：在鼠标处（离你最远 28 格）落 4 秒湿雨，半径 20 格；范围内的敌人每 30 刻受一次 30 点魔法伤害，并挂 `BuffID.Wet` 10 秒；对 Boss 合计 ≤ 最大生命的 6%（`ArcanaBossCap`）；`Wet` 不是伤害，Boss 也挂 |
| 克制 | K4：`RegisterEventCast`，南瓜月里放秘印，找到自己刚放的雨，`TryApplyArea(哀木, 雨心, 60 格, {哀木})`，20 秒内新走进范围的哀木每 10 刻补挂；K3：`ProjectileTweak(哀木, buff, 325, 0.29, 伤害 ×0.7)`（plan 的"间隔 ×1.4"= 丢 1 − 1/1.4 ≈ 29%；"伤害 −30%"= ×0.7） |
| 表现 | 蓝与叶绿的两层魔法圈（边缘一圈细线、中心一个三角套三角的六芒、符文），圈上方一团宽而淡的云光，雨滴粒子从云里直落；放出时爆一圈；被克制的哀木身前有几道雨痕（`PostDraw`，不是世界粒子）。全走 `FxQuality`、`FxSafety`；计时在 `AI` 里按刻走，`PreDraw` 只读 |

### 2.2 炉心（`RiteKind.FrostHearth` = 110，`Content/Ritual/Arcana/Frost/`，镇印）

| 项 | 内容 |
|---|---|
| 形与基座 | 领域形，重岩基座每边 ≥ 2，粉笔 ≥ 6（圆） |
| 阵核 | `CoreOk`：对冰雪女王签名（火·土，固定）对上 2 个；熔晶（火＋土）也是 2 |
| 祭品 | 狱石 ×20、鱼菇汤 ×1、魂印 ×1（`SoulSealCommon`） |
| 天时 / 地利 | 任何夜晚 / 地表；60 秒；不对成残印 |
| 签名 | 登记在冰雪女王 345，领域形，火·土，180 秒（专家 144、大师 117） |
| 镇印 | `WardData`：触发范围 100 格；`Triggers`：`Main.snowMoon` 且阵心 100 格内有任一敌对 NPC（"事件开始时"）；点燃后醒着 30 分钟 |
| 研究 | `C.M4r.FrostHearth`；本机玩家扫描过冰雪女王就设上；另需领域阵图 |
| 发现线索 | `AddBossClue(女王, 火)`、`AddItemClue(淘气礼物, 女王, -1)`、`AddNpcPoints(女王, 火 2、土 1、水 2)`；独眼巨鹿页 `arcana.deerclops` 用 `See` 引到本页（设计的"炉心篝火用过后图录给出提示"） |
| 通用效果 | 点燃后 180 秒内，阵心 60 格内的玩家保暖：不中冻伤（46）和霜火（44），并额外回血（`lifeRegen` +6，总回复最多 8 = 每秒 4 点）。每个客户端算自己的玩家（`FrostHearthPlayer`）；不造成伤害 |
| 克制 | K4：`WardSystem.WhileActive` 里（服务器，每 10 刻）等冰雪女王走进阵心 60 格，`TryApplyArea(女王, 阵心, 60 格, {女王}, 镇印, …, CounterSource.Ward)`，成功一次就停；K3：`ProjectileTweak(女王, buff, 348/349, 0, 速度 ×0.75)`；挂着克制时 60 格内玩家不会被冻住（`Frozen`），读的是同步过的 NPC 减益 |
| 表现 | 余烬橙与金的圆阵（环、八角星、刻度、符文），悬在阵心上的徽记（`HearthWard.png`），余烬沿阵缘盘旋上升；保暖期里范围边缘有一圈呼吸的细椭圆；被克制的女王身边有转动的椭圆和上升的火星；仪式进行中有三道火舌的字形 |

### 2.3 磁乱结界（`RiteKind.MagnetChaosWard` = 111，`Content/Ritual/Arcana/Martian/`，镇印）

| 项 | 内容 |
|---|---|
| 形与基座 | 封锁形，锁链桩（M2 的，只读）每边 ≥ 2，粉笔 ≥ 8（双环） |
| 阵核 | `CoreOk`：对军官签名（乱·律，固定）对上 2 个；星核晶 虚·律·乱 也是 2 |
| 祭品 | 电线 ×50、陨石锭 ×10、律药剂 ×1（`OrderDraught`） |
| 天时 / 地利 | 不限 / 阵心高于 `worldSurface × 0.5`；60 秒；不对成残印 |
| 签名 | 登记在火星军官 383，封锁形，乱·律，150 秒（专家 120、大师 97.5） |
| 镇印 | `WardData`：触发范围 120 格；`Triggers`：`Main.invasionType == InvasionID.MartianMadness` 且阵心 120 格内有任一敌对 NPC；醒着 25 分钟 |
| 研究 | `C.M4r.MagnetChaos`；本机玩家扫描过火星探测器就设上；另需封锁阵图 |
| 发现线索 | `AddBossClue(军官, 律)`、`AddNpcPoints(军官, 律 2、乱 2)`、`AddNpcPoints(探测器, 律 3、风 1)`；各条先查有没有人登记过 |
| 通用效果 | 展开后 150 秒内，阵心 80 格内的火星小怪移速 ×0.85（`MagnetNpc.PostAI`，位置拉回速度的 15%，同 `CounterKit.Slow` 的做法，每端各算；**不含 Boss**，飞碟核心是 Boss，走克制）。不造成伤害 |
| 克制 | K4：服务器每 10 刻等军官或飞碟核心走进阵心 80 格，`TryApplyArea(军官, 阵心, 80 格, {军官, 飞碟核心}, …, CounterSource.Ward)`；`SummonBlock(军官, buff, 384, 0.5)`；`Slow(飞碟核心, buff, 0.8)` |
| 表现 | 青与紫的双环封锁阵（两个反向的方框），四条游走的场线弧；阵缘喷火花；保暖期范围边缘有呼吸的细椭圆；被克制的军官和飞碟核心身边有转动的椭圆和交叉弧 |

## 3. 数值预算表

| 来源 | 区 | 份额 | 说明 |
|---|---|---|---|
| 湿木咒的湿雨 | 秘印基础效果，不进四个乘区 | 敌人：每 0.5 秒 30 点（4 秒最多 8 次）；**Boss 合计 ≤ 最大生命的 6%** | 照所有秘印基础效果的规则（chosen-design 4.7） |
| 湿木咒的克制 | 不计入 | 哀木的火焰丢 29%，余下伤害 ×0.7 | 不改护甲、不加伤害 |
| 炉心的回血 | 不是伤害 | 每秒最多 4 点生命，只在点燃后 180 秒、阵心 60 格内 | 直接加 `lifeRegen`，不走药水区也不走装备区；最多加到 8 |
| 炉心的克制 | 不计入 | 女王的冰弹飞行速度 ×0.75；范围内玩家不受冰冻 | 不改伤害 |
| 磁乱结界的通用效果 | 不是伤害 | 火星小怪移速 ×0.85（不含 Boss） | 不进 `LimitAccumulator`，不是玩家的减伤 |
| 磁乱结界的克制 | 不计入 | 军官的护盾每次重造有一半造不出；飞碟核心速度 ×0.8 | 不改伤害 |

没有任何一项给 Boss 加伤害；三个都没碰四个乘区的上限。

## 4. 选配方矩阵

完整表：`docs/dev/m4/t5a-matrix.md`。我做的改动：

- 把 T0 的三个桩换成真条件：湿木咒祭品改成 南瓜／乌木／瓶装水；炉心祭品改成 狱石／鱼菇汤／魂印；磁乱结界祭品改成 电线／陨石锭／律药剂（矩阵里的名字只用来区分，不影响选择）。
- 网格（"打算做 × 阵核"）的 `Setup` 里让湿木咒行用"下雨的夜"、磁乱结界行用"高处"，不然这两行是错条件下的结果。
- 新加 133–152 共 20 格，**全部 ✓，正序和反序都一样**：

| # | 情形 | 选中 |
|---|---|---|
| 133–135 | 水·生 阶3＋三角基座＋湿木咒祭品，夜雨／晴天／白天下雨（后两个成残印） | 湿木咒 ✓ |
| 136 | 同阵核＋背包空（通用爆发没有 CoreOk，让位给"阵核对上的"） | 湿木咒 ✓ |
| 137 | 同阵核＋湿木咒和通用爆发两套祭品 | 湿木咒 ✓ |
| 138 | 乱·律 阶3（碎晶音叉的阵核）＋只带湿木咒祭品（旧顺序会选碎晶音叉） | 湿木咒 ✓ |
| 139 | 无阵核＋湿木咒祭品 | 湿木咒 ✓ |
| 140–142 | 火·土 阶3＋重岩基座＋夜晚／白天（成残印）／背包空 | 炉心 ✓ |
| 143 | 火·土＋雨夜雪地＋炉心和炉心篝火两套祭品（篝火要火·生的阵核） | 炉心 ✓ |
| 144–145 | 火·生 阶3＋炉心篝火祭品（雪地雨天）／两套祭品都带 | 炉心篝火 ✓（照旧） |
| 146–148 | 乱·律 阶3＋锁链桩＋高处／地表（成残印）／背包空 | 磁乱结界 ✓ |
| 149 | 律·土 阶3＋磁乱结界和断途石圈两套祭品 | 断途石圈 ✓ |
| 150 | 乱·律＋夜晚＋磁乱结界和齿轮卡锁两套祭品 | 磁乱结界 ✓ |
| 151 | 土·火·律 星核晶＋只带磁乱结界祭品（对不上 2 个，成残印；旧顺序会选断途石圈） | 磁乱结界 ✓ |
| 152 | 同星核晶＋古砖密令祭品＋神庙高处 | 古砖密令 ✓（祭品先于阵核） |

另有 4 项游戏外规则检查（三个签名对各种阵核的匹配数、号 109/110/111）。plan 验收第 5 条"用别的阵核布阵：只出残印、没有克制"：138、147、151 三格都是"仍选它，成残印"，`Signatures.Match` 对对不上的阵核返回小于 2，`TryApplyArea` 拒绝，所以没有克制。调试器"报告会选哪条配方"没有在游戏里对（没进游戏）。

## 5. 联机：谁算数、谁同步

| 项 | 谁算数 | 谁同步 |
|---|---|---|
| 阵心、仪式进度 | 服务器 / 单人（`RiteCoreTE`）；预览在客户端算，读同样的世界数据 | `TileEntitySharing`；无新网络号，没用 `ArcanaMsg` |
| 镇印列表、触发 | 服务器（`WardSystem.PostUpdateWorld` 里 `Triggers`） | 触发和移除时 `WorldData`，中途进服的人拿到整张表（含醒着的） |
| 炉心：保暖、回血、免疫 | **每个玩家自己的客户端**（`FrostHearthPlayer` 读同步过的镇印列表） | 不发包；回血和免疫是各自客户端的状态 |
| 炉心 / 磁乱：保暖钟、通用效果钟 | 各端各自从"第一次看到镇印醒着"起算（`states`） | 不同步；中途进服的人从进服起重新算 180 / 150 秒（第 7 节 shortcut 2） |
| 克制：上减益、适应、K3 弹幕、K 召唤拦截 | 服务器 / 单人（`SigilSystem.TryApplyArea`、`CounterKitProjectiles`、`CounterKitSummons`） | 原版 NPC 减益包；被丢的弹幕服务器发 `KillProjectile`；被拦的护盾发 `SyncNPC`，中途进服的人看到的减益和 FX 都读 NPC 身上的减益 |
| 湿雨：伤害、6% 预算 | 秘印主人的客户端（命中和预算按弹幕走，同伪日轮） | 弹幕生成包；服务器读雨心位置做克制 |
| 磁乱：小怪减速 | 每端各算（位置拉回速度的 15%，和 `CounterKit.Slow` 同） | 不发包 |
| 研究（扫描哀木、女王、探测器） | 本机客户端（`EventScanGate`） | `ArcanePlayer` 已有的研究镜像 |
| 新网络号 | 无 | — |

## 6. 新页清单（三态可见性）

| id | 分类 | 挂的物品 / NPC | 解锁条件 | 由哪页 `See` 引出 |
|---|---|---|---|---|
| `arcana.pumpkin` | arcana | 湿木咒秘印；哀木 325 | 研究 `C.M4r.WetWood`（扫描哀木后自动记下），或背包里有过这枚秘印 | `arcana.overview`、`arcana.burst`（旧页，在 `CodexData.M4Arcana.Pumpkin.cs` 里用 `CodexRegistry.Get(…)?.See(…)` 加上）；本页再 `See("arcana.burst","arcana.signature","alchemy.crystal_aspects","rite.pedestal")` |
| `arcana.frost` | arcana | 冰雪女王 345（镇印没有物品） | 研究 `C.M4r.FrostHearth`（扫描女王后自动记下） | `arcana.overview`、`arcana.ward`、`arcana.deerclops`（旧页，同上加）；本页再 `See("arcana.deerclops","arcana.ward","arcana.signature","alchemy.crystal_aspects","rite.pedestal")` |
| `arcana.martian` | arcana | 火星军官 383、护盾 384、飞碟核心 395、探测器 399 | 研究 `C.M4r.MagnetChaos`（扫描探测器后自动记下） | `arcana.overview`、`arcana.ward`、`arcana.oldones`（旧页，同上加）；本页再 `See("arcana.ward","arcana.oldones","arcana.signature","alchemy.crystal_aspects","rite.pedestal")` |

页结构：`Lore`、`What`、`How`、`Obtain`、`Brief`（≤ 24 字，实数 19 / 21 / 21）、`Hint`。别名（`CodexIndex.RegisterAlias`）：湿木咒、湿木咒秘印、哀木、南瓜月；炉心、炉心镇印、冰雪女王、霜月；磁乱结界、火星暴乱、火星军官、火星探测器。引出页是旧页的三处（`arcana.burst`、`arcana.deerclops`、`arcana.oldones`、`arcana.ward`、`arcana.overview`）都已在本组的桩里用 `See` 加上，**不需要集成者改旧页**。

## 7. shortcut 清单

| # | 限制 | 何时升级 |
|---|---|---|
| 1 | 炉心和磁乱结界的镇印"醒着"的时间是固定值（30 分钟、25 分钟），不是"到事件结束"（镇印不能自己结束）。原因：冰雪女王只在最后几波来、军官和飞碟多在后几波，若只醒 180 / 150 秒，克制永远看不到它们；所以镇印醒得久，通用效果（保暖、回血、小怪减速）只算头 180 / 150 秒，克制窗口从女王、军官进范围时起算 | 手测发现镇印醒着但事件早结束时多余的圈很碍眼，就给 `WardSystem` 加"事件结束即撤"（共用文件，集成者改） |
| 2 | 保暖钟、通用效果钟各端各算，中途进服的人从进服起重算 | 要精确时让镇印触发时带一个起点刻，走 `ArcanaNet.Event` |
| 3 | 磁乱结界的克制窗口从军官**或**飞碟核心先到的那个起算，窗口 150 秒；飞碟若晚于它进范围 150 秒就没有克制 | 手测发现飞碟总是晚到，就分成两个签名两个减益（要多一张图） |
| 4 | 镇印的触发条件是"事件进行中且阵心附近有任一敌对 NPC"，不核对是不是事件怪（霜月时旁边走过一只僵尸也会点燃） | 同上，手测觉得误点燃再收紧（读 `NPCID.Sets.BelongsToInvasion…`） |
| 5 | 湿木咒的克制范围是雨心 60 格的静止圆，不跟着施放者走 | 手测发现哀木走出圈就脱离，再改成跟人 |
| 6 | 炉心的保暖只免冻伤和霜火，不免"冰冻"之外的别的寒冷减益；冰冻免疫只在女王带着克制时 | 手测发现想要更全，再加 |
| 7 | 回血用 `lifeRegen` 加，没有单独的上限账本，靠"总回复 ≤ 8"控制在每秒 4 点 | 若以后给回血加统一上限，改接那个账本 |
| 8 | 磁乱结界的小怪减速是"位置拉回速度的 15%"，对靠弹跳或冲刺的火星怪（飞碟以外的飞行怪）手感可能不一样 | 手测发现 |
| 9 | `EventScanGate` 放在湿木咒的目录里，三个秘仪共用 | M5 若还要做同类，挪进 `Shared/`（集成者） |
| 10 | 祭品里的三样替身，见第 8 节 | 做出对应物品后改 `Offerings()` 和矩阵桩 |

## 8. 偏离 plan / 设计的地方

| # | plan / 设计写的 | 实际 | 为什么 |
|---|---|---|---|
| 1 | 炉心祭品"热汤（原版食物）" | 鱼菇汤（`ItemID.BowlofSoup`） | 原版没有叫"热汤"的物品，最接近的汤就是它 |
| 2 | 磁乱结界祭品"乱·律药剂" | 律药剂（`OrderDraught`） | 仓库里没有乱·律药剂，也没有它的图；乱的那一半由陨石锭带 |
| 3 | 湿木咒祭品"水药剂（瓶装水 ×5 代）" | 瓶装水 ×5 | plan 自己写了代用 |
| 4 | 炉心"事件开始时点燃，180 秒内保暖回血"，克制"女王冰弹在范围内 ×0.75" | 点燃后醒 30 分钟，保暖回血头 180 秒，克制在女王进范围时起算 180 秒 | 女王只在后几波才来，按 plan 字面窗口永远碰不到她（第 7 节 1） |
| 5 | 磁乱结界"事件开始时展开 150 秒结界" | 醒 25 分钟，通用效果头 150 秒，克制从军官或飞碟进范围起算 150 秒 | 同上 |
| 6 | 湿木咒"湿溶（原版湿润）"，设计里"火系攻击变弱" | 只挂原版湿润 10 秒，"火系变弱"只通过克制（丢 29%、伤害 ×0.7）体现 | 湿润本身不改敌人火系攻击的伤害，没有这种原版机制 |
| 7 | 磁乱结界的通用效果"机械类敌人" | 火星暴乱的小怪（`BelongsToInvasionMartianMadness`，不含 Boss） | "机械类"没有对应的原版集合；火星人的东西都是机器 |
| 8 | 湿木咒"K4 范围施加到哀木" | 在南瓜月里放秘印才触发（`RegisterEventCast`），中心是雨 | M3 伪日轮的写法 |
| 9 | plan 3.2 的"圣诞礼物拓印 / 探测器拓印改成研究门槛" | 扫描冰雪女王、火星探测器；湿木咒扫描哀木（设计的发现写法） | 照 plan |
| 10 | plan 3.2、m4-systems 10.5 里军官"384" | 军官是 383，384 是护盾 | 反编译（第 1.3 节）；plan 的 `SummonBlock(MartianOfficer, buff, 384, 0.5f)` 本身是对的，只是常量名要用 `NPCID.MartianOfficer`、`NPCID.ForceBubble` |

## 9. 需集成

| 项 | 内容 |
|---|---|
| 主 hjson 中文（`Localization/zh-Hans/Mods.ArcaneResonance.hjson`，英文 `en-US/` 同键，英文默认值已在代码里注册，进游戏后 tML 会写进键） | `Ritual.Recipes.WetWood.Name` 湿木咒；`.Success` 雨珠挂满了南瓜，一枚湿木咒的秘印落入你手中。`Ritual.Recipes.FrostHearth.Name` 炉心；`.Success` 圈在炭火外合拢。镇印守着霜夜。`Ritual.Recipes.MagnetChaos.Name` 磁乱结界；`.Success` 电线在桩间嗡鸣。镇印等着火星人。`Research.Names.C_M4r_WetWood` 秘仪：湿木咒；`Research.Names.C_M4r_FrostHearth` 秘仪：炉心；`Research.Names.C_M4r_MagnetChaos` 秘仪：磁乱结界。英文默认值：Wet Wood Curse / Hearth Core / Magnetic Chaos Ward 及代码里的 Success 句 |
| 研究笔记里的暗示 | 三个都走扫描门槛，没有挂笔记；暗示在图录 `Hint`、学者传闻和 `EventScanGate` 的解锁台词里。若集成者想再往"灵脉"之类的笔记里加一句，笔记正文在共用文件，我没动 |
| 调试器入口（已在本组目录里 `RegisterAction` 登记） | 湿木咒：全套、召哀木（2）；炉心：全套、开霜月并召冰雪女王、给自己上冻伤与冰冻（3）；磁乱：全套、送到高空、开火星暴乱并召军官和飞碟（3）；共 8 个，名字以"湿木咒："“炉心：”“磁乱：”开头 |
| 重新打包 | 本批编译不会覆盖 `ArcaneResonance.tmod`（它被打成 `ArcaneResonance-m4-t5a.tmod`，已手动删掉）；集成者合并后照常在 main 打包 |
| worktree 目录名 | 本次 worktree 路径是 `..\ArcaneResonance-m4-t5a`（任务给的），末级目录不叫 `ArcaneResonance`，违反 `docs/dev/worktree-rules.md`：编译时 tML 按目录名打包，往 `Mods\` 写了 `ArcaneResonance-m4-t5a.tmod` 并把 `ArcaneResonance-m4-t5a` 加进 `enabled.json`。我每次编完手动清掉（删 tmod、从 `enabled.json` 去掉这一行）。合并后 `git worktree remove ..\ArcaneResonance-m4-t5a`，分支 `m4/t5-a` 保留 |
| 原版中文名（plan 2.6 第 7 条，T6 名单对照） | 哀木、冰雪女王、火星军官、火星探测器、火星飞碟、南瓜、乌木、暗影木、瓶装水、狱石、鱼菇汤（已核 wiki）、电线、陨石锭、常绿尖叫怪（已核 wiki）、圣诞坦克、南瓜王。**没有核的**："力场球"（384 的称呼，原版名可能是"火星护盾"之类；只在图录里出现一次，写成"力场球（护盾）"）、"淘气礼物"（没写进文本）。 |
| plan / m4-systems 文字 | 3.2 表里炉心"热汤"、磁乱结界"乱·律药剂"可改成实际祭品；10.5 里"军官：`SummonBlock(MartianOfficer, buff, 384, 0.5f)`"保持不变（常量名第 8 节 10） |
| 缺图 | 没有。6 张暂存图都用上了；法阵、湿雨、云光全是代码画的，没有新贴图 |
| 执行策略 | 本机 `.ps1` 一律跑不了；`check_mods_folder.ps1` 没跑，改手查 `Mods\`（见第 0 节） |

## 10. 验证结果

| 项 | 结果 |
|---|---|
| `dotnet build --no-incremental` | 0 error CS，0 warning CS（dll 里查到 `WetRainProj`、`FrostHearthPlayer`、`MagnetNpc`、`EventScanGate`、`HearthDebuff`，确认含最终代码） |
| 选配方矩阵 | `docs/dev/m4/t5a-matrix.md`：0 ✗、0 ⚠；133–152 全 ✓；游戏外检查全过（含 T2-F 的"枚举里没有两个名字同一个号""所有配方里没有两个同 Kind"） |
| `python tools/codex_check.py` | 187 页，1303 = 1303，0 ERROR 0 WARN |
| 编码 | 新增和改动的 `.cs`、`.hjson`、`.md` 共 28 个，UTF-8 无 BOM，裸 LF 为 0 |
| `Mods\` 目录 | 只有 `ArcaneResonance.tmod`（2026-12-05 03:12:58，没被改）和别的 mod；`enabled.json` 里本 mod 只有 `ArcaneResonance` |
| plan 2.6 验收 1（编译、`check_mods_folder.ps1`） | 编译过；脚本没跑（策略拦），改手查 |
| 验收 2（240 Hz、悬停不闪） | 没有新方块、没有悬停；特效的计时都在 `AI` / `PostUpdateEverything`（按刻），`Draw` 里只读（`Age` 取 `timeLeft`、时间取 `Main.GlobalTimeWrappedHourly`）；**未实测 60 / 240 Hz** |
| 验收 3（矩阵 0 ✗、调试器各对一次） | 矩阵过；调试器"报告会选哪条配方"没在游戏里对 |
| 验收 4（单人看到克制；第二个客户端中途进服看到克制台词） | 没进游戏。设计上：克制台词由 `SigilSystem.AnnounceCounter` 广播，镇印的状态由 `WorldData` 带给后来的人，减益读的是 NPC 减益包，所以中途进服的人看到 FX 和减益图标；**未实测** |
| 验收 5（别的阵核只出残印） | 矩阵 138、147、151 |
| 验收 6（四节） | 反编译依据（第 1 节）、联机一句话（第 5 节）、新页清单（第 6 节）、shortcut（第 7 节） |
| 验收 7（原版中文名） | 第 9 节，有两项没核 |

## 11. 没核的 / 没做的

- **全部没有进游戏**：布阵、仪式、预览的红字、湿雨的伤害和 6% 预算、克制（哀木的火焰丢弃与减弱、女王冰弹减速、护盾拦截、飞碟减速）、保暖回血、冰冻免疫、小怪减速、扫描解锁研究、图录页面显示、悬停和 P 键、联机路径、特效观感。
- 没核：`Player.lifeRegen` 的 +6 在游戏里是不是每秒 3 点（按 `lifeRegen` 每刻累加、满 120 加 1 点推出，没实测）；`PostUpdateBuffs` 里设 `buffImmune` 在联机时对别的客户端的玩家有没有副作用（只对自己的玩家设）；`SummonBlock` 拦下护盾后军官的 `dontTakeDamage` 在客户端是否同步（读反编译推：服务器发 `SyncNPC`）；`EventScanGate` 在 `CodexKeys` 里用的 NPC 键是不是扫描时真写的 `NPC/MourningWood` 这种（照 `M4BResearch` 里柱子的写法，没有实机）。
- 没写自动测试（仓库没有测试工程）；选配方用 `tools/rite_matrix`，其余新逻辑（判断函数）都很短、只读。
- 反编译只做了读源码，没有再起 `ilspycmd`（用的是 `scratch\t5a`、`scratch\tmlsrc` 里已有的反编译）。
