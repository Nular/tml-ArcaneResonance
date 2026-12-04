# M3 第三轮 T5-b：海盗入侵「海雾帷」、旧日军团「守晶叠阵」、不谐潮「调律长鸣」

> 条目 it_69e099e4，分支 `m3/t5-b`，基线 main `6a0f377`，worktree `..\ArcaneResonance-wt\t5b\ArcaneResonance`。依据 `docs/dev/m3/round3-plan.md` 2.1、2.6、第 3 节，`round3-plan-review.md` S4、S5，样板是 M2 朱月潮汐、断途石圈和 `t4-a.md`、`t4-integrate.md`、`t2-c.md`。
> 编译一律走 `tools\build_locked.ps1`：**0 error CS / 0 warning CS**（最后一次 22:01:15 开始，耗时 5.3 秒，峰值内存约 865 MB）。`tools\check_mods_folder.ps1` 通过。不推送、不合并、没进游戏。**所有行为结论都来自反编译和读代码，没有实机验证**，见第 9 节。
> 注意：本分支的编译把分支版 `Mods\ArcaneResonance.tmod` 打进了公共 Mods 目录（22:01:20）。请勿用它进游戏，等集成者在 main 重新打包。
> 目录名：用户任务书写的是 `PirateFog`、`CrystalWard`、`DiscordTide`，但仓库已有的约定是目录、`RiteKind`、图录桩同名（`RustRain`、`GearLock`、`CrystalFork`；T0 给本批留的桩是 `CodexData.M3Arcana.SeaVeil/CrystalGuard/TuneToll.cs`，`RiteKind.SeaVeil/CrystalGuard/TuneToll` = 87/88/89），所以照约定用 `Content/Ritual/Arcana/SeaVeil/**`、`CrystalGuard/**`、`TuneToll/**`。（`DiscordTide` 还会和 T2-C 的 `Content/World/DiscordTide/**` 撞名。）

## 0. 验收对照

| 项 | 结论 |
|---|---|
| 三个秘仪各一个目录 | `Content/Ritual/Arcana/SeaVeil/**`、`CrystalGuard/**`、`TuneToll/**`，每个有 `…Rite.cs`（配方、签名、镇印、克制）、`…Fx.cs`、`…Debug.cs` |
| 反编译核实两项 | 第 1 节：(a) 敌人打水晶 548 的两条路径都进 `ModifyIncomingHit`，不必改成护盾弹幕；(b) 荷兰人 491 在入侵过半后才有机会出现，炮 492 每 240 刻射一发 240 |
| 海盗 | 签名登记在 491；K4 `TryApplyArea` 的目标是 492；K3 `ProjectileTweak` 的 `NpcType=492`；窗口 120 秒从荷兰人出现起算，每 10 刻重扫新炮 |
| 旧日军团 | 第一波水晶受伤 −50%（`NPC.waveNumber == 1`）；`Site(te)` 查阵心 30 格内的原版水晶座方块 `TileID.ElderCrystalStand`；没有水晶座成残印（和 M2 秘仪一致，见 2.2） |
| 不谐潮 | 读 `DiscordTideState.Active`，标记的裂隙放怪间隔 ×1/0.6；`Site(te)` 用 `TuningTowers.TryNearest` 查 20 格内的调律塔；祭品是走调碎片 ×10 + 净化粉 ×20 |
| 选配方矩阵 | `tools/rite_matrix/Program.cs` 加封锁形的 CrystalGuard、必测情形 24–35、调律长鸣用真祭品；35 条必测全部符合，19 行配方每格选中自己（`docs/dev/m3/t5-b-matrix.md`，第 4 节） |
| 登记口 | 签名 `Signatures.Register`、K4 `SigilSystem.TryApplyArea`、K3 `CounterKit.ProjectileTweak`、扫描 `ResearchData.AddBossClue/AddItemClue/AddNpcPoints`、研究 `ResearchData.RegisterUnlock`、网络 `ArcanaNet.RegisterEvent`、调试器 `ArcaneDebugger.RegisterAction`，都在各自目录的 `OnModLoad` 里。研究暗示与学者传闻没有登记口，写进第 7 节 |
| 计时与悬停 | 本批没有新方块，没有新界面，所以没有 `HoverLine.Remember()`、`FrameClock` 要接；特效的动画只读 `Main.GlobalTimeWrappedHourly`，状态只在 `PostUpdateEverything`、`AI`、网络事件里变，`Draw` 里不推进状态 |
| 不碰 | T5-a 的目录（双子双镜棱光、日食伪日轮）和 `MirrorVeilProj.cs` 没碰 |
| 提交 | 前缀 `M3-T5B：`，在分支上，不合并、不推送 |

## 1. 反编译依据（tML 1.4.4.9 `tModLoader.dll`，ilspycmd 8.2，`DOTNET_ROLL_FORWARD=Major`；行号是 ilspycmd 对应类的反编译文件的行）

### 1.1 (a) DD2 敌人打埃特尼亚水晶 548 走哪条伤害路径

