# M4 T0 底座报告

> 条目 it_e307f2c9。集成者在 main 上做，基线 `2e57235`。代码提交 `aa49089`（前缀 `M4-T0：`），矩阵与报告在随后的提交里。
> 依据：`docs/dev/m4/plan.md` 2.1、2.2（0-1 到 0-18、T0 验收 1–12）、第 8 节评审修订；`docs/design/m4-systems.md` 2.4、4、5、10.1、11.1；`docs/dev/m4/plan-review.md` 必改 M1–M11。
> 没有进游戏：这份环境只能编译和跑游戏外的小程序。下面每条验收都写清"游戏外跑过"、"只读了代码"还是"要进游戏"。

目录：1 做了什么 ｜ 2 号段表 ｜ 3 RiteKind 表 ｜ 4 GlyphId 表 ｜ 5 前缀表 ｜ 6 接口签名 ｜ 7 选配方矩阵 ｜ 8 验收 1–12 ｜ 9 改了 M1–M3 哪里（前后对照）｜ 10 偏离 ｜ 11 需集成 ｜ 12 shortcut 与没查的

---

## 1. 做了什么

| 计划项 | 状态 | 主要文件 |
|---|---|---|
| 0-1 阶段表拆 H4/H5 | 做完 | `Common/Players/ArcaneZones.cs` |
| 0-2 `RiteKind` 一次预留，`RitePartKind` 加两项 | 做完 | `Content/Ritual/RiteRecipes.cs`、`RiteDiagram.cs` |
| 0-3 网络号段 | 做完 | `Common/Net/ArcaneNet.cs` |
| 0-4 `CrystalData` v3 与所有读点 | 做完 | `Common/Data/CrystalData.cs` 等，逐点见 8.9 |
| 0-5 以太登记 | 做完（第 18 帧是占位图） | `Common/Aspects/AspectRegistry.cs`、`AspectTree.cs`、`Content/UI/Aspects.png` |
| 0-6 字形 id 预留 | 做完 | `Common/Casting/Glyph.cs` |
| 0-7 洞见接口桩 | 做完 | `Common/Players/InsightApi.cs` |
| 0-8 共用上限累加器 | 做完 | `Common/Players/LimitAccumulator.cs` + 迁移 4 个文件 |
| 0-9 学者传闻登记口 | 做完 | `Content/Npcs/ScholarRumors.cs`、`ScholarNPC.cs` |
| 0-10 月亮事件位、四柱不占全队计数 | 做完 | `Content/Ritual/SigilSystem.cs` |
| 0-11 调试器 | 做完 | `Content/Debug/M4DebugActions.cs`、`M3DebugActions.cs` |
| 0-12 图录空文件、`codex_check.py` | 做完 | `Content/Codex/CodexData.M4*.cs`（19 个）、`tools/codex_check.py` |
| 0-13 研究前缀、`M4Ids` | 做完 | `Common/Research/ResearchIds.cs`、`M4Ids.cs` |
| 0-14 "符文片"改"铭片" | 做完（只改中文显示文本） | 3 个 zh hjson |
| 0-15 选配方矩阵 | 做完，0 ✗ | `tools/rite_matrix/Program.cs`、`docs/dev/m4/t0-matrix.md` |
| 0-16 两个回调口与别名 | 做完 | `Content/Research/ResearchData.cs`、`ScanTargets.cs`、`ObservationPrism.cs`、`ResearchTable.cs`、`ResearchHooks.cs`、`Content/Codex/CodexIndex.cs` |
| 0-17 `GenericCoreOk` | 做完 | `Content/Ritual/Arcana/Shared/GenericCore.cs`、`DomainRite.cs` |
| 0-18 提交、打包、检查、报告 | 做完 | 本文；`check_mods_folder.ps1` 通过 |

编译：`powershell -ExecutionPolicy Bypass -File tools\build_locked.ps1`，0 错误、0 警告（`已成功生成`，退出码 0）。打包后 `Mods\ArcaneResonance.tmod` 时间戳 2026-12-05 00:15:23，`check_mods_folder.ps1` 输出 "OK：Mods 目录没有发现疑似误打包的 tmod"。

---

## 2. 网络号段（`ArcaneNet`）

| 号 | 常量 | 归 | 用途 |
|---|---|---|---|
| 212–213 | `ArcanaEventId`、`ArcanaRequestId`（M3 已有） | 13 个 M4 秘仪共用，各自带 `RiteKind` 和子类型 | 不另占号 |
| 214–215 | `InsightFirst/Last` | T2-A | 洞见、禁忌字形代价 |
| 216–217 | `UltimateFirst/Last` | T2-B | 终极字形、吞池 `PoolPay`（不叫 `PoolDraw`） |
| 218–219 | `CauldronFirst/Last` | T2-C | 贤者之釜（点金请求、确认） |
| 220–222 | `NodeMoveFirst/Last` | T2-D | 220 节点移植、221 立枢、222 天穹仪式 |
| 223 | `AccessoryFirst/Last` | T2-E | 饰品（预留，可不用） |
| 224 | `StarForgeFirst/Last` | T2-F | 星核与铸终 |
| 225–254 | `M5First/Last` | M5 | 空着 |

