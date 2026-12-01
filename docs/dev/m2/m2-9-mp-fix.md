# M2-9：联机刷屏报错修复

用户联机手测时看到两类报错。第一类是我们的，已修。第二类（InnoVault）查下来不是我们的包。代码提交 `0466353`，没有 push。

## 1. 现象一：`FX draw failed: The type initializer for 'WeatherFx' threw an exception`

### 原因

`MagicCircle.Star(points, skip, ...)` 里这一行：

```csharp
N = Math.Max(5, points), Skip = Math.Clamp(skip, 2, points / 2)
```

上限用的是**传进来的** `points`，不是取过 5 之后的 `N`。`Math.Clamp` 在最小值大于最大值时抛 `ArgumentException`。

- `WeatherFx` 的 `WindGlyph` 写了 `.Star(3, 1, ...)`：`Clamp(1, 2, 3/2 = 1)`，最小值 2 大于最大值 1，抛异常。
- `LeyFx` 的 `PingRing` 写了 `.Star(4, 1, ...)`：`Clamp(1, 2, 4/2 = 2)` 范围没问题，但 `skip = 1` 取到 2，不抛。我扫的时候把它也记成问题是因为参数不合法（4 点的星没意义）；实际不会抛，但画出来是五角星，不是方形。两处都改了。

这两个 `static readonly MagicCircle` 字段是类型初始化器。它抛一次，这个类的所有静态成员以后每次访问都抛 `TypeInitializationException`。`WeatherFx.Draw` 每帧被 `FxSystem.DrawBehindNPCs` 调用，每帧抛一次，每帧被 catch 后打一条警告，所以刷屏。

其余 38 处 `Star(...)` 都合法（点数 ≥ 5，skip 在 2 到点数/2 之间）。

### 服务器那边

专用服务器不会走到 FX 绘制：

- `FxSystem.Load` 一开始就 `if (Main.dedServ) return;`，不装 `DoDraw_DrawNPCsOverTiles` 的钩子，所以 `DrawBehindNPCs` 在服务器上根本不会被调。
- 13 个订阅 `DrawWorldBehindNPCs` 的 `ModSystem`（包括 `WeatherFx`）都在 `Load` 里 `if (!Main.dedServ)` 才订阅（逐个看过）。

用户截图里的"服务器控制台"如果是同一个窗口，多半是**"开始并游戏"**（房主自己也是客户端），那个进程有绘制。如果真的是专用服务器窗口，也只会因为类型初始化器抛异常而在第一次访问 `WeatherFx` 的静态成员时（`OnWorldUnload`、`PostUpdateEverything` 之前）报一次，不会每帧。两种情况都由同一个根因解释，修了就没了。我找到的日志（见第 3 节）里没有这条报错，所以没法区分。

### 改动

| 文件 | 改什么 |
|---|---|
| `Common/Fx/MagicCircle.cs` | `Star` 的 skip 夹值改用取过 5 之后的点数（`ClampSkip(n, skip)`），以后传小点数不会抛。注释写明三角形、方形用 `Polygon` |
| `Content/Ritual/Weather/WeatherFx.cs` | `.Star(3, 1, ...)` → `.Polygon(3, ...)`（本来想画的是三角） |
| `Content/World/LeyFx.cs` | `.Star(4, 1, ...)` → `.Polygon(4, ...)`（方形） |
| `Common/Fx/FxSystem.cs` | 每个订阅者单独调用；出错的那个只在日志里写一次（带类型名和完整调用栈），之后跳过，别的特效照画。以前一个出错会连累同一帧里排在它后面的所有特效，而且每帧一条。服务器上直接不进这段 |
| `Common/StaticInitCheck.cs`（新） | 内容加载完（`PostSetupContent`，客户端和服务器都跑）时把本 mod 所有类型的静态初始化器跑一遍，抛异常的类型各记一条 `Error`，带真正的原因。以后这种问题在加载时就看到一行日志，不用等到某个画面第一次画 |

### 验证