| 事实 | 位置 | 结论 |
|---|---|---|
| 水晶 548：`friendly = true`、`hide = true`、`netAlways`；`lifeMax` 1000，肉后且击败任一机械 Boss 3000，击败石巨人 5000，专家 ×2、大师 ×3，防御 14／18／20 | `Terraria.NPC` 11151–11185 | 水晶是友好 NPC，伤害靠"别的 NPC 或敌弹碰它" |
| `UpdateNPC`：服务器和单人（`netMode != 1`）对 `friendly` 的 NPC 每刻跑 `GetHurtByOtherNPCs(NPCID.Sets.AllNPCs)` | `NPC` 107736–107744 | 接触伤害只在服务器算 |
| `GetHurtByOtherNPCs` 找碰到的敌对 NPC → `BeHurtByOtherNPC`：`GetIncomingStrikeModifiers(DamageClass.Default, 方向)` → `NPCLoader.ModifyHitNPC` → `modifiers.ToHitInfo(攻击者.damage, …)` → `StrikeNPC(hit)` → `NetMessage.SendStrikeNPC`。`dontTakeDamage`、`dontTakeDamageFromHostiles`、`immortal` 时直接返回 | `NPC` 109898–109982 | 近战、自爆的狗头人（它是接触伤害，`life = 0` 前碰到水晶）都走这里 |
| `GetIncomingStrikeModifiers` 最后一句是 `NPCLoader.ModifyIncomingHit(this, ref modifiers)` | `NPC` 92071–92108 | **`GlobalNPC.ModifyIncomingHit` 能改这类伤害** |
| `HitModifiers.ToHitInfo` 末尾 `this.ModifyHitInfo?.Invoke(ref info)` | `NPC` 334–349 | 可以挂 `modifiers.ModifyHitInfo`，在防御、克制之后拿到最终伤害（晶壁用它吸收） |
| 敌方弹幕：`Projectile.Damage` 里 `flag9 = npc.friendly && !npc.dontTakeDamageFromHostiles`，条件 `(hostile && flag9)`，之后 `nPC.GetIncomingStrikeModifiers(DamageType, direction)` | `Terraria.Projectile` 12124–12125、12292 | 远程敌人（弓、龙、巫师的弹幕）同样进 `ModifyIncomingHit` |
| 水晶第一次死亡：`checkDead` 把 `life` 补满、`dontTakeDamageFromHostiles = true`（"输了"状态） | `NPC` 84041–84049 | 输了之后不再受伤，与本批无关 |
| 事件：`DD2Event.StartInvasion` 里 `NPC.waveNumber = 1`；`CheckProgress` 里 `waveNumber++`；`UpdateTime` 里 `!NPC.AnyNPCs(548)` 就 `StopInvasion`；`SummonCrystalDirect` **先** `StartInvasion()` **再** `NPC.NewNPC(…, 548)`，坐标取水晶座 `(x,y)` 减去帧偏移再 +40、+64 | `DD2Event` 229–267、340–360、169–182、558–578 | 第一波＝`NPC.waveNumber == 1`；水晶只在事件里存在；镇印的触发条件写 `DD2Event.Ongoing` 且水晶在带里 |
| 客户端看到的波数：`Main.ReportInvasionProgress(…, progressWave)` 设 `Main.invasionProgressWave`（联机由 78 号包同步）；`NPC.waveNumber` 不一定同步 | `Terraria.Main` 61967、2415 | 特效在客户端读 `Main.invasionProgressWave`，伤害在服务器读 `NPC.waveNumber` |
| 水晶对 buff：`NPCID.DD2EterniaCrystal` 只对 buff 31 特别免疫 | `NPCID` 9867–9871 | 自己的减益能挂上 |

所以**不需要**改成"第一波期间水晶护盾弹幕／回血"：`GlobalNPC.ModifyIncomingHit` 就够。本批还多做了一层"晶壁"（通用效果，用 `ModifyHitInfo`）。

### 1.2 (b) 飞翔荷兰人 491 什么时候出现，炮 492 射什么

| 事实 | 位置 | 结论 |
|---|---|---|
| `SpawnNPC` 里 `Main.invasionType == 3`：**先**判 `invasionSize < invasionSizeStart / 2 && rand(20) == 0 && !AnyNPCs(491) && 头上 40×30 格无实心块`，成立就在地面上方 10 格 `NewNPC(…, 491)`；之后才是海盗小怪（216、215…） | `NPC` 87562–87567 | **荷兰人只在入侵打过一半之后才有机会出现**（每次刷怪 1/20），所以镇印窗口必须从荷兰人出现算 |
| 荷兰人 `aiStyle 93`：第一个 AI 刻 `localAI[0]==0` 时 `NewNPC(GetSpawnSourceForNPCFromNPCAI(), …, 492, …)` 生成 4 门炮；4 门炮都没了荷兰人自杀 | `NPC` 41742–41774 | 炮在荷兰人出现的同一刻出现；荷兰人本身不放弹幕 |
| 炮 492 的 AI：`ai[3]` 每刻 +1 到 240，`==2` 时 `TargetClosest`；`ai[3] >= 240` 且能看到目标：`Projectile.NewProjectile(GetSpawnSource_ForProjectile(), …, 速度 14（朝目标）+ (0, −5), 弹幕 240, 伤害 30)`。`GetSpawnSource_ForProjectile()` 就是 `GetSource_FromAI()` | `NPC` 36655–36688、107956–107959 | 炮弹的来源是**炮**（K3 的 `NpcType=492`），每 240 刻（4 秒）一发 |
| 炮弹 240：`aiStyle 2`，`hostile`；前 16 刻直飞，之后每刻 `velocity.Y += 0.18`、`velocity.X *= 0.991` | `Terraria.Projectile` 3508–3516、27103–27115 | K3 把速度转一个角度，落点向一侧移 |
| 491 `ImmuneToAllBuffs`，492 `ImmuneToRegularBuffs`（只吃"标签"buff）；`SetDefaults` 里 `buffImmune[i] = !BuffID.Sets.IsATagBuff[i]` | `NPCID` 9578–9592、`NPC` 12805–12817 | 炮上的克制减益必须 `BuffID.Sets.IsATagBuff[Type] = true`，否则 `AddBuff` 被吞（调律长鸣的裂隙同理，见 1.3） |
| 海盗小怪：`NPCID.Sets.BelongsToInvasionPirate = {212, 213, 214, 215, 216, 491}`，炮 492 不在里面 | `NPCID` 10927 | 通用效果的"海盗射手"用这张表，炮自然排除在外 |

