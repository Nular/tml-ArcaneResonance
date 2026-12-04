# M3 第三轮 T2-F：镶嵌效果

> 条目 it_10490163。分支 `m3/t2-f`，基线 main `17bc868`，worktree `ArcaneResonance-wt\t2f\ArcaneResonance`。
> 编译 `tools\build_locked.ps1`：0 错误 0 警告（最后一次 2026-12-04 19:42，耗时 2.6 秒）。未推送，未进游戏，未合并。
> 范围：效果表 G1–G8、U1–U3、U5–U10（U4 搁置），6 个符文片 R1–R6，同效果不叠、每秒 ≤ 6 次触发，`InlayWorldRequest`（U3、U7），逐孔提示，特性镶嵌列，图录 3 页，调试器“镶嵌全套”。只魔法武器（`InlayGlobalItem.Inlayable` 未动）。

## 1. 反编译依据

用 `ilspycmd` 反编译 `tModLoader.dll`（tML 1.4.4.9）核对，要用的原版机制如下，对不上的写在“偏差”里。

| 用到的机制 | 依据（类型 / 方法 / 常量） | 本组怎么用 |
|---|---|---|
| 命中钩子只在命中者客户端 | `ModPlayer.OnHitNPCWithProj / OnHitNPCWithItem / ModifyHitNPCWithProj / ModifyHitNPCWithItem`，签名 `(…, NPC target, NPC.HitInfo hit, int damageDone)` | 所有“命中、击杀类”效果（G1 G2 G5 G6 G8、U1 U2 U3 U6 U7 U9 U10、R1 R2 R3）。`hit.Crit` 判暴击；击杀＝`!target.active \|\| target.life <= 0`（`StrikeNPC` 已扣血后才进钩子） |
| 额外一击 | `NPC.SimpleStrikeNPC(int damage, int hitDirection, bool crit, float knockBack, DamageClass, …)`：内部 `StrikeNPC` 后，`Main.netMode != 0` 时 `NetMessage.SendStrikeNPC` | R2 双瞳、R5 荆刺的固定伤害。它不经过玩家命中钩子，所以不会再引出别的镶嵌效果 |
| 减益同步 | `NPC.AddBuff(type, time, quiet:false)`：`netMode == 1` 时发 `MessageID.AddNPCBuff(53)` | G1 G2 G8 与四个自有减益。服务器收下就加，不能核验触发（见联机） |
| 护甲穿透 / 防御 | `NPC.HitModifiers.ArmorPenetration`（`AddableFloat`）、`Defense`（`StatModifier`，文档：减 `Flat` 做固定减防）、`FinalDamage`（`MultipliableFloat`） | G6 加 `ArmorPenetration`；R3 减 `Defense.Flat`；R1、U9 乘 `FinalDamage` |
| 受击流程 | `Player.Hurt`：`PlayerLoader.ModifyHurt`（37511 行）→ 第 37604–37612 行 `if (channel && item.InterruptChannelOnHurt) channel=false; if (itemAnimation>0 && item.StopAnimationOnHurt) { channel=false; itemAnimation=0; itemAnimationMax=0; }` → `PostHurt`（38030 行） | R4 卡榫：`ModifyHurt` 记下 `channel / itemAnimation / itemAnimationMax`，`PostHurt` 放回。G7、R5 在 `PostHurt` |
| 免疫某类伤害 | `PlayerLoader.ImmuneTo(this, damageSource, cooldownCounter, dodgeable)` 在 `Player.Hurt` 最前（37483 行）。岩浆：`Hurt(PlayerDeathReason.ByOther(2), …)` 之后**另行** `AddBuff(24)`（点燃）；触碰伤害方块（尖刺）：`TouchDamageImmediate` → `ByOther(3)`；`Lang.CreateDeathMessage` 里 `other` 2＝`DeathText.Lava`、3＝`DeathText.Default` | R6：`ImmuneTo` 只拦 `SourceOtherIndex == 2/3` 与弹幕 `SpearTrap 186`、`PoisonDartTrap 184 / VenomDartTrap 980`。点燃是另一个 `AddBuff`，所以“不免疫岩浆灼烧”自然成立 |
| 魔力消耗 | `Player.CheckMana(item, amount, pay)`：`pay` 时先 `CombinedHooks.OnConsumeMana(this, item, amount)` 再扣；`ModPlayer.ModifyManaCost(item, ref reduce, ref mult)`、`CanConsumeAmmo(weapon, ammo)` | U10：魂火在手时 `mult *= 0`，`OnConsumeMana`（费用为 0 也会进）里花掉魂火；用弹药的武器走 `CanConsumeAmmo`→false 并花掉 |
| 攻速 | `ModPlayer.UseSpeedMultiplier(Item)` | U8 |
| 仇恨、击退、移速、减伤 | `Player.aggro`（int）、`noKnockback`、`moveSpeed`、`endurance` | U5、G7/R4、G4、G3；每帧在 `PostUpdateEquips` 里写（原版 `ResetEffects` 会清零） |
| 生命回复 | `Player.lifeRegen`（单位是半点/秒，所以乘 2）、`Player.Heal(int)` | R5、G5 |
| 弹幕来源 | `EntitySource_ItemUse(_WithAmmo).Item`、`EntitySource_Parent.Entity`（`Projectile.GetSource_FromThis` 即此）；`GlobalProjectile.OnSpawn(projectile, source)`、`OnTileCollide` | `InlayProjectile`：从武器发出的弹幕带上武器的效果清单；分裂出的弹幕是“子弹幕”，只给逐击效果，不数“每第 N 次” |
| 不同的伤害判定 | `Projectile.usesLocalNPCImmunity`、`localNPCHitCooldown`（60＝每敌人每秒一次；-1＝每敌人一次） | 熔池、落雷 |
| 草药、产能花生长 | `HerbTileBase`（`StageWidth=18`、`MatureStage=2`，阶＝`TileFrameX/18`）与 `ManaBloomTile`（同布局）；余韵植物是 `HerbTileBase` 子类 | U3 把 `TileFrameX` 加 18，`NetMessage.SendTileSquare` |
| 光照 | `Lighting.Brightness(x, y)`（客户端） | U8（只在本地玩家的客户端算，服务器不依赖） |
| 图录三态 | `CodexEntry.See / Locked / TextPrefix`；`CodexRegistry.Finish` 对未知 `See` 抛异常 | 第 5 节 |

