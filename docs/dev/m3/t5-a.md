# M3 第三轮 T5-a：双子魔眼「双镜棱光」、日食「伪日轮」

> 条目 it_6b699bd7，分支 `m3/t5-a`，基线 main `6a0f377`，worktree `..\ArcaneResonance-wt\t5a\ArcaneResonance`。依据 `docs/dev/m3/round3-plan.md` 2.1、2.6、第 3 节，`round3-plan-review.md` M2、S2，参照 `t4-a.md`、`t4-b.md`、`t4-integrate.md` 和 M1 镜光帷幕代码。
> 编译一律走 `tools\build_locked.ps1`：**0 error CS / 0 warning CS**（最后一次编译 21:47，耗时 4.7 秒）。未进游戏、未推送、未合并。**所有行为结论都是读反编译代码和读代码得来的，没有实机验证**，见第 10 节。
> 注意：编译把分支版 `Mods\ArcaneResonance.tmod` 打进了公共 Mods 目录（21:47）。请勿用它进游戏，等集成者在 main 重新打包。
> 美术：`docs/art/m3r3/Arcana/` 里本批的 6 张（秘印 `TwinsSigil`、`EclipseSigil`，减益 `PrismBeamDebuff`、`FalseSunDebuff`，弹幕 `TwinsPrismProj`、`FalseSunProj`）已复制到各自目录并改成类名（`TwinPrismSigil.png`、`PrismBeamDebuff.png`、`TwinPrismProj.png`、`FalseSunSigil.png`、`FalseSunDebuff.png`、`FalseSunProj.png`），与美术版逐字节相同。没有占位图。

## 0. 验收对照

| 项 | 结论 |
|---|---|
| 反编译核实，结论写第 1 节 | 激光眼 125 射 83（一阶段）、100（二阶段两处）；魔焰眼 126 射 96，二阶段另射 101；蛾魔 477 用 `NewNPC` 生蛋 478，蛋孵化是 `Transform(479)`。全部与计划一致，多出一条 101（第 1 节） |
| 两个秘仪各一个目录 | `Content/Ritual/Arcana/TwinPrism/**`、`Content/Ritual/Arcana/FalseSun/**` |
| 图录页 | 写进已有的桩 `CodexData.M3Arcana.TwinPrism.cs`（`arcana.twins`）、`CodexData.M3Arcana.FalseSun.cs`（`arcana.eclipse`） |
| 文本 | 每个秘仪 4 份：`…M3Arcana<名>.hjson`、`…Codex.M3Arcana<名>.hjson`，各中英两份，共 8 份。已用 python hjson 逐键比过，中英键集合一致（9/9、7/7、8/8、7/7）；中文先写，照 `docs/design/copy-style.md`（Brief 20 字和 19 字，≤ 24） |
| 双子：折射（步骤 4） | 服务器删敌弹，`ArcanaMsg.Event` 让秘印使用者的客户端在同位置生成友方副本（伤害 = 激光 ×0.5，计入 `ArcanaBossCap`，两只各自 6%）；单人直接生成。`MirrorVeilProj.cs` 18–19 行 shortcut 注释已改成指向 `PrismLaserGlobal.cs`，该文件**只改了注释** |
| 日食（步骤 5） | `CounterKit.SummonBlock(477, buff, 478, 0.5f)`；K4 范围施加（`SigilSystem.TryApplyArea`）的目标是伪日轮照到的蛾魔 477；不写 `ai[]`；图录只写"产蛋少一半" |
| 与镜光帷幕分开（步骤 6） | 靠"祭品齐全"先于阵核（T0 的 `PickRecipe`）；加进 `tools/rite_matrix/Program.cs` 并重跑：10 条新情形（24–33）全过，镜光帷幕、真视之眼照旧，整张矩阵没有 ✗（第 5 节） |
| 登记（步骤 7） | 签名、扫描（`AddBossClue`/`AddItemClue`/`AddNpcPoints`）、研究解锁（`RegisterUnlock`）、调试器（`RegisterAction`）都在各自目录登记。研究暗示和学者传闻没有登记口，写进第 8 节"需集成" |
| 悬停、计时（步骤 8） | 本批没有新方块，没有 `MouseOver`，不需要 `HoverLine.Remember()`；没有新界面，不需要 `FrameClock`。所有计时在 `AI` 里按刻走，`Draw` 只读（第 4 节） |
| 编译、提交 | 0 error CS / 0 warning CS；前缀 `M3-T5A：`；收尾 `check_mods_folder.ps1` 通过（第 10 节） |
| 编码 | 新增和改动的 `.cs`、`.hjson`、`.md` 都是 UTF-8 无 BOM、CRLF，裸 LF 为 0（逐文件查过） |
| 不碰 T5-b | 没有碰 `SeaVeil`、`CrystalGuard`、`TuneToll` 三个目录和它们的桩、hjson |