### 1.3 其余

| 事实 | 位置 | 结论 |
|---|---|---|
| 裂隙 `DiscordRift`：`NPCID.Sets.ImmuneToRegularBuffs[Type] = true`；`AI` 里 `ai[0] > 0` 就 `ai[0]--; return;`，到 0 时放怪并设 `ai[0] = 150 + rand(90)`；放怪来源 `NPC.GetSource_FromAI()` | `Content/World/DiscordTide/DiscordRift.cs` | 减益要标成标签 buff；放缓靠"把 `ai[0]` 的递减按比例退回去"，不改 T2-C 的文件 |
| `DiscordTideState.Active` 在每一端同步；`TuningTowers.TryNearest(Point tile, int range, out TowerInfo)` 在每一端答案相同 | `Common/World/DiscordTideState.cs`、`Common/Aura/TuningTowers.cs` | 地利判定和触发判定可以放心读 |
| `SigilSystem.EventMask()` 只认血月、入侵、日食、南瓜月、霏月、DD2，不认不谐潮；`TryApplyArea` 和 `CounterSource.Ward` 都要求 `fightActive` | `Content/Ritual/SigilSystem.cs` | **不加一位，调律长鸣的 K4 会被拒，也不会在潮开始、结束时重置全队名额和适应**。这是本批对共用文件的唯一改动（见第 7 节） |

## 2. 三个秘仪

### 2.1 海雾帷（`Content/Ritual/Arcana/SeaVeil/`，`RiteKind.SeaVeil` 87）

| 项 | 内容 |
|---|---|
| 形与基座 | 领域形，M1 重岩基座（只读），每边 ≥ 2，粉笔 ≥ 6 |
| 阵核 | `CoreOk`：对荷兰人签名（领域形）匹配 ≥ 2。默认 水·风；世界里第二种魔素若随机成火就是水·火 |
| 祭品 | 水桶 ×2（`ItemID.WaterBucket`）、雾气药剂 ×1（T2-D 的 `MistDraught`）、飞翔之魂 ×5 |
| 天时 / 地利 | 下雨（`Main.raining`）/ 地表（`te.Position.Y < worldSurface`）；构建 40 秒；时辰、地点或阵核不对成残印 |
| 签名 | 登记在 491：水固定＋风或火（随机池 2，默认风），领域形，基础 120 秒（专家 96、大师 78） |
| 镇印 | 布好后留在原地。`WardSystem.RegisterKind` 的 `Triggers`：`Main.invasionType == InvasionID.PirateInvasion` 且 491 在核心 80 格内。醒来后 180 秒 |
| 通用效果 | 醒着时，阵 80 格内、离最近玩家 ≥ 15 格的海盗射手（`BelongsToInvasionPirate`）射出的敌弹，速度方向随机转 ±0.08 弧度（≈ ±4.6°），在 `GlobalProjectile.OnSpawn` 里做，只在服务器和单人。炮弹不在其内（炮不在这张表里） |
| 克制 | `WhileActive` 里一次 `SigilSystem.TryApplyArea(491, 核心, 100 格, {492}, …, Ward)`：窗口 120 秒从荷兰人在带里算起，窗口内每 10 刻给新出现的炮补减益，整次只占 1 个全队名额；`CounterKit.ProjectileTweak(492, buff, 240, 0f, ShiftShot)`：标记的炮每发炮弹，速度转 `atan(偏移 / 目标距离)`，偏移随机 3～6 格，左右随机 |
| 表现 | 地面淡蓝几何阵（环、六芒星、刻度、符文），等待时暗；醒来后转动，外圈反向转，两圈波纹从雾边向阵里收，六团大而淡的雾（发光贴图，亮度上限 `MaxGlowOnEnemy×0.22`）绕阵缓移，雾点上旋，阵上浮着镇印图标 `PirateWard.png`；被标记的炮周围转一个椭圆、一段弧、三滴往下落（只在 NPC 后面画线，不生成世界粒子）；构建时一个随进度成形的阵和三道浪弧 |
| 图录 | `arcana.pirate` |

### 2.2 守晶叠阵（`Content/Ritual/Arcana/CrystalGuard/`，`RiteKind.CrystalGuard` 88）