`LaterFirst/LaterLast`（214–254）原样保留。

## 3. `RiteKind` 表（`byte`，只追加）

| 号 | 名 | 秘仪 / 仪式 | 归 |
|---|---|---|---|
| 90 | `NodeCreate` | 立枢 | T2-D |
| 91 | `CallMeteor` | 唤陨 | T2-D |
| 92 | `StarShower` | 星雨 | T2-D |
| 93 | `FinalMoon` | 终月 | T2-D |
| 94 | `StarCore` | 星核（C7） | T1 |
| 95 | `Rebind8` | 精粹阶重装订（**不许用 `Build` 的号公式，会算出 73**） | T2-F |
| 98 | `ForgeUltSolar` | 铸终·日耀 | T2-F |
| 99 | `ForgeUltVortex` | 铸终·星旋 | T2-F |
| 100 | `ForgeUltNebula` | 铸终·星云 | T2-F |
| 101 | `ForgeUltStardust` | 铸终·星尘 | T2-F |
| 102–103 | — | 空着 | — |
| 104 | `GolemBrickWrit` | 古砖密令（石巨人） | T4-a |
| 105 | `StillWind` | 静风咒（猪龙鱼公爵） | T4-a |
| 106 | `TwilightVeil` | 暮帘（光之女皇） | T4-b |
| 107 | `TrueNameSong` | 真名点唱（拜月教徒） | T4-b |
| 108 | `SkySeal` | 天穹封印（月亮领主） | T1 |
| 109 | `WetWoodCurse` | 湿木咒（南瓜月） | T5-a |
| 110 | `FrostHearth` | 炉心（霜月，镇印） | T5-a |
| 111 | `MagnetChaosWard` | 磁乱结界（火星暴乱，镇印） | T5-a |
| 112 | `PillarSolar` | 四柱共振·日耀 | T5-b |
| 113 | `PillarVortex` | 四柱共振·星旋 | T5-b |
| 114 | `PillarNebula` | 四柱共振·星云 | T5-b |
| 115 | `PillarStardust` | 四柱共振·星尘 | T1 |
| 116 | `BindBasic` | 通用封锁 | T5-b |
| 117 | `MirrorBasic` | 通用镜像 | T5-c |
| 118 | `AnchorBasic` | 通用锚定 | T5-c |
| 119 | `SummonBasic` | 通用唤引 | T5-c |
| 120–127 | — | 留给 M5 | — |

`RitePartKind` 追加：`SummonBell`（唤引铃座，T1 做物品和方块）、`SkyDial`（天穹盘，T2-D）。

## 4. `GlyphId` 表（6 位，63＝`None`）

| id | 名 | 中文 | 类 | 归 |
|---|---|---|---|---|
| 49 | `Sunfall` | 焚日 | 终极（印位） | T2-B |
| 50 | `Starshatter` | 碎星 | 终极 | T2-B |
| 51 | `NebulaFall` | 星云坠 | 终极 | T2-B |
| 52 | `Starfall` | 星陨 | 终极 | T2-B |
| 53 | `PoolSwallow` | 吞池 | 印位 | T2-B |
| 54 | `Rewind` | 逆时 | 禁忌（诵） | T2-B |
| 55 | `VoidStep` | 虚步 | 禁忌（形） | T2-B |
| 56 | `Blindcrowd` | 群盲 | 禁忌（效） | T2-B |
| 57 | `SoulEat` | 噬灵 | 禁忌（效） | T2-B |
| 58 | `Eclipse` | 星蚀 | 禁忌（形） | T2-B |
| 59 | `NameSeal` | 名之缄 | 禁忌（印） | T2-B |
| 60–62 | — | 空着 | — | — |

只加了枚举和 `GlyphDef.Forbidden`、`GlyphDef.Ultimate`（`init`，默认 false），**没有加定义行**，所以 `GlyphTable.Get(id)` 对这些 id 返回 null，直到 T2-B 补行。已确认没有代码对 0–62 逐个取定义后直接解引用（`GlyphAssemblyUI.BuildPalette` 先判 null；`GlyphPlayer.BodyBonus` 只循环前 25 个）。

## 5. 前缀表

研究 id 前缀（`ResearchIds.M2Prefixes` 追加）：

