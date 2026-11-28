# M1-0 底座报告

> 条目：M1-0 底座（核心数据 / 存档 / 配置 / 联机骨架 / 本地化 / 特效库小样）。
> 分支 main，提交 `b99d329`（"M1-0：底座（魔素/灵气格/存档/配置/联机骨架/中英本地化/特效库样本）"），本报告单独一个提交。
> tML 1.4.4.9（stable 2026.09.3.1，`TML_2026_09`）。没进游戏测试，只有编译结果。目录和共享文件规则见 `docs/dev/conventions.md`。

## 1. 改动文件

| 文件 | 内容 |
|---|---|
| `ArcaneResonance.cs` | `Load` 注册消息表，`HandlePacket` 转给 `ArcaneNet` |
| `Common/Aspects/AspectDef.cs` | 一个魔素：名字、颜色、是否发光、两个父魔素、本地化名 |
| `Common/Aspects/AspectRegistry.cs` | 8 基础魔素常量 + 内置复合（熔＝火＋土，育＝生＋水）+ `RegisterComposite` |
| `Common/Aspects/AspectList.cs` | 魔素数量表；存档按名字，网络按 id |
| `Common/Aspects/AspectSystem.cs` | 物品 → 魔素表（6 个原版样例），`PostSetupContent` 锁表 |
| `Common/Players/ArcanePlayer.cs` | 魔素点、研究完成表、扫描表（占位）；`"ver"` 存档；进世界向服务器要灵气格 |
| `Common/Aura/AuraGrid.cs` | 32×32 灵气格，三层：灵气 / 不谐 / 魔素倾向；gzip 存取 |
| `Common/Aura/AuraSystem.cs` | 世界数据：存档带 `"ver"` 和魔素名调色板；服务器权威写入；区域请求 / 区域同步 / 增量广播 |
| `Common/Configs/ArcaneClientConfig.cs` | 客户端：特效档位（默认高）、自动降档、震屏、闪光、队友亮度、敌弹描边、扭曲 |
| `Common/Configs/ArcaneServerConfig.cs` | 服务器：改世界总开关、不谐地（默认温和）、不谐潮、矿石再生、天象仪式、净化神圣、林地半径、旧存档补生成、大仪式仅房主、反噬、灵气影响法术、灵气调制全部魔法、签名随机、队伍共享研究、两个弹幕上限；只有房主能改 |
| `Common/Net/ArcaneMessageType.cs` | 消息枚举，按组分号段 |
| `Common/Net/ArcaneNet.cs` | 分发器：注册、`Start`、按接收方校验、短包保护 |
| `Common/Net/MessageTable.cs` | 唯一的分发表 |
| `Common/Fx/FxQuality.cs` | 四档表（6.4 节）、按档缩放、自动降档 |
| `Common/Fx/FxTextures.cs` | 程序生成贴图：Glow、Spark、Line、8 个符文图集 |
| `Common/Fx/FxPrim.cs` | 顶点条带批量绘制（BasicEffect，无自定义着色器）：线、光线、折线 |
| `Common/Fx/MagicCircle.cs` | 法阵构建器：圆环、正多边形、星形多边形、刻度环、符文环；逐层出现动画 |
| `Common/Fx/FxParticles.cs` | 粒子池：结构体数组、4 种运动、2 个绘制层 |
| `Common/Fx/FxTrail.cs` | 拖尾 |
| `Common/Fx/FxSafety.cs` | `FxColor.Glow/Lit`；亮度上限 85% / 敌人身上 60% / 队友亮度；闪光震屏常量 |
| `Common/Fx/FxSystem.cs` | 加载贴图、粒子更新、两层绘制钩子；`FxDraw` 批处理状态工具 |
| `Content/Debug/FxSampleWand.cs`、`FxSampleCircleProj.cs` | 特效小样调试物品 |
| `Localization/en-US/Mods.ArcaneResonance.hjson`、`Localization/zh-Hans/…` | 中英文本（魔素名、物品、配置） |
| `docs/dev/conventions.md` | 目录、共享文件、命名、注册示例 |

## 2. 接口用法

### 2.1 魔素