## 1. 反编译依据（tML 1.4.4.9 `tModLoader.dll`，ilspycmd 8.2，`DOTNET_ROLL_FORWARD=Major`；行号是我自己反编译出的 `Terraria.NPC` 和 `Terraria.Projectile` 文件的行）

| 事实 | 位置 | 对克制的意义 |
|---|---|---|
| 激光眼 `Retinazer` 125：`aiStyle 30`，`boss = true`，生命 20000，防御 10。魔焰眼 `Spazmatism` 126：`aiStyle 31`，`boss = true`，生命 23000 | NPC 5666–5704 | 两只都是 Boss，`BossFight.Counts` 为真；各自是一个 6% 预算组 |
| 125 的射击有三处 `Projectile.NewProjectile(GetSpawnSource_ForProjectile(), …, Main.myPlayer)`：一阶段（`ai[1]==0`）射 `num489 = 83`（`EyeLaser`），二阶段两处各射 `num508 = 100`、`num517 = 100`（`DeathLaser`） | NPC 27147（83）、27428（100）、27528（100），都在 `aiStyle == 30` 段（26900–27540）内；`ai[1] == 1f` 在 27152、`== 2f` 在 27174 | 计划写的 83/100 成立。三处都只在 `Main.netMode != 1` 时射，所以弹幕由服务器（单人是本机）生成 |
| 126 的射击：一阶段 `num537 = 96`（`CursedFlameHostile`，27773）；二阶段喷火 `num557 = 101`（`EyeFire`，28093），都在 `aiStyle == 31` 段（27541–28182）内 | NPC 27773、28093；`ProjectileID`：`EyeLaser = 83`、`CursedFlameHostile = 96`、`DeathLaser = 100`、`EyeFire = 101` | 计划写"魔焰眼 126 射 96"成立；**另有二阶段的 101**，同样不是激光眼的东西，本批不拦。图录只写"魔焰眼的火不受影响" |
| `GetSpawnSource_ForProjectile()` = `GetSource_FromAI()` = `new EntitySource_Parent(this, context)` | NPC 107956–107958；`Terraria.Entity`：`GetSource_FromAI` 返回 `new EntitySource_Parent(this, context)` | 弹幕的生成来源就是那只眼睛：`GlobalProjectile.OnSpawn` 里 `source is EntitySource_Parent { Entity: NPC }` 能认出是不是激光眼放的 |
| 弹幕 83、100 的 `SetDefaults`：`aiStyle 1`、`hostile = true`、`penetrate = 3`、`extraUpdates = 2`、`timeLeft` 600 / 2700 | Projectile 1817–1830（83）、2055–2068（100） | **`extraUpdates = 2`**：一刻里更新 3 次，每次飞约 9 像素（速度 8.5～10.5）；所以判断放在 `PostAI`（每次更新都跑）并用 30 像素宽的点判断，不会漏过 |
| 蛾魔 `Mothron` 477：`aiStyle 88`，**没有 `boss = true`**，生命 6000，防御 30。产蛋在 `ai[0] == 4.2f` 段：`ai[3] == 70`（专家 52）那一刻 `NewNPC(GetSpawnSourceForNPCFromNPCAI(), …, 478, whoAmI)`，随后只做 `netUpdate = true` | NPC 10753–10767（`SetDefaults`）、41193（`NewNPC(…, 478, whoAmI)`）；`GetSpawnSourceForNPCFromNPCAI()` 在 107966–107968，同样是 `GetSource_FromAI()` | 评审 M2 成立：产蛋是 `NewNPC`，来源是蛾魔，`CounterKitSummons.OnSpawn` 看得到 |
| 蛾魔卵 478：`aiStyle 89`，`ai[0]` 每刻 +1，到 900（专家 600）`Transform(479)`；被打还会加速。孵化是 `Transform`，不是 `NewNPC` | NPC 41225–41254 | 评审 M2 成立：蛋孵化拦不到，克制也不写 `ai[]`，所以只做"产蛋被拦"。图录不写"蛋不孵化" |
| `NewNPC` 之后，产蛋这一段没有再调用 `SetDefaults`（皇后才有这个问题，见 `t4-b.md`） | NPC 41193–41194 | `OnSpawn` 里把 `active` 设为假不会被覆盖，`SummonBlock` 直接可用（M2 蜂王同一做法） |
| 日食：`Main.eclipse`；`SigilSystem.EventMask()` 已把它记成一个事件（bit 4） | `SigilSystem.cs`（共用文件，只读） | K4 的事件施法入口（`RegisterEventCast`）在日食里会被问到 |

