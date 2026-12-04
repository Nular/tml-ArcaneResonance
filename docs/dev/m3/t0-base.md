# M3 第三轮 T0：底座报告

> 条目 it_d6f59db6。基线 main `cd603f0`，直接在 main 上做，未推送，未进游戏。依据 `docs/dev/m3/round3-plan.md` 2.2、3.2、6。
> 编译一律走 `tools\build_locked.ps1`；`dotnet build` 0 错误 0 警告；已打包；`tools\check_mods_folder.ps1` 通过。

## 1. 做了什么（0-0 到 0-11）

| 项 | 结果 | 文件 |
|---|---|---|
| 0-0 编译锁 | 锁文件 `%TEMP%\ArcaneResonance.build.lock`（`CreateNew` 原子取锁，内容两行：目录、开始时间），超过 30 分钟视为失效，结束删锁，打印耗时与峰值内存；含中文，UTF-8 BOM | `tools/build_locked.ps1` |
| 0-1 K1 克制连到部件 | `CounterLinks.Register(bossType, partTypes, isPart, singlePart)`；部件来源记在 `CounterLinkOrigin`（`EntitySource_Parent`）；`CounterLinkSync` 每 10 刻把母体的克制补给缺减益的部件，并在整组减益结束时给母体记"适应" | `Content/Ritual/Counters/CounterLinks.cs` |
| 0-1 K2 瞄准选目标 | `SigilCast` 多 8 字节光标；服务器在范围内的 Boss 与 K1 部件里按到光标的距离从近到远试，同一母体只试一次；`singlePart` 的组只给瞄准的那一个部件上克制 | `SigilSystem.cs`、`SigilItemBase.cs`、`RitualMsg.cs` |
| 0-1 K3 弹幕减量或改落点 | `CounterKit.ProjectileTweak(npcType, buff, projType, dropChance, tweak)`；`CounterKitProjectiles.OnSpawn` 里先按概率走"全清"，否则调 `tweak` | `CounterKit.cs`、`CounterKitRuntime.cs` |
| 0-1 K4 事件里的秘印 | `SigilSystem.TryApplyArea(...)`（范围施加、窗口内每 `rescanEvery` 刻重扫、整次占 1 个名额、适应）；`RegisterEventCast` 让秘仪在事件期间应答秘印使用 | `SigilSystem.cs` |
| 0-2 `RiteKind` 预留 | 73–77、80–89、96 | `RiteRecipes.cs` |
| 0-3 `PickRecipe` 新顺序 | 工件 → 祭品齐全 → `CoreOk` 通过 → 去掉拒绝的 → 天时 → 地利；窄到空就跳过；新增 `RiteRecipe.Fallback`；选择逻辑抽成 `RiteDiagram.PickAmong`（不依赖游戏世界，矩阵工具直接调它） | `RiteDiagram.cs`、`RiteRecipes.cs` |
| 0-4 乘区、阶段表、回魔 | `ArcaneZones.Compose/Stage/StageCap/BodyCapNow/GearCapNow/PoolRegenNow`；`Env` 下限 −0.10；`ArcaneLimits.MaxManaRegen` 改按阶段的属性；`ManaPool.RegenPerSecond` 改属性；`GlyphPlayer` 改读 `CastBudgetRegen=2`；`SpellCaster.DamageZone`、`InlayPlayer.ModifyWeaponDamage` 改调 `Compose`；`CircleAmpGlobal` 只改注释（见 5） | 见 git |
| 0-5 `CrystalData` v2 | `Trait` 一字节、`MaxTier=4`、`MaxGrowTier=3`、网络 5 字节、存档 ver 2（`tr` 只在有特性时写）、`Equals`/哈希加 `Trait`、`WithTrait`/`WithTier`；"长满"判断（`BookCore`、`InlayGlobalItem`、`Crystals.cs` 四处）改读 `MaxGrowTier`，所以阶 1–3 行为不变 | `CrystalData.cs`、`CrystalTrait.cs` |
| 0-5 特性表 | `CrystalTrait` 枚举 + `CrystalTraits`（内部名、本地化键、图标路径、三列全部数值常量、最低阶段、阶 4 数值）；6 张图标复制到 `Content/UI/TraitMarks/T1..T6.png`；名称与三列短句写在 `Localization/*_Mods.ArcaneResonance.Traits.hjson`（中英键集一致） | `Common/Data/CrystalTrait.cs`、`Localization/*Traits.hjson` |
| 0-6 研究登记口 | `ResearchData.RegisterNote`、`RegisterUnlock`（等同 `AddUnlocks`）、`AddNpcPoints`、`AddBossClue`、`AddItemClue`；`ResearchIds.M2Prefixes` 加 10 个 M3 前缀；`Notes` 去掉 `readonly`，单条校验抽成 `ValidateNote` | `ResearchData.cs`、`ResearchIds.cs` |
| 0-7 网络号段 | 见 2；新增 `ArcanaMsg.Event/Request` 与子类型分发 | `ArcaneNet.cs`、`Content/Ritual/ArcanaNet.cs` |
| 0-8 接口桩 | `TuningTowers`、`DiscordTideState`、`GroveQuery`、`RuneNames` | 见 5 |
| 0-9 调试器 | `ArcaneDebugger.RegisterAction(name, Action<Player>)`、`Reply`；T0 登记 16 个动作 | `ArcaneDebugger.cs`、`M3DebugActions.cs` |
| 0-10 图录 | 7 个 `CodexData.M3A..G.cs`、10 个 `CodexData.M3Arcana.<名>.cs` 空方法，已接进 `Register`；`CodexEntry.TextPrefix`；`CodexText` 按页面前缀取键 | `Content/Codex/` |
| 选配方矩阵 | `tools/rite_matrix`（见 8） | |

