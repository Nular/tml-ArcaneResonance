# M4 评审修复记录

> 依据 `docs/dev/m4/review.md` 第 2 节，在 main（基线 `83f8257`）上直接改，提交前缀 `M4-修复：`。必改 0 条，只修 S1、S2、S3、S5、S7、S9。没进游戏，行为结论来自读代码和编译。

## 1. 逐条

| # | 位置 | 改法 |
|---|---|---|
| S1 | `Content/Glyphs/PoolSwallow.cs` `HandlePay` | 限速不再 `return`：`tooFast` 时只是把本包的取走量截到 0（`take = 0`），不更新 `lastPay`，其余照走，所以 `take < amount` 成立，服务器仍给这个客户端回 `PoolEmpty`。客户端 `Flush` 已清零的账和池对得上，换池瞬间的第二包不会白拿耗魔减免 |
| S2 | `Content/World/Nodes/NodeTokens.cs`、`NodeNet.cs`、`NodeCommon.cs` | 令牌里记 `Owner`（取球玩家的**名字**，不用槽位，因为重连后槽位会变；旧存档里的令牌 `Owner` 为空＝谁都能放）；`Issue(node, newStrength, owner)` 多一个参数；`ServerPlace` 在令牌存在后、距离检查前查 `Owner`，不是本人就回新增的 `NodeRefusal.NotYours`（枚举末尾追加，`byte` 上线，旧号不变），令牌**不**被消耗；存档键 `owner`；中英 `Refusal.NotYours` 文字（`M4D` hjson）。**球的 tooltip 不显示令牌号**：`NodeOrbItem.ModifyTooltips` 只写魔素、强度和取出的坐标，已读代码确认。但令牌号在物品同步里（`NetSend` 写 `Token`），别的客户端读得到，所以服务器查 `Owner` 才是真正的防线 |
| S3 | `Content/Alchemy/Cauldron/CauldronNet.cs` `ServerTransmute` | 在服务器上，先数服务器自己那份玩家背包（槽 0–58，含光标槽）里有没有 `CauldronLadder.In`（10）根 `type` 的锭，没有就退款并回新的 `NoBars` 提示（中英 `M4C` hjson）；水和序点数查过之后再从服务器那份背包里扣掉这 10 根，再给产物。单人没有第二份背包（客户端已先付），不查。**这和你写的“服务器先按 type 扣，扣不到就拒绝”有一处不同，原因见第 2 节**；shortcut 已写进类注释 |
| S5 | `Content/Ritual/Arcana/BasicBind/BindRite.cs` `BindDebuff.Update` | 回拨位置只在 `Main.netMode != NetmodeID.MultiplayerClient` 时做。通用领域的 press（`DomainBasic/DomainRite.cs`）是同样写法，一起改；通用锚定的 `AnchorDebuff`（`BasicAnchor/AnchorRite.cs`）也是同样写法、同批写的，一并改。**已被 M5-C 撤回**：这三处的守卫已删，恢复每端各算（客户端也跑 NPC 移动，服务器同步的是速度，只在服务器回拨会让定身的怪在客户端按全速往前走再被拉回；见 `docs/dev/m5/c.md` 3.5） |
| S7 | `Content/Ritual/Arcana/SkySeal/SkySealRite.cs` | `CounterTicks` 40 → 60 秒（专家 48、大师 39 随比例变）；图录页中英文字里的“40 秒（专家 32、大师 26）”改成“60 秒（专家 48、大师 39）”。**“头在射线还没出之前不倒计时”没做**，只放到 60 秒并写明（第 2 节；**M5-C 已补做**，见 `docs/dev/m5/c.md` 3.2）；shortcut 写在常量的注释里 |
| S9 | `Content/Ritual/Arcana/Pumpkin/WetWoodRite.cs` | 注释“projectile 325 (FlamingWood)”改成“projectile `ProjectileID.FlamingWood`”；同一段里另一处“Flaming Woods (325)”也改成 `ProjectileID.FlamingWood` |

## 2. 和任务字面有出入的两处

1. **S3 不是“服务器真扣客户端的背包”**。这个 mod 没有服务器端角色（非 SSC）：玩家的背包是客户端自己的，服务器改它的那份不会同步回客户端，所以服务器扣不动“真付的锭”；从 M1 起整个炼金链都是“客户端先付、服务器验证、拒绝时退款”（`ClientRefunds`）。因此这里做的是：服务器验证它自己那份背包里确实有 10 根报的那种锭，并从那份里扣掉。结果：改过的客户端不能再“付铜报铅”换锡；同一批锭也不能在客户端同步前连发第二个请求。仍然拦不住“客户端什么都不付”，那是非 SSC 的固有限制，和 M1 同一决定。风险：请求恰好早于客户端的背包同步到达时会被拒并退款（提示“稍等一下再试”），不会丢锭。
2. **S7 的“不倒计时”没做**。要做就得知道头什么时候进入射线攻击（读反编译的攻击序列，没实机验证），并且让克制减益在射线一直不来时永不过期，还要处理适应。风险大于收益，按你说的“很难就只放到 60 秒并写明”处理。60 秒内头几乎一定会轮到一次射线攻击（`t1-slice.md` 估一轮约 10 秒），自由之眼有自己的循环。

## 3. 没改的（按你的决定）

S4 按设计 10.1 保留；S6、S8、S12 不动；S10（占位图、四柱合页图）、S11（`tools/art` 的 LF）留到 M5。

## 4. 顺带看到、没改的

同样写法的“位置回拨”还在 `GlyphChill.cs`、`GlyphHexes.cs`、`GlyphHexesM3.cs`、`GlyphReactions.cs`、`AbyssBand.cs`、`GearLockRuneProj.cs`、`MagnetChaosRite.cs`、`RequiemSigil.cs`、`SleepCloudProj.cs`、`CounterKitRuntime.cs`、`RainbowSlowGlobal.cs`（弹幕）。其中多数是 M2/M3 的老写法，已经手测过；`MagnetChaosRite`、`RainbowSlowGlobal` 在注释里写了“每端各算”，是有意的。若联机手测里别的被减速的怪也抖，再统一加同样的守卫（一次改十来处，不在这次范围）。

## 5. 检查

| 项 | 结果 |
|---|---|
| `dotnet build --no-incremental` | 0 error CS、0 warning CS；编前查过没有别的 dotnet 进程；编后 `dotnet build-server shutdown`。`tools\build_locked.ps1`、`check_mods_folder.ps1` 被执行策略拦住，没有绕过 |
| `tools/rite_matrix` | 重跑：0 ✗、0 ⚠、0 `[ ]`，游戏外检查全部通过，输出与 `t5-matrix.md` 一致（本批没改配方） |
| `tools/codex_check.py` | 188 页，1310 zh 键＝1310 en 键，0 ERROR 0 WARN |
| 语言文件 | 75 对 `zh-Hans_*`／`en-US_*` 用 `hjson` 解析逐份比对，键集合全部一致（新增键：`M4D` `Refusal.NotYours`、`M4C` `Cauldron.NoBars`） |
| `Mods\` | 只有 `ArcaneResonance.tmod`（2026-12-05 04:23:56），`enabled.json` 30 项正常 |
| 编码 | 改过的 `.cs`、`.hjson`、`.md` 保持无 BOM、CRLF，裸 LF 为 0 |

## 6. 没验

全部没进游戏：S1 换池瞬间的两包行为、S2 别人拿到球后的拒绝提示、S3 联机里真实的背包同步时序（是否常常早于请求）、S5 联机里被封锁怪的抖动、S7 60 秒是否够等到射线。S3 和 S5 最好在联机手测里各看一次。