## 2. 秘仪一：双镜棱光（`Content/Ritual/Arcana/TwinPrism/`）

| 项 | 内容 |
|---|---|
| 形与基座 | 镜像形，M1 镜座 `MirrorPedestalTile`（只读），每边 ≥ 2，粉笔 ≥ 6。镜光帷幕、真视之眼共用这种镜座，靠祭品、阵核、天时、地利分开（第 5 节） |
| 阵核 | `CoreOk`：阶 ≥ 3，且对激光眼签名匹配 ≥ 2。默认 火·律，一颗；世界里的第二种魔素若是风，就是 火·风 |
| 祭品 | 光明之魂 ×5、水晶碎块 ×5、玻璃 ×20 |
| 天时 / 地利 | 夜晚（`!Main.dayTime`）/ 地表（`te.Position.Y < Main.worldSurface`）；构建 45 秒。错了出残印 |
| 签名 | 登记在激光眼 125：火固定 + 律或风（随机池 2，默认 律），镜像形，15 秒（专家 12、大师 9.75）。**魔焰眼 126 没有签名**：两只各自有一次随机，而世界里的随机是按 NPC 类型各抽各的，两只会抽出不同的第二魔素；克制只落在激光眼上，所以只登记一个。放秘印时鼠标指着魔焰眼，`CastOnNearest` 试到它没有签名，会改试激光眼（`TryApplyCounter` 在匹配 < 2 时直接返回 false，不占名额） |
| 研究 | `C.M3r.TwinPrism`，挂在 A1 的真名二阶笔记 `NoteTrueName` 上（它已经解锁真视之眼，同属镜像形）；配方还要镜像阵图 `DiagramMirror` |
| 发现线索 | `AddBossClue(125, 火)`、`AddItemClue(机械之眼, 125, -1)`、`AddNpcPoints(125, 火 3、律 1)`、`AddNpcPoints(126, 火 3、混 1)`；各条先查有没有人登记过。魔焰眼本体扫描只出魔素点，不出签名线索（它没有签名） |
| 秘印的法术（通用效果） | `TwinPrismProj`：16 秒，两面棱镜浮在你身前、朝鼠标一侧（离你 56 像素，各偏 0.42 弧度），每面每 40 刻向 36 格内最近的敌人射一发 `PrismBoltProj`（30 点基础伤害），两面错开半拍。对 Boss 总伤害 ≤ 最大生命 6%（`ArcanaBossCap`，一次施法一份预算） |
| 克制（折射） | `PrismLaserGlobal`（`GlobalProjectile`，只管 83、100）：服务器 / 单人在每次 `PostAI` 里判断，激光眼带着 `PrismBeamDebuff`、激光离某面棱镜 ≤ 30 像素，就 `Kill` 掉这发激光（服务器再发 `KillProjectile`），并让秘印使用者那边生成一发友方 `PrismBoltProj`（折回模式）：同位置，朝激光眼飞，速度同激光，伤害 = 激光 ×0.5，穿透 2。魔焰眼的 96、101 不动 |
| 表现 | 棱镜：两面小水晶（美术图）朝外转，周围一圈随时间变色的光晕，两面之间一条向身体弯的七彩弦线，每面三道短射线；折回的光：七彩拖尾；克制：激光眼身上一圈七彩光点转，头顶一枚符文。全部画在 NPC 后面或自己的绘制里，不挡怪、不挡敌弹；粒子数走 `FxQuality.Particles`，亮度走 `FxSafety`；计时全在 `AI` 的刻数里，`Draw` 只读 |

数值预算（计划第 6 节的"区"：棱光弹是秘印物品的魔法基础伤害，折回的光是敌弹伤害的一半，都不进四个乘区的加成，只受 6% 约束）：

