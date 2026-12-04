# M5 C 组：秘仪

> 分支 `m5/c`，起点 `6b18577`，提交前缀 `M5-C：`。没推送，没进游戏。行为结论来自读码、反编译、编译和 `tools/rite_matrix`。
> 本机构建会覆盖 `Mods\ArcaneResonance.tmod`（含本组改动）。集成者合并后要在 main 上重新打包。

## 0. 一页结论

| 项 | 结果 |
|---|---|
| 柱事件能否重开 | **能**（第 1 节）。但重开要再打一次拜月教徒，所以 S4 选**放宽版** |
| ① S4 余烬 | 做：服务器按"这一发对准的柱"发，新文件 `EmberGrant.cs` |
| ② S7 冻结 | 做：`CounterLinkSync.RegisterHold`，上限 180 秒常量，不写回 60 秒 |
| ③ S13 | 做：K1 部件按母体 6% 预算 |
| ④ 双镜预算 | 做：每次施放各一份预算。离线算过，旧写法最坏 12% 等于两次施放各 6%，没有超设计，改动只是让两次施放互不吃 |
| ⑤ 位置守卫 | 第 3.5 节。其余 NPC 回拨本来就每端各算，核对后保留；**M4 S5 给 Bind/Domain/Anchor 加的三处守卫已删**（裁定：与其他 7 处减速一致），恢复每端各算 |
| ⑥ 镇印事件结束即撤 | 做：`WardSystem.RegisterKind(isOver)`，炉心、磁乱用 |
| ⑦ 配方自检 | 做：调试动作"配方自检"，新文件 `RecipeSelfCheck.cs` |
| ⑧ 矩阵 | 加 S4 七格、S7 两格，全过 |
| ⑨ Arcana 页 | `arcana.pillar`、`arcana.skyseal` 文字改完；合页入口留 TODO（B 的 `PillarSpreadView` 在 `m5/b`，接线归集成者），见"需集成" |

## 1. 反编译：柱事件能否重开

来源：M4 T4-b 等已用 `ilspycmd` 解 `tModLoader.dll` 的反编译文件，本组直接读，没有重新反编译：`C:\Users\yuanu\.kiro\crew\scratch\tmlsrc\Terraria.NPC.cs`、`scratch\t1\Terraria.WorldGen.decompiled.cs`、`scratch\t4b\Terraria.GameContent.Events.CultistRitual.decompiled.cs`。行号是这些文件里的。

| 事实 | 依据 |
|---|---|
| 拜月教徒（439）每次死亡都调用 `WorldGen.TriggerLunarApocalypse()`，前面没有 `downedAncientCultist` 判断 | `NPC.cs` 85420-85421（`DoDeathEvents` 里 `case 439`） |
| `TriggerLunarApocalypse` 每次新放四根柱（随机顺序）、四个 `TowerActive*` 置真、`LunarApocalypseIsUp = true`、四个护盾设回 `ShieldStrengthTowerMax` | `WorldGen.cs` 81238-81296 |
| 邪教徒仪式能再开：`CheckRitual` 只要 `delay == 0`、困难模式、石巨人和骷髅王已败、场上没有 437；**不看 `downedAncientCultist`** | `CultistRitual.cs` 72 |
| 冷却：教徒出场时 `TabletDestroyed` 设 `delay = 43200` 刻（12 分钟）；每杀一个信徒 `delay` 减 3600 | `CultistRitual.cs` 41-58，`NPC.cs` 39668-39690 |
| 四根柱倒完，`UpdateLunarApocalypse` 调 `StartImpendingDoom`，`LunarApocalypseIsUp = false`；月亮领主死亡也置假 | `WorldGen.cs` 81301-81345，`NPC.cs` 85425 |
| 柱死亡时 `NPCLoader.OnKill` 在 `DoDeathEvents` 之前被调用 | `NPC.cs` 84830-84831 |

**结论**：事件能重开：再打一次拜月教徒（至少等 12 分钟冷却，要走教徒仪式、打教徒），四根柱会再出现。但这条路很贵：还有一个副作用，教徒在事件还没结束时再死，会**多放四根柱**（没有"事件已在进行"的检查）。

