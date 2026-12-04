# M5 T5a 只读评审：M4 评审"未细读"的整块

> 日期：2026-12-05。主干 `bd47b9b`。只读评审：没改代码、没编译、没进游戏、没跑 `tools/rite_matrix`。
> 范围：`docs/dev/m5/plan.md` 2.8 的 T5a 一行，对应 `docs/dev/m4/review.md` 第 4 节"未细读"的部分。
> 重点：联机（谁算、谁同步、客户端有没有越权）和乘区上限（`docs/design/m4-systems.md` 11 节、`m3-systems.md` 5.3 节的上限表）。
> 原版行为用反编译源码核对：`Projectile.cs`（`trap` 标志、`Kill` 发消息 29、霜月弹幕的 Buff）、`NPC.cs`（石巨人头的弹幕 258/259）、`WorldGen.dropMeteor`、`Main.stopMoonEvent`、`NetMessage`（风速 `windSpeedTarget` 同步）。

## 0. 结论

| 项 | 数 |
|---|---|
| 必改 | 1 |
| 建议 | 11 |
| 乘区上限问题 | 0（5 个秘仪、以太、立枢、天穹仪式、星核晶都不进伤害乘区；`ArcaneZones` 的 8 档表与 11.1 节逐格相同） |
| 联机越权问题 | 0（所有"算"都在服务器或本人客户端，没有客户端替服务器做决定的地方） |

必改只有一条：霜月炉心和磁乱结界的"每座结界一份计时表"从不清理，第二次在同一格立结界时客户端永远没有暖意、没有磁场减速（联机才出，单人和房主不出）。

## 1. 必改

### M1. 炉心、磁乱结界：每座结界的状态表从不清理，同一格重建后客户端失效

- 位置：`Content/Ritual/Arcana/Frost/FrostHearthRite.cs:90`（`states`）、`:195-198`（`OnTrigger`）、`:209-214`（`WhileActive`）；`Content/Ritual/Arcana/Martian/MagnetChaosRite.cs:91`、`:196-204`、`:211-216`；结界被移除处在 `Content/Ritual/WardSystem.cs:106-111`。
- 现象：`states` 以 `w.Core`（阵核格坐标）为键，只在 `ClearWorld`/`Unload` 清空。结界触发后到期或事件结束被 `WardSystem` 移除时，`states` 里的条目留着，里面的 `Warm`（炉心 180 秒）或 `General`（磁乱 150 秒）已减到 0。
- 为什么：`OnTrigger` 只在服务器和单人跑（`WardSystem.cs:99-123` 在 `PostUpdateWorld`，客户端不跑）。同一格以后再立一座结界，服务器和单人的 `OnTrigger` 会写一个新的 `HearthState`，所以单人没事。联机客户端从不跑 `OnTrigger`，`WhileActive` 里 `TryGetValue` 取到的是上一座结界留下的旧条目，`Warm` 已经是 0。结果：
  - 炉心：`InWarmth` 恒为假，客户端玩家没有免疫冰缓/霜火，也没有回血。回血和免疫都只在本人客户端算（`FrostHearthPlayer`，`:262-291`），所以玩家实际一点好处都没有，而服务器上的女王弹幕减速照常（`Slower` 在服务器 `OnSpawn`）。
  - 磁乱：客户端 `MagnetNpc.PostAI`（`:261-270`）不再减速火星小怪，服务器照减。客户端预测的位置每帧被服务器位置拉回，小怪抖动。
  - 玩家常在同一竞技场、同一格重建（霜月、火星暴乱都能重复打），这条不是边角。
- 建议改法：状态不要跨结界活。二选一，选第一个：
  1. 在 `PostUpdateEverything` 里每 60 刻清一次：`states` 中键不在 `WardSystem.All`（或该结界 `ActiveTicks <= 0`）的条目全部删掉。炉心和磁乱各加 5 行。
  2. 或者给 `WardSystem` 加一个 `OnRemoved` 回调，两个仪式注册时清自己的条目。改动更大，不推荐。
