# ArcaneResonance 开发约定（M1 起）

> 适用：A（研究）、B（炼金与培育）、C（仪式）三组并行开发，和集成条目。
> tML 版本固定 1.4.4.9（stable 2026.09.3.1，.NET 8）。底座说明见 `docs/dev/m1/m1-0-foundation.md`。

## 1. 目录

| 目录 | 谁改 | 放什么 |
|---|---|---|
| `Common/Aspects/` | 集成 | 魔素表 `AspectRegistry`、`AspectList`、物品魔素表 `AspectSystem` |
| `Common/Aura/` | 集成（C 组可提需求） | 灵气网格 `AuraGrid`、`AuraSystem`（存档、同步） |
| `Common/Players/` | 集成 | `ArcanePlayer`（跨线共用的个人数据：魔素点、研究完成表、扫描表） |
| `Common/Configs/` | 集成 | 两个 ModConfig |
| `Common/Net/` | 集成 | 核心消息枚举、分发器（各组自注册，见 6.2） |
| `Common/Save/` | 集成 | 存档小工具 `ArcaneSave` |
| `Common/Data/` | 集成 | 跨组数据结构：`CrystalData`（带数据的晶体） |
| `Common/Research/` | 集成 | 解锁 ID 表 `ResearchIds`、配方条件 `ResearchConditions` |
| `Common/Fx/` | 集成 | 特效库 |
| `Content/Debug/` | 集成 | 调试物品（特效样本法杖、奥术调试器） |
| `Content/Research/` | **A 组** | 棱镜、图录、研究桌、字形书、A 组自己的 ModPlayer / ModSystem / UI |
| `Content/Alchemy/` | **B 组** | 草药、晶体、坩埚、B 组自己的 ModPlayer / ModSystem / TE / UI |
| `Content/Ritual/` | **C 组** | 粉笔、秘仪框架、节点、HUD、小仪式、C 组自己的 ModSystem / TE |
| `Content/World/` | **C 组** | 灵气节点、不谐小怪、以后的不谐地 |
| `Content/Glyphs/`、`Common/Casting/` | **A 组（字形）** | 字形书、字形弹幕、施法解释器、数值表 |
| `Assets/Fx/` | 集成 | 共享特效贴图（以后的 `.fx` / `.fxc` 也放这里） |
| `docs/dev/<期>/` | 各组 | 各组报告，文件名 `m1-a-xxx.md` 这样带组号 |

- 贴图跟类放在一起（tML 按命名空间路径自动找同名 `.png`）。
- 各组只改自己的 `Content/<组>/` 和自己的报告。要改共享文件，写进报告的"需要集成改"一节。
- 各组的子命名空间：`ArcaneResonance.Content.Research`、`.Alchemy`、`.Ritual`，下面可以再分 `Items`、`Tiles`、`Projectiles`、`UI`、`Systems`。

## 2. 只许集成条目改的共享文件

| 文件 | 原因 |
|---|---|
| `ArcaneResonance.cs` | Mod 主类，`Load` / `HandlePacket` |
| `build.txt`、`ArcaneResonance.csproj`、`.gitignore` | 打包与编译 |
| `Localization/**/*.hjson` | 两种语言的唯一来源，tML 加载时会自动改写，多人同改必冲突 |
| `Common/Net/*` | 核心消息编号（0-31）与分发器；各组的消息不用改它 |
| `Common/Research/ResearchIds.cs`、`Common/Data/*`、`Common/Save/*` | 跨组接口 |
| `Common/Aspects/AspectRegistry.cs` | 基础魔素和内置复合魔素 |
| `Common/Configs/*` | 配置项与默认值 |
| `Common/Fx/*` | 特效库 API；各组要新功能写需求，不直接改 |
| `docs/dev/conventions.md` | 本文件 |

## 3. 命名