```csharp
AspectDef fire = AspectRegistry.Get(AspectRegistry.Fire);      // 基础魔素用常量
AspectDef magma = AspectRegistry.Combine(AspectRegistry.Fire, AspectRegistry.Earth); // 熔
AspectRegistry.TryGet("Growth", out AspectDef growth);
string shown = fire.DisplayName.Value;                         // 本地化名
bool glows = fire.Glows;                                       // 特效发光规则

// 注册新的复合（只能在 ModSystem.OnModLoad）
AspectRegistry.RegisterComposite("Radiance", AspectRegistry.Fire, AspectRegistry.Order, new Color(255, 230, 150), glows: true);

// 物品魔素
AspectSystem.SetItemAspects(ItemID.Fireblossom, (AspectRegistry.Fire, 2), (AspectRegistry.Life, 1));
AspectList list = AspectSystem.GetItemAspects(ItemID.Torch);   // 没登记返回 null
```

### 2.2 玩家数据

```csharp
ArcanePlayer ap = player.Arcane();
ap.AspectPoints.Add(AspectRegistry.Fire, 5);
bool paid = ap.AspectPoints.TrySpend(AspectRegistry.Fire, 3);
ap.ResearchDone.Add("A.Glyph.Bolt");
ap.Scanned.Add("Item/Terraria/DirtBlock");
```

存档：`ver`=1，`points`（魔素名+数量）、`research`、`scanned`。改结构就加 `SaveVersion` 并在 `Migrate` 里加一步。各组自己的新数据放自己的 ModPlayer。

### 2.3 灵气格

```csharp
Point cell = AuraGrid.CellOfWorld(player.Center);     // 或 AuraGrid.CellOfTile(i, j)
ushort aura = AuraSystem.GetAura(cell.X, cell.Y);     // 两端都能读
byte tend = AuraSystem.GetTendency(cell.X, cell.Y);   // 魔素 id 或 AspectRegistry.None
AuraSystem.AddAura(cell.X, cell.Y, -50);              // 只在服务器 / 单机生效，客户端调用无效
AuraSystem.SetTendency(cell.X, cell.Y, AspectRegistry.Fire);
```

- 新格默认灵气 200、不谐 0、无倾向（占位，真正的世界生成是 C 组的事）。
- 存档：`ver`、`w`、`h`、`cells`（gzip，每格 5 字节）、`palette`（魔素名列表，复合魔素 id 变了也能还原）。尺寸变或版本不认识就重建并打日志。
- 联机：进服时 `NetSend` 只发尺寸；客户端 `OnEnterWorld` 请求身边 64×40 格；服务器改过的格每 1.5 秒增量广播。

### 2.4 配置

```csharp
FxTier tier = ArcaneClientConfig.Instance.EffectQuality;
if (ArcaneServerConfig.Instance.AllowWorldChanges && ArcaneServerConfig.Instance.DiscordLand != DiscordLandMode.Off) { … }
int cap = ArcaneServerConfig.Instance.MaxProjectilesPerCast;
```

服务器配置 `AcceptClientChanges` 只放行房主（`NetMessage.DoesPlayerSlotCountAsAHost`）。tML 默认是谁都能改。

### 2.5 网络消息

```csharp
ModPacket p = ArcaneNet.Start(ArcaneMessageType.AuraRegionRequest);
p.Write(...);
p.Send();                       // 客户端 → 服务器；服务器上用 p.Send(toClient: who) 或 p.Send()
```

处理函数签名 `static void Handle(BinaryReader r, int from)`，在 `MessageTable.RegisterAll` 里注册并写明接收方（`NetReceiver.Server` / `Client` / `Both`）。接收方不对、类型未注册、包太短都会丢弃并打日志。新增步骤见 `conventions.md` 6.2。

### 2.6 本地化

键都在 `Mods.ArcaneResonance` 下：`Aspects.<名>.DisplayName`、`Common.ConfigHostOnly`、`Items.FxSampleWand.*`、`Projectiles.FxSampleCircleProj.DisplayName`、`Configs.<配置类>.<字段>.Label/Tooltip`、`Configs.<枚举>.<值>.Label`。两个 hjson 已用 tML 自带的 Hjson 3.0.0 解析通过。tML 第一次加载时可能重排这两个文件，属正常。

## 3. 特效库 API

规则：发光用 `FxColor.Glow(color, k)`（A＝0，叠加）＋ `Lighting.AddLight`；受光用 `FxColor.Lit(color, pos)`。`k` 先乘 `FxSafety.Intensity(owner, center, radius)`。