- 验收：联机两端，立炉心→霜月触发→霜月结束→在同一格再立→再次霜月：客户端第二次也有暖意和回血。磁乱同理。

## 2. 建议

### S1. 后加入的客户端，暖期和磁场计时从头开始

- 位置：`FrostHearthRite.cs:211-214`，`MagnetChaosRite.cs:213-216`（代码注释已承认"a client that joined while the ward was awake: warmth starts when this side first sees it"）。
- 现象：中途进服的客户端把 `Warm`/`General` 当满的算，服务器那边已经走了一部分。
- 为什么：炉心只是对后加入者更宽松，不算越权。磁乱的减速两端不一致，后加入的人看到的小怪位置会和服务器有差。
- 建议改法：结界同步下来的 `ActiveTicks` 就是服务器那一刻的剩余刻数，用 `EffectTicks - ActiveTicks` 推已经过去的刻数，`Warm = max(0, WarmTicks - 已过)`。同步值只在结界变化时更新，客户端自己不再减 `ActiveTicks`，所以第一次见到结界时推一次、之后本端自己减即可。M1 改完后一起做最省事。

### S2. `WardSystem.Add` 失败时供品白扣、也不提示

- 位置：`FrostHearthRite.cs:184-185`，`MagnetChaosRite.cs:188-189`；`WardSystem.cs:83`（`wards.Count >= MaxWards` 返回 false）。
- 现象：32 座结界满了，`Complete` 什么都不做，阵核不扣（对），但供品已经被仪式吃掉，没有退还、没有提示。
- 为什么：立枢的 `Complete` 在同样情形会调 `RiteDiagram.Refund`（`NodeCreateRite.cs:100-104`），这两处没有。
- 建议改法：`Add` 返回 false 时照立枢的写法退还并给一句提示。32 座很难碰到，所以只是建议。

### S3. 炉心回血上限靠读 `Player.lifeRegen` 的当前值，和 `LimitAccumulator` 的次序有关

- 位置：`FrostHearthRite.cs:285-290`。
- 现象：`lifeRegen += clamp(MaxRegen(8) - max(lifeRegen,0), 0, 6)`。它读的是调用那一刻的 `lifeRegen`。
- 为什么：`CirclePlayer`、`InlayPlayer` 的回血走 `Player.Limits().AddLifeRegen`（`LimitAccumulator.cs:70-76`，它自己保证"与谁先跑无关"）。炉心如果先于它们跑，读到的是 0，加满 6，随后累加器再加最多 8（每秒 4 点）。两者叠起来最多 14（每秒 7 点），比"总数不超过每秒 4 点"的意图高。`ArcaneLimits.cs:7-9` 写明"秘印和结界的短时效果不计入"，所以不算破上限；只是炉心代码里那个 `MaxRegen - lifeRegen` 的算式给人一种"总量封顶"的错觉，实际不成立。ModPlayer 的执行次序也不能依赖。
- 建议改法：二选一。要么按设计承认炉心在上限之外，把算式改成无条件 `lifeRegen += WarmRegen`（和 `HearthfireProj.cs:317`、`WitheringFieldProj.cs:318` 写法一致），注释说明；要么真要封顶，就走 `Player.Limits()` 的累加器。推荐前者，因为炉心是 30 分钟里前 3 分钟的短时效果。

### S4. 天穹仪式和立枢：冷却、阶段、次数只在开始时查，完成时不复查

- 位置：`Content/Ritual/RiteCore.cs:327-342`（`Finish` 直接调 `recipe.Complete`）；`Content/Ritual/Sky/SkyRites.cs:155-165`（`Block`）、`:167-196`（三个 `run`）；`Content/World/Nodes/NodeCreateRite.cs:74-85`、`:96-106`。
- 现象：`ExtraBlock`（冷却、世界开关、阶段、立枢 12 个上限）只在 `RiteDiagram.Evaluate` 里查，`RiteCore.Finish` 不再查。
- 为什么：两个阵核同时开同一条仪式，两边的 `Block` 都在对方完成前查，都通过：
  - 唤陨：两块陨石（陨石数有 `MeteoriteCap` 的数量封顶，所以最多多落一块）。
  - 星雨、终月：第二次只是重置计时或没事，影响小。
  - 立枢：`Created` 在 11 时两座同时完成会到 13，超过设计的"每世界 ≤ 12"（`m4-systems.md` 7.2）。`AddNode` 只查 `MaxNodes=120` 和间距（`AuraNodeSystem.cs:277`），不查 12 个上限。