| 前缀 | 归 | 内容 |
|---|---|---|
| `A.M4i.` | T2-A、T2-B | 洞见与禁忌（5 张笔记、6 个禁忌字形） |
| `A.M4u.` | T2-B | 终极字形与吞池 |
| `A.M4b.` | T2-F | 金阶、精粹阶笔记 |
| `B.M4p.` | T2-C | 贤者之釜、清明剂、天穹药剂 |
| `B.M4x.` | T1、T2-F | 星核、以太晶 |
| `B.M4e.` | T2-E | 饰品 |
| `C.M4n.` | T2-D | 节点 |
| `C.M4s.` | T2-D | 天穹仪式 |
| `C.M4r.` | T1、T4、T5 | 秘仪 |

跨组用的具体 id 冻结在 `Common/Research/M4Ids.cs`：`NoteVeil/Blind/SoulEat/Eclipse/NameSeal`（`A.M4i.Note.*`）、六个禁忌字形 `GlyphRewind…GlyphNameSeal`（`A.M4i.Glyph.*`）、`GlyphPoolSwallow/Sunfall/Starshatter/NebulaFall/Starfall`（`A.M4u.Glyph.*`）、`RecipeClarity`、`RecipeCelestial`（`B.M4p.Recipe.*`）、`NoteStarCore`（`B.M4x.Note.StarCore`），加数组 `ForbiddenNotes`、`All`。常量只是字符串，登记仍由各自的组调 `ResearchIds.RegisterM2`。

图录：空文件 `CodexData.M4A.cs`…`M4F.cs`（方法 `M4A()`…`M4F()`，`TextPrefix` 同名）和 13 个 `CodexData.M4Arcana.<名>.cs`（方法 `M4Arcana<名>()`）：`SkySeal`、`PillarResonance`、`Golem`、`Duke`、`Empress`、`Cultist`、`Pumpkin`、`Frost`、`Martian`、`BasicBind`、`BasicMirror`、`BasicAnchor`、`BasicSummon`。都已接进 `CodexData.Register`。文本文件 `Localization/*_Mods.ArcaneResonance.Codex.<前缀>.hjson` 由各组自己建。

## 6. 接口签名

```csharp
// 洞见（函数体归 T2-A）
public static class InsightApi {
    public const int TierStill = 0, TierHearing = 1, TierSeeing = 2, TierOverflow = 3;
    public static event Action<Player, int> TierChanged;
    public static int Get(Player player);                         // 桩：0
    public static void Add(Player player, float amount, InsightSource src); // 桩：不做事
    public static int Tier(Player player);                        // 桩：0
    internal static void RaiseTierChanged(Player player, int tier);
}
public enum InsightSource : byte { Note, Scan, Glyph, Decay, Debug }

// 共用上限累加器（ModPlayer；player.Limits() 取）
public sealed class LimitAccumulator : ModPlayer {
    public void AddDamageReduction(float fraction);   // PostUpdateEquips；总和夹到 ArcaneLimits.MaxDamageReduction()
    public void AddMoveSpeed(float fraction);         // PostUpdateEquips；夹 20%
    public void AddLifeRegen(float perSecond);        // UpdateLifeRegen；夹 4/秒，内部乘 2 成半点
    public void AddManaCut(float fraction);           // 每刻来源（吞池、池心坠）；相乘合成，不写任何字段
    public void SetCastManaCut(float fraction);       // 正在算价的这一发的减免（书芯与池调谐取大者，M3 原样）
    public float ManaCutNow { get; }                  // 相乘合成后夹 35%；唯一读点是 SpellCaster
    public float DamageReductionNow, MoveSpeedNow, LifeRegenNow { get; }
}

// 学者传闻
public static class ScholarRumors {
    public static void Register(string key, Func<bool> when, int weight = 1); // key = "Line.X"（Research.Scholar.*）或 "Mods." 开头的完整本地化键
    public static void RegisterBoss(Func<int> npcType, Func<bool> down);      // 加进"下一个未知签名"的传闻链，排在 M3 那些之后
    public static int Count { get; }
    public static List<string> Lines();  public static List<string> ActiveKeys();
}

// 四柱（SigilSystem）
public static readonly int[] PillarTypes;                                     // 日耀、星旋、星云、星尘
public const int MoonEventBit = 128;                                          // EventMask 的月亮事件位
public static void RegisterPillarCast(Func<Player, SigilData, bool> handler); // 月亮事件里先于全队计数被调用
public static NPC NearestPillar(Player player, Vector2 aim);
public static bool TryApplyPillar(NPC tower, SigilData sigil, int owner);     // 不读、不加 teamCounters；每柱每次事件 1 次
public static bool PillarCountered(NPC tower);  public static int TeamCountersUsed { get; }

// 签名
public static void Signatures.RegisterStub(int npcType, Signature sig);       // 已有则忽略；之后真 Register 同一个 NPC 会替换桩而不是抛错

// 研究
public static void ResearchData.OnFirstScan(Action<Player, int, bool> handler);   // (玩家, NPC 或物品 type, 是不是 NPC)；某物首次扫描（该池次数为 0）时
public static void ResearchData.OnNoteComplete(Action<Player, string> handler);   // (玩家, 笔记 id)；研究桌完成笔记时
// ScanTarget 多了可选字段 Type（NPC、掉落物有值，其余 -1）

// 图录别名（中文）
public static void CodexIndex.RegisterAlias(string entryId, params string[] zh);

// 通用秘印阵核
public static bool GenericCore.GenericCoreOk(CrystalData core, RiteForm form, RitePartKind part);
public static bool GenericCore.GenericCoreOk(RiteCoreTE te, RiteForm form, RitePartKind part);

// 晶体
CrystalData(int a, int b, int quality, int tier, CrystalTrait trait = None, int aspectC = None)
byte AspectC { get; }  bool IsStarCore { get; }

// ArcaneZones（5 个数组各 8 项）
static float PotionCapNow();   // 新；PotionCap 常量删除
```