## 2. 网络号段表

| 号 | 归属 | 现状 |
|---|---|---|
| 0–31 / 32–79 / 80–127 / 128–191 | 核心 / 研究 / 炼金 / 仪式（M1/M2 原样） | 不变 |
| 192–195 | 工具包 K1–K4 | **一个都没用**：K1、K3 不发包（减益是原版 NPC buff，由原版同步），K2 搭在 `SigilCast` 上，K4 搭在 `SigilCounter` 上。号段留着 |
| 196–199 | T2-A 调律塔、调谐池 | 预留（`ArcaneNet.TuningFirst/Last`） |
| 200–201 | T2-B 林地 | 预留（`GroveFirst/Last`） |
| 202–205 | T2-C 不谐潮 | 预留（`TideFirst/Last`） |
| 206–207 | T2-E 注魔与特性 | 预留（`CraftFirst/Last`） |
| 208–209 | T2-F 镶嵌效果 | 预留（`InlayFxFirst/Last`） |
| 210–211 | T2-G 字形 | 预留（`GlyphExFirst/Last`） |
| 212 | `ArcanaMsg.Event`（服务器 → 客户端） | 已注册（客户端收） |
| 213 | `ArcanaMsg.Request`（客户端 → 服务器） | 已注册（服务器收） |
| 214–254 | M4 / M5 | 预留（`LaterFirst/Last`） |

秘仪消息格式：`[212 或 213][RiteKind u8][子类型 u8][载荷]`。登记：`ArcanaNet.RegisterEvent/RegisterRequest(kind, subtype, handler)`，造包：`ArcanaNet.StartEvent/StartRequest(kind, subtype)`。没有登记的子类型只写一条警告日志。

线上格式有两处变化，两端要同版本：`SigilCast` 末尾多 `f32 x, f32 y`；`SigilCounter` 末尾多 `i32`（签名所属的 NPC 类型）；所有带 `CrystalData` 的包从 4 字节变 5 字节。

## 3. `RiteKind` 表（只列新增）

