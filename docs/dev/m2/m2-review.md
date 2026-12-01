# M2 全量评审（只读）

> 结论：必改 1 条（联机下克制的“拦弹幕”会在客户端冒出来），建议 11 条。其余查到的部分没有发现会让功能不工作、存档坏或崩溃的问题。
> 评审对象：main HEAD `8d38864`（M2 起点 `f875dce` 之后全部内容）。`8d38864` 比任务里的 `d839066` 多两个提交（`f096e9e`、`8d38864`），只改 21 张 png、`tools/art/*` 和美术报告，没有 `.cs` / `.hjson` 改动，所以代码结论同样适用于 `d839066`。
> 编译：`dotnet build --no-incremental` 0 个警告 0 个错误。注意：这条命令会顺带打包，`Mods\ArcaneResonance.tmod` 被重写成 main HEAD 的版本（00:28，968845 字节）。当时没有 tModLoader / Terraria 进程，没有 TML003。
> 只写了本文件。没改代码，没提交，没 push，没进游戏。评审用的临时脚本放在 `obj\rv_check*.py`（被 git 忽略）。

## 1. 范围和方法

读了的：`SigilSystem`、`WardSystem`、`CounterKitRuntime`、`RiteDiagram`（`PickRecipe` / `Evaluate`）、`RiteRecipes`、`ArcaneNet` 和全部消息 id、`CrucibleNet`、`GlyphWorldNet`、`DiscordLand`、`ArcaneZones`、`SpellCaster`、`SignatureClueStore`、`TrueNameSystem`、`ArcaneSave` 和所有 `SaveVersion` 变更、`EowChainSync`、`ArcanaBossCap`、`BrokenPathRite`、`CrimsonTideRite`、`HearthfireProj`、`BrainPhantomGlobalNPC`、`WildHerbGlobalTile`、各秘仪的配方登记块。

用脚本全量查的：文件编码、hjson 键、贴图存在和尺寸、消息 id 冲突、`ai[]` 写入、物品生成点。

靠反编译 1.4.4.9（`ilspycmd`）确认的原版行为：`Projectile.NewProjectile` 的 `OnSpawn` 和发包顺序、`MessageBuffer` 收 27 号包、`NetMessage` 23 号包、`WorldGen.UpdateWorld` 只在 `netMode != 1` 调用、`NPCID.Sets.ShouldBeCountedAsBoss`、巨鹿三种弹幕的生成来源（`GetSpawnSource_ForProjectile()`，owner = `Main.myPlayer`）。

没有覆盖：任何游戏内行为、真实联机；各组大文件（`GlyphAssemblyUI`、`TrueNameBook`、`CircleProj`、`ResearchDesk`、`Crucible`、`ManaPool` 等）只做了机械检查，没有逐行读；粒子“跟随施法者”只抽查，没有逐个特效核对。

## 2. 必改

| # | 文件:行 | 现象 | 修法 |
|---|---|---|---|
| 2.1 | `Content/Ritual/Counters/CounterKitRuntime.cs:177`（弹幕），`:198`（召唤） | 注释说“在 `OnSpawn` 里把弹幕 `active = false`，原版根本不会发出去，客户端看不到”。反编译不是这样：`Projectile.NewProjectile` 先调 `ProjectileLoader.OnSpawn`，然后只要 `Owner == Main.myPlayer`（服务器上 NPC 弹幕的 owner 就是 `Main.myPlayer` = 255）就无条件 `NetMessage.SendData(27)`，打包里没有 `active` 检查；客户端收 27 号包时对空槽 `SetDefaults(type)`，`SetDefaults` 会把 `active` 设回 true。结果：服务器上被拦掉的弹幕在所有客户端照样出现，客户端自己算碰撞，玩家照样挨打。受影响的规则：炉心篝火拦暗影之手（`HearthRite.cs:98`，`InsanityShadowHostile`，巨鹿用 `GetSpawnSource_ForProjectile()` + `Main.myPlayer` 生成）、`HearthRite.cs:99` 的圈外削弱、`:100` 的冰刺削弱（削弱走 `damage`，会随包同步，这条不受影响，只有 `Keep = 0` 的拦截受影响）。单机不受影响，所以单机手测看不出来。召唤拦截（`SleepCloudRite.cs:69-70`，蜂王的蜜蜂）同类风险较小：`NPC.NewNPC` 自己不发包，调用方随后发 23 号包时，`NetMessage` 会把 `!active` 的 NPC 写成 `life = 0`，客户端应当把它清掉，但没验证过，联机时请一并测。 | 弹幕：`OnSpawn` 里不要 `active = false`。改成 `projectile.damage = 0` 并在 `GlobalProjectile` 里记一个标记，下一次 `PreAI`（只在服务器 / 单机）里 `projectile.Kill()`，服务器上再 `NetMessage.SendData(MessageID.KillProjectile, -1, -1, null, projectile.identity, projectile.owner)`，让已经收到 27 号包的客户端也删掉（`OnSpawn` 在发包之前，拦不住发包，只能事后删）。召唤：在 `npc.active = false` 之后，服务器上补 `npc.netSkip = -1; NetMessage.SendData(MessageID.SyncNPC, number: npc.whoAmI)`。并把 `:163` 的注释改成实际行为。验证办法：一台服务器 + 一个客户端，打炉心篝火圈外的巨鹿，看客户端是否还能看到暗影之手。 |