**选择**：放宽版。先打死一根柱是常见操作，严格版会让这一行余烬只能靠重打教徒才拿到，M4 的门（天穹封印要四枚）会卡很久。放宽版只多放过一种情形：这一行的柱在本事件里已倒，而且秘印阵核和它配对，则不要求对准，给一次。plan 的验收⑨按放宽版测。

## 2. 变更表（行为与数值）

格式：位置｜旧→新｜依据｜图录或 tooltip 是否同改

| # | 位置 | 旧 → 新 | 依据 | 同改 |
|---|---|---|---|---|
| 1 | 余烬来源 `PillarSigils.cs`、`EmberGrant.cs`、`SigilSystem.cs` | 使用者客户端只要月亮事件在就发"秘印这一行"的余烬 → 服务器按对准的柱判，每人每柱每事件 1 枚 | plan 3.1，反编译见第 1 节 | 是：`arcana.pillar` 页（zh/en）、四枚秘印 tooltip（zh/en）、`arcana.skyseal` 的"时序"一段 |
| 2 | 天穹封印克制时钟 `SkySealRite.cs`、`CounterLinks.cs` | 60 秒（专家 48、大师 39）从上身起倒数 → 射线出现前每刻加回 1 刻，最多冻结 180 秒（常量），之后走完 60/48/39 秒；`CounterTicks` 常量不变 | plan 3.2；`NPC.cs` 109454（减 1）、109371（到期清除只在非客户端） | 是：`arcana.skyseal` 页（zh/en） |
| 3 | `ArcanaBossCap.GroupOf` | K1 部件：非 Boss NPC 的部件不受限、Boss NPC 的部件自成预算 → 一律记入母体，6% 母体 `lifeMax` | t7-fix S13；plan 1.2 | 图录无具体数字变化。`c-balance.md` 的 S13 行见第 5 节 |
| 4 | 双镜 `TwinPrismProj.cs` | 一份静态预算，新施放替换旧的 → 每个导演弹幕一份，光弹带导演号，折回激光走主人最新的活施法 | t7-fix S4；离线算：旧写法两次施放总量 ≤ 前一次已用 + 6% ≤ 12%，等于两次各 6%，没有超 | 是：`TwinPrism` 页加"每次施放各算一份" |
| 5 | 炉心、磁乱镇印 | 醒来后固定 30/25 分钟 → 最长 30/25 分钟，霜月/火星暴乱一结束就撤 | `t5a.md` shortcut 1 | 是：`Frost`、`Martian` 页（zh/en） |

## 3. 逐项说明

### 3.1 S4 余烬（`EmberGrant.cs` 新）

- **谁判**：服务器或单机。`SigilSystem.ServerCast` 在月亮事件里、设好 `CastAim` 之后，先触发新事件 `PillarCastSeen`（只观察，不能拦截），再走原来的柱处理函数。`EmberGrant` 订阅这个事件，所以和"克制有没有成功""是不是残印""调试器的桩处理函数拦不拦"都无关。
- **行的来源**：`RowFor(aimedTower, fallen, core)`（纯函数，矩阵跑它）。严格条件：形态=唤引、`NearestPillar(caster, CastAim)` 活着、阵核与**该柱**签名配对 ≥ 2。放宽：否则看本事件已倒的柱，阵核配对就给那一行。
- **配额**：键 `(玩家名, 行)`，事件结束（`!LunarApocalypseIsUp`，`PostUpdateEverything`）清空。用名字不用槽位。
- **发放**：服务器发 `ArcanaMsg.Event`（`RiteKind.PillarSolar` 号，子类型 1）：`row u8, result u8`（0 给 / 1 没对准 / 2 已领）。只发给使用者客户端。客户端 `QuickSpawnItem`；背包里已有同行余烬就不再发。单机直接走同一个 `Apply`。客户端对包里两个字节做范围检查，超范围丢弃。
- **去掉**：`PillarSigilBase.Shoot` 里原来的客户端发放整段（只留"事件外"那句灰字）。
- **柱倒下记录**：`PillarFallenGlobal : GlobalNPC.OnKill`，只在非客户端、月亮事件在时记。
- **客户端本地标志** `EmberGrant.Claimed(row)`：给合页界面读（plan 3.3），不存档。
- **残印**：柱的配方里"残印"只会由**阵核不配对**产生（`Time`、`Site` 永远为真）。所以"残印也给"在实际游戏里只对**阵核配对的残印**成立，而这种残印只有调试器能造（新动作"余烬：给四枚残印"）。错核做出的残印没有余烬，要用对的核重做。这是 plan 3.1 条件"阵核配对"的直接后果，不是新限制。