没有核到、按设计假设的地方（要进游戏看）：
- `EntitySource_ItemUse.Item` 对所有原版魔法武器都是带 `InlayGlobalItem` 的那一件（设计里写的【未核实】）：若有武器用 `GetSource_Misc` 发弹幕，该弹幕得不到标记，只吃“持有类”效果。
- `PostHurt` 放回 `itemAnimation` 的时机与同刻 `ItemCheck` 的先后（卡榫）。

## 2. 效果清单：数值、进哪个区、冷却

“强度 s”＝ 阶系数（阶 2 ×0.5、阶 3 ×1、阶 4 ×1.25）× 品质系数（0.5 + 0.5·q/100，符文片没有）× 共鸣 1.15 × 厚重 1.3（只 G3、G7）。A 类的 s 封顶 1.25，使一件镶嵌物的伤害折合不超过它的份额。概率、次数、冷却不随 s 变，持续时间、伤害比例、防御数值、仇恨、回复量随 s 变。每个效果在世界到达它的“阶段”前不醒（`InlayEffects.Awake`，提示里写灰）。

| # | 效果 | 数值（s=1） | 类／进哪个区 | 阶段 | 冷却 | 谁算 |
|---|---|---|---|---|---|---|
| G1 | 余烬 | 击杀时 6 格内最多 8 个其余敌人点燃 3 s | B，不进伤害区 | 无 | 2 s | 命中者客户端 |
| G2 | 潮润 | 命中湿润 3 s | B | 无 | — | 同上 |
| G3 | 坚壁 | `endurance` +3%，经 `ArcaneLimits.ClampDamageReduction`（肉前 8%、肉后 12%） | B，减伤上限 | 无 | — | 持有者本机 |
| G4 | 轻足 | `moveSpeed` +6%，经 `ClampMoveSpeed`（20%） | B，移速上限 | 无 | — | 同上 |
| G5 | 汲命 | 命中累计 s 点，满 1 点回 1 点生命 | B，回血上限（与 R5 合计 ≤ 4/秒：本项 ≤ 2/秒） | 无 | 0.5 s | 同上 |
| G6 | 蚀骨 | 每个敌人的第一击 `ArmorPenetration` +8（Boss ×0.5） | **A，装备区 1.5%** | 无 | 8 s／敌 | 同上；记在自己的账上 |
| G7 | 稳固 | 受击后 1.5 s `noKnockback` | B | 无 | 8 s | 同上 |
| G8 | 紊流 | 命中 3%（Boss 1.5%）随机一种减益 3 s | B | 无 | — | 同上 |
| U1 | 熔心 | 每第 12 次主弹幕命中，熔池 3 s，池内敌人每秒受武器伤害的 20%（熔池弹幕，伤害固定，不进区） | **A，装备区 2.5%** | 肉后 | 4 s | 同上，弹幕由发起者拥有 |
| U2 | 棱镜 | 每第 6 次主弹幕撞到方块或敌人，折射一发，伤害 70%（取撞击弹幕的伤害） | B（见偏差 3） | 肉后 | — | 同上 |
| U3 | 盛放 | 击杀时 3×3 格内草药、产能花、余韵植物 +1 阶 | C，世界 | 肉后 | 8 s（固灵 ×0.7） | 服务器 |
| U5 | 隐雾 | 连续攻击 3 s 后 5 s 内 `aggro` −400；有 Boss 在场无效 | B | 三机械后 | 15 s | 持有者本机 |
| U6 | 雷引 | 暴击 15% 引雷，武器伤害 80%，半径 4 格（落雷弹幕，不进区） | **A，装备区 2%** | 三机械后 | 5 s | 命中者客户端 |
| U7 | 吞谐 | 击杀时清除所在格最多 ⌈4·s⌉ 点不谐，不返还灵气 | C，世界 | 三机械后 | 3 s（固灵 ×0.7） | 服务器 |
| U8 | 夜凛 | 光照 < 0.35 时攻速 +6% | **A，装备区 3%** | 世纪花后 | — | 持有者本机 |
| U9 | 圣辉 | 武器发光；命中标记一个敌人，8 s 内其受你的伤害 +3% | **A，装备区 3%** | 世纪花后 | 同时 1 个 | 标记者本机 |
| U10 | 魂归 | 每 6 个击杀凝一枚魂火（至多 1），下一次攻击或施法免耗魔力、弹药 | B | 世纪花后 | 10 s | 持有者本机 |
| R1 | 晶泪 | 对凝胶类（aiStyle 1/15/121）+10%，对史莱姆皇后及其三种仆从 +20%，乘 `FinalDamage` | **A，1%** | 肉后 | — | 命中者客户端 |
| R2 | 双瞳 | 暴击 8% 再打一次，伤害 50%（`SimpleStrikeNPC`） | **A，2%** | 肉后 | — | 同上 |
| R3 | 锈蚀 | 命中防御 −3，至多 4 层，5 s | **A，2%** | 肉后 | — | 同上；记在自己的账上 |
| R4 | 卡榫 | 手持时免疫击退；受击不打断攻击 | B | 肉后 | — | 持有者本机 |
| R5 | 荆刺 | 受击时对 4 格内最多 6 个敌人反伤 15；生命 < 40% 时每秒回复 2（`ClampLifeRegen`） | B | 世纪花后 | — | 持有者本机 |
| R6 | 古砖 | 手持时免疫岩浆、尖刺、矛、飞镖陷阱里随机一类的伤害；换手重选 | B | 世纪花后 | — | 持有者本机 |