## 3. 建议（以后做）

| # | 文件:行 | 现象 | 修法 |
|---|---|---|---|
| 3.1 | `RiteDiagram.cs:203`、`RitualNet.cs:84` / `:259` | `PickRecipe` 第 4 步“背包里有全套祭品”：客户端在扣祭品前算，服务器在收到 `StartRequest` 后算，且服务器看到的背包可能已经变（或还没同步）。两个配方在前 3 步都过不了筛时（例如核同时被脉锁链和安魂钟认，且天时地点都不对），客户端和服务器可能选不同的配方，客户端付的是 A 的祭品，服务器开的是 B。只有“核同时对上两个配方”的少数情况会碰到。 | `StartRequest` 里带上客户端选的 `RiteKind`，服务器 `Evaluate` 后只在两者相同时才开始，否则退款。 |
| 3.2 | `HearthfireProj.cs:177`、`TrueSightProj.cs:161`、`BurstProj.cs:182`、`MountainSeal.cs:222`、`MirrorVeilProj.cs:148` | 单个基础效果对 Boss 的 6% 血量上限用的是 `target.boss`。世界吞噬者每一节 `boss = false`，所以这几个域对它没有上限，设计 4.7 的“基础效果最多 6%”在这场战斗里不成立。`m2-5b-counterkit.md` 第 4 节写明这几处故意没改。`VeinChainSigil` / `RequiemSigil` 用的是 `ArcanaBossCap`，是对的。 | 这几处改用 `ArcanaBossCap`（它已经按“整条世吞共用一份预算”算），或者至少把判断换成 `BossFight.Counts`。 |
| 3.3 | `SigilSystem.cs:99` | 战斗 key 是 `boss | 事件位 << 1`。Boss 战打到一半血月开始（或结束），key 变，`usedThisFight` 和 `teamCounters` 被清零，同一个玩家可以再放一枚秘印、队伍克制数重新算。 | Boss 战状态和事件状态分开记：只有 Boss 位变化时才清 `usedThisFight`。 |
| 3.4 | `BrainPhantomGlobalNPC.cs:52-60` | 借 `npc.life` 画一次，靠 `PostDraw` 还回去。tML 里只要后面有别的 `PreDraw` 返回 false，`PostDraw` 就不会被调，这个客户端上的克脑血量会一直显示为满血，直到下一次同步。目前只有本 mod 的 GlobalNPC，没有别的 mod 时不会发生，但和 Calamity 之类同装时会。 | `PostUpdateNPCs` 或 `PostAI` 里也检查 `borrowedLife >= 0` 并还原。 |
| 3.5 | `Signatures.cs:140-145` | 随机签名开着时，每次 `Signatures.Get` 都会 `cached.Aspects.SequenceEqual(rolled)`（`IEnumerable<int>` 枚举，每次分配）。`Codex.PostUpdateNPCs` 每 15 帧对范围内每只怪调一次，`SigilItemBase.cs:106` 的使用提示也调。量不大，但可以不分配。 | 比 `ReferenceEquals(cached.Aspects, rolled)`，`SignatureWorld.Rolled` 的数组只在重掷时换。 |
| 3.6 | `RiteDiagram.cs:143-160`、`TrueNameSystem.cs:104-117`、`Codex.cs:79` | 每次调用都新建 `Dictionary` + 每种部件一个 `List`（`Enum.GetValues` 也分配）；`TrueNameSystem` 每秒、`Codex` 每 15 帧新建 `List` / `HashSet`。`ScanParts` 目前只在点法阵、每 30 帧的缓存和 `RequiemRite.Site` 里用，没有每帧调用。 | 复用静态集合；`ScanParts` 以后若进入每帧路径再改。 |
| 3.7 | `BiomeHerbs.cs:174-201` | 野生草药（`WildHerbGlobalTile.RandomUpdate`）会放新方块，但不看 `AllowWorldChanges`，也不看 `Dissonance.Protected`。 | 开头加 `if (!ArcaneServerConfig.Instance.AllowWorldChanges) return;`。 |
| 3.8 | `CounterKitRuntime.cs:47-70` | 慢速规则的“停一下 AI”（`holdLeft`）在每一端各自计时，客户端也 `PreAI` 返回 false。位置由服务器同步，所以看不出错，但客户端的计时和服务器不同步，停顿时间点不会完全一致。 | 不用改；联机手测时留意 Boss 抖动。 |
| 3.9 | `SigilSystem.cs:154`（`ServerCast`） | 服务器只信任客户端发来的 `SigilData`，没有核对该玩家身上有没有这枚秘印。联机时恶意客户端可以发一份“完美”秘印。和 M1 “扣祭品信任客户端”是同一个信任模型。 | 有服务器端角色（SSC）需求时再做。 |
| 3.10 | `CrucibleNet.cs:105`、`:115`、`ClientPayMana` | 黄铜坩埚的魔力由客户端先扣，服务器拒绝时不退。文件头已有 `shortcut` 注释，R3 写明要改。 | 照原计划。 |
| 3.11 | `AuraNodeSystem.cs:309` | Boss 死亡生成灵脉节点用 `npc.boss`，世界吞噬者每一节都不是，所以击杀它不会出节点。`m2-5b-counterkit.md` 说这条故意没改（要先定“整条只算一次”）。 | 先定规则再改。 |