| 值 | 名 | 用途 | 归 |
|---|---|---|---|
| 73 | `Fuse` | 融晶 C1 | T2-E |
| 74 | `GeoFuseLight` | 地利融晶·光 C2 | T2-E |
| 75 | `GeoFuseSpirit` | 地利融晶·灵 C2 | T2-E |
| 76 | `Quench` | 淬晶 C3 | T2-E |
| 77 | `ForgeRune` | 铸符 C6 | T2-E |
| 80 | `Withering` | 世纪之花 枯荣轮转 | T1 |
| 81 | `RustRain` | 毁灭者 锈蚀雨 | T4-a |
| 82 | `GearLock` | 机械骷髅王 齿轮卡锁 | T4-a |
| 83 | `CrystalFork` | 史莱姆皇后 碎晶音叉 | T4-b |
| 84 | `DomainBasic` | 通用领域 | T4-b |
| 85 | `TwinPrism` | 双子魔眼 双镜棱光 | T5-a |
| 86 | `FalseSun` | 日食 伪日轮 | T5-a |
| 87 | `SeaVeil` | 海盗入侵 海雾帷（镇印） | T5-b |
| 88 | `CrystalGuard` | 旧日军团 守晶叠阵（镇印） | T5-b |
| 89 | `TuneToll` | 不谐潮 调律长鸣（镇印） | T5-b |
| 96 | `GroveAltar` | 林地祭坛 | T2-B |

已有：0–2 M1，8 净化，16–22 天气，32 镇渊钉，40–47 M2 秘仪，64–72 装订与开孔。未用号：78–79、90–95、97 以后（M4/M5）。

## 4. 研究 id 前缀表

写在 `ResearchIds.M2Prefixes`，各组用 `ResearchIds.RegisterM2` 登记自己目录里的常量。

| 前缀 | 用途 | 归 |
|---|---|---|
| `A.M3d.` | 二元论笔记 | T1、T2-D |
| `A.M3s.` | 印位与新字形 | T2-G |
| `B.M3h.` | 草药 | T1、T2-D |
| `B.M3x.` | 晶体与注魔 | T2-E |
| `B.M3i.` | 镶嵌效果、符文片 | T2-F |
| `B.M3e.` | 魔力池调谐、深池 | T2-A |
| `C.M3t.` | 调律塔 | T2-A |
| `C.M3g.` | 林地 | T2-B |
| `C.M3d.` | 不谐扩散与不谐潮 | T2-C |
| `C.M3r.` | M3 秘仪与镇印 | T1、T4、T5 |

笔记登记：`ResearchData.RegisterNote(note)` 追加到 `Notes` 末尾，笔记号（网络 id，一字节）＝登记顺序，两端是同一份代码所以一致。上限 254 条，超了抛异常。

## 5. 接口签名（冻结）