- 建议改法：`NodeCreateRite.Complete` 开头加 `if (NodeTokenSystem.Created >= NodeTokenSystem.MaxCreated) { 退还; return; }`。天穹三条的 `run` 里开头加 `if (SkyRiteSystem.CooldownOf(kind) > 0) { 退还; return; }`。两处各 3 行。

### S5. 立枢的"已创造数"不同步，客户端预览不会给出上限的拒绝理由

- 位置：`Content/World/Nodes/NodeTokens.cs:58`（`created`），`:97`（`NoteCreated`）；`NodeCreateRite.cs:82`。
- 现象：`NodeTokenSystem` 里没有 `NetSend`/`NetReceive`（该文件内搜不到），客户端的 `Created` 永远是进服后自己看到的 0。
- 为什么：服务器的 `RitualNet.cs:335-342`（`ServerStart`）才是权威（`:118` 是客户端预览），所以不会放行；只是第 13 座节点在客户端预览里显示"可以做"，开始后被服务器拒，体验差。
- 建议改法：把 `created` 写进 `NetSend`/`NetReceive`（天穹冷却的写法，`SkyRiteSystem.cs:222-232`）。

### S6. 唤陨失败时的提示不分"上限满了"和"没落成"

- 位置：`SkyRites.cs:167-181`；`SkyRiteSystem.cs:125-133`。
- 现象：`CallMeteor(out bool capReached)` 的 `capReached` 在 `Meteor` 里没被用，两种失败都说"天上的石头已经够多了"并退还供品。
- 为什么：`WorldGen.dropMeteor` 在没有合适落点或落点被玩家挡住时也会返回（反编译里它先数陨石、再找落点，找不到就静默返回），这时再说"石头够多"是错的，玩家会以为陨石满了。
- 建议改法：`capReached` 为真才用 `MeteorEnough`；否则用一句"没找到落点"的新文本。

### S7. 以太：冷却表在进服时清空，换武器能连续保命

- 位置：`Content/Inlay/AetherWard.cs:25-27`（`readyAt`，`OnEnterWorld` 清空）、`:37-52`。
- 现象：冷却记在本人客户端的内存里。退出重进世界，所有武器的冷却归零。冷却按武器类型记，持有多把镶了以太的法器时，每把各有 120 秒。
- 为什么：设计（`m4-systems.md` 5.3）写的是"每件武器每 120 秒一次；同效果不叠"，所以按武器记是照设计的。重进清零不是设计写的，是个小漏洞（致命伤后断线重进即可再救一次，需要付出很大代价，所以只是建议）。另外 `SetImmuneTimeForAllTypes` 管不到持续伤害（燃烧、毒），冷却期里被这类伤害杀死不会被救，符合预期，不用改。
- 建议改法：把 `readyAt` 的截止刻数存进 `ModPlayer.SaveData`（存"剩余刻数"，读档时按剩余刻数还原）。要不要改交给设计：如果接受"断线重进可刷新"，在文档里写一句即可。

### S8. 洞见幻觉可能短暂盖住敌人和弹幕

- 位置：`Content/Research/Insight/InsightHallucinations.cs:139`（每 10 刻检查一次敌人）、`:142`（淡出每刻 0.1）、`:275-285`（画在 `Vanilla: Resource Bars` 前，`InterfaceScaleType.Game`，即盖在世界、NPC 和弹幕之上）。
- 现象：幻觉人影用普通混合画，最高亮度 `MaxBrightness=0.4`。敌人或弹幕进入 8 格范围后最多要等 10 刻才被发现，再用 10 刻淡出。
- 为什么：用户规则"视觉效果不能遮住怪物和弹幕"。快弹幕每刻 30 像素，4 刻就穿过 8 格（128 像素）；这期间它可能被一个 0.4 亮度的人影盖着最多约 20 刻。Rune 和 Light 两种也一样。
- 建议改法：检查改成每 3 刻，`HostileNear` 为真时淡出速度改成每刻 0.34（3 刻消失）。不要改画层（`Game` 层放在 NPC 之下做不到，只能用这个办法）。幻觉只在本地画，不影响联机。