## 4. 已核对且通过

按你的 10 项来：

1. **联机**
   - 消息 id：所有 `byte` 枚举（核心 0-6、研究 32-42、炼金 80-89、字形 56、仪式 128-136、不谐 137-138）没有重复，`ArcaneNet.Register` 重复登记会直接抛异常，所以如果有重复启动就会炸；落在各组范围里。
   - 服务器处理：`CrucibleNet`、`GlyphWorldNet`、`SignatureClueStore`、`TrueNameSystem`、`DebugNet` 的服务器入口都做了越界 / 距离 / 频率 / 配置检查，客户端消息在服务器上有 `NetReceiver` 方向检查。
   - `SigilSystem.PostUpdateWorld` 我担心过它在客户端也跑：反编译确认 `WorldGen.UpdateWorld` 只在 `Main.netMode != 1` 调，所以服务器权威的假设成立。
   - `ai[]`：全部代码里对原版 NPC 的 `ai[]` 写入为 0（只有 `DiscordWisp` 写自己的 `NPC.ai[0]`）。`BrokenPathGlobalNPC` / `CrimsonTideGlobalNPC` 只读 `ai[]` 并改位置 / 速度。
   - 客户端不生成物品：`QuickSpawnItem` / `Item.NewItem` 的调用点里，服务器 / 单机路径都有 `netMode` 保护；客户端生成只有三类：坩埚还空桶（`CrucibleNet.cs:93`）、玻璃瓶 / 退款走的 `ClientRefunds` 记账、书芯 / 镶嵌取出（`GlyphBook.cs:207`、`InlayGlobalItem.cs:94`），都是 M1 起的“客户端自己的物品”模型。