```csharp
// 1) 定义一次
static readonly MagicCircle Circle = new MagicCircle()
	.Ring(72, 3f)                                  // 半径, 线宽
	.Ticks(36, 64, 70, 1.5f, spin: 0.25f)          // 刻度
	.Runes(12, 57, 0.9f, spin: -0.35f)             // 符文（精灵）
	.Star(6, 2, 50, 2f, spin: 0.5f)                // {6/2} 六芒星
	.Polygon(6, 26, 1.5f, spin: -0.8f);            // 正六边形

// 2) 弹幕里：hide = true，DrawBehind 里 behindNPCs.Add(index)，然后 PreDraw：
float k = FxSafety.Intensity(Projectile.owner, c, 72f) * fade;
Color gold = FxColor.Glow(AspectRegistry.Get(AspectRegistry.Order).Color, k);
FxDraw.PrimsInsideProjectileDraw(() => {
	Circle.DrawLines(c, time, 1f, progress, gold, new Vector2(1f, 0.38f)); // (1,0.38) 平铺在地上
	FxPrim.Beam(foot, foot - new Vector2(0, 60), 3f, gold);               // 光线
	trail.Draw(4f, gold, Color.Transparent);                               // 拖尾
	FxPrim.Line(a, b, 2f, gold, gold);                                     // 任意线段
});
Circle.DrawRunes(Main.spriteBatch, c, time, 1f, progress, gold, new Vector2(1f, 0.38f));
return false;

// 3) 粒子（客户端，AI 里）
FxParticles.Spawn(new FxParticle { Anchor = c, Radius = 70, Angle = a, AngularSpeed = 0.03f,
	Motion = FxMotion.Orbit, Squash = new Vector2(1, 0.38f), Color = gold, Glow = true,
	Scale = 0.12f, MaxLife = 40, Sprite = FxSprite.Glow, Layer = FxLayer.BehindNPCs });
FxParticles.Burst(hitPos, 24, 3f, color, 0.3f, 20);   // 数量按"高"档写，自动缩放

// 4) 按档缩放
int n = FxQuality.Particles(30);            // 高档 30 → 低档 3、中档 12、极致 60
int segs = FxQuality.Segments(radius);      // 圆周分段
var trail = new FxTrail(14);                // 长度自动乘拖尾系数
float d = FxQuality.Distortion;             // 0 / 0.5 / 1
```

| API | 说明 |
|---|---|
| `MagicCircle` | `Ring / Polygon / Star / Ticks / Runes` 链式定义；`DrawLines`（条带）+ `DrawRunes`（精灵）；`progress` 0→1 逐层出现；`squash` 压扁成地面阵 |
| `FxPrim` | `Begin / Line / Beam / Polyline / Flush`；世界坐标；斜接拐角；一次 Flush 一个 draw call，满 4096 段自动分批 |
| `FxParticles` | `Spawn / Burst`；运动 `Drift / Orbit / Converge / Spiral`；层 `BehindNPCs`（默认）/ `BehindProjectiles` |
| `FxTrail` | `Push` 每 tick 一次，`Draw` 头宽尾尖 |
| `FxQuality` | `Current`、`Effective`、`Particles`、`Segments`、`TrailLength`、`Distortion` |
| `FxSafety` / `FxColor` | 亮度上限、队友系数、`ParticleScale(owner)`、`FlashScale`、`ShakeScale`、闪光 / 震屏 / 扭曲时长常量 |
| `FxDraw` | `BeginWorld(sb)`、`PrimsInsideProjectileDraw(action)` |

### 3.1 绘制层（对照反编译的 1.4.4.9 `Main.DoDraw` 确认）

| 层 | 挂在哪 | 在谁上面 / 下面 |
|---|---|---|
| `FxLayer.BehindNPCs` | `On_Main.DoDraw_DrawNPCsOverTiles` 之前 | 物块之上，NPC 和所有弹幕之下 |
| 弹幕 `DrawBehind` → `behindNPCs` | 原版缓存 | 同上（在本层粒子之上） |
| `FxLayer.BehindProjectiles` | `ModSystem.PostDrawTiles` | NPC 之上，所有弹幕和玩家之下 |

所以敌弹永远在本 mod 光效上面；地面法阵永远在怪物下面。