### S9. 立枢和移植的落点规则不一致

- 位置：`NodeCreateRite.cs:58`（`Site` 只查 `IsFree` 间距）对比 `NodeCommon.cs:100-115`（`PlacementProblem` 还查地狱、露天、城镇房屋 25 格）。
- 现象：移植放下时不能在地狱、不能被封死、不能在城镇房屋附近；立枢创造时只查间距。
- 为什么：设计 7.2 只写了"离其他节点 ≥ 60 格"，所以代码对得上设计，但两条同类操作规则不同，玩家可以用立枢在地狱以下或房屋旁造节点（地狱本来就有 2 个保底）。
- 建议改法：问设计。如果要一致，`Site` 改成 `NodeRules.PlacementProblem(te.Position.X, te.Position.Y) == NodeRefusal.Ok`。

### S10. 立枢阵核不让用磁（Magma）魔素，与设计不同

- 位置：`NodeCreateRite.cs:38`（`CoreOk` 排除 `Magma`）、`:62-63` 的拒绝文本。
- 现象：设计 7.2 写"任一阶 3 晶体（单魔素或复合都行）"，代码多排除了 Magma。
- 为什么：可能是有意的（地狱节点的魔素），但设计文档和代码文档里都没写理由。
- 建议改法：在 `m4-systems.md` 7.2 补一句理由，或者放开。不改代码也行。

### S11. 秘印仪式完成时若起始者已离线，阵核被吞、没有秘印

- 位置：`Duke/StillWindRite.cs:147-155`、`Empress/EmpressRite.cs:137-145`、`Golem/GolemEdictRite.cs:158-166`；同样写法还在 `SkySeal`、`Cultist`、`CrystalFork`、`Hearth`、`TrueSight` 等约 20 个仪式。
- 现象：`if (starter != null && starter.active) { 发秘印 }` 之后无条件 `te.Core = default`。起始者在 60 秒施法期间断线，秘印没有、阵核已清空。
- 为什么：这是丢物品。`BurstRite.cs:102-103` 的写法是对的（没人领就直接返回，不动阵核）。
- 建议改法：把 `te.Core = default` 挪进 `if` 里，条件不成立时阵核留在原处、供品照扣或退还都可以。用一个共用的小函数改 20 处，T6 一起做。这是跨仪式的旧写法（M2 起），不是 M4 新加的，所以只是建议。

## 3. 乘区与上限核对

核对对象：`docs/design/m4-systems.md` 11.1、11.2，`m3-systems.md` 5.3，`Common/Players/ArcaneZones.cs`、`ArcaneLimits.cs`、`Content/Inlay/InlayEffects.cs`。