- 编译：`error CS` 0 个（游戏开着，不能打包，见第 5 节）。
- 我写了一个小程序（不在仓库里），把新编译出的 `ArcaneResonance.dll` 和 tModLoader 的库一起加载，对所有 645 个类型跑静态初始化：**645 个通过，0 个失败**。这包括 `WeatherFx`、`LeyFx`。没有拿旧版本跑对照（旧 dll 已被覆盖），异常本身来自 `Math.Clamp` 最小值大于最大值，这是文档里写明会抛的情形。

## 2. 现象二：`Read underflow 42 of 48 bytes caused by InnoVault in HandlePacket`

**结论：不是我们的包。**

证据（反编译 tML 1.4.4.9 的 `Terraria.ModLoader.ModNet.HandleModPacket`）：

```csharp
short id = reader.ReadByte();                       // 包头第一个字节是发送方 mod 的网络 ID
int start = (int)reader.BaseStream.Position;
int expected = length - 1 - 1;
GetMod(id)?.HandlePacket(reader, whoAmI);
if (!ReadUnderflowBypass && reader.BaseStream.Position - start != expected)
    throw new IOException($"Read underflow {reader.BaseStream.Position - start} of {expected} bytes caused by {GetMod(id)?.Name} in HandlePacket");
```

1. 消息里的 mod 名来自包头的 mod ID。我们的包是 `ModContent.GetInstance<ArcaneResonance>().GetPacket()` 建的（`ArcaneNet.Start`，全仓只有这一个入口），包头是我们自己的 ID。
2. 每个 mod 的 `HandlePacket` 只读自己那个包的字节。读多读少只会让**那一个 mod 自己**报 underflow，不会让别的 mod 的读取错位。如果是我们读错了，消息里写的会是 `ArcaneResonance`。
3. 全仓没有引用 InnoVault，没有 `HijackGetData`、`HijackSendData`，没有对 `NetMessage` 的 On 钩子，没有改别的 mod 的包。
4. 数字 42/48、41/55、41/46、40/51 里"期望值"每次不同：是 InnoVault 自己的变长消息，它的处理函数读到约 40-42 字节就停，后面还剩 6-14 字节没读。这是 InnoVault（或服务器和客户端装的 InnoVault 版本不一样）自己的问题。

建议用户：确认服务器和客户端的 InnoVault 是同一个版本；去掉其他 mod 只留我们和它再试一次，看是否仍然出现；仍出现就报给 InnoVault 作者，附上这段证据。

### 顺手查了我们自己所有包的读写是否对称

写了一个脚本（`pktscan.ps1`，在 scratch 里，没提交）列出每条消息的"发送写入顺序"和"接收读取顺序"，再逐条对照代码：

- 范围：全部自定义消息（核心、研究、炼金、字形、仪式、不谐各号段），加上所有 `NetSend / NetReceive`（物品、方块实体、世界数据）。
- 全部字段顺序和类型一致，除了下面两处：

| 位置 | 问题 | 改 |
|---|---|---|
| `DiscordLand.SendFx` / `HandleFx`（消息 137 `LandFx`） | 发送方写 `(byte)changed.Count` 然后写**全部**点；接收方只读 `min(n, 64)` 个。一批超过 64 个点时，客户端少读，tML 会报 `Read underflow ... caused by ArcaneResonance`（我们自己的，不是 InnoVault 的）。一批目前通常不到 64，所以这次没触发 | 发送方也按 64 封顶（`FxMax` 常量，两端共用），写多少读多少 |
| `WardSystem.NetSend / NetReceive`（世界数据） | 镇印所有者 `Owner`（`-1` 表示没人）写成 `(byte)`，客户端读成 255，不是 -1。不会读错位，但客户端看到的所有者是 255，画特效时 `FxSafety.Intensity(255, ...)` 把 255 当玩家编号 | 改成写 `short`、读 `short` |

另外，上一轮（M2-8）加的 `StartRequest` 多一个字节，两端都改了，对称。