---

## 7. 选配方矩阵

完整输出：`docs/dev/m4/t0-matrix.md`（`dotnet run --project tools\rite_matrix`）。

- **必测情形 1–45（M1–M3，旧）和新增 46–67：全部 ✓，0 ✗。** 每一格同时看"新顺序"和"反注册顺序"两种加载顺序。
- 桩配方加到的同形表：封锁形（M2 3 条、M3 2 条、新增天穹封印、古砖密令、磁乱结界、通用封锁）；领域形（M1–M3 9 条、新增静风咒、暮帘、炉心）；唤引形（全新 6 条：真名点唱、四柱 ×4、通用唤引）；镜像形（加通用镜像）；爆发形（加湿木咒）；锚定形（新表：镇渊钉、立枢、通用锚定）。矩阵的阵核列加了两颗星核晶（虚·律·乱、火·土·律）；七曜台格里星核晶没有被任何制作类仪式选中（融晶、地利融晶、淬晶、铸符的阵核都过 `IsPlain3`，铸符另外直接拒）。
- **评审 S6 那一格（阵核 水·风、重岩基座、两边祭品都不带），静风咒的天时设成"无风"后：**

| 无风 | 雨 | 地点 | 静风咒先注册 | 海雾帷先注册 | 结论 |
|---|---|---|---|---|---|
| 是 | 是 | 海洋 | 静风咒 | 海雾帷 | ⚠ 顺序相关（两边天时都满足、地利也都满足） |
| 是 | 是 | 内陆 | 海雾帷 | 海雾帷 | 确定 |
| 是 | 否 | 海洋 / 内陆 | 静风咒 | 静风咒 | 确定 |
| 否 | 是 | 海洋 / 内陆 | 海雾帷 | 海雾帷 | 确定 |
| 否 | 否 | 海洋 | 静风咒 | 海雾帷 | ⚠ 顺序相关（两边天时都不满足、地利都满足） |
| 否 | 否 | 内陆 | 海雾帷 | 海雾帷 | 确定 |

  6 种世界里 6 种确定，**还剩 2 种顺序相关：在海洋边、两边祭品都不带时，无风且下雨，或无风也没雨**。这两格不是 ✗（没有哪个结果是错的，只是选哪个取决于谁先登记）。建议 T4-a 的静风咒把地利收窄成"海洋且不在雨里"（或把天时写成 `windless && !raining`），这样第一行也确定。只靠"无风必须满足"不够。
- **新发现的另一个顺序相关格**：唤引形上 真名点唱 与 四柱·星尘 共用 律·虚，两套祭品都带、人在地牢里时，选哪个取决于注册顺序（地表则确定是星尘柱，因为点唱要地牢）。正常玩法两套祭品不会同时在包里。T4-b 的真名点唱建议把"起阵人真名书教徒页亮一半"也放进阵核之外的选择条件，或在祭品里放一件只有它要的物品（真名之书）。
- 矩阵里 `GenericCoreOk` 是桩（和真代码同样的规则：阶 ≥ 2、没有同基座别的配方的 `CoreOk` 接受）。真代码要启动整套 mod 才能跑（`RiteRecipes.All` 要 TileType），所以验收 12 的"通用领域结果不变"在矩阵里是桩的结果；真代码是把 `DomainRite.CoreOk` 原样搬出来，唯一的差别是"其他配方"的过滤从 `r.Kind != DomainBasic && !r.Fallback` 变成 `!r.Fallback`（`DomainBasic` 本身是 Fallback，结果相同）。

---

## 8. 验收 1–12 逐条

标记：**✓ 游戏外跑过**＝在矩阵程序里实际运行（`tools/rite_matrix`，输出在 `t0-matrix.md` 末尾的"游戏外检查"表）；**✓ 读代码**＝只对照了代码；**待游戏**＝需要进游戏手点，调试器动作已备好。