| 来源 | 区 | 份额 | 说明 |
|---|---|---|---|
| 棱镜光弹 | 魔法基础伤害（`Item.damage = 30`） | 非 Boss：每 20 刻一发，约 90 点/秒（防御前）；Boss：与折回的光共用 6% | 16 秒里最多 48 发；对小怪够用，对 Boss 被 6% 封住 |
| 折回的光 | 敌弹伤害 ×0.5 | 一发的量级 ≈ 激光伤害的一半（普通模式约 10～20 点），穿透 2 | 与光弹共用一份预算 |
| 6% 上限 | `ArcanaBossCap`（一次施法一份，`TwinPrismProj.SharedCap`） | 激光眼 20000 × 6% = 1200，魔焰眼 23000 × 6% = 1380（经典模式基础生命；专家、大师按各自生命的 6%） | 两只各自一组，各算各的 |
| 克制本身 | 不计入 | 激光眼的激光被收走，少受的伤害不记账 | 克制的收益是玩家少吃伤害，不是 Boss 少血 |

## 3. 秘仪二：伪日轮（`Content/Ritual/Arcana/FalseSun/`）

| 项 | 内容 |
|---|---|
| 形与基座 | 镜像形，同一种镜座，每边 ≥ 2，粉笔 ≥ 8 |
| 阵核 | `CoreOk`：对蛾魔签名匹配 ≥ 2，阶不限。默认 火·律；第二魔素若是虚，就是 火·虚 |
| 祭品 | 金锭 ×5（铂金世界是铂金锭，`FalseSunRite.Bar`）、火焰花 ×3、火·律药剂 ×1（与镜光帷幕共用的 `FireOrderDraught`） |
| 天时 / 地利 | 白天（`Main.dayTime`）/ 地表；构建 40 秒 |
| 签名 | 登记在蛾魔 477（日食的代表）：火固定 + 律或虚（随机池 2，默认 律），镜像形，15 秒（专家 12、大师 9.75） |
| 研究 | `C.M3r.FalseSun`，同样挂在 `NoteTrueName` 上 |
| 发现线索 | `AddBossClue(477, 火)`、`AddItemClue(日耀碑, 477, -1)`、`AddNpcPoints(477, 火 3、律 1)` |
| 秘印的法术 | `FalseSunProj`：伪日轮升在鼠标处（离你至多 28 格，不出世界边界），停 16 秒；22 格以内的敌人每 30 刻受 18 点基础伤害，非 Boss 另着狱火 2 秒（Boss 不着火：着火是持续伤害，6% 预算看不见）。对 Boss 总伤害 ≤ 最大生命 6%（每发弹幕一份） |
| 克制（K4） | 日食里没有 Boss，`SigilSystem.ServerCast` 走事件施法入口：`FalseSunRite.CastInEvent` 找这位施法者刚放出的伪日轮（不老于 180 刻，且当前是日食），调 `SigilSystem.TryApplyArea(477, 伪日轮中心, 22 格, {477}, …)`：范围内的蛾魔带上 `FalseSunDebuff`，窗口内每 10 刻重扫新飞进来的；**整次只占 1 个全队名额**；"不叠""适应""难度缩放"都在 `TryApplyArea` 里。减益在时，`CounterKit.SummonBlock(477, buff, 478, 0.5f)`：蛾魔每产一个蛋，一半的蛋在出生那一刻被关掉。没有 `ai[]` 写入 |
| 表现 | 伪日轮：金盘加暗盘（美术图）放大 1.3 倍，两层光晕，外圈转动的符文环和刻度，22 格处一圈会呼吸的细环（也就是克制够得到的范围），盘缘不断飘出火星；克制：蛾魔身上一圈金红光点转，头顶一团金光。画在 NPC 后面，不挡怪；计时在刻数里 |

数值预算：

| 来源 | 区 | 份额 | 说明 |
|---|---|---|---|
| 伪日灼烧 | 魔法基础伤害（`Item.damage = 18`） | 每个敌人每 30 刻 18 点，约 36 点/秒（防御前），16 秒；非 Boss 另加狱火 | 范围大（22 格）、单点弱，是清场用的 |
| 6% 上限 | `ArcanaBossCap`（每发弹幕一份） | Boss 总伤害 ≤ 6% 最大生命；Boss 不着火 | 蛾魔不是 Boss，不受 6% 管，只受它自己的防御 30 |
| 克制本身 | 不计入 | 蛾魔产的蛋少一半 | 已产下的蛋照常孵化；蛾魔卵孵化、幼蛾数量的上限（`CountNPCS(478)+CountNPCS(479) < …`）不被改动，读代码推断：被拦的蛋不计入卵数，蛾魔会更常去产蛋，总产出不一定掉到一半，见第 9 节第 7 条（未实测） |

## 4. 谁算数、谁同步