```csharp
// K1
CounterLinks.Register(int bossType, int[] partTypes, Func<NPC,NPC,bool> isPart = null, bool singlePart = false);
CounterLinks.RealLife(NPC boss, NPC part);  CounterLinks.SpawnedBy(NPC boss, NPC part);   // 现成的 isPart
CounterLinks.TryGetParent(NPC part, out NPC boss, out bool singlePart);
CounterLinks.GroupHasBuff(NPC boss, int buff);  CounterLinks.IsPartOf(NPC boss, NPC part);
// K2：SigilSystem.RequestCast(SigilData sigil, Vector2 aim)（SigilItemBase 传 Main.MouseWorld）
// K3
CounterKit.ProjectileTweak(int npcType, int buff, int projType, float dropChance, Action<Projectile> tweak);
// K4
SigilSystem.TryApplyArea(int repType, Vector2 center, float radius, int[] npcTypes, SigilData sigil, int owner, CounterSource src, int ticks = 0, int rescanEvery = 10);
SigilSystem.RegisterEventCast(Func<Player, SigilData, bool> handler);
// 秘仪消息
ArcanaNet.RegisterEvent/RegisterRequest(RiteKind kind, byte subtype, ArcaneNet.Handler h);  ArcanaNet.StartEvent/StartRequest(RiteKind kind, byte subtype);
// 研究
ResearchData.RegisterNote(ResearchNote note);  RegisterUnlock(string noteId, params string[] ids);
ResearchData.AddNpcPoints(int npcType, params (int aspect,int amount)[] pts);  AddBossClue(int bossType, int aspect);  AddItemClue(int itemType, int bossType, int aspect);
// 调试器
ArcaneDebugger.RegisterAction(string name, Action<Player> act);  ArcaneDebugger.Reply(Player p, string text);
// 图录
CodexEntry.TextPrefix(string group)   // 例 "M3A"：文本读 Mods.ArcaneResonance.Codex.M3A.Entries.{id}.*
// 乘区
ArcaneZones.Compose(float body, float gear, float potion, float env, bool magic);  ArcaneZones.Stage();  StageCap();  BodyCapNow();  GearCapNow();  PoolRegenNow();
ArcaneLimits.MaxManaRegen (static 属性);  ArcaneLimits.CastBudgetRegen = 2f;
// 晶体
CrystalData(int a, int b, int q, int tier, CrystalTrait trait = None);  .Trait / .TraitValue / .WithTrait(t) / .WithTier(n);  MaxTier=4, MaxGrowTier=3
// 接口桩（函数体归后面的组）
TuningTowers.TryNearest(Point tile, int range, out TowerInfo t);  TuningTowers.TendencyAt(Point cell);       // T2-A
DiscordTideState.Active / Progress / Started / Ended / Start() / SetProgress(f) / End() / Reset()            // T2-C 写，别人读
GroveQuery.InGrove(Point tile);                                                                              // T2-B
RuneNames.All / TryItemType(int index, out int type)                                                         // T2-F 定义物品，T2-E 按名字找
```

K1–K4 与 T4/T5 的衔接细节：

- `CounterLinks` 规则写部件的 NPC 类型：`CounterKit.Slow(263, buff, 0.65f)`；部件拿到的是同一个减益，所以 `CounterKit` 的规则不用改。
- `isPart` 例：钩索和手臂用 `CounterLinks.SpawnedBy`，毁灭者体节用 `CounterLinks.RealLife`。不写 `isPart` 就两种都试。
- `singlePart: true`（机械骷髅王的手臂）：K2 选中哪个部件就只给它上减益；有部件在范围内时，母体本身不当目标。
- 不 `singlePart` 的组：不管光标落在母体还是部件上，减益都先上母体，再由同步补给全部部件。
- 母体仍要用 `Signatures.Register` 登记签名（机械骷髅王 127、日食 477、海盗 491），适应记在母体的 `CounterGlobalNPC.Adapted`。
- K4：事件里的秘印由各秘仪在 `OnModLoad` 里 `RegisterEventCast`，处理函数里自己判断阵核和形，再调 `TryApplyArea`；没有登记的话行为和 M2 完全一样（没有 Boss 时秘印只有基础效果）。

## 6. 乘区与阶段表（验收 3）

公式：`魔法 = min((1+身体)(1+装备)(1+药剂), 阶段上限) × (1+环境)`，环境 ∈ [−10%, +12%]；非魔法 `min((1+装备)(1+药剂), 1.20)` 不变。

| 阶段 | `Stage()` | 阶段上限 旧→新 | 身体区 旧→新 | 装备区 旧→新 | 药剂区 | 终值最大（上限 ×1.12） | 池旁回魔 旧→新 |
|---|---|---|---|---|---|---|---|
| P0 | 0 | 1.25 → 1.25 | 25% → 25% | 12% → 12% | 8% | 1.40 | 2 → 2 |
| P1 | 1 | 1.30 → 1.30 | 25% → 25% | 12% → 12% | 8% | 1.46 | 2 → 2 |
| P2 | 2 | 1.35 → 1.35 | 25% → 25% | 12% → 12% | 8% | 1.51 | 2 → 2 |
| H1 | 3 | 1.40 → 1.40 | 25% → **26%** | 12% → 12% | 8% | 1.57 | 2 → **4** |
| H2 | 4 | 1.40 → **1.42** | 25% → **30%** | 12% → 12% | 8% | 1.59 | 2 → 4 |
| H3 | 5 | 1.45 → 1.45 | 25% → **33%** | 12% → **16%** | 8% | 1.62 | 2 → **6** |
| 教徒之后 | 6 | 1.50 → 1.50 | 25% → 33% | 12% → 16% | 8% | 1.68 | 2 → 6 |