| # | 验收 | 结果 |
|---|---|---|
| 1 | 编译 0 错 0 警告 | ✓ `build_locked.ps1` 退出码 0，无 `error CS`、无 warning（中间有一条 `ChangeMagicNumberToID` 提示，已改） |
| 2 | P0–H3 旧值逐档不变；H4、H5 按 11.1；列表 | ✓ 游戏外跑过：五个数组都是 8 项；P0–H3 与旧代码逐项比对相同。H4：阶段 1.50、身体 33%、装备 20%、药剂 10%、回魔 6。H5：阶段 1.55、身体 33%、装备 20%、药剂 10%、回魔 8。`Stage()` 的分档逻辑（`downedMoonlord`→7，`downedAncientCultist`→6）✓ 读代码 |
| 3 | 旧档晶体读成 `AspectC=None`；`Equals`、堆叠、网络往返不变；星核晶对月总签名 `Match`＝3 | ✓ 游戏外跑过：v2 存档（无 `c` 键）读出的 `AspectC` 是 None 且与原晶体相等；星核晶存读档往返相等；网络 6 字节往返相等；堆叠：星核晶 ≠ 同 A、B 的两槽晶体；`Signatures.Match(虚·律·乱 签名, 星核晶)`＝3，虚·律双晶＝2，虚晶＝1。（魔素表在矩阵里用反射灌入，真实登记要进游戏看。）"调试器种一颗星核晶"待游戏：动作"晶体：第三魔素 +1"、"晶体：给一颗"已备好 |
| 4 | 镶嵌 G3/G4/G5/R5 改走累加器后数值不变 | ✓ 读代码：只有一个来源时 `clamp(x)` 等价于原来的 `clamp(x)` 后直接加（给出前后对照见第 9 节）；多个来源时按设计改成共用一个上限。待游戏：用调试器"镶嵌全套"看一次 |
| 5 | M3 的 10 个与 M2 的 9 个秘仪在新 `EventMask` 下行为不变；学者传闻挪成登记后条数与条件不变 | ✓ 读代码：`EventMask` 只追加一个位（128），其它位原样；唯一变化是月亮事件期间 `fightKey` 变、镇印在月亮事件里开始起作用（原来月亮事件里 `fightActive` 为假），见第 9 节。✓ 游戏外跑过：`ScholarRumorSystem.OnModLoad` 登记后 `ScholarRumors.Count`＝8（M3 的 `Lines()` 也是 2 条常驻、5 条按进度互斥、1 条真名书）；重复 key 抛错。逐条件对照在第 9 节。待游戏：对学者说话看条数 |
| 6 | 矩阵 0 ✗；"报告会选哪条配方"在重山印、镜光帷幕、通用领域三处输出和矩阵一致 | ✓ 矩阵 0 ✗。动作"报告：站在阵心，说出会选哪条配方"已做：逐步打印每一步剩下的候选，最后打印真正的 `PickRecipe` 结果，两者不同就写"不一致！"。待游戏 |
| 7 | `codex_check.py` 对 main 不报 M3 页"不属于任何页" | ✓ 游戏外跑过：`python tools/codex_check.py` 155 页、12 类、1074 个 zh 键与 1074 个 en 键，**0 个 ERROR**（脚本现在读每页 `TextPrefix` 指向的组文件，并报没有任何页点名的组文件） |
| 8 | 调试器设月总已击败后，施法和原版魔法武器伤害结算不抛；`StageCap/BodyCapNow/GearCapNow/PotionCapNow/PoolRegenNow` 在索引 7 都有值 | ✓ 读代码＋游戏外：五个数组索引 7 都有值（见验收 2）。动作"M4 进度：月亮领主（开/关）"已备好。待游戏 |
| 9 | 星核晶经存读档、堆叠、网络往返、放进七曜台阵心后仍是三魔素；放进融晶、淬晶、地利融晶、铸符的工件槽和调律塔晶体槽都被拒 | ✓ 游戏外跑过：存读档、网络、堆叠（同 3）；`IsPlain3` 拒收；`TryFuse` 两个方向都拒；`RuneCoreOk` 六种符文都拒；`InlayPiece.OfCrystal` 拒收。✓ 读代码：七曜台阵核走 `RitualNet.InsertCore`→`CrystalData.Read`，`RiteCoreTE` 存档走 `CrystalData.Save/Load`（都带 C）；调律塔和魔力池调谐槽在 `TuningNet` 客户端和服务器两处都拒。待游戏：放进七曜台看 |
| 10 | 法阵减伤＋坚壁同时生效被 `MaxDamageReduction` 截住；耗魔减免只有 `SpellCaster` 一处读 `ManaCutNow` | ✓ 读代码：`git grep ManaCutNow` 只有 `SpellCaster.cs`（和累加器自己）；`endurance +=`、`moveSpeed +=` 只剩 `LimitAccumulator` 和 `AbyssBand`（后者是镇印的短效果，设计说不计入）。前后对照第 9 节。待游戏 |
| 11 | 单人开月亮事件，对四根柱各放一枚桩共振秘印，四次都进 `TryApplyPillar` 并生效；对 Boss 的全队计数不受影响 | 做完、待游戏：动作"事件：月亮事件"开事件（四根柱在头顶），动作"柱：对四根天界柱各放一枚桩共振秘印"走真实的 `ServerCast`（先于全队计数的柱路径），逐根报告结果和"全队计数 前→后（应不变）"。读代码：`TryApplyPillar` 不读也不加 `teamCounters`；`ServerCast` 里柱路径在 `teamCounters >= TeamCounterCap` 之前 |
| 12 | `GenericCoreOk` 接入后通用领域在矩阵里的结果不变 | ✓ 矩阵（桩）全部不变（情形 5、11、12、16、17 与旧结果一致）；真代码见第 7 节末说明 |

