# Mod.Call 接口（给别的 mod 的作者）

[项目首页](../../../README.md) · [文档导航](../../README.md)

接口版本 **1**。入口见 [ArcaneResonance.Call](../../../ArcaneResonance.cs)。[ArcaneApi](../../../Common/Api/ArcaneApi.cs) 核对参数，[ApiTarget](../../../Common/Api/ApiTarget.cs) 写入目标，[ApiSystem](../../../Common/Api/ApiSystem.cs) 关闭注册窗口并登记[调试器自测](../../../Common/Api/ApiSelfTest.cs)。

## 1. 先看这三条

1. **调用时机**：登记类命令（`RegisterAspects`、`RegisterSignature`、`RegisterBossClue`）**只在你自己 mod 的 `Load` 或 `OnModLoad` 里调用**。游戏进入“载入内容”阶段（本 mod 的 `SetStaticDefaults` 起）之后，这三条一律返回 `false`。`Version` 任何时候都能调。
2. **你要在自己的 `build.txt` 里引用本 mod**：`modReferences = ArcaneResonance`（强引用）或 `weakReferences = ArcaneResonance`（弱引用，对方没装时 `ModLoader.TryGetMod` 返回 `false`）。tML 按引用顺序加载，这样本 mod 先加载，你的 `Load` 才在窗口内。
3. **魔素一律用名字（字符串）**：`"Fire"`、`"Water"`、`"Earth"`、`"Air"`、`"Life"`、`"Void"`、`"Order"`、`"Chaos"` 八个基础魔素，以及复合魔素 `"Magma"`、`"Growth"`、`"Mist"`、`"Crystalline"`、`"Decay"`、`"Storm"`、`"Light"`、`"Spirit"`、`"Frost"`、`"Aether"`。名字区分大小写。不用整数 id：复合魔素的 id 在本 mod 载入末尾才定，别的 mod 拿不到稳定的整数。

任何错误输入都**不抛异常**：返回 `false`，原因写进 tML 日志（`client.log` 或 `server.log`）里以 `Mod.Call <命令>: refused:` 开头的一行。成功返回 `true`（`Version` 返回 `int`）。

## 2. 四条命令

| 命令 | 参数 | 成功返回 |
|---|---|---|
| `"Version"` | 无 | `int`，当前为 `1` |
| `"RegisterAspects"` | `string kind`、`int type`、`string[] aspectNames` | `true` |
| `"RegisterSignature"` | `int npcType`、`string[] aspectNames`、`string form`（或 `int`）、`int buffType`、`int ticks` | `true` |
| `"RegisterBossClue"` | `int npcType`、`string aspectName` | `true` |

命令名不分大小写。参数个数、类型必须对得上；整数参数可以是 `int`、`short`、`byte`、`ushort`、`sbyte` 或范围内的 `long`，不能是浮点或字符串。

### 2.1 `RegisterAspects(kind, type, aspectNames[])`

给一个物品、方块或 NPC 登记魔素。

- `kind`：`"Item"`（写进魔素表，坩埚与扫描都读它）、`"Tile"`（扫描方块的魔素点）、`"Npc"`（扫描 NPC 的魔素点）。
- `type`：对应类型 id（原版或你自己的，物品 `ItemLoader.ItemCount` 以内，方块 `TileLoader.TileCount` 以内，NPC `NPCLoader.NPCCount` 以内）。
- `aspectNames`：1 到 8 个名字，基础和复合都行。**同一个名字写几次就是几点**，一个魔素最多 4 点。例：`{ "Earth", "Earth", "Life" }` = 土 2、生 1。
- 已有数据的不覆盖：物品已有魔素、方块或 NPC 已有扫描点，返回 `false`。
- 注意：本 mod 在自己的 `PostSetupContent` 里给 6 个原版物品（泥土、石块、火把、凝胶、木头、坠落之星）写了魔素，**会覆盖**你在 `Load` 里给这几个物品登记的值。别登记它们。

### 2.2 `RegisterSignature(npcType, aspectNames[], form, buffType, ticks)`

给一个 Boss 登记隐藏的魔素签名和能克制它的形（秘印的“对上”规则）。