数值部分：晶体仍是每孔 +2%（`InlayGlobalItem.MaxBonus`，阶 4 也按“满”，没加 ×1.25：见偏差 6），进装备区。**符文片没有这一份数值**。旧晶体（`LegacyCrystal`）只有 8%，没有效果。最坏 3 孔 ×（2＋3）＝15% < H3 装备区上限 16%；H1–H2 装备区 12% 会截掉多出的，与 T0 一致。

特性镶嵌列（读 `CrystalTrait.cs`，只读）：

| 特性 | 实现 |
|---|---|
| 共鸣 | 这颗晶体的效果数值 ×1.15（`CrystalTraits.ResonanceInlayMult`） |
| 固灵 | 这颗晶体的 C 类效果冷却 ×0.70 |
| 汲池 | 击杀回复 2 点魔力（取全武器最大值，不叠） |
| 回环 | 这颗晶体的效果冷却 ×0.90 |
| 明辉 | 镶嵌光点、弹幕和雷、折射弹的颜色加白（`InlayFx.Tint`），无数值 |
| 厚重 | G3、G7 数值 ×1.3 |

## 3. 手测路径（调试器“镶嵌全套”）

前提：单人，打开 `DebugTools`；调试器右键切到“镶嵌全套（T2-F）”（在内置模式之后，其余 M3 登记动作之后）。动作做的事：设世界为“世纪之花后”（效果全部醒来）、单人时解锁研究“镶嵌”、给两把已开 3 孔的魔法武器（紫晶法杖、水晶风暴）、一个靶子、17 颗阶 3 品质 100 的晶体（每种效果一颗：火水土风生虚律混、熔晶构育雾暴腐霜光灵）、6 颗阶 4 的生晶（各带一种特性）、6 枚符文片。