---

## 9. 改了 M1–M3 哪里（前后对照）

| 位置 | 之前 | 之后 | 可见变化 |
|---|---|---|---|
| `ArcaneZones.Stage()` | 教徒后**或**月后 → 6 | 月后 → 7；教徒后 → 6 | P0–H3 无变化；H4 起区上限变（装备 20%、药剂 10%），月后另有阶段上限 1.55、回魔 8（这是设计要的） |
| `PotionCap` 常量 0.08 | 常量 | `PotionCapNow()`：P0–H3 仍 0.08，H4 起 0.10 | 无（P0–H3） |
| 镶嵌 坚壁（G3）、字形法阵 减伤 | 各自夹到 `MaxDamageReduction()` 再加到 `endurance` | 都 `AddDamageReduction(原始值)`，总和夹一次，只把新增的部分写进 `endurance` | 例：H3 上限 12%，法阵 8% ＋ 三孔都是坚壁 9% ＝ 原来 17%（各夹各的，坚壁 9% 在 12% 内，法阵 8% 在 12% 内），现在 12%。单个来源或总和不超上限时完全相同 |
| 镶嵌 疾行（G4）、荆刺回血（R5）、字形法阵 回血 | 各自夹后加 | 同上（移速夹 20%，回血夹 4/秒，`AddLifeRegen` 内部乘 2 成半点，`(int)(clamp×2)`） | 同上 |
| `SpellCaster.CoreCut` 和 `ManaCost(chain,…)` | `ClampManaCut(cut)` | `SetCastManaCut(cut)` 后读 `ManaCutNow`；没有每刻来源时和原来逐位相同（`keep == 1` 时直通） | 无（现在没有每刻来源） |
| `SigilSystem.EventMask()` | 7 个位 | 加 128＝月亮事件（`NPC.LunarApocalypseIsUp`） | 月亮事件期间 `fightKey` 变：全队计数在事件开始和结束时清零；**镇印（wards）在月亮事件里开始被当作"战斗中"**（原来没有）。M2、M3 的 Boss 战和事件不受影响 |
| `ScholarNPC.Lines()` | 写死的 if / else if | `ScholarRumors.Lines()`，M3 的 8 条由 `ScholarRumorSystem` 登记，条件逐条等价：Any1、Any2 常驻；Early＝¬击败克眼；Eye＝克眼∧¬世界吞噬/克脑；Evil＝前两者∧¬骷髅王；Skeletron＝三者∧¬肉山后；Hardmode＝三者∧肉山后；Book＝克眼∧身上没有真名之书 | 无 |
| `DomainRite.CoreOk` | 内联实现 | 调 `GenericCore.GenericCoreOk(core, Domain, StonePedestal)` | 无 |
| `Signatures.Match` | 总展开成基础魔素，最多 3 个 | 星核晶直接取三槽；其余原样 | 无（M3 没有星核晶） |
| `SleepCloud / TrueSight / VeinChain` 的 `HasBase` | 查 A、B | 查 A、B、C | 无（M3 没有第三槽） |
| `CrystalCraft.IsPlain3 / TryFuse / RuneCoreOk`、铸符 `CoreOk` | — | 拒星核晶 | 无 |
| `InlayPiece.OfCrystal`、`TuningNet`（塔和池的调谐槽） | — | 拒星核晶 | 无 |
| `CrystalData` 存档 / 网络 | v2，5 字节 | v3，6 字节；存档键 `c` 只在有值时写 | **网络格式变了**：旧版客户端连新版服务器会读错。开发期两边同版本，不处理 |
| `ResearchPanel.GemFrames` 17 → 18、`Aspects.png` 加第 18 帧 | — | 占位图（光的那帧调了色） | 魔素条里多一个以太（`Count` 17 → 18），月后才能合成 |
| `ScanTarget` 加可选 `Type` | — | — | 无 |
| 中文显示名"符文片" → "铭片" | | `zh-Hans_…Codex.M3E.hjson`（5 处）、`…Codex.M3F.hjson`（4 处）、`…M3F.hjson`（7 处：`RuneSlot` 一条、六个物品名 `晶泪/双瞳/锈蚀/卡榫/荆刺/古砖铭片`）| 内部名、类名、研究 id 不动。`InlayDebug.cs` 里一句调试回复还写"符文片"，没改 |

