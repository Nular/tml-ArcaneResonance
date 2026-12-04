# M3 T2-C 不谐：跨格扩散、高阶净化、不谐潮事件

> 条目 it_eff80b80。分支 `m3/t2-c`，基线 main `3f04f94`，提交前缀 `M3-T2C：`。不推送，没进游戏，没测联机。
> 编译：`tools\build_locked.ps1`，最后一次 20:19:31 开始，0 警告 0 错误，耗时 3.6 秒，峰值内存 980 MB（含别组的 dotnet）。`tools\check_mods_folder.ps1` 通过。
> 注意：本分支编译会把 `Mods\ArcaneResonance.tmod` 覆盖成本分支版本，集成者在 main 上重新打包前不要进游戏。

## 1. 做了什么

| 项 | 做法 | 文件 |
|---|---|---|
| 保护范围加塔与祭坛 | 新增 `DiscordProtection.IsShielded(tile)`：原来的 `IsProtected`，再加调律塔（`TuningTowers.All`）和林地祭坛（`GroveAltarTE.All`）各 25 格，再加林地内部（`GroveQuery.InGrove`）。不谐地的转化和扩散都问它。`IsProtected` 本身没改，因为 `Dissonance.Protected` 还被野生草药（`BiomeHerbs.cs:204`）用，草药要继续能长在塔和祭坛旁边 | `Content/World/DiscordProtection.cs` |
| 标准档跨格扩散 | `GlobalTile.RandomUpdate`（`DiscordSpread`）：挑到不谐方块，一半几率把周围 8 格里能转的石、土、沙、雪排进队列（上限 96），每刻至多转 8 格并合并成一次 `SendTileSquare`。肉前不扩散，设置“不谐地”必须是标准，“允许改造世界”和“不谐”要开，同一份“永不转化”名单，再加 `IsShielded` | `Content/World/DiscordSpread.cs`、`DiscordLand.cs` |
| 世纪花后高阶净化 | `DiscordLand.PurifyRadius(r)`：`NPC.downedPlantBoss` 时 ×2。`QueueRestore` 内部用它，所以净化仪式的 40 格在世纪花后清到 80 格；多出来的一圈灵气格也扣 `PurifyRite.Calm`（500），否则转回去的方块马上会被下一轮转化拿走。`MaxRestoreRadius` 60→80 | `DiscordLand.cs` |
| 不谐潮 | 触发、裂隙、进度、走调者、奖励、联机、存档，见第 3 节 | `Content/World/DiscordTide/**` |
| 美术 | 9 张（`docs/art/m3r3/Discord`）进 `Content/World/DiscordTide/`，`OffKeyOne_Head.png` 改名 `OffKeyOne_Head_Boss.png`；尺寸都核对过（帧高 = 图高 ÷ 帧数，含 2 px 间隔） | 同上 |
| 图录 | 3 页：`world.discord_spread`、`world.discord_tide`、`world.tide_creatures`；由 `world.discord_land`、`world.dissonance`、`rite.purify` 的 `See` 引出 | `CodexData.M3C.cs`、`Localization/*Codex.M3C.hjson` |
| 调试器 | 7 个动作，见第 5 节 | `DiscordTideDebug.cs` |

没有改：`PurifyRite.cs`、`PurifyFx.cs`、主 hjson、`ArcaneDebugger.cs`、`M3DebugActions.cs`、`Common/**`（`DiscordTideState.cs` 只是被调用，没改）。

## 2. 原版机制核对（ilspycmd 反编译 tModLoader.dll 1.4.4.9，`DOTNET_ROLL_FORWARD=Major`）

