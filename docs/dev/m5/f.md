# M5 F：`Mod.Call` 接口

分支 `m5/ef`（自 main `e58cfb9`，在 E 之后），前缀 `M5-EF：`。给别的 mod 用的说明在 `docs/dev/m5/modcall.md`。没进游戏，没推送，不读不写 Calamity。

## 0. 结论

| 项 | 结果 |
|---|---|
| 反编译核实 `AppliesToEntity` 晚登记 | 第 1 节。**本 mod 的 `CounterGlobalNPC` 不用改成 `lateInstantiation` 判断**；晚登记的真实截止点比 P4 写的“`OnModLoad`”更晚，但窗口按 P4 定的收紧，没有放宽 |
| 4 条命令 | `Version`（返回 `1`）、`RegisterAspects`、`RegisterSignature`、`RegisterBossClue`；魔素一律用名字 |
| 调用时机 | 只在别的 mod 自己的 `Load` / `OnModLoad` 里接受；本 mod 的 `SetStaticDefaults` 起返回 `false` |
| 自测 | 调试器动作“Mod.Call 自测”，47 项；同一份代码我在游戏外跑过（第 3 节）：**47 项全过** |
| 编译 | `dotnet build --no-incremental`：0 error CS，0 warning CS |

## 1. 反编译核实：`AppliesToEntity` 在晚登记时的行为