| 项 | 结果 |
|---|---|
| `ArcaneZones` 8 档表（阶段上限、身体区、装备区、药剂区、池旁回魔） | 与 11.1 节逐格相同：H3 1.45/33%/16%/8%/6，H4 1.50/33%/20%/10%/6，H5 1.55/33%/20%/10%/8 |
| 非魔法 | `Compose` 对非魔法取 `min((1+装备)(1+药剂), 1.20)`，装备 20% 加药剂 10% 也被 1.20 截住，没有绕过 |
| 公爵、女皇、石巨人、霜月、火星五个秘仪 | 都不进乘区。效果是减速（公爵、女皇 ×0.9，霜月弹幕 ×0.75，火星小怪 ×0.85，飞碟核 ×0.8）、挡召唤（泡 50%）、减弹幕掉落（石巨人 44% 概率丢掉头的火球/眼激光）。没有"受伤增加"（没有 `CounterKit.Mark`），所以不占"对 Boss ≤ 6%"的预算 |
| 炉心回血 | 见 S3。属于结界短时效果，按 `ArcaneLimits.cs:7-9` 不计入上限，合设计；但算式的"总量封顶"不成立 |
| 以太（U11） | B 类（非伤害）。`InlayEffects.cs:72` 阶段 7（月总之后）与 `ArcaneZones.Stage()` 的 7 对得上；`InlayLoadout.Has` 经 `Strength` 过 `Awake`，月总之前不会生效 |
| 镶嵌 A 类总量 | 现在靠 `ClassAScale`（`ArcaneZones.cs:77-83`）把"装备区 + A 类份额"截到常量 `GearTotalCap=0.20`。H1–H3 的装备区上限是 12%/16%，而这里用的是固定 20%。按现有数据（第 3 孔在 H4 才开，H1–H3 最多 2 孔：数值 4% + A 类 6% + 律环 4% ≤ 14%）达不到 16%，所以不破。若以后在 H1–H3 增加来源，应把 `room` 改成 `GearCapNow() - Gear`。现在不用改 |
| 立枢 | 新节点强度＝全体平均 ×60%（`NodeCreateRite.cs:88-94`），和设计一致。强度只影响灵脉光环，进环境区（上限 +12%、下限 −10%，`ArcaneZones.Compose` 已截） |
| 天穹仪式 | 不涉伤害。陨石数封顶 `400 × 世界宽/4200`，与原版 `dropMeteor` 里的数法相同（反编译核对） |
| 星核晶 | 品质 ＝ (甲+乙)/2 − 10，第三魔素槽不改伤害公式；设计 11.2 写"星核晶当书芯：身体 0"，代码没有新增来源 |

## 4. 逐条核对后没有问题的部分（联机）

| 项 | 谁算、谁同步 | 核对结果 |
|---|---|---|
| 公爵 静风区 `StillWindZones` | 服务器：弹幕首次 `AI` 登记区；`OnSpawn` 改速度（发给客户端前） | 对。`Main.netMode == MultiplayerClient` 时不登记也不改。`localAI` 不同步，服务器那份是 0，所以登记一次 |
| 公爵 缩短龙卷 `StillWindShot` | 服务器 `OnSpawn` 改 `timeLeft` | 对。原版 `Projectile.Kill` 在 `netMode != 0` 时发消息 29（反编译 `Projectile.cs:91763-91766`），服务器先死，客户端跟着死 |
| 公爵 风静判定 | `Main.windSpeedTarget` | 对。`NetMessage.cs:309` 在世界数据里发 |
| 女皇 彩虹减速 | 各端按同一个 `HasBuff` 算 `SlowOn`，各端 `PostAI` 退位置 | 对。NPC 的 Buff 由原版同步；两端算法相同 |
| 女皇 暮帘区 `VeilSlowGlobal` | 同公爵 | 对 |
| 石巨人 铭文场 | `Projectile.Center` 每刻跟着主人；`Covers` 查 `ActiveProjectiles`；服务器杀陷阱弹幕并发消息 | 对。陷阱弹幕在原版 `SetDefaults` 里设 `trap=true`，用 `lateInstantiation` 的 `AppliesToEntity` 可行（`Projectile.cs:2023-2979` 一带） |
| 石巨人 弹幕丢弃 | 头发射的弹幕是 258（火球）、259（眼激光），与代码 `Fireball`、`EyeBeam` 对得上 | 对（`NPC.cs:31889`、`:31973`） |
| 石巨人 免陷阱 | 只在施放者客户端设 `ImmuneTicks`；玩家受伤本来就在本人客户端判定 | 对。只是它不看距离，见下面的"未列入"一条 |
| 霜月 | 触发和 `TryApplyArea` 只在服务器；回血免疫在本人客户端；`HasBuff` 靠原版同步 | 除 M1、S1、S3 外对 |
| 磁乱 | 同上；`SummonBlock`、`Slow` 走 `CounterKit` | 除 M1、S1 外对 |
| 天穹 冷却 | 服务器每刻减；`Sync` 用世界数据；`NetSend`/`NetReceive` 带冷却 | 对。`Sync` 的时机在每次改完之后 |
| 天穹 星雨 | 服务器 `PostUpdateWorld` 里按玩家生成原版 `FallingStarSpawner`（720，`ProjectileID` 里核实） | 对。每人 ≤ 10 颗、总 60 秒；只对地表及以上的玩家 |
| 天穹 终月 | `Main.stopMoonEvent` 在客户端不动计数，随后 `Sync` 发世界数据带标志位 | 对（`Main.cs` 反编译核对：它只在 `netMode != 1` 时清波数） |
| 立枢 | 服务器 `Complete` 里 `AddNode`、`NodeNet.Notify` | 对；`AddNode` 在客户端直接返回 false |
| 星核晶、融晶出以太 | `Produce` 在服务器；以太要在太空层，用 `Site` 和 `Refusal` 两处都写 | 对 |
| 以太 U11 | `PreKill` 只在本人客户端；改生命后发 `PlayerLifeMana` | 对，符合设计 5.3"只影响本人" |
| 洞见幻觉 | 纯本地：`PostUpdateEverything` 对 `dedServ` 直接返回，不同步 | 对 |
| 调试动作 | 服务器配置 `DebugTools` 关时不可用（`ArcaneDebugger.cs:159`） | 对 |