---

## 10. 偏离

计划写错或做不到的地方，按最接近本意的方式做。

1. **累加器写字段的时机**：计划写"`PostUpdateEquips` 末尾按各夹一次后写回"。多个 `ModPlayer` 的 `PostUpdateEquips` 先后顺序不可控，末尾钩子拿不到后面的加数。改成：每次 `AddX` 立刻把"夹之后的新总数减旧总数"这一差写进 `endurance`/`moveSpeed`/`lifeRegen`，结果与顺序无关，等价于"夹一次"。
2. **耗魔减免**：计划写 `BookCore.cs`、`DeepPool.cs` 的调用点迁移。这两个文件只返回一个分数（调用方自己夹），真正的读点是 `SpellCaster.CoreCut`，所以只改了 `SpellCaster`，两个文件没动。书芯和池调谐在 M3 是"取大者"，保持原样（先取大者再 `SetCastManaCut`）；吞池、池心坠以后调 `AddManaCut`，与它相乘合成。
3. **`GenericCoreOk` 的签名**：计划是 `(RiteCoreTE te, RiteForm form)`。实际要知道"哪个基座"才能排除"同基座别的配方的阵核"，所以是 `(core 或 te, RiteForm form, RitePartKind part)`。
4. **"`Inlayable` 拒收星核晶"**：`InlayGlobalItem.Inlayable` 判断的是武器，不是晶体。拒收做在 `InlayPiece.OfCrystal`（镶嵌件的唯一入口）。
5. **调律塔晶体槽之外也拒了魔力池调谐槽**（`TuningNet`，客户端和服务器）：池调谐按魔素挂效果，三魔素晶体会多拿一份。
6. **`SigilSystem` 多了几个入口**：`RegisterPillarCast`、`NearestPillar`、`PillarTypes`、`MoonEventBit`、`TeamCountersUsed`、`DebugCast`。计划只写了 `TryApplyPillar`，但 `ServerCast` 开头的全队计数检查会在 `TryApplyPillar` 被调到之前就把第二根柱拒了，所以必须有一个先于全队计数的入口。
7. **`Signatures.RegisterStub` 和四根柱的桩签名**：验收 11 要对四根柱放桩秘印，而 `CounterGlobalNPC` 只挂在 OnModLoad 时已有签名的 NPC 上。`M4DebugActions` 用 `RegisterStub` 登记四根柱的桩签名（日耀 火·律、星旋 风·律、星云 乱·虚、星尘 律·虚，唤引形），T1/T5-b 直接 `Signatures.Register` 即可替换，不用先删。桩签名不影响玩法：没有唤引形的秘印物品。`M4DebugActions` 还登记了一个桩柱处理函数，只在调试动作运行期间生效。
8. **`ScholarRumors.RegisterBoss`**（计划没写）：T4/T5 的新 Boss 要进"学者传闻"那条链，而 `ScholarNPC.cs` 是冻结文件，所以加了这个口。
9. **`CrystalData` 内部把第三槽存成 +1**：`default(CrystalData)`（"没有晶体"）的所有字节都是 0，若直接存 id，默认值的 `AspectC` 会是 0（火）。对外 `AspectC` 仍是"默认 None"。
10. **`ResearchData.OnFirstScan` 的 `type`**：`ScanTarget` 原来不带 NPC/物品的 type，加了可选字段 `Type`（只有 NPC 和掉落物有值）。瓷砖、液体、天空没有 type，不触发回调。
11. **星核晶外观**：只有物品上的颜色按三魔素调（`Item.color`）和一行提示"星核。只能安放在阵心。"，没有专用贴图（美术清单里的"星核晶物品图"）。
12. **`RiteKind` 名**：计划只给了中文和号，代码名我起的（第 3 节）。
13. **`rite_matrix` 的魔素表**：`AspectRegistry` 离开游戏建不起来（要 `ModContent`），矩阵用反射把 18 项按 `EnsureBase` 的顺序灌进去。所以"以太 id 17"在矩阵里是灌入的，真实登记要进游戏看。
14. **`CodexIndex.RegisterAlias`**：只做了中文别名（英文原来就没有别名表，见 `CodexIndex` 的 shortcut）。要在第一页被画出之前登记（OnModLoad 或各组 `CodexData.M4x` 方法里），索引在条目表完整后建一次。
15. **`ArcaneLimits.cs` 没改**：计划 0-1 把它列进文件，但它不需要改（`MaxDamageReduction` 不变，`MaxManaRegen` 读 `PoolRegenNow()`）。
16. **调试器 `InsightApi`**：T0 的"设洞见"动作调 `InsightApi.Add`，桩不做事；动作会在回复里说明洞见由 T2-A 实现。