| 项 | 内容 |
|---|---|
| 形与基座 | **封锁形**（双环），锁链桩（`ChainStakeTile`，只读），每边 ≥ 2，粉笔 ≥ 8；研究要封锁阵图。设计写"双环"，和断途石圈、齿轮卡锁同一形 |
| 阵核 | `CoreOk`：对水晶签名（封锁形）匹配 ≥ 2。默认 律·土；第二种魔素可能是水 |
| 祭品 | 护卫药剂 ×1（T2-D 的 `GuardDraught`）、石块 ×100 |
| 天时 / 地利 | 不限 / 阵心 30 格内有 `TileID.ElderCrystalStand`（466，原版方块，**不依赖事件在进行**，`StandNear` 扫一个圆）；构建 50 秒。**没有水晶座成残印，和 M2、T4-a 的秘仪一致，不是拒绝开始**：`ResidualAllowed = false` 会把"阵核不对成残印"也一起封死，破坏"试错留下记录"的设计，所以没这么做 |
| 签名 | 登记在 548：律固定＋土或水（随机池 2，默认土），封锁形，基础 300 秒（专家 240、大师 195）。设计写"1 波"，这里取 5 分钟作窗口上限，真正的"一波"由 `NPC.waveNumber == 1` 判 |
| 镇印 | `Triggers`：`DD2Event.Ongoing` 且水晶 548 在核心 80 格内。醒来后最长 10 分钟 |
| 通用效果 | **晶壁**：触发时记下水晶 `lifeMax × 15%`（1000／3000／5000 的水晶是 150／450／750，专家 ×2、大师 ×3）。`CrystalGuardNpc.ModifyIncomingHit` 挂 `modifiers.ModifyHitInfo`：每一击在防御和克制之后，最多扣走壁里剩下的量，且每一击至少仍造成 1 点。每次变化服务器发 `ArcanaMsg.Event`（`RiteKind.CrystalGuard`，子类型 1：核心 x、y、剩余百分比）。残印也有晶壁 |
| 克制 | `WhileActive` 里一次 `TryApplyArea(548, 水晶, 60 格, {548}, …, Ward)`，减益 `CrystalGuardDebuff` 落在水晶上；`ModifyIncomingHit`：减益在身、`NPC.waveNumber == 1` 时 `FinalDamage ×0.5`（先于晶壁）。第一波结束，标记还在但不起作用 |
| 表现 | 地面灰金双环阵（两圈环、转 45° 的两个方框、刻度、符文），等待时暗；醒来后在水晶身边画三个反向旋转的六边形线框（线宽和亮度随晶壁剩余百分比，被打中时变白变粗），晶壁清零时爆一团碎晶光和声音；第一波里带标记的水晶外面再转八个石环；阵上浮着镇印图标 `DefenseWard.png`；构建时随进度叠起一列石环 |
| 图录 | `arcana.oldones` |

### 2.3 调律长鸣（`Content/Ritual/Arcana/TuneToll/`，`RiteKind.TuneToll` 89）

| 项 | 内容 |
|---|---|
| 形与基座 | 领域形，重岩基座每边 ≥ 2，粉笔 ≥ 6 |
| 阵核 | `CoreOk`：对裂隙签名（领域形）匹配 ≥ 2。默认 混·虚（只在不谐地方块上长）；第二种魔素也可能是律（混·律，乱·律晶有别的来路） |
| 祭品 | 走调碎片 ×10（`OffKeyShard`）、**净化粉 ×20（`ItemID.PurificationPowder`）**。T2-D 没新做"净心草"，M2 的净化仪式本来就用净化粉 ×20，这里照 main 上实际物品写（`t3-integrate-2.md` 第 9 节的建议） |
| 天时 / 地利 | 不限 / 阵心 20 格内有调律塔（`TuningTowers.TryNearest(te.Position, 20, out _)`）；构建 45 秒。没有塔成残印 |
| 签名 | 登记在**裂隙**（`ModContent.NPCType<DiscordRift>()`）：混固定＋虚或律（随机池 2，默认虚），领域形，基础 180 秒（专家 144、大师 117） |
| 镇印 | `Triggers`：`DiscordTideState.Active` 且一道裂隙在核心 80 格内。醒来后 180 秒 |
| 通用效果 | 醒来那一刻一次：核心 60 格内每个灵气格（以格中心算）的不谐 −20%（`AuraSystem.AddDissonance(cx, cy, −max(1, 20%))`，只清不谐，不还灵气）。残印也有 |
| 克制 | `TryApplyArea(裂隙, 核心, 120 格, {裂隙}, …, Ward)`，每 10 刻给新开的裂隙补减益；`TuneTollRiftNpc`（`GlobalNPC`，只挂在 `DiscordRift` 上）：`PreAI` 记下 `ai[0]`，`PostAI` 里减益在身、潮在进行、`ai[0]` 恰好少了 1，就按 0.4 的累计量把 1 刻"退回去"，于是 `ai[0]` 以 0.6 的速度下降，放怪间隔拉长到 1/0.6 ≈ 1.67 倍（150～239 刻 → 250～398 刻）。`ai[0]` 是 T2-C 文件里写明的放怪计时，**没有改 T2-C 的任何文件**；放怪那一刻 `ai[0]` 重置成 150 以上，不是"少 1"，不受影响 |
| 表现 | 地面紫色几何阵（环、八角星、音叉刻度、符文），等待时暗；醒来后转动，四圈"声环"每 1.5 秒从阵边扩到 60 格边并变淡，音符粒子上旋；每道被标记的裂隙周围三圈逐渐变小变淡的阻尼环；阵上浮着镇印图标 `TideWard.png`；构建时一个音叉在阵上方震，声环随进度变宽 |
| 图录 | `arcana.tide` |

### 2.4 数值预算

三个秘仪都**不对敌人造成伤害**，不进四个乘区，没有 `ArcanaBossCap` 要守。