| 项 | 谁算数 | 谁同步 |
|---|---|---|
| 阵心、仪式进度 | 服务器 / 单人（`RiteCoreTE.Update`） | `TileEntitySharing`（原有） |
| 棱镜（导演弹幕 `TwinPrismProj`） | 使用者客户端生成并拥有；朝向由它每刻平滑，变化大时 `netUpdate` | 弹幕包带 `ai[0]`、`ai[1]`；每一端、包括服务器，都用同一条公式 `PrismPos` 从同步来的中心、朝向和刻数算棱镜的位置，所以不需要棱镜位置的包 |
| 棱镜光弹、折回的光（`PrismBoltProj`） | 使用者客户端：生成、命中、伤害、6% 预算（`TwinPrismProj.SharedCap`，在使用者客户端） | 弹幕包（它是玩家弹幕，客户端权威） |
| 激光的删除和折射的判断 | 服务器 / 单人（`PrismLaserGlobal.PostAI`）。客户端不判断 | 删除：`KillProjectile`；折射：一条 `ArcanaMsg.Event`（212，`RiteKind.TwinPrism`，子类型 1，载荷：使用者 1 字节、位置、速度、伤害 4 字节），**只发给使用者那一个客户端**（`Send(toClient: owner)`）。客户端收到后检查：自己是该使用者、数值有限、速度钳到 32、伤害钳到 500，才生成 |
| 克制的上减益（激光眼） | 服务器 / 单人（`SigilSystem.TryApplyCounter`，K2 选目标） | 原版 NPC 减益同步（53/54 号包） |
| 伪日轮 | 使用者客户端生成并拥有；命中和 6% 预算在那里 | 弹幕包。服务器读它的中心点来做 K4 范围 |
| 范围克制（蛾魔） | 服务器 / 单人（`SigilSystem.TryApplyArea`；窗口每 10 刻重扫在 `PostUpdateNPCs`） | 原版 NPC 减益同步；台词和爆发是原有的 `SigilCounter` 广播 |
| 蛋的拦截 | 服务器 / 单人（`CounterKitSummons.OnSpawn`，`NewNPC` 里、发包之前把它关掉并发一次 `SyncNPC`） | 原版 `SyncNPC` |
| 新网络号 | **无**。只用共用的 `ArcanaMsg.Event`（212）：`TwinPrism` 子类型 1（折射）；`FalseSun` 子类型 1（只有调试器的"清点蛾魔卵"用）。没有占 192–254 的新号，没有用 `ArcanaMsg.Request` | — |

按刻推进（`docs/dev/m3/r4-frametime.md`）：棱镜朝向、光弹节拍（每 40 刻）、伪日的火星生成、年龄全在 `AI` 里按刻走；`PreDraw` 里用 `Age`（由 `timeLeft` 算出的刻数）取相位，所以 60 Hz 和 240 Hz 速度一样；NPC 身上的光点转动用 `Main.GlobalTimeWrappedHourly`（真实时间）。`Draw` 里不推进任何状态。

## 5. 选配方矩阵

`tools/rite_matrix/Program.cs`：镜像形里 T0 的桩（双镜棱光、伪日轮的 `CoreOk`、时辰、地利、祭品）本来就与真配方一致，没改；这一批加了 10 条必测情形（24–33），整张表见 `docs/dev/m3/t5-a-matrix.md`（`dotnet run -c Release --project tools\rite_matrix` 的输出）。全部"新顺序 / 旧顺序 / 反注册顺序"三列，只有"新顺序"和"反注册顺序"要等于期望：

| # | 情形 | 选中 |
|---|---|---|
| 24 | 火·律阶 3＋夜晚地表＋只带双镜棱光祭品 | 双镜棱光 ✓ |
| 25 | 火·律阶 3＋白天地表＋只带伪日轮祭品 | 伪日轮 ✓ |
| 26 | 火·律阶 3＋夜晚＋两个新秘仪的祭品都带 | 双镜棱光 ✓（时辰分开） |
| 27 | 同上，白天 | 伪日轮 ✓ |
| 28 | 火·律阶 3＋夜晚＋镜光帷幕和伪日轮祭品都带（共用火·律药剂） | 伪日轮 ✓（两套都带、阵核合格，选新的。不是新问题，同 T4 的 10、23 号） |
| 29 | 火·律阶 3＋白天＋只带镜光帷幕祭品 | **镜光帷幕**（时辰不对仍选它，成残印；旧顺序会选伪日轮）✓ |
| 30 | 火·律阶 2＋夜晚＋只带双镜棱光祭品 | 双镜棱光（阶不够，成残印）✓ |
| 31 | 火·律阶 2＋夜晚＋镜光帷幕和双镜棱光祭品都带 | **镜光帷幕**（阶 2 过不了双镜棱光的阵核）✓ |
| 32 | 虚·乱阶 3＋夜晚猩红地＋真视之眼祭品 | 真视之眼 ✓ |
| 33 | 无阵核＋夜晚＋只带镜光帷幕祭品 | 镜光帷幕 ✓（M1 原样） |