### 3.2 S7 冻结

- `CounterLinkSync.RegisterHold(bossType, capTicks)`，天穹封印在 `OnModLoad` 登记 `HoldCapTicks = 180 * 60`。
- `PostUpdateNPCs`（所有 NPC 本刻更新之后）：核心上有克制减益时，核心和每个带这个减益的部件 `buffTime[idx]++`，冻结计数 +1；计数到上限停手。**不写回常量**，所以专家剩 48 秒、大师 39 秒原样保留。
- 射线出现：`SlowOneRay` 摘掉减益，`idx < 0`，冻结表项自动删除；核心死亡或失活也删。
- 净变化为 0 的依据：原版 `UpdateNPC_BuffSetFlags` 在 NPC 自己的更新里先减 1（`NPC.cs` 109454），到期清除在同一次更新里、只在非客户端（109371）；我们的 +1 在之后，所以减益时间到不了 0。
- 客户端：不改任何东西，客户端本地的倒计时数字可能比服务器短，但客户端不清除减益（到期清除只在非客户端），效果在服务器的弹幕生成里。
- 调试：新动作"天穹：报告克制冻结"。

### 3.3 S13

`GroupOf`：在 EoW、`realLife` 两个分支之后、`BossFight.Counts(npc)` 之前，加 `CounterLinks.TryGetParent(npc, ..., out mother) && BossFight.Counts(mother)` → 键与生命取母体。受影响的 K1 联动：机械骷髅王手臂、世纪之花钩、毁灭者体节与尾、石巨人部件、月亮领主头手眼。

### 3.4 双镜预算

`TwinPrismProj`：`caps[director.whoAmI]`（只在主人客户端），光弹 `OnSpawn` 取走并保存引用（导演没了也不丢）；导演 `OnKill` 删表项。光弹的导演号放 `ai[1]`。折回激光走 `CapOfNewest(owner)`（主人最新的活导演，没有就新建一份，见 shortcut）。

### 3.5 位置回拨守卫：逐个核对

结论：**没有加新守卫；删掉 M4 S5 的三处守卫**（`BindRite.cs`、`DomainRite.cs`、`AnchorRite.cs`，第二次提交），十处全部每端各算。理由来自反编译：客户端也跑 NPC 的移动，并用 `netOffset` 把自己的位置慢慢平滑到服务器位置（`NPC.cs` 107540 起），服务器同步的是**速度**，不是回拨后的速度。回拨只在服务器做，客户端在两次同步之间会按完整速度往前走，同步一来被拉回，看上去就是抖。每端都回拨，各端走的是同样的慢速，反而一致。

| 文件 | 回拨的是什么 | 现状 | 判 |
|---|---|---|---|
| `Anchor/AbyssBand.cs:24` | NPC，来自同步的镇印列表 | 每端 | 保留 |
| `GearLock/GearLockRuneProj.cs:60` | NPC（`GearLockHoldGlobalNPC`，减益是原版同步的） | 每端 | 保留 |
| `Martian/MagnetChaosRite.cs:268` | NPC（火星人），注释写明"每端各算" | 每端 | 保留 |
| `Requiem/RequiemSigil.cs:313` | NPC（钟的光环），注释写明每端 | 每端 | 保留 |
| `SleepCloud/SleepCloudProj.cs:220` | NPC（`SleepCloudNPC`），注释写明每端 | 每端 | 保留 |
| `Counters/CounterKitRuntime.cs:76` | NPC（`CounterKitNPC.PostAI`，所有 `Slow` 规则） | 每端 | 保留 |
| `Empress/RainbowSlowGlobal.cs:35` | **弹幕**。弹幕位置出生后不再同步，各端都要自己走；敌弹伤害在被打玩家自己的客户端算 | 每端 | 保留，必须每端 |
| `BasicBind/BindRite.cs:42`、`DomainBasic/DomainRite.cs:45`、`BasicAnchor/AnchorRite.cs:37` | NPC | M4 S5 加了 `netMode != MultiplayerClient` | **已删守卫**，恢复每端各算，注释各写了一句原因 |