| 秘仪 | 来源 | 份额 | 说明 |
|---|---|---|---|
| 海雾帷 | 海盗射手弹丸转向 ±4.6° | 不计入 | 只在 180 秒里、阵 80 格内、离最近玩家 ≥ 15 格 |
| 海雾帷 | 炮弹落点偏 3～6 格 | 不计入 | 120 秒，4 门炮；每门炮每 240 刻一发，一次最多约 30 发。按平飞估算，抛物线没算（shortcut 1） |
| 守晶叠阵 | 晶壁 | 水晶最大生命的 15% | 一次性的壁，吃完为止，最长 10 分钟；每一击仍至少 1 点 |
| 守晶叠阵 | 第一波受伤 ×0.5 | 不计入 | 最长 300 秒（专家 240、大师 195），第一波结束即失效；与晶壁叠加：先减半，再被壁吸收 |
| 调律长鸣 | 60 格内不谐 −20% | 不计入 | 一次；只清不谐 |
| 调律长鸣 | 裂隙放怪间隔 ×1.67 | 不计入 | 180 秒（专家 144、大师 117），120 格内 |

联机一行：见第 3 节。

## 3. 谁算数、谁同步

| 项 | 谁算数 | 谁同步 |
|---|---|---|
| 镇印列表、触发、醒来 | 服务器 / 单人（`WardSystem.PostUpdateWorld`，本批只提供 `Triggers` 判定） | `WardSystem` 自己的 `WorldData`、`NetSend/NetReceive`（M2 现成） |
| K4 范围克制（`TryApplyArea`）的减益 | 服务器 / 单人（`WhileActive` 里 `Main.netMode != 1` 才问；`PostUpdateNPCs` 每 10 刻补） | NPC 减益走原版 53/54 号包；台词一次性广播（`SigilCounter`，M2 现成） |
| 炮弹偏转（K3）、射手弹丸转向 | 服务器 / 单人，在 `OnSpawn` 里改速度，发包前 | 弹幕生成包自带新速度 |
| 水晶受伤 ×0.5、晶壁吸收 | 服务器 / 单人（`ModifyIncomingHit` 里 `MultiplayerClient` 直接返回；伤害本来也只在服务器算） | `StrikeNPC` 的结果由原版发给客户端；晶壁剩余百分比走 `ArcanaMsg.Event`（212）的 `CrystalGuard` 子类型 1 |
| 裂隙放怪计时 | 服务器 / 单人（T2-C 的 `ai[0]` 只在那里递减；`TuneTollRiftNpc` 在 `MultiplayerClient` 直接返回） | 放出的怪走原版 NPC 同步 |
| 不谐 −20% | 服务器 / 单人（`AuraSystem.AddDissonance`） | 灵气系统自己的脏格同步 |
| 特效 | 各客户端按同步来的镇印、减益、事件自己画；不写 `ai[]`，不生成跟着怪走的世界粒子 | — |
| 网络号 | 没有占新号。只用共用的 `ArcanaMsg.Event`（212），`RiteKind.CrystalGuard`（88）子类型 1 一个 | — |

## 4. 选配方矩阵

完整表在 `docs/dev/m3/t5-b-matrix.md`（`tools/rite_matrix` 生成，用 mod 自己的 `RiteDiagram.PickAmong`，配方是桩，条件照真配方写）。本批改动：`CrystalGuard` 加进封锁形一行（锁链桩，律·土，不限时辰，地利"阵旁有水晶座"，祭品护卫药剂＋石块）；`TuneToll` 的祭品从 T0 的桩名换成真名（走调碎片、净化粉）；必测情形加 24–35；格子表的地利名加 `stand`。

| # | 情形 | 结果 |
|---|---|---|
| 24 | 水·风 T3＋重岩基座＋雨天地表＋只带海雾帷祭品 | 海雾帷 ✓ |
| 25 | 同阵核＋晴天地表（时辰不对） | 海雾帷 ✓（成残印） |
| 26 | 水·风＋雨天＋重山印和海雾帷的祭品都带 | 海雾帷 ✓（重山印没有 `CoreOk`，被阵核步筛掉） |
| 27 | 水·风＋背包空 | 海雾帷 ✓（通用领域让路） |
| 28 | 律·土 T3＋锁链桩＋阵旁有水晶座＋只带守晶叠阵祭品 | 守晶叠阵 ✓ |
| 29 | 同阵核＋白天地表、没有水晶座（地利不对） | 守晶叠阵 ✓（旧顺序会选断途石圈；成残印） |
| 30 | 同阵核＋白天地表＋只带断途石圈祭品 | 断途石圈 ✓（同一种锁链桩分得开） |
| 31 | 同阵核＋夜晚＋有电线、没有水晶座＋齿轮卡锁和守晶叠阵两套祭品都带 | 齿轮卡锁 ✓（靠地利分开） |
| 32 | 乱·虚 T3＋重岩基座＋塔旁＋只带调律长鸣祭品 | 调律长鸣 ✓ |
| 33 | 同阵核＋20 格内没有塔 | 调律长鸣 ✓（成残印） |
| 34 | 乱·虚＋背包空 | 调律长鸣 ✓（通用领域让路） |
| 35 | 乱·虚＋夜晚地下丛林＋枯荣轮转和调律长鸣的祭品都带 | 调律长鸣 ✓（枯荣轮转只认生·虚） |

结论：必测 35 条全部 ✓（含"反注册顺序"一列）；领域形、镜像形、封锁形、爆发形共 19 行配方（不含通用领域），**每个配方在每个阵核下都选中自己**，0 格不符。已知的 T4-a 限制（两套祭品都带时由阵核判，情形 23）不变。