1. 用调试器“镶嵌全套”拿东西。
2. 晶体放在光标上，右键法杖，落进孔；Shift＋右键取出。符文片同样。提示栏逐孔显示“孔 n/3”和每个效果一行（名称、说明、数值 %）。
3. G1–G8：每种放一颗，打几只敌人。G1 看周围点燃，G5 看每次命中的血量，G6 看对同一敌人 8 秒内第二击无穿甲（伤害数字变化），G7 被打后不被击退。
4. U1：放熔晶，连打 12 次，脚下出熔池，站在里面的敌人受伤并带“熔池”减益。U2：晶构晶＋水晶风暴，每第 6 次撞击折射一发。U6：暴晶，暴击时落雷。U9：光晶，命中后敌人挂“圣辉标记”。U10：灵晶，杀 6 个后玩家出现“魂火”增益，下一次施法魔力不扣。
5. U3：在 3 格内种几株草药再杀敌，草药长一阶。U7：用调试器把某格污染（净化相关模式）后在该格杀敌，不谐减少；灵气不变。
6. R1–R6：靶子、史莱姆测 R1；R2 看暴击双击；R3 看防御层数（同一敌人的伤害逐次变高）；R4 被打后挥舞不中断；R5 近身挨打反伤；R6 站进岩浆（不掉血，仍点燃）。
7. 特性：6 颗生晶各镶一颗，对照提示里“特性”一行和第 2 节表。
8. 图录：打开图录“炼金”类，`alchemy.inlay` 引出“镶嵌的效果”，其后“复合魔素的独门句”（需肉后）、“符文片”（持有任一符文片）。

## 4. 联机：谁算数、谁同步