### 3.2 着色器（Effect）结论

- tML 1.4.4.9 打包**不编译 `.fx`**（`ModCompile` 里没有 fx 处理；`tMLMod.targets` 只把 `.fx` 列为编辑器附加文件）。
- 能读两种：`.xnb`（`XnbReader`）和 `.fxc`（`Terraria.ModLoader.Assets.FxcReader`，`AssetInitializer` 里按扩展名 `.fxc` 注册，内容直接 `new Effect(device, bytes)`）。
- 本机有 Windows SDK 的 fxc：`C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64\fxc.exe`。试编了一个 ps_2_0 小着色器：`/T fx_2_0` 成功（1116 字节），只报 X4717"Effects deprecated"警告，没进游戏加载过。
- 决定：M1-0 **不用**自定义着色器，条带用 FNA 自带 `BasicEffect`，发光靠 A＝0 叠加。扭曲（设计 6.4、12 第 9 条默认"用"）留到秘印 / 秘仪那步，按上面路线预编译 `.fxc` 再用 `Filters.Scene`；做法写进 `conventions.md` 第 7 节。

## 4. 特效小样怎么用

1. 进游戏（单机即可），手持 **1 个土块**，徒手合成 **特效样本法杖**（FX Sample Wand，`FxSampleWand`，贴图借原版紫晶法杖）。
2. 使用：脚下出现扁平的旋转法阵 5 秒：
   - 金色外圈、刻度环（慢转）、12 个符文（反转）、内圈、中心小圈；
   - 紫色六芒星（顺转）、正六边形（反转）、五芒星（快转）；
   - 6 道忽高忽低的金色细光柱、3 颗绕阵飞的紫色火花带拖尾；
   - 粒子：绕外圈的金色光点、从内圈螺旋上升的紫色星芒、开场 1 秒向中心汇聚的光点；
   - 前 1 秒逐层画出，最后 0.5 秒淡出；地上发金光（`Lighting.AddLight`）。
3. 再用一次会重开，不叠加。不造成伤害。
4. 手测要看：★ 法阵在怪物身后（让史莱姆走进阵里）；★ 敌弹压在光效上面；★ 设置里改"特效档位"低 / 中 / 高 / 极致，粒子数和圆的平滑度要跟着变；暗处光效仍亮；联机时别人的法阵变暗一半。

High 档本样本大约同时 150 个粒子（池上限 2500）。

## 5. 编译结果（原文末几行）

```
  Building: ArcaneResonance
  Edit and continue path: C:\Users\yuanu\Documents\My Games\Terraria\tModLoader\ModSources\ArcaneResonance\bin\Debug\net8.0\ArcaneResonance.pdb
  Loading pre-compiled ArcaneResonance.dll from ArcaneResonance.dll
  Packaging: ArcaneResonance

已成功生成。
    0 个警告
    0 个错误

已用时间 00:00:01.77
```

游戏没开，打包也成功（`Mods\ArcaneResonance.tmod`）。新文件都是 UTF-8 无 BOM、CRLF、裸 LF 为 0（仓库 `core.autocrlf=true`，提交时存成 LF）。

## 6. 没做的事

- 没进游戏，没测联机。法阵外观、层次、性能都只有编译保证。
- 敌弹描边：只有配置项，没有实现。
- 屏幕扭曲、闪光、震屏：只有配置和常量，没有实现（见 3.2）。
- 灵气格：客户端只在进世界时要一次身边区域，走远后靠增量广播，没有"跟着玩家补区域"；客户端扣灵气上报没做（C 组）。
- 节点、世界生成、旧存档补生成逻辑没做，`BackfillOldWorlds` 只是开关。
- 物品魔素表只有 6 个原版样例；其他 mod 物品按价值推算没做（A 组）。
- 7 节乘区与阶段上限没做（不在本条范围）。
- 自动降档只降不升，改档位或重进世界才复位。
- 亮度上限按整个效果算一个系数，不是逐像素（代码里写了 shortcut 注释）。
- `Main.cs` 里还有第二条绘制路径直接画 NPC，不经过 `DoDraw_DrawNPCsOverTiles`（推测是相机截图）；那条路径下 `BehindNPCs` 层粒子不画【未核实】。
- `docs/dev/m1/plan-review.md` 不是本条目的文件，没动也没提交。