| 东西 | 规则 | 例 |
|---|---|---|
| 类名 | PascalCase，用第 1 节术语表的英文代码名 | `ObservationPrism`、`ClayCrucible`、`ChalkTile` |
| 弹幕 | 以 `Proj` 结尾 | `GlyphBoltProj` |
| ModSystem / ModPlayer | 以 `System` / `Player` 结尾，前面带组的词 | `ResearchPlayer`、`CrystalSystem`、`RitualSystem` |
| 魔素代码名 | 英文单词，PascalCase，永不改名（存档按名字存） | `Fire`、`Magma` |
| 研究 id、扫描 key 等字符串 | `组.类别.名字` | `A.Glyph.Bolt` |
| 本地化键 | 系统文本放 `Mods.ArcaneResonance.<组>.<类>.<名>`；某个物品自己的附加文本用 `this.GetLocalization("X")`，落在 `Items.<物品>.X` | `Research.Table.Title`、`Items.ArcaneCrystal.AspectLine` |

## 4. 存档

- 一律用 `Common/Save/ArcaneSave`：每个模块写一个子标签，键名带模块前缀（`core.` / `a.` / `b.` / `c.`），子标签里自带 `ver`。物品和 TE 只有一个模块，键名用 `data`。

```csharp
public override void SaveWorldData(TagCompound tag) =>
	ArcaneSave.Write(tag, "c.rites", 1, t => t["wards"] = wards);
public override void LoadWorldData(TagCompound tag) =>
	ArcaneSave.Read(tag, "c.rites", 1, t => wards = t.GetList<TagCompound>("wards").ToList(),
		migrate: (t, from) => { /* 把 from 版本改写到 1，返回 false 表示丢弃 */ return true; });
```

- 读到旧版本走迁移函数；读到更新的版本只读能读的，并打日志（`ArcaneSave.Read` 已经做了）。
- 旧世界：`AuraSystem` 在第一个世界 tick（`PreUpdateWorld`）发现没有存档数据就按方块补生成灵气格。各组的世界数据同理：没读到就在第一 tick 补。
- 魔素按**名字**存（`AspectList.Save()` 已经这样做），不按 id 存。id 只在一次加载内有效。
- 各组自己的数据放各组自己的 `ModPlayer` / `ModSystem`，不要往 `ArcanePlayer` 里加字段。

## 5. 联机

- 世界数据（灵气、方块、TE、秘仪进度、镇印）和 Boss 状态：服务器权威。客户端只发"请求"，服务器校验后执行并广播。
- 服务器的处理函数：每个字段都当作不可信，先夹到合法范围，再检查发送者 `from` 有没有权限。
- 个人进度：每人一份，不同步给别人（以后按 `ShareResearchWithTeam` 再加）。
- 弹幕和伤害：和原版一样客户端权威。
- 特效、粒子：只在客户端算，不同步。服务器不跑任何绘制代码（`Main.dedServ` 时直接返回）。

## 6. 怎么注册新东西（示例）

### 6.1 新的复合魔素

在自己组的 `ModSystem.OnModLoad` 里注册（`PostSetupContent` 之后会锁表，再注册会抛异常）：

```csharp
namespace ArcaneResonance.Content.Alchemy.Systems
{
	public sealed class CrystalSystem : ModSystem
	{
		public override void OnModLoad()
		{
			// 火＋律＝辉 "Radiance"（名字以后不能改，存档靠它）
			AspectRegistry.RegisterComposite("Radiance", AspectRegistry.Fire, AspectRegistry.Order, new Color(255, 230, 150), glows: true);
		}
	}
}
```

然后在报告里写出两个本地化键，由集成加进 hjson：

```hjson
// en-US
Aspects: { Radiance.DisplayName: Radiance }
// zh-Hans
Aspects: { Radiance.DisplayName: 辉 }
```

给物品配魔素：在自己的 `ModSystem.PostSetupContent` 里

```csharp
AspectSystem.SetItemAspects(ItemID.Fireblossom, (AspectRegistry.Fire, 2), (AspectRegistry.Life, 1));
```