- 触发类：**命中者自己的客户端算**（原版命中钩子只在那里跑）。减益走 `NPC.AddBuff`（原版消息 53），额外一击走 `SimpleStrikeNPC`（原版 `SendStrikeNPC`），熔池、落雷、折射弹是发起者拥有的弹幕（原版弹幕同步）。
- 客户端自限：每个效果自己的冷却 ＋ 共用的“每秒 ≤ 6 次”（`TriggerLimiter`，6 个时间戳的环）。计时用 `Main.GameUpdateCount`（只在世界刻前进，暂停即停，绘制帧不动它）；`FrameClock` 只有界面计时和绘制插值，不适用。
- 服务器再限（`InlayTriggers.ServerTake`，每玩家每秒 6 次）：① 世界类请求 `InlayMsg.WorldRequest`（208）：每玩家每秒 ≤ 2 条、玩家 30 格内、手持武器的镶嵌里真有这个效果且已醒、该玩家该效果的冷却（取清单里的冷却系数，留 20% 误差）、每格每分钟 ≤ 6 次，全过了才改世界（U3 改 `TileFrameX` 并 `SendTileSquare`，U7 减不谐）；② 三种效果弹幕在服务器上的第一刻也占一个名额，满了就删。**服务器看不到减益、额外一击的触发**：这些伤害本来由命中者客户端结算，和所有原版武器一样信任客户端，只能在上面两处限。
- 熔池、落雷、折射弹由发起者的客户端结算命中；每个效果弹幕都不带 `InlayProjectile` 标记，不会再引出别的效果。
- 标记（U9）、锈蚀层数（R3）、蚀骨（G6）的“账”是命中者本机的状态，别的玩家打同一敌人不吃；标记的减益图标全员可见。
- 世界类的显示：发起者本机出特效；其他客户端看到的是草药长大（`SendTileSquare`）和不谐值变化（`AuraSystem` 自己的同步）。
- 魂火、增益图标、仇恨、击退、移速、减伤都是持有者本机状态；`InlayData` 随物品同步（`InlayGlobalItem.NetSend/NetReceive`，每孔多 2 字节：符文号、符文阶），服务器据此核验。

## 5. 新页清单（`Content/Codex/CodexData.M3F.cs`，文案 `…Codex.M3F.hjson` 中英）

| id | 类 | 挂的物品 | 解锁条件 | 由哪页的 `See` 引出 |
|---|---|---|---|---|
| `inlay.effects` 镶嵌的效果（G1–G8、规矩） | alchemy | — | 研究“镶嵌”（`B2ResearchIds.Inlay`） | `alchemy.inlay`、`alchemy.crystal_use`（两页是 M2 旧页，`See` 由本文件里的 `CodexRegistry.Get(...)?.See(...)` 补上，见“需集成”）；`inlay.unique`、`inlay.runes` 也指回它 |
| `inlay.unique` 复合魔素的独门句（U1–U10 与特性镶嵌列） | alchemy | — | 研究“镶嵌”且肉后 | `inlay.effects`、`inlay.runes` |
| `inlay.runes` 符文片（R1–R6） | alchemy | 6 个符文片物品（悬停 P 跳转） | 持有任一符文片 | `inlay.effects`、`inlay.unique` |

新方块没有；四个减益、三个弹幕不是图录对象，写在 `inlay.unique` 正文里。

## 6. 需集成

1. **旧页的 `See`**：`alchemy.inlay`、`alchemy.crystal_use` 要指向 `inlay.effects`。本分支在 `CodexData.M3F.cs` 里用 `CodexRegistry.Get(...)?.See(...)` 补了（T1 先例），集成者可挪进 `CodexData.Craft.cs` 并删这两行。
2. **主 hjson 的镶嵌提示**：`Inlay.Empty/Filled/NoSocket` 等（`Localization/*/Mods.ArcaneResonance.hjson`）没动；新的逐孔效果行、符文片行、特性行在本组 `M3F.hjson`（`Tooltip.*`）。
3. **符文片的来路**：T2-E 的铸符（C6）按 `RuneNames.All` 的名字找物品；本分支物品已在 `Content/Inlay/Runes/`，没有合成配方，调试器可发。
4. **`Content/Debug/ArcaneDebugger.cs` 等不动**：动作在 `InlayDebug` 的 `OnModLoad` 登记。
5. **研究**：没有给 `B.M3i.`（镶嵌效果）前缀登记新笔记；图录页用已有研究“镶嵌”和持有符文片作为解锁。若要“效果按阶段研究”，T3 决定。
6. **美术**：4 张减益图标、熔池地面贴图从 `docs/art/m3r3/Inlay/` 复制到 `Content/Inlay/Effects/`，6 张符文片从 `docs/art/m3/Runes/` 复制到 `Content/Inlay/Runes/<内部名>.png`（20×16，与清单一致，原图未改）。魂火那张在清单里叫“Debuff”，这里用作玩家身上的增益图标，没有改图。`docs/art/m3/manifest.md`、`docs/art/m3r3/manifest.md` 的“已接入”标记是美术会话的文件，没动。
7. 两处共用文件的行为变化：`InlayData` 的网络格式每孔多 2 字节；旧存档读法不变（`kind` 缺省仍为晶体）。两端要同版本。

