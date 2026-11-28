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
| `Common/Net/` | 集成 | 消息枚举、分发器、分发表 |
| `Common/Fx/` | 集成 | 特效库 |
| `Content/Debug/` | 集成 | 调试物品（特效样本法杖） |
| `Content/Research/` | **A 组** | 棱镜、图录、研究桌、字形书、A 组自己的 ModPlayer / ModSystem / UI |
| `Content/Alchemy/` | **B 组** | 草药、晶体、坩埚、B 组自己的 ModPlayer / ModSystem / TE / UI |
| `Content/Ritual/` | **C 组** | 粉笔、秘仪框架、节点、HUD、小仪式、C 组自己的 ModSystem / TE |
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
| `Common/Net/ArcaneMessageType.cs`、`Common/Net/MessageTable.cs` | 消息编号与分发表 |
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
| 本地化键 | `Mods.ArcaneResonance.<组>.<类>.<名>`，自定义键不要放到 `Items`、`Tiles` 这些 tML 自动段里 | `Mods.ArcaneResonance.Research.Codex.PageTitle` |

## 4. 存档

- 每个 `SaveData` / `SaveWorldData` / TE 的 `TagCompound` 都写 `tag["ver"] = SaveVersion`。
- 读到旧版本走迁移函数；读到更新的版本只读能读的，并打日志。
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

### 6.2 新的网络消息

1. 在自己组的代码里写处理函数（服务器端要校验）：

```csharp
// Content/Ritual/Systems/RitualSystem.cs
internal static void HandleStartRequest(BinaryReader r, int from)
{
	int x = r.ReadInt16(), y = r.ReadInt16();
	if (!WorldGen.InWorld(x, y) || !Main.player[from].active)
		return; // 不可信输入直接丢
	// ……服务器执行，然后广播结果
}

// 发送端
ModPacket p = ArcaneNet.Start(ArcaneMessageType.RitualStartRequest);
p.Write((short)x);
p.Write((short)y);
p.Send();
```

2. 在报告的"需要集成改"里写：

```
ArcaneMessageType：C 段（128-191）加 RitualStartRequest = 128
MessageTable：ArcaneNet.Register(ArcaneMessageType.RitualStartRequest, NetReceiver.Server, RitualSystem.HandleStartRequest);
```

编号段：0-31 底座，32-79 A，80-127 B，128-191 C，192-254 以后。发布过的编号永不改。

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
- 粒子数、拖尾长度按"高"档写，交给 `FxQuality.Particles(n)` / `FxQuality.TrailLength(n)` 缩放。
- 发光 / 受光（设计第 6.3 节）：发光用 `FxColor.Glow(color, k)`（A=0，叠加），并 `Lighting.AddLight`；受光用 `FxColor.Lit(color, pos)`。魔素的 `AspectDef.Glows` 已经标好。
- 亮度：每个效果的发光强度乘 `FxSafety.Intensity(owner, center, radius)`，它管 85% 顶格、敌人身上 60%、队友亮度。
- 地面法阵、领域：弹幕 `hide = true` + `DrawBehind` 放进 `behindNPCs`。粒子默认 `FxLayer.BehindNPCs`。
- 着色器：tML 1.4.4.9 **不会编译 `.fx`**。它能读 `.xnb` 和 `.fxc`（`Terraria.ModLoader.Assets.FxcReader`，扩展名 `.fxc`，内容是 fx_2_0 效果字节码）。要用就本机预编译：
  `"C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64\fxc.exe" /nologo /T fx_2_0 /Fo Assets\Fx\X.fxc Assets\Fx\X.fx`
  源 `.fx` 和 `.fxc` 一起提交，`build.txt` 的 `buildIgnore` 加 `*.fx`（由集成改）。加载：`Mod.Assets.Request<Effect>("Assets/Fx/X", AssetRequestMode.ImmediateLoad)`，只在客户端。

## 8. 文件与编译

- 新建 `.cs`、`.hjson`、`.md`：UTF-8 无 BOM，工作区里 CRLF，不留裸 LF（仓库 `core.autocrlf=true`，提交时 git 自动存成 LF）。
- PowerShell 脚本：不要用只差大小写的变量名；函数别叫 `Rd`（是 `Remove-Item` 的别名）。
- 每步 `dotnet build` 要 0 错误 0 新警告。游戏开着时打包会报 TML003，只看编译结果。
- 不自动进游戏测试，用户自己手测。
- 提交信息：简短中文，前缀 `M1-<条目>：`，例 `M1-A1：观测棱镜与扫描`。