### 6.2 新的网络消息（各组自注册，不碰共享文件）

每组在自己的目录里放一个 `byte` 枚举，值落在自己的号段；在自己的 `ModSystem.OnModLoad` 里注册。号段：0-31 底座（`ArcaneMessageType`），32-79 A，80-127 B，128-191 C，192-254 以后。两组撞号时加载就会抛异常并报出两个名字。发布过的编号永不改。现成样板：`Content/Ritual/RitualMsg.cs` + `RitualNet.cs`。

```csharp
// Content/Alchemy/AlchemyMsg.cs
public enum AlchemyMsg : byte { CrucibleBrew = 80 }

// Content/Alchemy/CrucibleSystem.cs
public sealed class CrucibleSystem : ModSystem
{
	public override void OnModLoad() =>
		ArcaneNet.Register(AlchemyMsg.CrucibleBrew, NetReceiver.Server, HandleBrew);

	private static void HandleBrew(BinaryReader r, int from)
	{
		int x = r.ReadInt16(), y = r.ReadInt16();
		if (!WorldGen.InWorld(x, y) || !Main.player[from].active)
			return; // 不可信输入直接丢
		// ……服务器执行，然后广播结果
	}

	// 发送端（单机直接调用服务器函数，两条路走同一段代码）
	public static void RequestBrew(int x, int y)
	{
		ModPacket p = ArcaneNet.Start(AlchemyMsg.CrucibleBrew);
		p.Write((short)x);
		p.Write((short)y);
		p.Send();
	}
}
```

### 6.4 研究解锁、晶体数据

```csharp
bool ok = player.Arcane().IsUnlocked(ResearchIds.HerbEmberbloom);          // B、C 只读
player.Arcane().Unlock(ResearchIds.GlyphBolt);                               // A 写；会自动同步给服务器
CreateRecipe().AddCondition(ResearchConditions.Unlocked(ResearchIds.CrystalSeed));
CrystalData c = ((ArcaneCrystal)item.ModItem).Data;  // 魔素 1-2 个、品质 0-100、阶 1-3；数据全等才堆叠
```

新 ID 加进 `ResearchIds` 并放进 `ResearchIds.M1`（调试器的"解锁全部"靠它）。

- A 读书芯用 `BookCore.TryGet(item, out core)`（`Common/Data/BookCore.cs`），不要引用 `ArcaneCrystal`。
- 灵气：正常玩法改灵气用 `AuraSystem.AddAura`（会慢慢恢复）。`SetAura` 会同时改自然灵气（Base），只给调试器用。

### 6.5 已占用的编号和存档键（M1-4 集成时）

| 类 | 已用 |
|---|---|
| 消息 | 底座 0-4；A 32-39（`ResearchMsg`）；B 80-85（`AlchemyMsg`）；C 128-136（`RitualMsg`）；A2 字形书没有自己的消息 |
| 世界存档键 | `core.aura` v2；`c.nodes`、`c.weather`；TE 都用 `data`（研究桌、晶簇、陶锅、阵心 v2） |
| 玩家存档键 | `core.player`；`a.research` v1 |
| 物品存档键 | `data`（字形书等） |

M2-5 集成后（R3，7 组合并）：