T0 的必测 4（火·律阶 3＋镜光帷幕与双镜棱光祭品都带 → 双镜棱光）仍然对。"打算做的配方 × 阵核"格子里，镜像形 4 行 × 12 个阵核，**每个配方在每个阵核下都选中自己**（只要带的是它自己的祭品）；镜光帷幕在所有阵核下都选中自己。

**镜光帷幕照旧**：它没有 `CoreOk`，只靠祭品（玻璃 20、紫水晶 3、火·律药剂 1）；这一批没有改它的任何代码（只改了 `MirrorVeilProj.cs` 的一段注释）。

## 6. 调试器手测路径（单人档，`DebugTools` 开；调试器模式按右键 +1 循环，本批 6 个，名字以"双镜："、"伪日："开头）

**双镜棱光**

1. "M3 进度：三机械 Boss 之后"（T0）可选；"双镜：全套"：设肉后、夜晚，给阵核（阶 3、本世界激光眼签名对应的晶）、镜座 6、阵心、粉笔 10、光明之魂 5、水晶碎块 5、玻璃 20、机械之眼、现成秘印 2；单人时直接解锁镜像阵图和秘仪。
2. 到地表布阵（镜座每边 2 座，粉笔 6 枚），晶体放进阵心，右键开始，45 秒，得到"双镜棱光秘印"。对照：阶 2 的晶体或在白天布，得残印（"残印：没有克制效果"）。
3. "召唤：双子魔眼"（T0），站在它们旁边，鼠标朝激光眼，放秘印：两面棱镜浮在身前，向最近的敌人射光弹；激光眼头顶浮出克制台词，身上转七彩光点。
4. 它的激光（一阶段的细激光、二阶段的死亡激光）撞上棱镜就消失，原处生出一发七彩光朝激光眼飞。魔焰眼的魔焰照常穿过。
5. "双镜：折射不看克制"开关：不用带克制，只要放出棱镜，激光碰到棱镜就折回；"双镜：报告折射数"看服务器数到了几发。
6. 对照：别的阵核（如 M1 火·律晶但阶 2 的版本，或随便一颗）放出的是残印，只有棱镜和光弹，没有台词，激光不折回。
7. 联机检查点：第二个客户端中途进服，能看到别人的棱镜和折回的光；自己放秘印时，折回的光只由自己的客户端生成（别人那里只看到弹幕），伤害数字一致。

**伪日轮**

1. "伪日：全套"：设肉后、白天，给阵核（本世界蛾魔签名对应的晶）、镜座 6、阵心、粉笔 12、金锭（或铂金锭）5、火焰花 3、火·律药剂 1、日耀碑、现成秘印 2；单人时直接解锁。
2. 地表布阵（镜座每边 2 座，粉笔 8 枚），右键开始，40 秒，得"伪日轮秘印"。
3. "伪日：开日食并召唤蛾魔"：日食开，蛾魔在身边（也可用 T0 的"事件：日食"）。把鼠标指在蛾魔附近放秘印：鼠标处升起伪日轮，22 格内的敌人受灼烧；22 格以内的蛾魔头顶浮出克制台词，身上转金红光点。
4. 让蛾魔产蛋（它落到地面附近、静止一会儿），用"伪日：清点蛾魔卵"数：对照一场不放秘印、一场放，放过的明显少一半左右。联机时服务器和本机各报一次，卵的数目必须相同。
5. 对照：日食没开时放秘印，只有法术；别的阵核放出的残印，没有台词。
6. 联机检查点：第二个客户端中途进服，能看到伪日轮和蛾魔身上的光点；卵数与服务器一致。

## 7. 新页清单

| id | 分类 | 挂的物品 / NPC | 解锁条件 | 由哪页 `See` 引出 |
|---|---|---|---|---|
| `arcana.twins` | arcana | 双镜棱光秘印；激光眼 125、魔焰眼 126 | 研究 `C.M3r.TwinPrism`，或背包里有过这枚秘印 | `arcana.overview`、`arcana.eye`（本批在 `CodexData.M3ArcanaTwinPrism` 里用 `CodexRegistry.Get(…)?.See(…)` 加上）；本页再 `See("arcana.signature","arcana.eye")` |
| `arcana.eclipse` | arcana | 伪日轮秘印；蛾魔 477、蛾魔卵 478、幼蛾 479 | 研究 `C.M3r.FalseSun`，或背包里有过这枚秘印 | `arcana.overview`、`arcana.twins`（同样在 `CodexData.M3ArcanaFalseSun` 里加上）；本页再 `See("arcana.signature","arcana.twins")` |