## 5. 手测路径（调试器，单人档，`DebugTools` 开；调试器模式按右键 +1 循环，名字以"海雾帷："、"守晶叠阵："、"调律长鸣："开头）

**海雾帷**（10 分钟内）

1. 选"海雾帷：全套"，左键：设肉后、下雨，给阵核（水·风 T3，或本世界签名对应的晶）、重岩基座 6、阵心、粉笔 10、水桶 2、雾气药剂 1、飞翔之魂 5；单人时直接解锁领域阵图和秘仪。
2. 去地表，放阵心，左右各 2 座重岩基座、6 枚粉笔，晶体放进阵心，右键开始，40 秒。图录"海盗入侵 · 海雾帷"可见。（对照：别的阵核、晴天或地下布，成残印。）
3. 选"海雾帷：召荷兰人"：开海盗入侵并在头顶上方召出荷兰人。聊天栏出"海雾帷升起，雾从水面漫了过来。"，头顶浮出克制台词，阵上雾团漂起，四门炮周围转椭圆、落水滴。
4. 看炮弹：同一位置站定，标记前炮弹直奔你，标记后每发都偏向一侧（离你几格落下）；120 秒后恢复。在窗口里对残印阵重做一次，只有射手弹丸的 ±4.6° 散布，炮弹不偏。
5. 联机检查点：第二个客户端中途进服，能看到阵、雾和炮上的标记。

**守晶叠阵**

1. 选"守晶叠阵：全套"：给阵核（律·土 T3）、锁链桩 6、阵心、粉笔 12、护卫药剂 1、石块 100、水晶座、水晶；单人时解锁封锁阵图和秘仪。
2. 平地上放水晶座；30 格内放阵心，左右各 2 座锁链桩、8 枚粉笔，晶体放进阵心，右键开始，50 秒。（对照：搬走水晶座再布，成残印。验收项"搬开后布阵被拒"在这里是"成残印"，见 2.2。）
3. 选"守晶叠阵：开军团"（等同手持水晶对座右键）：聊天栏出"守晶叠阵合拢…"；水晶身边出现三个旋转六边形，外面转八个石环。
4. 选"守晶叠阵：状态"：晶壁 100%，水晶带克制。打第一波，每被打一下晶壁的百分比往下掉、六边形变细；晶壁用完爆一团碎晶光；第一波结束石环消失。对照：残印没有石环，水晶受伤是全额（只有晶壁）。
5. 联机检查点：第二个客户端中途进服，能看到六边形（百分比从 100 开始，下一击才对准，见 shortcut 5）。

**调律长鸣**

1. 先"调律：全套"（T2-A）立一座调律塔；再选"调律长鸣：全套"：给阵核（混·虚 T3）、重岩基座 6、阵心、粉笔 10、走调碎片 10、净化粉 20；单人时解锁。
2. 站在塔 20 格内布阵，6 枚粉笔、每边 2 座基座，45 秒。（对照：塔在 20 格外，成残印。）
3. 选"不谐潮：开始"（T2-C）：第一道裂隙开在 80 格内时镇印醒来，聊天栏出"调律长鸣响起，这片地安静了几分。"，灵气 HUD 上 60 格内不谐少 20%，裂隙头顶浮出克制台词，每道裂隙周围转三圈阻尼环。
4. 选"调律长鸣：状态"：能看到裂隙数和带克制的裂隙数。数 60 秒内一道裂隙放出的怪：平时约 18 只（194.5 刻一只），克制中约 11 只。180 秒后恢复。
5. 联机检查点：第二个客户端中途进服，能看到阵和裂隙上的环。

## 6. 新页清单

| id | 分类 | 挂的物品 / NPC / 方块 | 解锁条件 | 由哪页 `See` 引出 |
|---|---|---|---|---|
| `arcana.pirate` | arcana | 海盗地图、雾气药剂；飞翔荷兰人 491、炮 492 | 研究 `C.M3r.SeaVeil` | `arcana.overview`、`arcana.ward`（本批在 `CodexData.M3ArcanaSeaVeil` 里用 `CodexRegistry.Get(…)?.See(…)` 加上）；本页再 `See("arcana.ward","arcana.signature","alchemy.crystal_aspects","rite.pedestal")` |
| `arcana.oldones` | arcana | 埃特尼亚水晶、水晶座（物品和方块）、护卫药剂；水晶 548 | 研究 `C.M3r.CrystalGuard` | `arcana.overview`、`arcana.ward`（同上，在 `CodexData.M3ArcanaCrystalGuard`）；本页再 `See("arcana.ward","arcana.signature","alchemy.crystal_aspects","rite.pedestal")` |
| `arcana.tide` | arcana | 走调碎片；裂隙 `DiscordRift` | 研究 `C.M3r.TuneToll` | `arcana.overview`、`arcana.ward`、T2-C 的 `world.discord_tide`（同上，在 `CodexData.M3ArcanaTuneToll`）；本页再 `See("arcana.ward","world.discord_tide","arcana.signature","rite.purify","rite.pedestal")` |

页结构：`Lore`、`What`、`How`、`Obtain`、`Brief`（≤ 24 字，实测 17、16、23）、`Hint`；小标题没有写死在代码里。文案照 `docs/design/copy-style.md`；中英键集合用 python `hjson` 逐键比过：`M3ArcanaSeaVeil` 4/4、`Codex.M3ArcanaSeaVeil` 7/7、`M3ArcanaCrystalGuard` 4/4、`Codex.M3ArcanaCrystalGuard` 7/7、`M3ArcanaTuneToll` 4/4、`Codex.M3ArcanaTuneToll` 7/7，全部一致。