## 5. 未列入但值得记一笔

- 石巨人的铭文：`LihzahrdEdictPlayer.ImmuneTicks`（`LihzahrdEdictProj.cs:188-199`）施放后 15 秒内对任何陷阱弹幕免疫，不看玩家是否还在 20 格场内；场外的陷阱仍会杀死别的玩家。设计写的是"让陷阱哑火"，所以可以接受，只是效果比场的范围大。要收紧的话把 `CanBeHitByProjectile` 改成 `ImmuneTicks > 0 && proj.trap && LihzahrdEdictProj.Covers(proj.Center)`。

## 6. 没读的部分

没读（或只用 grep 和类名核对）：

- `Duke/DukeDebug.cs`、`Empress/EmpressDebug.cs`、`Golem/GolemDebug.cs`；`Frost/FrostDebug.cs`、`Martian/MartianDebug.cs` 只读了动作入口和门槛。
- `Frost/FrostHearthFx.cs`、`Martian/MagnetChaosFx.cs`：只核对类、`dedServ` 保护（`Load`、`PostUpdateEverything` 都有）和 `netMode` 用法，没读绘制。
- `DuskVeilProj.cs`、`StillWindProj.cs`、`LihzahrdEdictProj.cs` 的绘制和粒子段（`CastFx`、`AmbientFx`、`PreDraw`）：没读。
- `SigilItemBase.cs`、`SigilSystem.cs`（M4 评审已读）：只假定"使用物品在本人客户端、`TryApplyCounter` 在服务器"。
- `Content/Codex/CodexData.M4Arcana.*.cs` 和 hjson 文案、美术：没读。
- `Content/Inlay/` 里 `AetherWard.cs`、`InlayEffects.cs` 之外的文件（`InlayGlobalItem`、`InlayFx`、`InlayEffectProjs`）：只 grep 了以太相关行。
- 洞见：`InsightPlayer.cs`、`InsightPlayer.Whisper.cs`、`InsightHud.cs`、`InsightSystem.cs`：没读。
- 立枢：`LeyPliers`、`NodeOrb`、`NodeNet`、`NodeTokens`（移植那条线，M4 评审已读）：这次只读 `NodeCreateRite.cs`、`NodeCommon.cs` 和 `NodeTokens.cs` 的字段与同步。
- 天穹：`SkyDebug.cs`，天穹盘方块、物品、研究笔记文本。
- 星核晶：`StarCoreDebug.cs`；`CrystalCraft.TryFuse` 里"一对晶体里有多个可合成的魔素对时先到先得"的顺序没有逐例验证。
- 以太药剂：`CauldronRecipes.cs` 只看到了注释；`RebindRiteTiers.cs` 的第 8 阶精粹没读。
- 联机实测：没有。所有结论来自读代码和反编译。