没做：`ArcaneNet.Handle` 没有"读完才算完"的检查。如果以后某个处理函数提前 `return` 而没读完剩下的字段，tML 会报我们的名字，要看日志才知道是哪条消息。需要的话再加。

## 3. 日志

- 日志目录：`C:\NGame\steam\steamapps\common\tModLoader\tModLoader-Logs\`（不在 Documents 下）。
- 当前的 `client.log` 是 0 字节（客户端还开着，日志被占用）；`server.log`（02:06 启动的新服务器）没有任何 `WARN` / `ERROR`。
- 上一轮的 `server.log`、`server2.log`、`client.log` 在 `Old\2024-01-04-385.zip` 和 `-384.zip` 里，我解开搜了 `FX draw failed`、`type initializer`、`underflow`、`[ERROR]`、`[WARN]`：**0 条命中**。用户看到的那些刷屏是聊天栏和控制台里的，没进这些文件（或者在还没落盘的那一次运行里）。所以完整调用栈我拿不到，上面的原因是从代码和异常条件推出来的，加上第 1 节的类型初始化器全量检查（修之前该类型必抛，修之后全部通过）。

## 4. 提交

| sha | 内容 |
|---|---|
| `0466353` | 代码 |
| 本报告 | 单独一个提交（sha 见 work_report） |

工作区里还有 `Localization/*.hjson` 两个文件被改：这是 tML 在用户游戏运行时按英文文件把我们追加的点号键改写成嵌套格式（`m2-5-integrate.md` 第 2.3 节说过会这样），不是我改的，这次没提交。要提交的话，进游戏一次后合并看一下 diff 再提。`docs/dev/m2/m2-review.md` 是评审会话放的，也没动。

## 5. 打包

用户的游戏（客户端和服务器）正开着，tML 拒绝打包（`TML003: Please close tModLoader or disable the mod in-game`）。所以这次**只编译、没打包**：`Mods\ArcaneResonance.tmod` 还是 M2-8 的版本，**用户要先关游戏，才能装上这次的修复**。

关游戏后在项目目录运行 `dotnet build --no-incremental` 就会打包（或者交给我）。

## 6. 用户复测步骤

1. 关掉游戏和服务器。让我（或用户）在项目目录运行 `dotnet build --no-incremental`，确认最后一行 `0 个错误`，且 `Mods\ArcaneResonance.tmod` 的时间是刚才的。
2. 开服务器（专用服务器窗口或"开始并游戏"都行），**先看控制台和 `tModLoader-Logs\server.log`**：
   - 加载完后不应有 `Static initialiser of ... failed`（这是新加的检查，有就是还有同类问题，把那行发我）。
   - 不应再出现 `FX draw failed`。
3. 客户端进服，进一个有天象仪式的世界（有风之仪式、晨昏仪式的唤风 / 晨昏基座也行，不放也行，因为以前是每帧报，不管有没有仪式）。聊天栏不应再刷 `FX draw failed`。
4. 放一个唤风基座阵（风之仪式）看建造画面：三个旋转的符文环、三角、风线；晨昏基座阵看半圆日轮。单人和联机都测。
5. 手拿占卜叉、戴灵视护符，靠近灵气节点：脚下应出现灵脉的方形涟漪环（`LeyFx` 的 `PingRing`）。
6. 联机里放不谐地的事件（用调试器"当前格不谐 +400"到 800 以上），看石头变紫时客户端聊天栏有没有 `Read underflow ... caused by ArcaneResonance`。
7. `Read underflow ... caused by InnoVault` 如果还在：这是 InnoVault 自己的，试着只装我们和 InnoVault 再进服；或确认服务器和客户端的 InnoVault 版本一致。
8. 如果还有任何新报错，把 `tModLoader-Logs\server.log` 和 `client.log` 发我（客户端要先关掉游戏，日志才会写完）。

## 7. 没做 / 没测

- 没进游戏测，没拿到当时的日志。
- 没有打包（游戏开着）。
- 评审建议里的其余项仍没做。