## 11. 需集成 / 后面的组注意

| 给谁 | 事 |
|---|---|
| T1 | ① 四柱共振走 `SigilSystem.RegisterPillarCast(handler)`，handler 里 `SigilSystem.NearestPillar` → `TryApplyPillar` → 成功后调自己的 `PillarShield.Reduce`；`TryApplyPillar` 不会替你改护盾。② 真签名用 `Signatures.Register`，会替换桩。③ 星核晶物品图、`SummonBell` 物品与方块（`RitePartKind.SummonBell` 已有）。④ 不要用 `CrystalCraft.IsPlain3` 之外的方式给星核晶开口子。 |
| T2-A | `InsightApi` 函数体、`RaiseTierChanged`；订阅 `ResearchData.OnNoteComplete`、`OnFirstScan`；`M4DebugActions` 的"洞见：设为"动作会直接用。 |
| T2-B | `GlyphTable` 补 11 个定义行（`Forbidden`、`Ultimate` 用 `init`）；`LimitAccumulator.AddManaCut` 给吞池；研究 id 读 `M4Ids`。`GlyphTable.Get` 对 49–59 现在返回 null。 |
| T2-E | `Content/Inlay/InlayPlayer.cs` 现在走 `Limits()`；饰品都用 `AddDamageReduction/AddMoveSpeed/AddLifeRegen/AddManaCut`，**不要**直接写 `endurance` 等。 |
| T2-F | ① `Rebind8` 号位是 95，`RebindRiteTiers.Build` 的公式会算出 73（融晶）。② **月后融晶的副作用**：现在 `TryFuse` 只排除"产物是光或灵"，`AspectTree.IsLayerOpen(4)` 月后为真，所以月后拿光晶＋灵晶在融晶仪式里就能做出以太晶（没有"太空层"条件）。设计要它只能在太空层做；T2-F 需要给 `TryFuse` 或融晶配方加地利。③ `RiteRecipes.cs` 枚举上方、`RebindRiteTiers.cs:21` 的"Rebind8 故意没登记"旧注释现在过时。④ `Aspects.png` 第 18 帧是占位。 |
| T4/T5 | 配方加进 `tools/rite_matrix` 时替换我的桩（按 `Kind` 名）；静风咒的地利收窄（第 7 节）；真名点唱与星尘柱同签名的顺序相关格。 |
| T3 | 语言文件比对：本次动了 `Localization/en-US/Mods.ArcaneResonance.hjson`、`zh-Hans/…`（加 `Aether.DisplayName` 和 `Items.ArcaneCrystal.StarCoreLine`）和三个 zh 铭片文件。tML 载入时可能重写 hjson。 |
| T6/T7 | 把"第 6 种手段：改柱护盾计数"写进 chosen-design 4.9；评审 M1 的 `TryApplyPillar` 已按评审的改法 ① 做。 |

## 12. shortcut 与没查的

- `LimitAccumulator`：耗魔减免的 `SetCastManaCut` 是单机字段，假设只在本机客户端算价；服务器不算价（`SpellCaster.ManaCutNow` 在专用服务器上退回旧的 `ClampManaCut`）。
- `RecipeReport`（"报告会选哪条配方"）复制了 `PickAmong` 的步骤，最后一行用真函数对比；以后 `PickAmong` 加步骤时这里要跟着加，否则输出会写"不一致"。
- `M4DebugActions` 的月亮事件动作按反编译看到的字段设置（`TowerActive*`、`LunarApocalypseIsUp`、`ShieldStrengthTower*`、`SendData(101)`、四根柱 `NPC.NewNPC`），没有调原版的 `StartLunarApocalypse`（没核实它的名字），原版"最后一根柱倒下 60 秒后月总降临"的收尾逻辑照常工作（它读的是同一批字段）。
- 没进游戏，所以：施法伤害结算、学者对话、调试器动作输出、联机、240 Hz 都没看。T0 没有新方块和新特效，所以验收里"悬停行不闪"这一条不适用。
- 没查：`CrystalData` 网络格式变了对 `RiteCoreTE` 的 `NetSend` 以外的自定义读法有没有遗漏——我 grep 了所有 `CrystalData.Read`（见 `git grep "CrystalData.Read"`），全部走同一个 `Read`，没有自己读字节的。