说明：

1. 阶段上限 P0–H1 与旧代码逐档相同，只新增 H2 一档；没有任何一档下降。验收条目写的"P0–H1 各区上限相同"与计划第 6 节表里的"H1 身体 26%"互相矛盾，这里按第 6 节表和 m3-systems 5.3.1 实现（H1 身体 +1 是设计写明的"新增的提高"）；P0–P2 的各区上限与旧代码相同。当前所有身体来源之和最大 23%（研究 15＋书芯 8），所以 H1 的 26% 现在不改变任何实际伤害。
2. "教徒之后"一行：旧代码在 `downedAncientCultist/Moonlord` 给 1.50，计划表没写这一档。保持 1.50，区上限沿用 H3 的值；M4 的 H4/H5（装备 20%、药剂 10%）留到 M4。shortcut 已写在 `ArcaneZones` 注释里。
3. 环境区移出截断，下限 −0.5 → −0.10。唯一会改变现有数值的地方：灵气满额时多出的正向空间，以及灵枯加不谐的惩罚不再超过 −10%。
4. 池旁回魔按阶段；`GlyphPlayer` 的"施法返魔预算"保持常量 2（`ArcaneLimits.CastBudgetRegen`）。`ManaPool.cs` 里付池魔（`:206`）和给玩家回魔（`:389`）两处读同一个属性，数值始终相同。
5. `CircleAmpGlobal`：增幅环的加成本来就是在命中时对弹幕伤害再乘一次 `(1+b)`，环境区现在在阶段上限之外，所以结果与"放进环境区再 `Compose`"相同，不需要改代码，只把原来的 shortcut 注释改成现在的事实。`b` 仍按 `EnvCap − max(0, env)` 截。

## 7. 编译耗时与内存

`tools\build_locked.ps1` 取锁后跑 `dotnet build --no-incremental`，本机（`ArcaneResonance`，约 25 万行以内的单个 mod 项目）：

| 次 | 耗时 | dotnet 进程峰值内存合计 |
|---|---|---|
| 基线（改动前） | 3.7 s | 734 MB |
| 改动后各次 | 2.6–4.1 s | 767–1281 MB |

内存是 `dotnet`、`MSBuild`、`VBCSCompiler` 三类进程的工作集每 500 ms 采样的合计，**包含本机上其它正在跑的 dotnet 进程**（编译服务器常驻），所以是上界，不是单次编译的净占用。结论：单组编译约 3 秒、约 1 GB 以内；4 组同时排队也只是串行，不会撞内存。第二波不用拆成 2＋2。

验收 5：两个终端同时跑，第二个打印"等待编译锁（已等 0 秒），当前持有者：<目录>"，每 5 秒重试，第一个结束后才拿到锁并编译（实测等了 5 秒）。

## 8. 选配方矩阵（验收 4）

工具：`tools/rite_matrix`（独立控制台项目，不进 mod 构建）。先 `tools\build_locked.ps1` 编译 mod，再 `dotnet run --project tools\rite_matrix`，结果同时写到 `tools\rite_matrix\bin\Debug\net8.0\matrix.md`。它调用 mod 里真正的 `RiteDiagram.PickAmong`；配方是桩（M1/M2 的条件抄自代码，M3 的按计划 3.1 表），桩只在工具里，不进 mod。**T4/T5 每个 worker：把自己的配方加进 `Program.cs` 的 `domain`/`mirror` 列表，再跑一遍，把结果贴进自己的报告。**
"旧顺序"是工具里复刻的 T0 之前的步骤顺序，用来对照。

### 必测五条（全部符合期望）