页结构：`Lore`、`What`、`How`、`Obtain`、`Brief`、`Hint`；小标题没有写死在代码里。每页的克制秒数写全（专家 ×0.8、大师 ×0.65）。

## 8. 需集成

| 项 | 内容 |
|---|---|
| 主 hjson 中文 | `Localization/zh-Hans/Mods.ArcaneResonance.hjson`：`Ritual.Recipes.TwinPrism.Name` 双镜棱光；`.Success` 玻璃清响一声，一枚双镜棱光的秘印落入你手中。`Ritual.Recipes.FalseSun.Name` 伪日轮；`.Success` 圆盘升起又停住，一枚伪日轮的秘印落入你手中。`Research.Names.C_M3r_TwinPrism` 秘仪：双镜棱光；`Research.Names.C_M3r_FalseSun` 秘仪：伪日轮。英文默认值已在两个 `OnModLoad` 里注册，进游戏后 tML 会把键写进主 hjson，请集成者补中文 |
| 图录关键词 | `CodexIndex.cs` 别名表（共用文件，没动）：`双子魔眼`、`激光眼`、`魔焰眼`、`双镜棱光` → `arcana.twins`；`日食`、`蛾魔`、`伪日轮` → `arcana.eclipse`（英文没有别名机制） |
| 图录连线 | 本批用 `CodexRegistry.Get("arcana.overview")?.See(…)`、`Get("arcana.eye")?.See(…)` 加了到新页的 `See`，这两页在共用文件里；集成者可以把它们挪进 `CodexData.Rites.cs` 原来的 `See(...)` |
| 研究暗示 | 真名二阶笔记正文（`Notes.TrueName.Body`，共用 hjson）各加一句：双子"玻璃折光，光认旧主。"（英：Glass bends light, and the light knows its master.）；日食"天上那轮会黑，手里这轮不会。"（英：The one in the sky goes dark; the one in your hand does not.）。没有登记口，没动 |
| 学者传闻 | `ScholarNPC.Order`（共用文件）加两项：`(NPCID.Retinazer, () => NPC.downedMechBoss2)`；日食 `(NPCID.Mothron, () => false)`（蛾魔不是 Boss，没有"已击败"标志；写成永远不算击败，学者就一直会说，直到玩家读到火为止，`NextUnknown` 本来就会跳过已知的）。传闻沿用"某某的签名里有 X"一句，`Scholar.AspectHint.Fire` 已有 |
| 重新打包 | 本批编译把分支版 `ArcaneResonance.tmod` 写进了公共 Mods 目录（21:47）。集成者合并后在 main 重新打包，再 `check_mods_folder.ps1` |
| 美术 | 本批 6 张已用上，从 T3 的缺图清单里划掉：`TwinsSigil`、`PrismBeamDebuff`、`TwinsPrismProj`、`EclipseSigil`、`FalseSunDebuff`、`FalseSunProj`。**两个秘仪的光弹 `PrismBoltProj` 没有贴图**（借用原版魔法飞弹的图路径，实际全由代码画拖尾），不缺图 |
| 秘仪图总数 | 加上本批 6 张：T4 集成时接入 68 张 → 现在 **74 张**；m3r3 清单共 80 张，**还剩 6 张给 T5-b**：海雾帷（`PirateWard`、`SeaFogDebuff`）、守晶叠阵（`DefenseWard`、`CrystalGuardDebuff`）、调律长鸣（`TideWard`、`HarmonyDebuff`） |
| 缺口：魔焰眼 | 魔焰眼没有签名，扫描它读不出线索（只有激光眼、机械之眼读得出火）。要不要把 126 的扫描线索也指向 125，由集成者定（`AddBossClue(126, …)` 需要 126 有签名，`ScanTargets.ClueAspect` 会找不到） |

## 9. shortcut 清单（每条写了什么时候该升级）