| 类 | 已用 |
|---|---|
| 消息 | A1 40-42（`TrueNameMove`、`ClueShare`、`ClueShared`；38 `TableCompleted` 格式变了）；A2 56（`GlyphMsg.WorldUse`）；B1 86-89（`CrucibleTransmute`、`PlantSeed`、`PlantData`、`SoulKill`）；C1 137-138（`DiscordMsg.LandFx`、`PurifyWave`）；A3、B2、C2 没有自己的消息 |
| 世界存档键 | `c.discord` v1、`c.purify` v1、`c.weather` **v2**（按仪式名存冷却、锁月相）、`b.garden` v1、`b.lingering` v1；`c.signatures` v1、`c.wards` v1 |
| 玩家存档键 | `a.research` **v2**、`a.truename` v1 |
| 物品存档键 | 字形书 `data` **v2**（4 条整链）；A3 的拼装布局不再单独存档（M2-5 起拼装界面直接读写书的链） |
| 研究 ID（C2） | `C.M2b.Divining`、`C.M2b.LeyStake`、`C.M2b.Wind`、`C.M2b.Twilight`、`C.M2b.MoonLock` |
| 研究 ID（秘仪，M2-6） | `C.M2r.DiagramSeal`、`C.M2r.VeinChain`、`C.M2r.Requiem`、`C.M2r.DiagramBurst`、`C.M2r.ArcanumBurst`、`C.M2r.ArcanumHearth`、`C.M2r.TrueSight`、`C.M2r.SleepCloud`、`C.M2r.CrimsonTide`、`C.M2r.BrokenPath`；秘仪组没有新消息号、没有新存档键 |
| 基座种类（秘仪） | `ChainStake`（锁链桩、断途立石两种方块都登记成它）、`BurstPedestal`（三角基座）；重岩基座、镜面基座沿用 M1 |
| 字形 ID | 0-24（M1 + A2）、25-27 阵（`CircleTrap`、`CircleAmp`、`CircleZone`）；`None` = 31；5 位打包，最多 30 |

### 6.6 M2 起的规矩（M2-2 写入，依据 `docs/dev/m2/plan.md` 第 2 节）

**号段**（`ArcaneNet` 里有同名常量）：

| 段 | 已用 | 各组可用 |
|---|---|---|
| 底座 0-31 | 0-5（5 = `DissonanceReport`） | 6-31，集成者 |
| A 32-79 | 32-39 | A1 40-55、A2 56-67、A3 68-79 |
| B 80-127 | 80-85 | B1 86-105、B2 106-127 |
| C 128-191 | 128-136 | C1 137-160、C2 161-180、秘仪与镇印 181-191 |

**研究 ID**：各组只用自己的前缀，在本组目录写常量，`OnModLoad` 里 `ResearchIds.RegisterM2(...)`。前缀不对或重复登记，加载时就报错。

| 组 | 前缀 |
|---|---|
| A1 / A2 / A3 | `A.M2a.` / `A.M2g.` / `A.M2u.` |
| B1 / B2 | `B.M2a.` / `B.M2b.` |
| C1 / C2 | `C.M2a.` / `C.M2b.` |
| 秘仪 | `C.M2r.` |
| 门（已写好） | `A.Note.Anchor`、`C.Diagram.Anchor`、`C.Arcanum.AbyssNail` |

**登记式中心表**（在本组 `ModSystem.OnModLoad` 里调，不改中心文件）：

```csharp
RiteRecipes.Register(new RiteRecipe { Kind = RiteKind.AbyssNail, Part = RitePartKind.AnchorPile, CoreOk = c => ..., Output = RiteOutput.Ward, ... });
RiteParts.RegisterPart(ModContent.TileType<AnchorPileTile>, RitePartKind.AnchorPile, topRowOnly: true);
Signatures.Register(NPCID.WallofFlesh, new Signature(new[] { Fire, Earth, Order }, RiteForm.Anchor, buff, 25 * 60, line, pool));
WardSystem.RegisterKind(RiteKind.AbyssNail, onTrigger: (ward, boss) => SigilSystem.TryApplyCounter(boss, ward.AsSigil, ward.Owner, CounterSource.Ward));
CounterKit.Slow(NPCID.WallofFlesh, buff, 1f);   // R3 起生效
```

`RiteKind`、`RitePartKind` 的 M2 值已在 M2-2 一次预留，各组只用不加。

**新存档键**：世界 `c.signatures` v1（签名随机部分）、`c.wards` v1（镇印）。

**共享接口**（`Common/`）：`ArcaneZones`、`ArcaneLimits`、`AuraNodes`、`LeyLines`、`Dissonance`、`InlayData`、`ManaNetwork`、`SeedData`、`SignatureClues`、`TrueNames`、`ArcaneTownNPCBase`、`SpellEvents`。签名见 `docs/dev/m2/m2-2-r0a.md`。拥有组可以改函数体，不能改签名。