| # | 情形 | 新顺序 | 旧顺序 |
|---|---|---|---|
| 1 | 土·水阵核＋重岩基座＋晴天＋只带重山印祭品 | MountainSeal ✓ | RustRain ✗ |
| 2 | 同阵核＋雨夜地下＋带锈药 | RustRain ✓ | RustRain |
| 3 | 火·律阶 3＋镜面基座＋夜晚地表＋只带镜光帷幕祭品 | MirrorVeil ✓ | TwinPrism ✗ |
| 4 | 同上＋再带光明之魂 | TwinPrism ✓ | TwinPrism |
| 5 | 任意阶 2 晶体（风·土）＋重岩基座＋只带石块和草药 | DomainBasic ✓ | DomainBasic |

第 3 条按"镜光帷幕自己的祭品"理解（玻璃 ×20、紫水晶 ×3、火·律药剂 ×1）；计划原文"只带玻璃紫水晶"漏了药剂，按字面则没有任何一条祭品齐全，就会落到阵核决定。

### 领域形：打算做的配方 × 阵核（括号为旧顺序的结果，只在不同时写）

| 打算做 | 土·水 T3 | 火·生 T3 | 生 T3 | 水·风 T3 | 乱·虚 T3 | 生·虚 T3 | 火·律 T3 | 风·土 T2 | 风 T1 | 无阵核 |
|---|---|---|---|---|---|---|---|---|---|---|
| DomainBasic | DomainBasic (旧:RustRain) | DomainBasic (旧:Hearth) | DomainBasic (旧:SleepCloud) | DomainBasic (旧:SeaVeil) | DomainBasic (旧:TuneToll) | DomainBasic (旧:Withering) | DomainBasic | DomainBasic | DomainBasic (旧:MountainSeal) | DomainBasic |
| MountainSeal | MountainSeal (旧:RustRain) | MountainSeal (旧:Hearth) | MountainSeal (旧:SleepCloud) | MountainSeal (旧:SeaVeil) | MountainSeal (旧:TuneToll) | MountainSeal (旧:Withering) | MountainSeal (旧:DomainBasic) | MountainSeal (旧:DomainBasic) | MountainSeal | MountainSeal |
| Hearth | Hearth (旧:RustRain) | Hearth | Hearth (旧:SleepCloud) | Hearth (旧:SeaVeil) | Hearth (旧:TuneToll) | Hearth (旧:Withering) | Hearth (旧:DomainBasic) | Hearth (旧:DomainBasic) | Hearth (旧:MountainSeal) | Hearth |
| SleepCloud | SleepCloud (旧:RustRain) | SleepCloud | SleepCloud | SleepCloud (旧:SeaVeil) | SleepCloud (旧:TuneToll) | SleepCloud | SleepCloud (旧:DomainBasic) | SleepCloud (旧:DomainBasic) | SleepCloud (旧:MountainSeal) | SleepCloud |
| CrimsonTide | CrimsonTide (旧:RustRain) | CrimsonTide (旧:Hearth) | CrimsonTide (旧:SleepCloud) | CrimsonTide (旧:SeaVeil) | CrimsonTide (旧:TuneToll) | CrimsonTide (旧:Withering) | CrimsonTide (旧:DomainBasic) | CrimsonTide (旧:DomainBasic) | CrimsonTide (旧:MountainSeal) | CrimsonTide |
| Withering | Withering (旧:RustRain) | Withering (旧:Hearth) | Withering (旧:SleepCloud) | Withering (旧:SeaVeil) | Withering (旧:TuneToll) | Withering | Withering (旧:DomainBasic) | Withering (旧:DomainBasic) | Withering (旧:MountainSeal) | Withering |
| RustRain | RustRain | RustRain (旧:Hearth) | RustRain (旧:SleepCloud) | RustRain (旧:SeaVeil) | RustRain (旧:TuneToll) | RustRain (旧:Withering) | RustRain (旧:DomainBasic) | RustRain (旧:DomainBasic) | RustRain (旧:MountainSeal) | RustRain |
| SeaVeil | SeaVeil (旧:RustRain) | SeaVeil (旧:Hearth) | SeaVeil (旧:SleepCloud) | SeaVeil | SeaVeil (旧:TuneToll) | SeaVeil (旧:Withering) | SeaVeil (旧:DomainBasic) | SeaVeil (旧:DomainBasic) | SeaVeil (旧:MountainSeal) | SeaVeil |
| TuneToll | TuneToll (旧:RustRain) | TuneToll (旧:Hearth) | TuneToll (旧:SleepCloud) | TuneToll (旧:SeaVeil) | TuneToll | TuneToll (旧:Withering) | TuneToll (旧:DomainBasic) | TuneToll (旧:DomainBasic) | TuneToll (旧:MountainSeal) | TuneToll |