## 7. 偏差与 shortcut

偏差（对设计的取舍，都在代码注释里）：

1. **G8 的“脆弱”**：原版没有对敌人有效的“脆弱”减益，用灵液（`BuffID.Ichor`，防御 −15）代替；3% 概率、3 秒，影响很小。
2. **U10 的魂火图标**：清单里叫“魂火灼烧”减益图标，这里当“持有魂火”的玩家增益显示，不可右键取消。
3. **U2 的伤害**：设计把棱镜归 B 类（不占伤害区），但每第 6 次撞击折射一发 70% 伤害，折算约 +10%（70% ÷ 6，近战和穿透弹不同）。**这与“B 类不直接加输出”冲突**。实现照设计的数写成常量 `PrismRatio`，T6 评审要么降到 25%、要么改记为 A 类。
4. **R4 卡榫的“受击后 3 秒”**：做成手持时每次受击都不打断（比“3 秒内”略强）。
5. **U5 隐雾“Boss 不受影响”**：原版仇恨是全局数，没法分敌人。做成“场上有 Boss 时整个效果不生效”。
6. **阶 4 的 ×1.25**：只作用于效果强度 s；每孔 +2% 的数值部分（`InlayGlobalItem.Bonus`）里阶 ≥3 都按满，没有再 ×1.25（那一处是 T0 之前的代码，A 类封顶已使整件不超份额）。
7. **U9 标记的 +3%、R3 锈蚀、G6 蚀骨**：只对发起者自己的命中生效（伤害由命中者客户端计算，别的客户端没有这份状态）；设计里“同一 Boss 只能一个玩家的标记生效”因此自然成立，但多人时标记不会让队友的伤害增加。
8. **符文片没有 +2% 数值份额**（计划表只给了效果份额，预算更稳）。
9. **R1 的“凝胶类”**：按 aiStyle 1/15/121 判，没有逐个列 NPC；他 mod 的史莱姆多数也走 aiStyle 1。

shortcut：

- `shortcut`：G3、G4、G5、R5 的上限用 `ArcaneLimits.Clamp*` 夹在本组自己的数上，不与圆阵区域、别的来源加总；若两者同时满，实际会超一点。要严格就加一个共用累加器，约半天。
- `shortcut`：服务器不核验减益、额外一击（上节）。
- `shortcut`：同一把武器换手后，已发出的弹幕仍按发出时的孔算（比设计 4.6 的旧写法更准）；但从非 `EntitySource_ItemUse` 来源发弹幕的武器不会被标记，只吃持有类效果。
- `shortcut`：U3 在客户端先扫一遍 3×3 内有没有能长的植物，没有就不扣冷却；U7 在客户端等不谐数据就绪后才判断“该格为 0 不触发”，联机且数据没到时交给服务器判。
- `shortcut`：效果清单缓存最多 48 条，满了清空重算（`InlayLoadout`）。
- `shortcut`：熔池贴地用“向下找 8 格内第一个实心块”，飞行敌人下方 8 格无地时落在脚底。
- 没有为 U7 清掉的不谐发 `DissonanceSource`；它只减，走 `AuraSystem.AddDissonance` 的负数（该函数本来允许）。

## 8. 没做、没测

- 没进游戏：所有效果、联机路径、图录页文本、符文片图标都只编译过，没有运行；第 1 节两处假设待验。
- 没有单元测试：仓库没有测试项目，`InlayLoadout` 依赖游戏里的魔素表，没法在控制台里跑。
- 没做 U4（搁置）、没做符文片的合成配方（T2-E）、没做研究笔记。