| # | 限制 | 何时升级 |
|---|---|---|
| 1 | 签名只登记在激光眼 125，魔焰眼 126 没有；激光眼先倒下，克制无处可落（图录写明） | 要让两只都能被克制时，给 126 单独设计一个克制，再决定两只的随机池是否要相同 |
| 2 | 随机池是我定的：双镜棱光 火＋{律,风}，伪日轮 火＋{律,虚}；设计只给了默认 火·律。风和虚的阵核要有对应晶体 | 设计要改池时只改各自 `Pool` 一行 |
| 3 | 折回的光与棱镜光弹共用的 6% 预算是使用者客户端的一个静态对象（`TwinPrismProj.SharedCap`），新一次施法重置；两张秘印同时有效时共用较新的那份 | 两张同时施放要分开记账时，把预算做成按施法一份，经 `ai[]` 传 |
| 4 | 折射只看"光到棱镜 ≤ 30 像素"的点判断，不看棱镜的朝向（棱镜是两个点，不是镜面）；激光从任何方向打到都折 | 想做"只折正面"时，按棱镜朝外方向和激光方向的夹角判断 |
| 5 | 折回的光的方向是"从折回点指向激光眼的位置"，不预判它的移动；它在远处时可能打空 | 要追踪时给 `PrismBoltProj` 加一点转向 |
| 6 | 折回的光的伤害取 `laser.damage / 2`，不区分难度模式（原版的激光伤害已含难度） | 发现太弱或太强时调系数 |
| 7 | 蛾魔：被拦的蛋让蛾魔产蛋计数偏低，读代码推断（未实测）：蛾魔会更频繁进入产蛋状态（原版按"卵加幼蛾总数 < 上限"决定是否再产，41203），所以总产出可能不是精确减半，只是每次产蛋成功率减半 | 手测发现产蛋几乎没少时，把 `EggBlock` 提到 0.75，或同时拦下蛾魔进入产蛋状态（要写 `ai[]`，目前不允许） |
| 8 | 范围克制的圆心是放秘印那一刻的伪日轮位置，蛾魔飞出圈后减益保留到窗口结束；新飞进圈的才会被补上 | 要"离开圈就失效"时，每次重扫时清掉圈外的 |
| 9 | 日食里同一个施法者 3 秒（180 刻）内放出的伪日轮才被认作这次的圆心；同时在 3 秒内再放一张镜光帷幕，也会被当成伪日轮的克制（它的阵核匹配蛾魔签名时） | 想精确分开，要在 `RegisterEventCast` 的回调里带上秘印的种类（共用文件，集成者定） |
| 10 | 研究没有单开笔记：两个秘仪都挂在真名二阶笔记上，意味着秘仪随着那张笔记就解锁，不看肉后、机械 Boss | 要加门槛（肉后、双子被击败）时在图录页和配方的 `Research` 里加 |
| 11 | 金锭只认本世界的矿（金或铂金），`Offerings` 不支持"任选一种" | M5 或需要时给 `Offerings` 加"任选" |
| 12 | 同时带镜光帷幕和伪日轮的祭品、阵核合格时选伪日轮（矩阵 28 号）；要布镜光帷幕，别带金锭和火焰花 | T0 的 `PickRecipe` 顺序是集成者的，不动 |
| 13 | 联机、单人的克制生效都没有实测 | 手测 |

## 10. 没核的 / 没做的

- **全部没有进游戏**：布阵、仪式、折射、K4 范围克制、蛋拦截、伤害、悬停、联机路径都只做了代码对照和反编译核对。
- 激光眼的激光是否在 `PostAI` 里真的每个子更新都被 `GlobalProjectile.PostAI` 调到（`extraUpdates 2`）没有实测；读 tML 的更新循环是每次 `Projectile.Update` 都调，但没有看到它跑。如果某次更新漏判，棱镜的 30 像素半径（直径 60，一刻里激光最多飞约 27）仍然覆盖。
- 服务器上激光眼放出的弹幕，`GlobalProjectile.OnSpawn` 的 `source` 在联机服务器上是否带 `EntitySource_Parent`（它来自 `GetSource_FromAI`，反编译确认过），但 OnSpawn 的触发顺序没有实测。
- 手臂以外：`EyeFire` 101 是魔焰眼二阶段的火，本批没有拦；如果玩家想要"魔焰眼的火也被折"，那是另一个克制。
- 240 Hz：本批没有新方块，没有 `MouseOver`；弹幕和 NPC 绘制的计时都在刻里或用现实时钟，`Draw` 里不推进状态。未实测。
- 没有写自动测试：本仓库没有测试工程；选配方用的是 `tools/rite_matrix`（已更新），其余新逻辑（折射的点判断、K4 的找伪日轮）很短，没有拆成可独立跑的函数。未测。
- 收尾 `tools\check_mods_folder.ps1`（21:49）：`OK：Mods 目录没有发现疑似误打包的 tmod。`