### 镜像形

| 打算做 | 土·水 T3 | 火·生 T3 | 生 T3 | 水·风 T3 | 乱·虚 T3 | 生·虚 T3 | 火·律 T3 | 风·土 T2 | 风 T1 | 无阵核 |
|---|---|---|---|---|---|---|---|---|---|---|
| MirrorVeil | MirrorVeil | MirrorVeil | MirrorVeil | MirrorVeil | MirrorVeil (旧:TrueSight) | MirrorVeil (旧:TrueSight) | MirrorVeil (旧:TwinPrism) | MirrorVeil | MirrorVeil | MirrorVeil |
| TrueSight | TrueSight (旧:MirrorVeil) | TrueSight (旧:MirrorVeil) | TrueSight (旧:MirrorVeil) | TrueSight (旧:MirrorVeil) | TrueSight | TrueSight | TrueSight (旧:TwinPrism) | TrueSight (旧:MirrorVeil) | TrueSight (旧:MirrorVeil) | TrueSight |
| TwinPrism | TwinPrism (旧:MirrorVeil) | TwinPrism (旧:MirrorVeil) | TwinPrism (旧:MirrorVeil) | TwinPrism (旧:MirrorVeil) | TwinPrism (旧:TrueSight) | TwinPrism (旧:TrueSight) | TwinPrism | TwinPrism (旧:MirrorVeil) | TwinPrism (旧:MirrorVeil) | TwinPrism |
| FalseSun | FalseSun (旧:MirrorVeil) | FalseSun (旧:MirrorVeil) | FalseSun (旧:MirrorVeil) | FalseSun (旧:MirrorVeil) | FalseSun (旧:TrueSight) | FalseSun (旧:TrueSight) | FalseSun | FalseSun (旧:MirrorVeil) | FalseSun (旧:MirrorVeil) | FalseSun |

读法：每行都是"玩家带着这条配方自己的祭品、在它自己的天时地利下布阵"，列是阵核。**新顺序下，带齐某条配方祭品的玩家永远得到那条配方**（行名＝格内结果，无论阵核是什么；阵核不对时只出残印）。旧顺序下这会被阵核抢走（括号里的差异）。差异里没有任何一格是"新顺序选了一个玩家没带祭品的配方"。
注意：只含 M1/M2 配方时，差异只出现在"带的是 A 的祭品、阵核却只被 B 接受"这一类格；旧顺序会选 B，随后因为玩家没有 B 的祭品被 `NoOfferings` 挡下，等于布不出阵，所以新顺序是纠正，不是退化。

## 9. 验收逐条