**已删守卫**：M4 S5 的理由是"客户端也回拨会和服务器同步的位置打架"，按上面的反编译不成立：服务器同步的是速度，客户端自己也在移动怪，只在服务器回拨会让定身的怪在客户端按完整速度往前走再被拉回。裁定采用这个结论，三处与其余七处一致。联机看定身怪在客户端是否还抖（第 6 节条目 10）。`docs/dev/m4/review-fix.md` 没改，见第 5 节第 6 条。

### 3.6 镇印事件结束即撤

`WardSystem.RegisterKind(..., isOver)`：服务器每刻在"醒着"的镇印上调 `isOver`，真则和到期一样移除并 `Sync()`。炉心 `!Main.snowMoon`，磁乱 `Main.invasionType != InvasionID.MartianMadness`。别的镇印不传，行为不变。

### 3.7 配方自检（`RecipeSelfCheck.cs` 新）

动作名"配方自检：每条配方用自己的阵核和祭品跑一遍真 PickAmong（两种天时，不选自己的标 ✗）"。对每条已登记配方：同基座的配方各复制一份，场景 A 全部天时地利为真，场景 B 只有自己为真；祭品=这条配方自己的祭品；阵核从候选里试（1、2、3 魔素，阶 1-4）：对每个自己的 `CoreOk` 接受的核，真 `PickAmong` 选到自己就记 ✓。所有候选都选不到自己 → ✗，并写出输了给谁。`WorkFilter` 的配方（制作类）没法造工件，列在"⚠ 没测"里。结果既发聊天也写日志。

### 3.8 矩阵

`tools/rite_matrix/Program.cs` 新增：S4 七格（四行对四柱、核不配对、核与任何柱都不配、朝空地、放宽版、已倒的柱不抢对准的、四对子不串、记账键）、S7 两格（常量 180/60 秒与 48、39 秒；`RegisterHold` 0 抛错）。`EmberGrant.RowFor` 多一个可选参数 `coreOk`，只有矩阵传（`Signatures.Get` 读服务器配置，游戏外为空）。

### 3.9 Arcana 页

- `arcana.pillar`（zh/en）：Brief、"余烬"一段、阵核对不上一句、页边。
- `arcana.skyseal`（zh/en）：克制一段改成冻结说法；"时序"里"余烬只能在柱还立着时得到"改成"只能在月亮事件里领"。
- `Frost`、`Martian`（zh/en）：镇印醒着一句。
- `TwinPrism`（zh/en）：每次施放各算一份。
- 四枚秘印 tooltip（zh/en）、`Ember.NotAimed`、`Ember.Already` 两个新键（zh/en）。
- 合页入口：见第 5 节。

## 4. 联机一句话

| 系统 | 谁算数、谁同步 |
|---|---|
| S4 余烬 | 服务器判并记账，一条 `ArcanaMsg.Event` 只发给使用者客户端，客户端发物品；别的客户端不参与 |
| S7 冻结 | 服务器加时间；NPC 减益由原版同步；客户端不参与 |
| S13 | 弹幕所有者的客户端（命中本来就由客户端定） |
| 双镜预算 | 弹幕所有者的客户端；折回激光仍由服务器判、发给所有者 |
| 镇印撤销 | 服务器判，`WorldData` 同步 |
| 配方自检 | 调试动作，服务器或单机 |

## 5. 需集成