2. **存档**：升版本的模块 `AuraSystem`（2）、`GlyphBook`（2）、`ResearchPlayer`（2）、`RainRiteSystem`（2）、`RiteCore`（2）都有 `migrate`，旧数据能读（`GlyphBook` v1 的 `slots` 换成预设链、其余缺键按 0 / 空读）。新模块 `c.signatures`、`c.wards`、`c.discord`、`c.nodes`、`c.purify`、`a.truename`、`b.garden`、`b.lingering` 都是 v1 带 `ver`；读时都有 `Clamp`。`RiteKind` 只增不改，未知值走 `Sanitize`。`GlyphId.None` 从 15 变成 31：M1 存的是预设下标不是字形值，不影响旧书。
3. **9 个秘仪**
   - `PickRecipe`：按 `m2-6-integrate.md` 第 3 节的表逐条对照各 `*Rite.cs` 里的 `Part` / `CoreOk` / `Time` / `Site`，结果一致；`RiteRecipes.Add` 要求 `Time` / `Site` 非空，`Evaluate` 里直接调用是安全的。
   - `CounterKit` 执行端：`CounterKitNPC`（慢、增伤、显形）、`CounterKitPlayer`（免疫）、弹幕 / 召唤拦截都有执行代码，规则按“NPC 类型 + 对应 Debuff”生效，不写 `ai[]`。弹幕拦截在联机下有问题，见 2.1。
   - “算作 Boss”：`BossFight.Counts` 在 8 处被用到（`SigilSystem` ×3、`SigilItemBase`、`Codex`、`TrueNameSystem`、`RiteDiagram.BossOrEventNear`、`WardSystem` 默认触发、`GlyphAssemblySystem`），和 `m2-5b-counterkit.md` 第 4 节的表一致。只有 `ShouldBeCountedAsBoss` 里有 13（世吞头），身体和尾巴靠 `EowChainSync` 同步 Debuff。
   - 事件里的镇印次数：`TryApplyCounter` 对镇印只在 `fightActive` 时生效，计入队伍上限（`min(3, 1 + max(1, 人数) / 2)`）；`EventMask` 把每种事件当一场战斗。“每个玩家每场只放一枚”由 `ServerCast` 管，镇印不受限，行为和 `m2-5b-counterkit.md` 一致。边界问题见 3.3。
4. **数值上限**：`ArcaneZones.StageCap()` 是 1.25 / 1.30 / 1.35 / 1.40 / 1.45 / 1.50，和 `chosen-design.md` 7.2 表一致；`Final(true)`、`SpellCaster.DamageZone`、`InlayGlobalItem` 三处都用它封顶；非魔法伤害封 1.20。`SpellCaster.Cast` 的弹幕数取 `min(书本上限, 服务器设置)`，每人同时在场数也取较小值，并且“伤害按设计数量分摊”，上限降低不会让剩下的弹幕变强。
5. **改世界**：`DiscordLand` 白名单（石、土、沙、雪）、房屋墙 / 家具 / 床 / 晶塔 / 城镇 NPC 家 / 净化阵保护、每批 8 格、每 20 帧一批、`DiscordLand = 关` / `AllowWorldChanges` 关 / 不谐关都不再转化（还原仍会跑）、一批只发一次 `SendTileSquare`，都在。`GlyphWorldNet` 有距离、`AllowWorldChanges`、6 帧限频。
6. **性能**：没有每帧遍历全图的代码（`DiscordLand.RebuildHot` 每秒一次，只扫光环格数组）；每帧分配集中在 3.6，量级都很小。粒子数走 `FxQuality.Particles` / `FxParticles.Burst` 的档位缩放，池大小按档位封顶；直接用 `Dust.NewDust` 的 M2 文件为 0。
7. **特效**：M2 的域 / 法阵投射物都走 `DrawBehind` 的 `behindNPCs`；`FxSafety` 的亮度上限（敌人处 0.60）按 `Intensity` 用。粒子跟随施法者只抽查，未逐个核对。
8. **hjson**：en 与 zh 无重复键；zh 少的只是 en 里那 17 个空 `Tooltip`（zh 里被注释掉）；代码里 15 处字面键都存在；所有配方 `Ritual.Recipes.{Key}.Name / Success`（M2 的 10 个 + 天气 7 个 + 净化 + 重山印 + 祈雨）en / zh 都有，镜光帷幕走 `Rite.Result.Success`，这是 M1 的做法。
9. **编码**：自 `f875dce` 起新增 / 修改的 `.cs`、`.hjson`、`.md`、`.py`、`.json` 共 363 个文件里没有裸 LF、没有裸 CR；新增文件没有 BOM。
10. **资源**：所有继承 `ModItem` / `ModProjectile` / `ModTile` / `ModBuff` / `ModNPC` 的类都有同路径 png；代码里 `ModContent.Request` 的路径全部存在。`GlyphRunes.png` 320×16 = 20 帧 × 16，和 `SheetFrames = 20` 一致；学者 / 女巫 40×1400 = 25 帧 × 56，和 `FrameCount = 25` 一致；`VeinChainLink` 8×12；`f096e9e` 重画的 21 张图和旧图尺寸完全相同。

## 5. 最后一行

没做 / 没查：游戏内和联机实测（2.1 必须联机复测）；大文件逐行阅读；粒子跟随施法者的逐个核对；`Mods\ArcaneResonance.tmod` 被评审时的 `dotnet build` 重打包，内容就是 main HEAD，没有别的影响。
