# M4 T4-a：石巨人「古砖密令」、猪龙鱼公爵「静风咒」

> 条目 it_bc428d7b，分支 `m4/t4-a`，基线 main `6faa646`，worktree `..\ArcaneResonance-wt\m4-t4a\ArcaneResonance`。依据 `docs/dev/m4/plan.md` 2.6、第 3 节，`docs/design/m4-systems.md` 10.5，参照 `docs/dev/m3/t4-a.md`。
> 编译：`dotnet build --no-incremental`（执行策略禁了 .ps1，`tools\build_locked.ps1` 和 `check_mods_folder.ps1` 跑不了，没有绕过；经调度同意，改用脚本里的同一条命令，开编前查过没有别的 dotnet build 在跑）：**0 error CS / 0 warning CS**（2.89 秒）。编完 `dotnet build-server shutdown`。`Mods\` 手查：本 mod 只有 `ArcaneResonance.tmod`（02:54:09），没有分支名 tmod。**这是分支版的包，别拿它进游戏，等集成者在 main 重新打。**
> 未进游戏、未推送、未合并。**所有行为结论来自读反编译代码和读代码，没有实机验证**，见第 11 节。

## 0. 验收对照

| 项 | 结论 |
|---|---|
| 目录 | `Content/Ritual/Arcana/Golem/**`、`Content/Ritual/Arcana/Duke/**`；图录页 `CodexData.M4Arcana.Golem.cs`、`CodexData.M4Arcana.Duke.cs`；文本 `…M4ArcanaGolem.hjson`、`…Codex.M4ArcanaGolem.hjson`、`…M4ArcanaDuke.hjson`、`…Codex.M4ArcanaDuke.hjson`，各中英两份 |
| 碰到的别的文件 | 只有 `tools/rite_matrix/Program.cs`（把两个桩换成真条件、加 17 格、让网格里两行用对条件；任务第 5 条要求）。共用文件一个没改，要改的在第 8 节 |
| 学者传闻 | `ScholarRumors.Register` 各 1 句，`RegisterBoss` 各 1 条（石巨人、公爵的固定魔素提示） |
| 暂存图 | `LihzahrdEdictSigil.png`、`LihzahrdEdictDebuff.png`、`StillWindSigil.png`、`StillWindDebuff.png` 已复制进各自目录，类名与图名一致，没有占位图 |
| 选配方矩阵 | `docs/dev/m4/t4-a-matrix.md`（`tools/rite_matrix` 生成）。我加的 103–119 共 17 格全部 ✓；整张表 0 个 ✗；唯一的 ⚠ 是 T0 就有的 律·虚 格（真名点唱对星尘柱，T4-b / T1 的范围，不是我的，也不是我造成的） |
| 秘印没有每场每人上限 | 没有加任何上限；两个秘印走 `SigilItemBase` 原样 |

## 1. 反编译依据（tML 1.4.4.9；`Terraria.NPC` / `Terraria.Projectile` 的行号是 `C:\Users\yuanu\.kiro\crew\scratch\t5a\` 里的反编译文件；`WallID`、`ItemID`、`ItemDropDatabase`、`GlobalProjectile`、`ModPlayer` 是这次用 ilspycmd 新反编译 `tModLoader.dll` 的，在 `scratch\ar_m4t4a\`）

3.3 表里石巨人、公爵两行"待核"的项，结论如下。

### 1.1 石巨人

| 待核项 | 结论 | 位置 |
|---|---|---|
| 各部件类型 | 身体 `Golem` 245（aiStyle 45，`boss=true`，防御 26）；头 `GolemHead` 246（aiStyle 46）；拳 `GolemFistLeft` 247、`GolemFistRight` 248（aiStyle 47）；飞出的头 `GolemHeadFree` 249（aiStyle 48，`dontTakeDamage=true`） | NPC.cs 7315–7372 |
| 部件怎么生出来的 | 身体第一刻（`localAI[0]==0`）用 `NewNPC(GetSpawnSourceForNPCFromNPCAI(), …)` 生出 247、248、246；来源是 `GetSource_FromAI()`，也就是 `EntitySource_Parent(身体)`。身体每刻写 `NPC.golemBoss = whoAmI`（静态字段，`golemBoss=-1` 表示没有） | 14567、14580–14582；`GetSpawnSource…` 107956–107969 |
| 谁射 | **身体不射**。连着的头 246 射火球 258 和激光 259：`ai[0]==0`（头血量 ≥ 一半）只射 258，`ai[0]==1` 射 258 和 259（单发或一对）；飞出的头 249 也射 258 和 259（`ai[1]` 到 300 射 258，`ai[2]` 到点射一对 259）。来源都是 `GetSpawnSource_ForProjectile()` = `GetSource_FromAI()` = `EntitySource_Parent(那个头)`。**拳（aiStyle 47）整段没有 `NewProjectile`** | 31814–32039（头）、32044–32283（飞头）、14147–14500（拳） |
| 飞出的头怎么来 | 头 246 的 `HitEffect`（血量到 0）里 `NewNPC(GetSpawnSource_NPCHurt(), …, 249, whoAmI)`；来源是 `EntitySource_Parent(那个正在死的头)`，**不是石巨人**。所以 `CounterLinks.SpawnedBy` 认不出 249；我用 `NPC.golemBoss == boss.whoAmI` 当"属于它"的判断（`CounterLinks.TryGetParent` 在来源链对不上时会扫所有候选，这个判断能接住） | 101885–101891 |
| 弹幕 id | 258 = `ProjectileID.Fireball`（火球），259 = `ProjectileID.EyeBeam`（激光）。plan 里写的 258、259 对 | ProjectileID.cs 1141、1143 |
| 神庙墙 id | `WallID.LihzahrdBrickUnsafe` = **87**（神庙里天然生成的背景墙，原版 `ZoneLihzhardTemple` 就是看玩家所在格 `wall == 87`）；`WallID.LihzahrdBrick` = 112 是玩家能放的安全墙，不用。候选名对 | WallID（反编译）239、289；Player.cs 15322–15328 |

### 1.2 猪龙鱼公爵

| 待核项 | 结论 | 位置 |
|---|---|---|
| 龙卷是什么 | **弹幕**（plan 已核），但名字和 plan 里的写法**反了**：`ProjectileID.Sharknado` = **384**（龙卷本体），`ProjectileID.SharknadoBolt` = **385**（龙卷箭，伤害 0，`timeLeft` 300）。公爵生出的是 **385**，不是 384；plan 写的"384 箭、385 龙卷"要改成"385 箭、384 龙卷"。另有大龙卷 **386**（原版 ProjectileID 里没名字，我在代码里写成常量 `BigSharknado = 386`） | ProjectileID.cs 1393、1395；Projectile.cs 4980–5001 |
| 公爵怎么放 | `AI_069_DukeFishron`：`ai[0]==3` 时一次放两枚箭 `(±2, 8)`；`ai[0]==8` 时放一枚追踪箭（`ai[0]=1, ai[1]=target+1`）。都是 `NewProjectile(GetSpawnSource_ForProjectile(), …, 385, 0, …)`，来源 `EntitySource_Parent(公爵)` | NPC.cs 52285–52286、52513 |
| 箭之后 | 箭在水里、追上目标（50 像素内）或 `timeLeft` 到了就 `Kill()`；`Kill()` 里：`ai[1]<1` 的箭生出 384（伤害 25/40，`timeLeft` 540），追踪箭生出 386（伤害 50/80）。这些来源是 `GetProjectileSource_FromThis()` = `EntitySource_Parent(那枚箭)`，**不是公爵**。龙卷 aiStyle 64 每 10 刻再生出下一节（同样的来源规则），并生出鲨鱼龙 NPC 372/373 | Projectile.cs 87096–87155、33832–33946 |
| `timeLeft` 减半同步吗 | 同步得上：`Projectile.Kill()` 只要 `netMode != 0` 就发 `KillProjectile`（消息 29）。服务器上缩短 `timeLeft`，到点杀的时候客户端的那份跟着消失；新生弹幕的消息里没有 `timeLeft`，客户端那份只会多活到服务器杀它为止 | Projectile.cs 91765 |
| "无风"阈值 | `Main.windSpeedTarget` 存在，且在世界数据包里发给客户端（NetMessage 第 309 行），所以预览（客户端）和检查（服务器）读同一个值。原版随机风速最大约 0.85，天象仪式"呼风"设 0.8、"止风"设 0（`RainRiteSystem`，并 `windCounter` 撑 4 个游戏小时）。0.1 作"无风"阈值可用：止风仪式之后一定满足，不下令的自然风也常有低于 0.1 的时候 | `RainRiteSystem.cs` 110–125 |
| 海洋判定 | `WorldGen.oceanDepths(x, y)`（`y ≤ oceanLevel` 且 `x < beachDistance(380)` 或 `x > maxTilesX − 380`），原版 `ZoneBeach` 就用它。地利直接调它 | WorldGen.cs 7913–7924；Player.cs 15402 |

### 1.3 顺手核的两件事（影响设计）

| 事 | 结论 | 后果 |
|---|---|---|
| **太阳石是石巨人的战利品** | `ItemID.SunStone`（899）只在 `RegisterBoss_Golem` 的一选多里出（普通模式；专家模式在宝藏袋里）；没有别的来源 | plan 3.2 把"太阳石 ×1"当祭品，做不出来：要先打过石巨人才有。**换成太阳盘块**（`SunplateBlock`，824，天空岛上能采），取名义上同属"日"。见第 9 节 |
| 蜥蜴能量电池 | 神庙里的蜥蜴人（198）、蜥蜴爬行者（199）、飞蛇（226）各 1/50 掉；召石巨人要用；本仪式也吃 1 个 | 要备两个，图录页边写了 |
| 机关弹幕的识别 | `Projectile.trap` 是 `SetDefaults(type)` 里按类型设的（飞镖 98、尖刺球 99/727/1013/1014、1005、108、184–188、654、655、980、1002、1007），不依赖谁生成，所以每一端都认得 | 古砖密令的"机关弹幕"直接读这个标志；联机时不用同步 |
| 松露虫 | 原版 `TruffleWorm` 2673：肉后地下发光蘑菇地，用捕虫网抓；是召公爵的唯一材料 | 仪式吃 1 条，等于每做一次少一次召公爵，见第 11 节 |

## 2. 秘仪一：古砖密令（`Content/Ritual/Arcana/Golem/`，`RiteKind.GolemBrickWrit` = 104）

| 项 | 内容 |
|---|---|
| 形与基座 | 封锁形，锁链桩（M2 的，只读）每边 ≥ 2，粉笔 ≥ 8（双环），左右对称 |
| 阵核 | `CoreOk`：对石巨人签名（土·火·律，固定，无随机池）`Signatures.Match ≥ 2`。熔·律晶（熔拆成火、土）三种全对；律·土、火·律晶两种；星核晶也行 |
| 祭品 | 丛林蜥蜴砖 ×30、太阳盘块 ×10、蜥蜴能量电池 ×1 |
| 天时 / 地利 | 白天（`Main.dayTime`）/ 阵心 2×2 四格里任一格的背景墙是 `LihzahrdBrickUnsafe`（神庙墙）；60 秒；不对成残印 |
| 签名 | 登记在石巨人身体 245，封锁形，15 秒（专家 12 秒、大师 9.75 秒、三种全对 ×1.3） |
| 研究 | `C.M4r.Golem`；在客户端，本机玩家的扫描记录里有"蜥蜴祭坛"或"丛林蜥蜴砖"时设上（`GolemScanGate`，每秒看一次，`ArcanePlayer.Unlock` 会镜像到服务器），另需封锁阵图。祭坛原版扫描表里没有，我在 `OnModLoad` 里 `ResearchData.Tiles.TryAdd` 了一行（律 3、土 2，同神庙砖） |
| 发现线索 | `AddBossClue(Golem, 土)`、`AddItemClue(蜥蜴能量电池, Golem, -1)`、`AddNpcPoints(Golem, 土 3、律 1)`；各条先查有没有人登记过 |
| 通用效果 | `LihzahrdEdictProj`：15 秒，跟着施放者走的砖环（半径 20 格）；环内一切机关弹幕（`trap && hostile`）出现第一刻就被关掉（`active=false`，不调 `Kill`，所以爆炸机关不会炸；服务器同时发 `KillProjectile`）；施放者本人 15 秒内不被机关弹幕打中（`LihzahrdEdictPlayer.CanBeHitByProjectile`，在受害者自己的客户端判）。不造成伤害 |
| 克制 | K1：头、两拳、飞出的头连到身体（判断 `NPC.golemBoss == boss.whoAmI`）；K3 `ProjectileTweak`：头 246 和飞头 249 射出的 258、259，每枚 44% 丢弃（plan："间隔 ×1.8"，1 − 1/1.8 ≈ 44%）。身体和拳不射，不登记 |
| 表现 | 砖红与金色的两层魔法圈（外环刻度、符文环、转动的方框＝神庙的字形），脚下椭圆；砖红和金色粒子从圈里升起；放出时爆一圈。全走 `FxQuality`、`FxSafety`；计时在 `AI` 里按刻走，`PreDraw` 只读 |

## 3. 秘仪二：静风咒（`Content/Ritual/Arcana/Duke/`，`RiteKind.StillWind` = 105）

| 项 | 内容 |
|---|---|
| 形与基座 | 领域形，M1 重岩基座每边 ≥ 2，粉笔 ≥ 6 |
| 阵核 | `CoreOk`：对公爵签名（水·风，固定）`Match ≥ 2` |
| 祭品 | 松露虫 ×1、水桶 ×2（plan 的后备：本 mod 没有海水药剂）、飞翔之魂 ×5 |
| 天时 / 地利 | **无风**（`|Main.windSpeedTarget| < 0.1`）/ `WorldGen.oceanDepths(阵心)`（海边）；60 秒；地点或阵核不对成残印。**无风是开始条件**：阵心放进晶体后风大，`RiteRecipe.Refusal` 返回一句话，预览红字写明、不能开始（plan："无风必须满足，不满足就不能开始"） |
| 和海雾帷分开 | 两条同基座、同签名。分法：先看祭品（只带一套就认那套）；再看天时（无风的是静风咒、下雨的是海雾帷）；两边天时都不满足、地利都满足时，登记顺序要看两个 `ModSystem` 的加载先后，所以静风咒设了 `Preferred = true`（T3 加的口，同星核仪式）。矩阵 111–119 验这些格，S6 那一格见第 5 节 |
| 签名 | 登记在公爵 370，领域形，20 秒（专家 16、大师 13），固定 水·风，没有随机池（plan 与 T0 矩阵都按 水·风；海雾帷的第二魔素随世界掷 风或火） |
| 研究 | `C.M4r.StillWind`，挂在二级笔记"灵脉"（`NoteLey`）上，和海雾帷、风与天象仪式同一条；另需领域阵图 |
| 发现线索 | `AddBossClue(公爵, 水)`、`AddItemClue(松露虫, 公爵, -1)`、`AddNpcPoints(公爵, 水 3、风 1)`、`AddNpcPoints(鲨鱼龙 372, 风 2、水 1)`（"扫描鲨鱼龙卷得风"：龙卷本身是弹幕扫不了，扫它生出的鲨鱼龙） |
| 通用效果 | `StillWindProj`：脚下一圈静风，半径 20 格，20 秒；圈内的敌人这段时间射出的弹幕出手慢 10%（服务器在 `OnSpawn` 里改一次速度，同天穹封印的做法）；玩家弹幕不动；伤害为 0 的（龙卷箭）不算。不造成伤害 |
| 克制 | K3：公爵放出的龙卷箭 385，`timeLeft` 减半；`StillWindShot` 把这枚箭标记，标记的箭死后生出的 384 / 386 `timeLeft` 也减半，再往下一节节生出的也继承标记（"龙卷生成后寿命 −50%" 原句；plan 只写了箭，龙卷本体靠这条）。只写弹幕自己的 `timeLeft`，不写任何 NPC 的 `ai[]` |
| 表现 | 青白与海蓝的两层魔法圈（转得很慢，静）；淡色光点几乎悬着不动，慢慢下沉；放出时一圈光点飞出又停住 |

## 4. 数值预算（两个秘仪都没有伤害来源）

| 来源 | 区 | 份额 | 说明 |
|---|---|---|---|
| 古砖密令的通用效果 | 无 | 对 Boss 0 | 不造成伤害，6% 上限没有东西可限 |
| 古砖密令的克制 | 不计入四个乘区 | 头的火球、激光各少 44%（15 秒内约 3 轮出手，各轮减半左右） | 不改伤害、不改护甲 |
| 静风咒的通用效果 | 无 | 0 | 敌弹出手慢 10%，不是玩家的减伤，也不进 `LimitAccumulator` |
| 静风咒的克制 | 不计入 | 龙卷箭飞行时间和龙卷存在时间各 ×0.5 | 不改伤害、不改护甲、不碰公爵自己的冲锋 |

## 5. 选配方矩阵

完整表：`docs/dev/m4/t4-a-matrix.md`。我做的改动：

- 把 T0 的两个桩换成真条件：古砖密令祭品改成 蜥蜴砖／太阳盘块／能量电池；静风咒祭品改成 松露虫／水桶／飞翔之魂，并 `Pref(...)`（同模组里的 `Preferred = true`）。
- 网格（"打算做 × 阵核"）的 `Setup` 里让静风咒行用"无风 + 海边"、古砖密令行用"白天 + 神庙"，之前这两行是错条件下的结果。
- 新加 103–119，共 17 格，**全部 ✓，正序和反序都一样**：

| # | 情形 | 选中 |
|---|---|---|
| 103–105 | 熔·律 阶3（对石巨人满 3）＋锁链桩，白天神庙＋只带古砖密令祭品／背包空／夜晚（成残印） | 古砖密令 ✓ |
| 106 | 律·土 阶3＋白天＋神庙＋古砖密令和断途石圈两套祭品 | 古砖密令 ✓（地利分开：神庙里没有地表） |
| 107 | 同上但在地表 | 断途石圈 ✓ |
| 108 | 律·土＋夜晚＋电线＋神庙＋齿轮卡锁和古砖密令两套祭品 | 齿轮卡锁 ✓（天时分开） |
| 109 | 火·水 阶2（对不上）＋只带古砖密令祭品 | 古砖密令 ✓（成残印；祭品先于阵核） |
| 110 | 水·风（别的阵核）＋背包空 | 通用封锁 ✓（任务验收 5：别的阵核只出残印、没有克制） |
| 111–112 | 水·风＋重岩基座＋海边＋只带静风咒祭品，无风／风大 | 静风咒 ✓（风大时由预览的拒绝拦住开始） |
| 113 | 雨天地表＋只带海雾帷祭品 | 海雾帷 ✓ |
| 114 | 无风、不下雨、海边，两套祭品都带 | 静风咒 ✓ |
| 115 | 下雨、风大、海边，两套祭品都带 | 海雾帷 ✓ |
| 116 | 下雨且无风、海边，两套祭品都带（两边都成立） | 静风咒 ✓（`Preferred`，不看登记顺序） |
| 117 | **S6 那一格**：晴天、风大、海边、背包空（两边天时都不满足、地利都满足） | 静风咒 ✓（`Preferred`；T0 矩阵里这格是"⚠ 顺序相关"，现在确定） |
| 118 | 同上，在内陆地表 | 海雾帷 ✓ |
| 119 | 无风、晴天、内陆地表、背包空 | 静风咒 ✓ |

文件里原有的 S6 小表（`### 评审 S6 那一格`，8 行）现在全是"确定"（T0 时有两行是"⚠ 顺序相关"）。
调试器的"报告会选哪条配方"没有在游戏里对（没进游戏）。

## 6. 谁算数、谁同步

| 项 | 谁算数 | 谁同步 |
|---|---|---|
| 阵心、仪式进度 | 服务器 / 单人（`RiteCoreTE`）；预览在客户端算，读同样的世界数据（风、墙、海边都是已同步的数据） | `TileEntitySharing`；无新网络号，没用 `ArcanaMsg` |
| 克制：上减益、K1 传给部件、适应 | 服务器 / 单人（`SigilSystem.TryApplyCounter`，`CounterLinkSync` 每 10 刻补） | 原版 NPC 减益包 |
| 石巨人头的弹幕丢弃 | 服务器 / 单人（`CounterKitProjectiles.OnSpawn`，伤害置 0、下一刻杀掉并发 `KillProjectile`） | 原版弹幕包与 `KillProjectile` |
| 龙卷箭和龙卷寿命减半 | 服务器 / 单人（`OnSpawn` 里改 `timeLeft`，只改弹幕自己的字段） | 服务器到点 `Kill()` 时原版发消息 29，客户端那份跟着消失 |
| 古砖密令：砖环、关机关弹幕 | 弹幕 `netImportant`，各端都有；环的位置每刻读施放者位置，不用发包。关机关弹幕每端各自在它的第一次 `PreAI` 里判（`trap` 是类型默认值），服务器再发 `KillProjectile` | 弹幕包 |
| 古砖密令：施放者免疫 | 施放者客户端（`LihzahrdEdictPlayer.ImmuneTicks`，用秘印时设）；谁被打由受害者自己的客户端判 | 不发包 |
| 静风咒：减速区 | 服务器 / 单人（`StillWindProj.AI` 第一刻登记区，`StillWindZones.OnSpawn` 改速度） | 随弹幕的生成包 |
| 研究（扫描祭坛） | 本机客户端（`GolemScanGate`） | `ArcanePlayer` 已有的研究镜像 |
| 新网络号 | 无 | — |

## 7. 新页清单（三态可见性）

| id | 分类 | 挂的物品 / NPC | 解锁条件 | 由哪页 `See` 引出 |
|---|---|---|---|---|
| `arcana.golem` | arcana | 古砖密令秘印；石巨人 245、头 246、拳 247 / 248、飞头 249 | 研究 `C.M4r.Golem`（扫描祭坛或神庙砖后自动记下），或背包里有过这枚秘印 | `arcana.overview`、`arcana.plantera`（在 `CodexData.M4ArcanaGolem` 里用 `CodexRegistry.Get(…)?.See(…)` 加上）；本页再 `See("arcana.plantera","arcana.prime","arcana.signature","alchemy.crystal_aspects","rite.pedestal")` |
| `arcana.duke` | arcana | 静风咒秘印；猪龙鱼公爵 370、鲨鱼龙 372 / 373 | 研究 `C.M4r.StillWind`（二级笔记"灵脉"），或背包里有过这枚秘印 | `arcana.overview`、`rite.weather_wind`（plan 写的 `rites.weather` 在代码里是这个 id）、`arcana.pirate`（海雾帷页，让玩家看到两条怎么分）；本页再 `See("rite.weather_wind","arcana.pirate","arcana.signature","alchemy.crystal_aspects","rite.pedestal")` |

页结构：`Lore`、`What`、`How`、`Obtain`、`Brief`（≤ 24 字，实数 20 和 21）、`Hint`；小标题没有写死在代码里。别名：`古砖密令`、`古砖密令秘印`、`石巨人` → `arcana.golem`；`静风咒`、`静风咒秘印`、`猪龙鱼公爵` → `arcana.duke`（`CodexIndex.RegisterAlias`）。

## 8. 需集成

| 项 | 内容 |
|---|---|
| 主 hjson 中文 | `Localization/zh-Hans/Mods.ArcaneResonance.hjson`（和 `en-US/` 同键，英文默认值已在代码里注册，进游戏后 tML 会写进键）：`Ritual.Recipes.GolemWrit.Name` 古砖密令；`.Success` 砖上的字一一亮起，一枚古砖密令落入你手中。`Ritual.Recipes.StillWind.Name` 静风咒；`.Success` 风屏住了呼吸，一枚静风咒的秘印落入你手中。`Research.Names.C_M4r_Golem` 秘仪：古砖密令；`Research.Names.C_M4r_StillWind` 秘仪：静风咒。其余文本都在本批 4 对 hjson 里 |
| 研究笔记里的暗示 | plan 要求"研究暗示一句"。静风咒挂在"灵脉"笔记上，笔记正文（`Notes.Ley.Body`）可加一句"无风的海上，龙卷站不稳"；古砖密令没有笔记（走扫描），暗示在图录 Hint 和学者传闻里。笔记正文在共用文件，我没动 |
| `CodexIndex.cs` | 不用动：别名全部用 `RegisterAlias` |
| 公爵祭品里的水桶 | 如果 T2-C 以后做了海水药剂，把 `StillWindRite.Offerings()` 里的水桶 ×2 换成它；同一处，矩阵桩也改 |
| 石巨人祭品里的太阳盘块 | 见第 9 节；若集成者想用别的"日"材料，只改 `GolemEdictRite.Offerings()` 与矩阵桩 |
| plan 与 m4-systems 的文字 | 3.2 表和 10.5 的"384 箭 / 385 龙卷"要改成"385 箭 / 384 龙卷"（第 1.2 节）；m4-systems 里"静风咒只走 K3 把 385 `timeLeft` 减半"，实际再加了龙卷本体的减半（第 3 节） |
| 重新打包 | 本批编译把分支版 `ArcaneResonance.tmod` 写进了公共 Mods 目录（02:54:09）。集成者合并后在 main 重新打 |
| 缺图 | 没有。4 张暂存图都用上了；两个效果（砖环、静风圈）都是代码画的，没有新贴图 |
| 执行策略 | 本机 `Restricted`，`.ps1` 一律跑不了；集成者若也要编译，用 `dotnet build --no-incremental`（见开头） |

## 9. 偏离 plan / 设计的地方

| # | plan 写的 | 实际 | 为什么 |
|---|---|---|---|
| 1 | 祭品"太阳石 ×1" | 太阳盘块 ×10 | 太阳石是石巨人的战利品（1.3），第一次打之前拿不到 |
| 2 | 古砖密令的研究门槛"扫描过蜥蜴祭坛" | 扫描祭坛**或**神庙砖都行（`GolemScanGate`） | 设计原文写"扫描蜥蜴祭坛和神庙砖"；砖是地上到处有的，更容易让玩家碰上 |
| 3 | 静风咒"可先做止风"+"无风放进 Time，不满足就不能开始" | `Time = 无风`，另用 `Refusal` 拦住开始 | `Time` 不满足在 `ResidualAllowed=true` 时只出残印，达不到"不能开始"；`Refusal` 已有且预览红字显示 |
| 4 | 静风咒"敌弹不受风影响" | 圈内敌人射出的弹幕出手慢 10% | 原版弹幕的风物理代码存在（`Projectile.ShouldUseWindPhysics`，Projectile.cs 16012、21052、26904），但开关 `Main.windPhysics` 默认 false，整套反编译里没有任何地方把它设成 true，所以实际上没有弹幕受风，没东西可去掉。改成一个能看见的小效果，数值同天穹封印的"压慢"。若以后有 mod 打开 `windPhysics`，再把"让圈内弹幕不吃风"补上 |
| 5 | 克制"385 的 `timeLeft` 减半" | 385 和它生出的 384 / 386 都减半 | 385 是箭，龙卷是它死后生出的另一枚弹幕；只减箭只让龙卷更早、更近地出现，不让龙卷变短。设计原文"鲨鱼龙卷生成后寿命 −50%"指的是龙卷 |
| 6 | 静风咒的图录解锁"做过一次止风" | 研究 `C.M4r.StillWind` 或有过秘印 | 客户端看不到"某人做过止风仪式"，没有记录可读；该秘仪与"灵脉"笔记一起解锁，和风仪式同一条，效果上先学风才有它 |
| 7 | 图录引出页 `rites.weather` | `rite.weather_wind` | 真 id |
| 8 | 静风咒"随机池"（plan 未写） | 固定 水·风 | plan、T0 矩阵、设计表都写 水·风；海雾帷才掷第二魔素 |

## 10. shortcut 清单

| # | 限制 | 何时升级 |
|---|---|---|
| 1 | 古砖密令的"机关停"只管 `Projectile.trap` 的弹幕（飞镖、尖刺球、火焰、长矛、爆炸机关等原版机关射出的）；踩上去才伤人的方块（木刺、尖刺块）不管，别的 mod 的机关若没设 `trap` 也不管 | 手测发现缺了再加 |
| 2 | 免疫只对机关**弹幕**；机关的"火焰陷阱"等若走的不是弹幕就不覆盖（原版的都是弹幕） | 同上 |
| 3 | 神庙地利只看阵心 2×2 的背景墙是不是 87，玩家把墙拆掉就不算 | 有人钻空子时再看周围一圈 |
| 4 | 静风咒的减速区用一个普通 List，每次敌方弹幕生成时过一遍，不做空间索引（同天穹封印） | 同时的区数到几十个再改 |
| 5 | 静风咒的"无风"读 `windSpeedTarget`，不是 `windSpeedCurrent`（当前风会慢慢追目标）；刚止完风一小会儿当前风还没到 0，但目标已经是 0，游戏规则按目标算 | 手测觉得别扭时改读当前风 |
| 6 | 龙卷箭追踪的那种在死前的位置决定 386 出现在哪；`timeLeft` 减半后它可能在半路就生出龙卷，位置更靠近公爵。设计上接受（寿命也减半） | 手测发现太弱再调 |
| 7 | 石巨人头射击的第一发可能在克制传到头（每 10 刻补一次）之前射出 | 要精确时给 `CounterLinkSync` 加立刻传 |
| 8 | 扫描祭坛的记录只在本机客户端判，多人时服务器看到的研究 id 靠 `ArcanePlayer` 镜像（和别的研究一样） | — |
| 9 | 松露虫消耗 1 条（plan 的设定）。这是召公爵的唯一材料，一次布阵就少一次召唤机会 | 若手测觉得太贵，改成别的祭品，同一处 |

## 11. 没核的 / 没做的

- **全部没有进游戏**：布阵、仪式、预览的拒绝、克制（头的弹幕丢弃、龙卷箭和龙卷减半）、砖环关机关、施放者免疫、减速区、扫描祭坛解锁研究、悬停、联机路径，都只做了代码对照和反编译核对。
- 没核：`EntitySource_Parent` 就是 `GetSource_FromAI()` / `GetSource_FromThis()` 的返回值（M3 的海雾帷、毁灭者已经依赖同一点，没出过问题，但这批没实机）；`ModPlayer.CanBeHitByProjectile` 对 `trap` 弹幕确实拦得住受伤（反编译里只确认了这个钩子存在）；石巨人头 249 被 `CounterLinkSync` 补上减益的时机；`ResearchData.Tiles.TryAdd` 之后观测棱镜扫祭坛的条目是否正常显示。
- 240 Hz：没有新方块、没有悬停。两个砖环 / 静风圈都用 `Age`（`timeLeft`）和按刻的粒子，`PreDraw` 里不推进状态；未实测。
- 没有写自动测试（仓库没有测试工程）；选配方用 `tools/rite_matrix`，其余新逻辑（判断函数）都很短、只读。
- `tools\check_mods_folder.ps1` 没跑（策略禁止）；改手查，见开头。