1. **合页入口**（plan 3.3）：`CodexData.M4Arcana.PillarResonance.cs` 里已留 TODO。B 的类是 `PillarSpreadView`（在 `m5/b` 上，本分支编不过），接线留给集成者：在 `arcana.pillar` 上挂入口。合页读 `EmberGrant.Claimed(row)`（行 = `PillarResonanceRite.Rows` 的下标）。本组没有写任何"点合页按钮"的文字，接线时再补一句。
2. **`c-balance.md` S13 行**（由集成者抄入）：`S13｜K1 部件（机械骷髅王手臂、世纪之花钩、毁灭者体节与尾、石巨人部件、月亮领主头手眼）命中，直接按母体 lifeMax 记入母体 6% 预算，与 ArcanaBossCap.GroupOf 对 realLife 部件的做法一致｜之前非 Boss 的部件不受限、是 Boss 的部件自成预算｜离线能核吗：能（预算数 = 母体 lifeMax × 0.06）｜手测：对机械骷髅王，头和手臂合计伤害不超过它最大生命的 6%`。
3. **打包**：本组的构建覆盖了 `Mods\ArcaneResonance.tmod`；合并后在 main 重打。
4. **`docs/dev/m5/handtest.md`**：并入第 6 节十一条。
5. 主 hjson：本组没有动。
6. `docs/dev/m4/review-fix.md` 的 S5 行被 M5-C 撤回（Bind/Domain/Anchor 的守卫已删，恢复每端各算）。本组没改那份文件，集成者按需处理。

## 6. 手测怎么看

调试器动作名全部在合并后能找到（本组注册的在 `PillarResonanceDebug.cs`、`SkySealDebug.cs`、`RecipeSelfCheck.cs`；M4 的"事件：月亮事件"等在 `M4DebugActions.cs`）。

| # | 入口 | 预期 | 最早可测进度 | ★ |
|---|---|---|---|---|
| 1 | "事件：月亮事件（四根天界柱，开始/停止）"→"四柱共振：全套"（给四枚现成秘印，各配一根柱）→站在四根柱的 150 格内，鼠标各指一根，放对应的那枚 | 每放一枚，那根柱护盾少 25%，背包里多**那根柱**的余烬；共 4 枚各不同 | 进入困难模式（全套会设）；真实进度：拜月教徒后 | ★ |
| 2 | 再点几次"全套"拿多枚同一行的秘印，对**同一根柱**连放 | 第一次得 1 枚；之后灰字"这根柱的余烬已经在你手里了"；不会多出第二枚 | 同上 | ★ |
| 3 | 鼠标指向没有柱的地方（离柱 150 格以外，或指向配不上的那根柱）放 | 灰字"这一发没有对准对应的柱，没有余烬"；没有余烬 | 同上 | ★ |
| 4 | "余烬：给四枚残印（阵核配对…）"，对准各自的柱放 | 柱护盾不变（残印不克制），仍得那根柱的余烬 | 同上 |  |
| 5 | 把事件"停止"再"开始"，再放一枚 | 重新可拿（背包里已有的话不会重复发，但会算已领） | 同上 | ★ |
| 6 | "柱：四根柱护盾清零 / 复原（开关）"清零后打死一根柱（或弄死它），再用**那一行**的秘印朝空地放；另用"余烬：报告领取记账、本事件已倒的柱、本机已领"看记账 | 得到那根柱的余烬一次，第二次灰字已领；报告里"已倒的柱类型"含这根柱 | 同上 | ★ |
| 7 | 联机：A 当主机，B 中途进服；B 放对准某柱的秘印 | 余烬出现在 **B** 的背包，不在 A 的；B 重新进服后再放，提示没有重复 | 联机，同上 | ★ |
| 8 | "天穹：全套"→"召唤：月亮领主"→放天穹封印秘印，立即"天穹：报告克制冻结"；等 70 秒再报告；等头放第一束射线后再报告 | 放下时核心上剩 60 秒（专家 48、大师 39）、已冻结约 0；70 秒后剩余**不变**、已冻结约 70 秒；射线一放，克制消失、已冻结表空；那一束射线转得慢；一直没射线则 180 秒后才开始走剩余时间 | 月亮领主可召唤（调试器），真实进度：月亮领主 | ★ |
| 9 | "炉心：开霜月并召冰雪女王"，镇印醒来后用"事件：霜月（开始/停止）"停止；磁乱同样用"事件：火星暴乱（开始/停止）" | 事件一停，镇印的圈和效果马上消失（以前要等 30/25 分钟） | 霜月、火星暴乱可开 |  |
| 10 | 联机：A 主机，B 客户端；对一群怪放通用封锁（定身）、通用领域、通用锚定，再放安眠云/安魂钟，在 **B** 的屏幕上看怪（M4 S5 的三处守卫已删，第 3.5 节） | 定身的怪在 B 上不抖、不往前滑再被拉回；定身 1.5 秒内位置基本不动 | 联机，任一时期 | ★ |
| 11 | "配方自检：…" | 回复"已登记 N 条，✓ x，✗ 0，⚠ 没测 y"；⚠ 列出制作类配方和找不到合格阵核的配方 | 任何时候，进世界后 | ★ |
| 12 | "召唤"机械骷髅王 + "齿轮卡锁：全套"，放秘印和符文弹幕，同时看对头和手臂的伤害 | 头和手臂的合计不超过它最大生命的 6%（S13） | 机械骷髅王可召唤 |  |
| 13 | 双镜：连放两枚秘印（前一枚的光弹还在飞），打同一个双子之一 | 两枚各自最多 6%，互不占用预算（难测，只验没有报错和两枚都有伤害） | 双子魔眼可召唤 |  |