- `npcType`：这个 Boss 的 NPC 类型，必须还没有签名。
- `aspectNames`：**2 到 3 个基础魔素**，互不重复，**第一个是固定魔素**（扫描 Boss 时揭示的那个）。复合名字会被拒绝。
- `form`：`"Burst"`、`"Domain"`、`"Seal"`、`"Mirror"`、`"Anchor"`、`"Summon"` 之一，或 `0` 到 `5`（顺序同上）。不接受工艺形 `Qiyao`。
- `buffType`：克制成功时挂在 Boss 身上的减益的类型，**用你自己 mod 里的减益**（`ModContent.BuffType<...>()`）。不能已经是另一个签名的克制减益。减益本身的效果（减速、增伤等）由你的 `ModBuff` 自己写，本 mod 只负责挂上、计时、同步和“适应”的记账。
- `ticks`：基础持续刻数，`300` 到 `3600`（5 到 60 秒）。本 mod 会按难度缩短。
- 显示的台词：用一条通用台词（“反制已经落下。”），不能自带。

登记后本 mod 会：给这个 NPC 挂上适应记账（`CounterGlobalNPC`）、让扫描、真名书、悟视低语读到它、让秘印按这个签名判断“对上几个魔素”。**副作用**：任何与这个形匹配 2 个以上魔素的核心，将不再被该形的“通用”秘仪接受（通用核心规则会避开所有已登记签名）。

### 2.3 `RegisterBossClue(npcType, aspectName)`

扫描这个 Boss 时揭示的魔素。

- `aspectName`：8 个基础魔素之一。
- 若这个 Boss 也登记了签名，扫描实际揭示的是签名的第一个魔素；这条登记只在它没有签名时起作用。
- 已有线索的返回 `false`。

## 3. 示例（在你的 mod 里）

```csharp
public override void OnModLoad()   // 或 Load()
{
    if (!ModLoader.TryGetMod("ArcaneResonance", out Mod arcane))
        return;                     // 没装
    if (arcane.Call("Version") is not int v || v < 1)
        return;                     // 接口不可用

    int wyrm = ModContent.NPCType<MyBoss.MyWyrm>();
    bool ok = (bool)arcane.Call("RegisterSignature",
        wyrm, new[] { "Fire", "Order", "Earth" }, "Anchor",
        ModContent.BuffType<MyBoss.MyWyrmBound>(), 20 * 60);
    arcane.Call("RegisterAspects", "Item", ModContent.ItemType<MyBoss.WyrmScale>(), new[] { "Fire", "Fire", "Earth" });
    arcane.Call("RegisterBossClue", wyrm, "Fire");
}
```

`Call` 返回 `object`，登记类命令返回装箱的 `bool`。

## 4. 本 mod 的限制与没做的

- **读接口没有**：不能查本 mod 的魔素表、签名。没人要。
- **没有 Calamity 的任何读写**（plan P5）。
- 随机签名：用这条命令登记的签名没有“随世界随机的那部分”（`RandomPool` 为空），是固定的。
- 不能撤销：登记后在本次游戏里改不了；重载 mod 才会清。
- 联机：登记发生在载入阶段，服务器与每个客户端各自执行同一份调用，所以两端表一致。**要求两端装同一个版本的你的 mod**，否则两端表不一致。
- 调用线程：载入阶段在主线程，接口内部加了锁。

## 5. 自测

调试器物品里有动作 **“Mod.Call 自测”**（单机或房主端用）。它用样例数据和各种坏参数跑同一份决策代码，写进一个只记录的目标，**不写真实表**，可反复点。输出一行“N 项，全部通过”或列出失败项。它覆盖：

- 三条登记命令各一个成功例，登记出的签名交给 `Signatures.Match` 验：对上返回 2，换形返回 0，残印返回 0。
- 重复登记 4 种（重复物品魔素、重复签名、同一个克制减益、重复线索）。
- 坏参数 28 种：无参数、空数组、首参不是字符串、未知命令、参数个数不对、整型给了字符串、NPC 类型越界与负数、未知魔素名、签名里放复合魔素、重复魔素名、签名魔素太少、魔素名列表不是数组、列表为空、元素为空、名字太多、同名超过 4 次、未知 `kind`、物品类型越界、未知形、数字字符串当形、工艺形、减益越界、`ticks` 太小、太大、浮点、枚举器抛异常。
- 窗口关着时三条登记命令都返回 `false`，`Version` 仍返回 `1`；并且用真实目标和真实窗口再试一次（窗口应已关）。
- `Mod.Call("Version")` 经真实入口返回 `1`。

没覆盖：别的 mod 在自己 `Load` 里的真实调用（要另配一个测试 mod）。