| # | 条目 | 结果 |
|---|---|---|
| 1 | 编译 0 错误 0 警告 | 通过（`build_locked.ps1`，最后一次 0 警告 0 错误） |
| 2 | M2 克制规则在新工具包下行为不变 | 通过（代码对照）。`CounterKit.Slow/ProjectileBlock/SummonBlock/Reveal/Mark/HasRules` 的签名一个字没改，调用点（`HearthRite`、`SleepCloudRite`、`RequiemRite`、`TrueSightRite`、`VeinChainRite`、`CommonRegistries`）都没动；`SigilSystem.TryApplyCounter` 签名不变，`BrokenPath`/`CrimsonTide`/`AbyssNail` 镇印调用点没动；T0 没有登记任何 `CounterLinks`，所以新增的分支都不会触发。**会变的三处**：① 同时有多个 Boss 在范围内时，试的顺序由"数组顺序"变成"离光标近的先试"（单个 Boss 不变）；② `SigilCounter` 包多 4 字节，两端同版本；③ 选配方顺序（第 8 节），M1/M2 配方在祭品齐全时不会再被别的阵核抢走。未在游戏里实测 |
| 3 | 乘区 P0–H1 的 `StageCap` 与各区上限与旧代码相同；列第 6.1 表 | 阶段上限相同；区上限 P0–P2 相同，H1 身体按设计 +1（见第 6 节说明 1）。表见第 6 节，含"终值最大"列 |
| 4 | 选配方矩阵 | 通过（第 8 节，必测五条全部符合期望） |
| 5 | `build_locked.ps1` 两个终端同时跑，第二个等第一个结束 | 通过（第 7 节） |

## 10. 偏差、shortcut 与没核的

偏差（都是实现细节，没有改设计）：

1. `TryApplyArea` 比计划多了第一个参数 `repType`：计划写"签名登记在代表母体上（海盗＝荷兰人 491），目标是炮 492"，签名查找需要代表类型，而 `npcTypes` 里没有它。`ticks` 默认 0（取签名长度并按难度缩放）。
2. K4 的"事件里也能进入"：做成 `RegisterEventCast` 的处理函数，没有处理函数时与 M2 完全相同。没有把有签名的事件怪（如哥布林术士）一律当候选，那样会让 M2 事件里的秘印行为变化。
3. `singlePart` 是 `CounterLinks.Register` 的可选第四参数：机械骷髅王"只给瞄准的那只手臂"需要它，毁灭者、世纪花则要全组。
4. `RiteRecipe.Fallback` 与 `RiteDiagram.PickAmong` 是新增的：计划要求"通用领域最后注册"，但 T4-b 与 T5-b 的注册先后没法保证，所以由 `Fallback` 保证它只在别的配方都被排除后才被选；T4-b 给通用领域设 `Fallback = true` 即可。
5. K1–K4 的 192–195 号没有用到（见第 2 节）。
6. 特性文本：名称和三列短句我先写了一份最小的 `Traits.hjson`，T2-E/T2-F 可以改措辞，但键名不要动。
7. `docs/art/m3/manifest.md` 里 6 张特性图标的"已接入"状态没有改（美术会话的文件）；复制到了 `Content/UI/TraitMarks/T1..T6.png`。

shortcut：

- 编译内存是三类进程工作集的合计，包含本机其它 dotnet 进程（`build_locked.ps1` 注释里写了，要精确值改用 Job Object）。
- `SigilSystem` 的区域适应集合在每次"战斗键"变化（Boss 或事件开始、结束）时清空，不按事件类型分。
- `CounterLinks.TryGetParent` 对每个部件类型的 NPC 扫一遍 `Main.npc`，只在秘印使用与同步里调用，部件类型很少，没有缓存。
- `ArcanaBossCap` 没有改：机械骷髅王手臂、世纪花钩索不是 Boss NPC，基础效果对它们不受 6% 上限限制（M2 的骷髅王手臂本来就这样）。要不要把 K1 部件算进母体的预算，T4-a 决定。
- 调试器登记动作的名字是直接显示的字符串，没有本地化。

没核的：

- 没有进游戏：`TextPrefix` 的两份同根文件加载，只读了 `LocalizationLoader.TryGetCultureAndPrefixFromPath` 的反编译（前缀取自文件名，每个文件独立加前缀，`...Codex.hjson` 与 `...Codex.M3A.hjson` 不会冲突），没有实际加载过。
- `DD2Event.StartInvasion()`（旧日军团）、`Main.StartInvasion(InvasionID.PirateInvasion)`、`NPC.SpawnOnPlayer` 的调试动作只确认了能编译，没有运行。
- 联机路径（`SigilCast` 新字段、`ArcanaMsg`）没有两端实测。