| 问题 | 依据 |
|---|---|
| `GlobalTile.RandomUpdate` 什么时候跑、在哪一侧 | `WorldGen.UpdateWorld_OvergroundTile` 和 `_UndergroundTile` 的第一句都是 `TileLoader.RandomUpdate(i, j, type)`；`TileLoader.RandomUpdate` 先调 `ModTile.RandomUpdate`，再调所有 `GlobalTile.RandomUpdate`。`Main.DoUpdate_AnotherTick` 里 `if (netMode != 1) WorldGen.UpdateWorld()`（`Main` 反编译 17919、17928 行附近），所以只在服务器和单人跑，客户端没有 |
| 挑格的速率 | `WorldGen.UpdateWorld_Inner`：地表每刻挑 `总格数 × 3E-05 × worldUpdateRate` 次，范围 `j < worldSurface-1`；地下 `总格数 × 1.5E-05 × worldUpdateRate`，范围 `worldSurface-1` 以下。折算：每块地表方块每刻被挑中约 `maxY × 3E-05 / worldSurface` ≈ 1E-4（约 2.8 分钟一次，60 刻/秒），地下约 2.2E-5（约 12 分钟一次）。**【粗算】**，随世界高度和 `worldSurface` 略变 |
| 原版蔓延怎么转 | 挑到的感染草块，`SpreadGrass` 一次把 3×3 邻格里能转的全转（没有再掷骰）。所以“原版的一半”做成“每次挑中只有 1/2 动手，动手时转全部邻格”，同一个挑格速率下速度正好减半。图录里的 6 分钟（地表）和 25 分钟（地下）是 ×2 算的，同样是粗算 |
| 战士 AI（碎音傀儡用 `NPCAIStyleID.Fighter` + `AIType = ArmoredSkeleton`，类型 77） | `NPC.AI_003_Fighter`：白天（`Main.IsItDay()`）且高于 `worldSurface` 时 `EncourageDespawn(10)`（类型 624、631 除外），77 不在例外里。所以 `TideMonster.CheckActive()` 在有活着的玩家 3000 px 内时返回 false，不让它白天消失；远了才走原版清除。类型 77 的其他特例只有偶发的低吼声、摩擦、走近时的飞扑跳，对本怪无害 |
| `NPC.NewNPC` 的 Y | Y 是怪的脚底，裂隙放在地面格的上沿（`gy * 16`） |
| 被裂隙放出的怪可以被“拦召唤”拦 | `CounterKitSummons.OnSpawn` 只认 `source is EntitySource_Parent { Entity: NPC }`；裂隙用 `NPC.GetSource_FromAI()` 放怪，满足 |

## 3. 每个新系统：谁算数、谁同步

| 系统 | 谁算数 | 谁同步 |
|---|---|---|
| 扩散（`DiscordSpread`、`DiscordLand.QueueSpread`） | 服务器 / 单人（随机更新只在这两侧跑） | 转格走 `SendTileSquare`，粒子用已有的 `LandFx` 包，没加新包 |
| 高阶净化（`PurifyRadius`、`QueueRestore` 的外圈扣不谐） | 服务器 / 单人（`QueueRestore` 在客户端直接返回） | 还原的方块走原来的 `SendTileSquare`；外圈不谐走 `AuraSystem.AddDissonance` 的原有同步 |
| 保护范围 `IsShielded` | 读调律塔与祭坛 TE，两者联机都是同步的，所以任何一侧问结果一样；转化只在服务器 | — |
| 不谐潮状态机（触发、裂隙、点数、走调者、结束、奖励） | 服务器 / 单人独算；客户端只显示 | `TideMsg.State`（202）：阶段、百分比、是否出现过，每次变化广播，进服时走 `NetSend/NetReceive`；`DiscordTideState` 在各侧同步更新 |
| 裂隙开合特效 | 服务器决定位置 | `TideMsg.RiftFx`（203）发给 3000 px 内的玩家 |
| 怪、裂隙、走调者 | 服务器跑 AI（刷怪、发音符、闪现、分身都在 `netMode != MultiplayerClient` 里） | 原版 NPC 同步，闪现和愤怒阶段设 `netUpdate`；音符是普通弹幕，由服务器生成 |
| 进度条 | 客户端本地画，读同步来的百分比，缓动在 `PostUpdateEverything`（游戏刻）里做，`Draw` 只读 | — |
| 存档 `c.tide` v1 | 服务器 | 距上次开始的刻数、到过的格（位图）、是否出现过。进行中的潮不存：NPC 不存档，读档就是空闲 |

## 4. 不谐潮规则与数值