## 7. 检查

| 项 | 结果 |
|---|---|
| `dotnet build --no-incremental` | 0 error CS、0 warning CS；编前查过没有别的 dotnet 构建；编后 `dotnet build-server shutdown` |
| `tools/rite_matrix` | "游戏外检查：全部通过"，无 ✗、无 `[ ]`，新增 S4 七格、S7 两格 |
| 配方自检动作 | 只能在游戏里跑，本轮**未跑**（编译通过；代码审阅）。矩阵里没有对应格 |
| `tools/codex_check.py` | 188 页，1310 zh 键 = 1310 en 键，无输出错误 |
| 语言文件 | 75 对 `zh-Hans_*`／`en-US_*` 键集合逐份一致（hjson 解析） |
| `Mods\` | 只有 `ArcaneResonance.tmod`（本机构建，含本组改动），`enabled.json` 603 字节、没有分支条目 |
| 编码 | 新增与改动的 `.cs`、`.hjson`、`.md`、`Program.cs`：UTF-8 无 BOM、CRLF、裸 LF 0 |
| 改动文件 | 只在 `Content/Ritual/**`、`Content/Codex/CodexData.M4Arcana.PillarResonance.cs`、`Localization/*Arcana*`、`*M3ArcanaTwinPrism*`、`tools/rite_matrix/**`、本报告 |

## 8. shortcut 清单

1. 余烬"对准"沿用克制的算法：离鼠标最近、在你 150 格内的柱，没有"鼠标到柱最大距离"。
2. 记账键是玩家名，同名的两个人共用配额。
3. 客户端发放只查背包（不含存钱罐、箱子）：把余烬放进箱子后再领，会再给一枚。
4. 合页用的"已领"是本地标志，不存档；重连后显示"未领"。
5. 放宽版的"柱已倒"只在本事件里记，事件结束清空；教徒再死、事件内再放四根柱（原版行为）时，已倒的记录不清。
6. 冻结 180 秒是整数，没实测；上限太短就改 `HoldCapTicks`。
7. 冻结在服务器做；客户端本地减益倒计时的显示可能比服务器短。
8. 双镜折回激光走"主人最新的活导演"；施法已结束时给一份新预算。
9. 配方自检不测制作类配方（要工件）；阵核是暴力候选，不看真实的世界条件；不测 `PickRecipe` 对输入的准备（真阵心的"报告"动作测它）。
10. 镇印撤销只在服务器判，客户端到 `WorldData` 同步前的几刻内还会画圈。
11. 位置回拨：每端各算，删了 M4 S5 的三处守卫，见第 3.5 节，已列手测 10。

## 9. 没验、建议

- 没验：所有游戏内行为（余烬的联机路径、冻结的净变化为 0、镇印撤销、配方自检的输出、K1 部件预算）。
- 建议：事件内教徒再死会多放四根柱，原版就有，本组不处理。要不要在 M5 防，请集成者定。
- 联机看定身怪在客户端是否还抖（手测 10）；抖的话问题不在这三处守卫。