## 7. 需集成

| 项 | 内容 |
|---|---|
| **共用文件已改一处（请确认）** | `Content/Ritual/SigilSystem.cs` `EventMask()` 加 3 行：`if (Common.World.DiscordTideState.Active) m |= 64;`。没有它，调律长鸣的 `TryApplyArea` 被 `fightActive` 拒绝，潮开始和结束也不会重置全队名额与适应。位 64 空闲（入侵类型在 `<< 8`）。如果你们不想让分支动共用文件，把这三行挪走即可，其他代码不依赖它的位置 |
| 主 hjson 中文 | `Localization/zh-Hans/Mods.ArcaneResonance.hjson`：`Ritual.Recipes.SeaVeil.Name` 海雾帷；`.Success` 雾落成帷，镇印留在水边，等荷兰人来。`Ritual.Recipes.CrystalGuard.Name` 守晶叠阵；`.Success` 双环合拢，镇印守在水晶座旁。`Ritual.Recipes.TuneToll.Name` 调律长鸣；`.Success` 音落在塔边，镇印等着潮来。`Research.Names.C_M3r_SeaVeil` 秘仪：海雾帷；`Research.Names.C_M3r_CrystalGuard` 秘仪：守晶叠阵；`Research.Names.C_M3r_TuneToll` 秘仪：调律长鸣。英文默认值已在三个 `OnModLoad` 里注册，进游戏后 tML 会把键写进主 hjson，请集成者补中文（其余文本都在本批 12 份 hjson 里，不用动主文件） |
| 图录关键词 | `CodexIndex.AliasesZh`：`海雾帷`、`飞翔荷兰人`、`海盗入侵` → `arcana.pirate`；`守晶叠阵`、`旧日军团`、`埃特尼亚水晶` → `arcana.oldones`；`调律长鸣`、`不谐潮`（已指向 `world.discord_tide` 就保留，两页互相 `See`）、`走调碎片` → `arcana.tide`（共用文件，没动） |
| 研究暗示（笔记正文，共用主 hjson） | `Notes.Ley.Body` 加"海上起雾，炮口便找不着靶子。"；`Notes.Circles.Body` 加"石头堆得再高，不如给那块晶叠一层。"；`Notes.Purity.Body` 加"一个准音落下，满地杂音便慢。"（中英）。本批笔记解锁挂在：海雾帷→"灵脉"（`A1ResearchIds.NoteLey`）、守晶叠阵→"阵学二层"（`NoteCircles`）、调律长鸣→"净化"（`NotePurity`） |
| 学者传闻（`ScholarNPC.Order`，私有静态表，没有登记口） | 加三项：`(NPCID.PirateShip, () => NPC.downedPirates)`、`(NPCID.DD2EterniaCrystal, () => DD2Event.DownedInvasionT1)`、`(ModContent.NPCType<DiscordRift>(), () => DiscordTideSystem.EverStarted)`。`NextUnknown` 读 `Signatures.Get(type).Aspects[0]`，这三个都有签名，传闻沿用"某某的签名里有 X"一句，`Scholar.AspectHint.水/律/混` 已有 |
| 女巫传闻（可选） | `WitchNpc.Rumor` 现在只有脑子和哥布林两句；可加"雾气药剂＝荷兰人"、"护卫药剂＝水晶"各一句（`MistDraught`、`GuardDraught` 是 T2-D 的药剂） |
| 坩埚中心配方表 | 雾气药剂、护卫药剂的坩埚配方没有登记口（T2-D 已记，本批不动） |
| 重新打包 | 本批的编译把分支版 `ArcaneResonance.tmod` 写进了公共 Mods 目录（22:01:20）。集成者合并后在 main 重新打包，再 `check_mods_folder.ps1` |
| 矩阵合并冲突预告 | T5-a 同样会改 `tools/rite_matrix/Program.cs`（情形编号、封锁形/镜像形列表）。本批情形编号 24–35，T5-a 请用 36 起；冲突照 T4 的做法手工合并 |
| 美术 | 本批 6 张已用上，可从缺图清单划掉：`PirateWard`、`SeaFogDebuff`、`DefenseWard`、`CrystalGuardDebuff`、`TideWard`、`HarmonyDebuff`（文件名不变，各在自己的目录；镇印图标在特效里浮在阵上，不是物品）。没有占位图，代码里没有新贴图 |

## 8. shortcut 清单（每条写了什么时候该升级）