方法：`ilspycmd`（`DOTNET_ROLL_FORWARD=Major`）反编译 `C:\NGame\steam\steamapps\common\tModLoader\tModLoader.dll`，输出在 `C:\Users\yuanu\.kiro\crew\scratch\ef\` 下，类型：`Terraria.ModLoader.ModContent`、`NPCLoader`、`Core.GlobalLoaderUtils<,>`、`Core.GlobalTypeLookups<>`、`GlobalType<,>`、`ProjectileLoader`、`Mod`。

### 1.1 事实

1. **载入顺序**（`ModContent` 载入函数）：第一轮对每个 mod 依次 `Autoload()`、`Mod.Load()`、`SystemLoader.OnModLoad`；全部 mod 做完后 `ResizeArrays`；第二轮对每个 mod 依次 `Mod.SetupContent()`（每个 `ModType` 的 `SetStaticDefaults`，包括 `ModSystem`）；`ContentSamples.Initialize()`；第三轮对每个 mod 依次 `PostSetupContent()` 与 `ModSystem.PostSetupContent`；**然后**才 `NPCLoader.FinishSetup()`。
2. **`AppliesToEntity` 只在 `NPCLoader.FinishSetup` 里被对每个 NPC 类型各算一次**：`FinishSetup` 调 `GlobalLoaderUtils<GlobalNPC, NPC>.BuildTypeLookups`，它对每个类型 `temp.SetDefaults(type)`；这时 `Initialized` 还是假，走 `SetDefaultsBeforeLookupsAreBuilt`，先用 `lateInstantiation: false` 问一遍，`ModNPC.SetDefaults` 之后再用 `lateInstantiation: true` 问一遍；结果记进每个全局的 `AppliesToTypeSet` 和每个类型的全局列表，最后 `GlobalTypeLookups<>.Init(...)`。
3. **`Init` 之后不再问**：`GlobalLoaderUtils.SetDefaults` 在 `Initialized` 为真时只取 `SlotPerEntityGlobals[type]`、`HookSetDefaultsEarly/Late[type]`，没有一处再调 `AppliesToEntity`；`GlobalTypeLookups.AppliesToTypeCacheLookup` 也只读缓存。
4. `ContentSamples.Initialize()`（第二轮之后、第三轮之前）也会 `SetDefaults` 每个 NPC 做样本，那是 `Initialized` 为假的路径，会问 `AppliesToEntity`，但**结果不进类型缓存**（`UpdateGlobalTypeData` 只在 `BuildTypeLookups` 内才有值），只影响样本实体。
5. `ProjectileLoader.PreDraw/PostDraw` 的顺序（E 用到）：全局先于弹幕自己的 `PreDraw`，弹幕自己的 `PostDraw` 先于全局（与本 F 无关，记在这里避免重做）。

### 1.2 对本 mod 的结论

- 本 mod 里读签名表做 `AppliesToEntity` 的**只有** `CounterGlobalNPC`（`Content/Ritual/MirrorGlare.cs:42`，`Signatures.Has(npc.type)`）。签名在 `FinishSetup` 之前登记就会被它“看到”，之后登记**永远看不到**（第 3 条）：这个 NPC 的适应记账（`CounterGlobalNPC.Adapted`）静默缺失，其余读运行时表的代码（秘印判断、扫描、真名书）仍然工作，于是会出现“一半生效”。
- **P4 的窗口（别的 mod 的 `Load` / `OnModLoad`）完全落在安全范围内**；真实的安全范围到“所有 mod 的 `PostSetupContent` 结束”。所以 plan 2.6 F 的 ③ 的备用方案（把 `CounterGlobalNPC` 等改成 `lateInstantiation` 判断）**不需要**：数据在评估之前就定了，改成晚判断只会让评估更晚、仍然在 `FinishSetup` 里一次性算完，对晚于它的登记无帮助。
- `AspectRegistry` 在本 mod 自己的 `PostSetupContent` 冻结，但本接口只**读**魔素名（`TryGet`），不登记新复合魔素，所以冻结不限制本接口。
- `SignatureWorld.Rolled`（世界随机签名）按世界加载时抽，只对 `RandomPool` 非空的签名；本接口登记的签名 `RandomPool` 为空，不受影响。

### 1.3 建议（不做，等决定）

窗口可以放宽到别的 mod 的 `PostSetupContent` 结束为止：很多 mod 习惯在 `PostSetupContent` 里做跨 mod 集成。放宽要同时处理：本 mod 的 `AspectSystem.PostSetupContent` 会覆盖 6 个原版物品的魔素（登记顺序问题）；调用顺序按 mod 加载顺序，依赖本 mod 的 mod 一定晚于本 mod 的 `PostSetupContent`。改动只在 `ApiSystem`（把关窗口挪到 `PostSetupContent` 之后的 `PostAddRecipes` 一类钩子）和 `modcall.md`。**按 P4 已定，这次没做。**

## 2. 实现

| 文件 | 作用 |
|---|---|
| `ArcaneResonance.cs` | `Load()` 开窗口；`Call` 重写，转给 `ArcaneApi.Call`；`Unload` 不变 |
| `Common/Api/ArcaneApi.cs` | 四条命令的解析与全部校验；`Run` 把任何异常变成拒绝；`Call` 加锁、记日志 |
| `Common/Api/ApiTarget.cs` | `ApiTarget`（“存在吗、有了吗、写进去”）、`LiveTarget`（真实表）、`RecordingTarget`（只记录，自测用） |
| `Common/Api/ApiSystem.cs` | `SetStaticDefaults` 关窗口；`OnModLoad` 登记调试器动作“Mod.Call 自测” |
| `Common/Api/ApiSelfTest.cs` | 自测 47 项 |
| `Localization/*M5F.hjson` | 一条通用克制台词 `Api.CounterLine`（中英） |
| `docs/dev/m5/modcall.md` | 给别的 mod 作者的说明 |

### 2.1 校验（每条都有自测）

| 命令 | 校验 |
|---|---|
| 全部 | 第一参数是字符串；命令名不分大小写；参数个数；任何异常 → 拒绝；登记类先查窗口 |
| `RegisterAspects` | `kind` ∈ Item、Tile、Npc；`type` 在 `ItemLoader.ItemCount` / `TileLoader.TileCount` / `NPCLoader.NPCCount` 以内；名字 1 到 8 个、非空、≤ 32 字符、都存在；同名最多 4 次；已有数据不覆盖 |
| `RegisterSignature` | NPC 类型存在且没签名；魔素 2 到 3 个、都是基础魔素、不重复；形是 Burst..Summon 的名字或 0..5（不收 Qiyao、不收数字字符串）；减益类型存在且不是别的签名的克制减益；`ticks` 300..3600 |
| `RegisterBossClue` | NPC 类型存在；魔素名是基础魔素；没有已登记的线索 |

整数参数接受 `int`、`short`、`ushort`、`byte`、`sbyte` 和范围内的 `long`；浮点、字符串都拒绝。

### 2.2 为什么 `RegisterAspects` 有三个 `kind`

plan 写的是 `RegisterAspects(kind, type, aspectNames[])`，没有写 `kind` 的取值。代码里魔素有三张表：物品（`AspectSystem`，坩埚与扫描读）、方块和 NPC 的扫描点（`ResearchData.Tiles`、`ResearchData.Npcs`）。取这三个，没有加别的。

## 3. 自测结果

| 做法 | 结果 |
|---|---|
| 游戏外跑同一份决策代码：`C:\Users\yuanu\.kiro\crew\scratch\ef\harness`（引用已编译的 `ArcaneResonance.dll`，像 `tools/rite_matrix` 那样用反射填 `AspectRegistry`，调 `ApiSelfTest.Execute`；不在仓库里） | **47 项，全部通过** |
| 游戏内：调试器动作“Mod.Call 自测” | **还没跑**（没进游戏）；预期同样 47 项过 |

47 项构成：成功例 7（版本两条、三条登记各一、工艺列表写法两种）；登记签名交给 `Signatures.Match` 验 1（对上 2、换形 0、残印 0）；魔素点数 1；重复登记 4；坏参数 28；真实窗口与真实 `Mod.Call` 入口 2；窗口关着 4。

游戏外跑覆盖不到的：`LiveTarget` 的几行写入（`Signatures.Register`、`ResearchData.AddBossClue` 等一行一调）；别的 mod 的 `Load` 里的真实调用；窗口在真实载入顺序里的开与关（读码与反编译核了，没跑）。

## 4. 手测怎么看

| # | 做什么 | 预期 | 最早可测进度 | ★ |
|---|---|---|---|---|
| F1 | 调试器：右键切到最后几个模式里的“Mod.Call 自测”，左键 | 聊天出现“Mod.Call 自测：47 项，全部通过（接口版本 1）”；有失败会列出“✗ 原因” | 开局，进世界即可 | ★ |
| F2 | 同上，但进的是与别的 mod 一起加载的存档（Calamity 等） | 同样 47 项过；日志里没有 `Mod.Call ... refused` 之外的异常；本 mod 载入没有因为 `Call` 重写出错 | 开局 | ★ |
| F3 | 看 `client.log` | 载入阶段没有任何别的 mod 调本接口时，日志里没有 `Mod.Call` 行（正常）；有人调就会有 `accepted` 或 `refused` 行 | 开局 |  |
| F4 | 有空配一个测试 mod：在它的 `OnModLoad` 里调 `modcall.md` 的示例，进世界扫描它的 Boss | 日志 `accepted`；扫描那个 Boss 揭示签名的第一个魔素；用魔素对得上的秘印打它，挂上你的减益 | 需要测试 mod，**本轮没做** |  |
| F5 | 同一个测试 mod 在 `PostSetupContent` 里调 | 日志 `refused: outside the registration window`；返回 `false` | 同上 |  |

## 5. shortcut 清单

- 窗口按 P4 收紧（只到别的 mod 的 `Load` / `OnModLoad`）。真实安全范围更宽，见 1.3，放宽时要处理原版物品魔素被覆盖。
- `RegisterAspects` 的 `Item` 不覆盖已有数据，但本 mod 的 `AspectSystem.PostSetupContent` 会覆盖 6 个原版物品；已写进 `modcall.md`。
- 克制台词是一条通用的，调用者不能自带（没有传本地化键的参数）。
- 登记不能撤销，要重载 mod；`ApiTarget` 里没有 `Remove`。
- 签名没有随机池（`RandomPool` 为空），所以是固定的。
- 量级上限（名字 8 个、同名 4 次、ticks 300..3600）是按现有数据取的，没有设计表依据，是【估算】。
- 自测用 `RecordingTarget`，不写真实表，所以验不到“真实表真的收到了”；`LiveTarget` 是一行一调，靠读码。

## 6. 没做、没查

- 没进游戏，没有别的 mod 真实调用过本接口。
- 没验 `Mod.Call` 返回值被别的 mod 以 `object` 接收后的拆箱（`(bool)arcane.Call(...)`）：返回的就是装箱 `bool` 与 `int`。
- 没查别的 mod 的 `GetLocalization` 缺失时 `CounterLine` 的显示（本 mod 自己的键，在 `M5F.hjson` 里有中英）。
- 没动 `build.txt`、没动 `Content/Debug/**`。

## 7. 需集成

- `handtest.md`：把第 4 节 F1、F2 并入“跨系统”段。
- 无主 hjson、无 `.csproj`、无 `docs/design/**` 改动。