### 6.3 新的本地化键

- 物品、方块、弹幕、Buff、配置项：tML 加载时会自动补键。各组在报告里给出中英两份文本，集成填进 `Localization/en-US/Mods.ArcaneResonance.hjson` 和 `Localization/zh-Hans/Mods.ArcaneResonance.hjson`。
- 自定义文本：放在组名段下，代码里用 `Mod.GetLocalization`：

```csharp
// Content/Research/Systems/CodexSystem.cs（任何 ModType 里都行）
public static LocalizedText Title { get; private set; }
public override void SetStaticDefaults() => Title = Mod.GetLocalization("Research.Codex.PageTitle");
```

```hjson
Research: { Codex: { PageTitle: Codex } }      // en-US
Research: { Codex: { PageTitle: 图录 } }        // zh-Hans
```

## 7. 特效

- 用 `Common/Fx` 的 API，不用原版 Dust（原版 Dust 和别的 mod 共用上限）。用法见底座报告第 5 节。
- 椭圆、两头尖的弧、定种子的锯齿闪电：`FxShapes.Ellipse` / `Arc` / `Lightning`（在 `FxPrim.Begin` 和 `Flush` 之间调）。
- `MagicCircle` 的线宽和符文大小跟 `scale` 一起放大：大圆按真实像素半径建，用 `scale = 半径 / 参考半径` 画，不要建单位圆再放大。
- 粒子数、拖尾长度按"高"档写，交给 `FxQuality.Particles(n)` / `FxQuality.TrailLength(n)` 缩放。
- 发光 / 受光（设计第 6.3 节）：发光用 `FxColor.Glow(color, k)`（A=0，叠加），并 `Lighting.AddLight`；受光用 `FxColor.Lit(color, pos)`。魔素的 `AspectDef.Glows` 已经标好。
- 亮度：每个效果的发光强度乘 `FxSafety.Intensity(owner, center, radius)`，它管 85% 顶格、敌人身上 60%、队友亮度。
- 地面法阵、领域：弹幕 `hide = true` + `DrawBehind` 放进 `behindNPCs`。粒子默认 `FxLayer.BehindNPCs`。
- 没有弹幕的世界特效（比如进行中的秘仪）：订阅 `FxSystem.DrawWorldBehindNPCs`（客户端，`Load` 里 `if (!Main.dedServ)`），样板 `Content/Ritual/RiteFx.cs`。
- 着色器：tML 1.4.4.9 **不会编译 `.fx`**。它能读 `.xnb` 和 `.fxc`（`Terraria.ModLoader.Assets.FxcReader`，扩展名 `.fxc`，内容是 fx_2_0 效果字节码）。要用就本机预编译：
  `"C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64\fxc.exe" /nologo /T fx_2_0 /Fo Assets\Fx\X.fxc Assets\Fx\X.fx`
  源 `.fx` 和 `.fxc` 一起提交，`build.txt` 的 `buildIgnore` 加 `*.fx`（由集成改）。加载：`Mod.Assets.Request<Effect>("Assets/Fx/X", AssetRequestMode.ImmediateLoad)`，只在客户端。

## 8. 文件与编译

- 新建 `.cs`、`.hjson`、`.md`：UTF-8 无 BOM，工作区里 CRLF，不留裸 LF（仓库 `core.autocrlf=true`，提交时 git 自动存成 LF）。
- PowerShell 脚本：不要用只差大小写的变量名；函数别叫 `Rd`（是 `Remove-Item` 的别名）。
- 每步 `dotnet build` 要 0 错误 0 新警告。游戏开着时打包会报 TML003，只看编译结果。
- 不自动进游戏测试，用户自己手测。
- 提交信息：简短中文，前缀 `M1-<条目>：`，例 `M1-A1：观测棱镜与扫描`。