| # | 限制 | 何时升级 |
|---|---|---|
| 1 | 炮弹偏转按"目标距离上的弧长"转角，没算 16 刻后的重力弧和 −5 的上抛，所以只有平射时落点才是 3～6 格；目标取离炮最近的玩家（炮也是这样挑的） | 手测发现偏得不够或太多时，改成按飞行时间算落点 |
| 2 | 海雾的通用效果只转射手的弹丸方向，不改炮弹；"远处"定为离最近玩家 ≥ 15 格 | 要连炮弹一起时，把通用效果的偏转并进 `ShiftShot` 的无克制分支 |
| 3 | 荷兰人出现的时机是原版的概率（入侵过半、每次刷怪 1/20），本批不改；镇印在荷兰人出现前一直等 | 玩家嫌等太久时，给调试器之外的路径加"拉到近处" |
| 4 | 守晶叠阵的窗口 300 秒是上限，实际靠"第一波"判。同时有两个守晶叠阵镇印醒来：两道壁依次吸收（`Absorb` 取第一个还有壁的镇印），克制只有第一个生效（`TryApplyArea` 对同一减益"不叠"） | 要两道克制叠加时再改，设计里就是不叠 |
| 5 | 晶壁剩余百分比只在服务器知道，客户端靠 `ArcanaMsg.Event` 更新；中途进服的客户端看到满壁，直到下一击 | 要精确时，在 `WardSystem` 同步里带一个字节，或进服时补发一次 |
| 6 | 晶壁吸收放在 `ModifyHitInfo`，最后一击若让水晶"死亡"，吸收后水晶才不死；`checkDead` 的"输了"流程不变 | — |
| 7 | 守晶叠阵没有水晶座成残印，不是拒绝开始（见 2.2）；预览只会说"地利不对，成残印"，没有"缺水晶座"的专门提示（要改共用预览界面） | 同 T4-a 第 8 节 |
| 8 | 调律长鸣放缓靠"把 `ai[0]` 的递减按 0.4 累计退回"，依赖 T2-C 的 `DiscordRift.AI` 里 `ai[0]` 每刻 −1 这一写法；T2-C 改了计时方式就要同步改 | T2-C 的 `DiscordRift` 暴露一个"放怪间隔倍数"属性时改读它 |
| 9 | 调律长鸣的 60 格按"灵气格中心到核心的距离"算（格 32 格宽），格是整格清，不按距离衰减 | 觉得边缘不自然时加衰减 |
| 10 | 随机池是我定的：海雾帷 水＋{风,火}，守晶叠阵 律＋{土,水}，调律长鸣 混＋{虚,律}；设计只给了默认 水·风、律·土、混·虚。调律长鸣池里放律，是因为乱·律晶在珍珠石上也能长（T4-b），避免世界里随机成"虚"而玩家没法凑核 | 设计要改池时只改一行 |
| 11 | "拓印门槛：扫描过该物品或敌人"没有做成硬门槛，只做成线索：扫描荷兰人、海盗地图、水晶、水晶物品、裂隙、走调碎片读出固定魔素（`AddBossClue`/`AddItemClue`）；研究解锁走笔记 | 要硬门槛时在 `Research` 里加一个由 `ArcanePlayer.Scanned` 授予的研究 id |
| 12 | 学者传闻、研究暗示、女巫传闻没有登记口，写进"需集成" | 以后给 `ScholarNPC` 一个登记表 |
| 13 | 联机、单人的克制生效都没有实测 | 手测 |

## 9. 没核的 / 没做的

- **全部没有进游戏**：布阵、仪式、触发、克制（炮弹偏转、晶壁、第一波减半、裂隙放缓）、特效、悬停、联机路径都只做了编译、反编译对照、矩阵。
- 荷兰人出现后 4 门炮几乎同一刻出现，`TryApplyArea` 的首次施加和每 10 刻重扫是否正好盖住，没实测。
- `BuffID.Sets.IsATagBuff` 把减益标成"标签 buff"后，炮和裂隙确实收下它，没实测；标签 buff 在原版里是鞭子的标记，没读到其他副作用（如清除时机）。
- `ModifyHitInfo` 里把 `Damage` 改小后，`StrikeNPC` 和 `SendStrikeNPC` 用的是改后的 `HitInfo`，读了代码没实测；`SourceDamage` 没改，原版的"受伤后效果"（如吸血）按原伤害算，水晶没有这类效果。
- 240 Hz：本批没有新方块，没有新界面；特效读真实时间，状态在游戏刻里变。未实测。
- 没有写自动测试：本仓库没有测试工程；选配方用 `tools/rite_matrix`（已更新）。新逻辑里的触发、窗口、放缓、晶壁都依赖原版运行时，拆不出可独立跑的函数。未测。

## 10. 文件清单

- 新：`Content/Ritual/Arcana/SeaVeil/`（`SeaVeilRite.cs`、`SeaVeilFx.cs`、`SeaVeilDebug.cs`、`PirateWard.png`、`SeaFogDebuff.png`）、`Content/Ritual/Arcana/CrystalGuard/`（`CrystalGuardRite.cs`、`CrystalGuardFx.cs`、`CrystalGuardDebug.cs`、`DefenseWard.png`、`CrystalGuardDebuff.png`）、`Content/Ritual/Arcana/TuneToll/`（`TuneTollRite.cs`、`TuneTollFx.cs`、`TuneTollDebug.cs`、`TideWard.png`、`HarmonyDebuff.png`）；`Localization/{zh-Hans,en-US}_Mods.ArcaneResonance.{M3Arcana,Codex.M3Arcana}{SeaVeil,CrystalGuard,TuneToll}.hjson`（12 份）；`docs/dev/m3/t5-b-matrix.md`；本报告。
- 改：三个图录桩 `Content/Codex/CodexData.M3Arcana.{SeaVeil,CrystalGuard,TuneToll}.cs`（本来就是给本批的）、`tools/rite_matrix/Program.cs`（矩阵登记，T0 约定）、**`Content/Ritual/SigilSystem.cs`（3 行，见第 7 节第一项）**。
- 编码：新文件 UTF-8 无 BOM、CRLF，裸 LF 为 0；改的文件保持原来的无 BOM、CRLF。