| 项 | 值 |
|---|---|
| 触发 | 每 10 秒查一次。设置“不谐潮”开；肉后；距上次开始 ≥ 5 个游戏日（`432000` 刻，睡觉加速按 `Main.dayRate` 计）；无活着的 Boss、无原版入侵、无日食；到过的格 ≥ 40 且不谐 ≥ 300 的格 ≥ 6，且占到过的格 ≥ 8% |
| “到过的格” | 玩家周围 5×5 个灵气格（约 160 格见方）每 2 秒标记一次；服务器没有地图，只能这样近似 |
| 裂隙 | 3–5 道（`2 + 玩家数`，夹在 3–5）；先在附近 ±5×±3 格里找不谐 ≥ 300 的格，在格内的地面立；10 秒（已开过一道则 5 秒）还找不到就放宽成玩家附近 30–90 格的任意地面；裂隙间距 ≥ 30 格 |
| 裂隙放怪 | 120 格内有人，每 150–239 刻一只；场上潮怪 ≤ `min(18, 6 + 3 × 人数)` |
| 点数 | 满 100：游魂、蝠 3，噪晶 5，傀儡 6，关一道裂隙 10 |
| 走调者 | 满后裂隙全关，随机一名活着的玩家身边 360 px、上方 240 px 出场；血 4200，伤害 60，防御 18；每 110 刻（愤怒 80 刻）一扇 3 枚（5 枚）音符，每 420 刻闪现，血 < 50% 愤怒一次并放两只噪晶 |
| 结束 | 赢：走调者死。输：20 分钟（`72000` 刻）未完成；所有人倒下 ≥ 10 秒；走调者消失 ≥ 5 秒。输只清裂隙和怪 |
| 赢的奖励 | 走调碎片（走调者必掉 14–20，裂隙 1–2，怪 1/6 或 1/12）；全世界不谐 ≥ 300 的格各 −150 |
| 怪 | 游魂 140 血/42 伤害/10 防御（穿墙飘）；蝠 90/44/6（之字扑）；傀儡 320/56/20（战士 AI）；噪晶 200/30/12（保持 200–300 px，每 150 刻丢一枚音符）；每只死时本格不谐 −10。这些数没做平衡，只是按肉后前期的怪量级【估算】 |

## 5. 手测路径（调试器，单人先走一遍）

0. 先开 DebugTools，进肉后存档。本分支的 `.tmod` 不是 main 的，集成后再测更稳。
1. **不谐潮**：调试器选“不谐潮：全套”→ 聊天栏出现“地底传来一声酸涩的低鸣”，右下角出现“不谐潮”进度条 → 附近出现 3 道裂隙（没有不谐地就在地面上，最多等 10 秒）→ 打怪、砍裂隙（800 血），条会涨 → 满后裂隙消失，走调者出场，条变满并显示它的名字，血条是原版 Boss 血条 → 打败它：聊天栏“走调者哑了…”，进度条消失，掉 14–20 块走调碎片。
2. “不谐潮：状态”看阶段、点数、裂隙数、不谐格 / 到过的格和冷却。“不谐潮：结束”看失败收尾（裂隙和怪消失）。
3. **扩散**：选“不谐地：标准档扩散”→ 脚下 6 格半径内的石土沙雪变成不谐方块，设置临时切到标准，60 秒内快进。看它向外长；在附近放一张床、调律塔或林地祭坛，25 格内的方块不再被转。
4. **高阶净化**：先“切换世纪花已击败”打开，做一场净化仪式（或用 M2 调试器的净化）→ 80 格内的不谐地逐行转回；再切回关掉，做同样的仪式，只清 40 格。外圈（40–80 格）的灵气格不谐 −500 应能在 HUD 上看到。
5. **联机**：第二个客户端中途进服，看进度条与阶段一致（`NetSend`）；裂隙开关的特效。

## 6. shortcut 清单

| shortcut | 什么时候升级 |
|---|---|
| “到过的格”按玩家周围 5×5 格近似，不读玩家地图 | 手测发现 8% 太容易或太难触发 |
| 扩散只转石、土、沙、雪（`DiscordTileBase` 四种）；草、泥、冰、腐化草没有对应不谐方块和美术 | 美术补了草 / 泥 / 冰的不谐版 |
| 扩散速度用原版随机更新的挑格速率，没有自己的计数器；世界高度会让实际快慢略变 | 手测觉得快慢不对时加一个设置倍率 |
| 走调者闪现的特效只在主机（服务器 / 单人）看得到，联机客户端只看到它位置跳变 | 做一条 `RiftFx` 同类包或让客户端检测位置跳变 |
| 高阶净化只翻倍半径；净化仪式自己的“扣不谐”圈和波纹特效仍是 40 格（见需集成） | 集成者改 `PurifyRite.Complete` |
| 潮怪、走调者的数值没平衡 | 手测后调 |
| 怪、走调者没有掉落以外的图鉴（bestiary）分类设置 | M5 图鉴整理 |
| 走调音符没有专属图，用走调碎片的图加光晕转着画 | 美术补一张 |
| 怪朝向按“图朝左、direction=1 就翻”的原版约定，没有核对美术实际朝向（傀儡、蝠、游魂、噪晶）；走调者、裂隙是对称的不受影响 | 游戏里看一次，反了就翻 `Face()` |
| `tools/codex_check.py` 不认 `Brief` 键，会对所有页报“不属于任何页”（这是 T3 以前就有的）；我用 `hjson` 包单独核对了本组 4 份文件能解析，中英键数一致（Codex 19/19，普通 15/15） | 集成者更新脚本 |
| 没有研究笔记门槛：不谐潮页只按世界状态 / 持有走调碎片解锁 | 若要加研究门，写进 `ResearchData` |

## 7. 需集成

1. **`Content/Ritual/Purify/PurifyRite.cs` `Complete`**：
   - 清不谐的格循环（`for cx…cy… AddDissonance(-Calm)`）和波纹 `PurifyFx.SendWave(te.Center, Radius * 16f)` 改读 `DiscordLand.PurifyRadius(Radius)`（世纪花后 80）。**`DiscordLand.QueueRestore(mid, Radius)` 这一行不要改**：它内部已经乘了。外圈我已经在 `QueueRestore` 里扣过，所以内圈改成 80 后外圈重复扣一次不谐，值夹在 0 以下无害。
   - `Content/Ritual/Purify/PurifyFx.cs:96` 的 `60 * 16` 夹值要放到 `80 * 16`，否则波纹最大只到 60 格。
   - 成功文案可以加一句世纪花后的说明。
2. **`Content/Debug/M3DebugActions.cs:35,103-110`** 的“事件：不谐潮（开始/停止）”现在直接调 `DiscordTideState.Start()/End()`，只翻状态，不开裂隙，也会和本组的阶段不同步。改成调 `DiscordTideSystem.TryStart(true, out string why)` 和 `DiscordTideSystem.End(false)`；或者删掉，用本组的 7 个调试器动作。
3. **图录主文件**（`Codex.hjson`，zh / en）：
   - `world.discord_land.What` 里“‘标准’档眼下和温和一样”改成“肉后标准档会向邻格扩散，见‘不谐地的扩散’”；`How` 里“服务器设置‘不谐地’能调成关或温和”改成“关、温和或标准”。
   - `rite.purify` 页的 40 格后面补“世纪花后 80 格”。
   - `world.dissonance` 页“去处”里可补一句“走调的潮怪死时 −10”。
4. **T5-b 调律长鸣**（读本组）：
   - `DiscordTideState.Active` 可读；裂隙类型 `ModContent.NPCType<DiscordRift>()`；子怪类型 `DiscordGhost`、`DiscordBat`、`DiscordGolem`、`DiscordShard`，都是 `TideMonster` 子类；裂隙放怪的来源是 `rift.GetSource_FromAI()`，所以 `CounterKit.SummonBlock(riftType, buff, childType, 0.4f)` 对四种子怪各登记一条就能拦 40%。
   - 秘仪的“镇印”要把克制 buff 施到裂隙上；裂隙是普通 NPC，`SigilSystem.TryApplyCounter` 能不能点到它，要 T5-b 自己核对。
   - “第一次不谐潮后调律塔指出一颗乱·虚晶种”读 `DiscordTideSystem.EverStarted`（联机同步）。
   - 祭品“走调碎片”是 `ModContent.ItemType<OffKeyShard>()`（内部名 `OffKeyShard`）。
5. **号段**：202 `TideMsg.State`、203 `TideMsg.RiftFx` 已用；204、205 留空。
6. **研究、坩埚、`RiteRecipes`、`ResearchData`、主 hjson**：本组都没动，也不需要。
7. **美术**：9 张已进 `Content/World/DiscordTide/`，名字与图录 manifest 一致；缺图清单里 T2-C 的 9 张可划掉。

## 8. 文件清单

- 改：`Content/World/DiscordLand.cs`、`Content/World/DiscordProtection.cs`、`Content/Codex/CodexData.M3C.cs`
- 新：`Content/World/DiscordSpread.cs`；`Content/World/DiscordTide/`（`DiscordTideSystem.cs`、`DiscordTideSystem.Rifts.cs`、`DiscordRift.cs`、`DiscordTideMonsters.cs`、`OffKeyOne.cs`、`DiscordTideUi.cs`、`DiscordTideDebug.cs` 和 9 张 png）；`Localization/{zh-Hans,en-US}_Mods.ArcaneResonance.{M3C,Codex.M3C}.hjson`；本报告

## 9. 没做 / 没核对

没进游戏，没测联机，没测 240 Hz；没验证 tML 加载时是否改写本组 hjson；`Face()` 朝向和美术实际朝向没看；走调者的 Boss 血条与 `Music = MusicID.Boss3` 没实际听；怪的数值没平衡；扩散的实际快慢是理论折算。
