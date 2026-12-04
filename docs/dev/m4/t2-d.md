# M4 T2-D 节点与天穹 报告

> 条目 it_d44e5343。分支 `m4/t2-d`，基线 main `f2773f6`，worktree `ArcaneResonance-wt\m4-t2d\ArcaneResonance`。提交前缀 `M4-T2D：`。
> 依据：`docs/dev/m4/plan.md` 2.4（T2-D 行）、`docs/design/m4-systems.md` 第 7、8 节、`docs/dev/m4/t0-base.md`、`t1-slice.md`。
> 没有进游戏，没有合并，没有推送。下面每条都写清"游戏外跑过"、"只读了代码"还是"要进游戏"。

目录：1 反编译依据 ｜ 2 做了什么 ｜ 3 联机一句话 ｜ 4 号段与 RiteKind ｜ 5 选配方 ｜ 6 手测路径 ｜ 7 新页清单 ｜ 8 需集成 ｜ 9 偏离与待定 ｜ 10 shortcut ｜ 11 没查、没测

---

## 1. 反编译依据（tML 1.4.4.9，`ilspycmd` 8.2，只反编译了 `Terraria.WorldGen`、`Terraria.Main`、`Terraria.Star`，用完已删临时文件）

| 事 | 结论 |
|---|---|
| `WorldGen.dropMeteor()` | 存在，无参数无返回值。没有活着的玩家就什么也不做；天上（`y < worldSurface`）的陨石块（`TileID.Meteorite`）数大于 `400 × (世界宽 / 4200)` 时**静默返回**；否则随机找离出生点够远的实心处，调 `WorldGen.meteor(i, j)`。**`meteor` 末尾：单机 `Main.NewText`、服务器 `ChatHelper.BroadcastChatMessage`，`netMode != 1` 时 `NetMessage.SendTileSquare(-1, i, j, 40)`**。所以"陨石在服务器上的方块同步"已核：原版自己发了方块（plan 3.3 的待核项关闭） |
| 失败怎么知道 | `dropMeteor` 不返回成败，所以仪式前后各数一遍陨石块（`SkyRiteSystem.CountMeteorite`）：上限满、或数量没涨，都当没落，退还祭品、不计冷却 |
| 星雨倍率 | **`Main.starfallBoost` 不存在（plan 评审说对了），但 `Terraria.Star.starfallBoost` 存在**（`public static float`，`Star.NightSetup` 每夜随机 1、1～1.5 或 3～5），`WorldGen.UpdateWorld` 里 `num7 *= Star.starfallBoost`。它是整夜的全局倍率，不能"60 秒、每人 ≤ 10 颗"，所以仍按计划直接生成弹幕 |
| 落星怎么生成 | `WorldGen.UpdateWorld`（只在 `netMode != 1`，夜晚）：`Projectile.NewProjectile(new EntitySource_Misc("FallingStar"), x, y, vx, vy, 720, 0, 0f, Main.myPlayer, 0f, 玩家下标)`。**是弹幕 720（落星生成器），不是 12**；x 在 `0..世界宽` 或（专家模式 1/15）玩家 ±640 像素内，y 在世界顶部 5% 内，速度 12 朝下；`ai[1]` 是它瞄准的玩家，没有就 −1；落点检查 `!Collision.SolidCollision(pos, 16, 16)`。本组照这个做，`ai[1]` 填玩家 |
| 提前结束月亮事件 | `Main.stopMoonEvent()`：南瓜月、霜月各自 `pumpkinMoon/snowMoon = false`，服务器上清 `NPC.totalInvasionPoints`、`waveKills`、`waveNumber`。事件开关在 `WorldData` 包里随世界同步（和 M2 提前结束血月同一做法：改字段后 `SendData(WorldData)`）。没有"事件奖励"这回事，直接用即可 |

## 2. 做了什么

| 计划项 | 状态 | 文件 |
|---|---|---|
| 节点移除/移动接口 | 做完 | `Content/World/AuraNodeSystem.cs`：`RemoveNode`、`RestoreNode`、`MoveNode`、`InUnderworld`、`IsFree`、`IsOpenAir`；上限检查（`AddNode`、`OnBossDeath`）把待放回的令牌算进 120 |
| 移脉钳 | 做完 | `Content/World/Nodes/LeyPliers.cs`（物品＋3 秒读条 `NodeChannelPlayer`），图 `LeyPliers.png` |
| 节点晶球 | 做完 | `NodeOrb.cs`（物品、存档、联机数据、悬浮预览圈 `NodeOrbPreview`），图 `NodeOrb.png`（灰阶，按魔素乘色） |
| 令牌制 | 做完 | `NodeTokens.cs`（待放回表、每日次数、立枢计数，存档键 `c.nodetokens` v1）、`NodeNet.cs`（号 220、221） |
| 放置规则 | 做完 | `NodeCommon.cs`：`NodeRules.PlacementProblem`（客户端预览和服务器共用同一个函数） |
| 立枢 RiteKind 90 | 做完 | `NodeCreateRite.cs` |
| 天穹盘基座 | 做完 | `Content/Ritual/Sky/SkyRites.cs`：`SkyDiscTile`、`SkyDiscItem`（`RitePartKind.SkyDial`），图 `SkyDiscItem.png`、`SkyDiscTile.png` |
| 唤陨、星雨、终月 RiteKind 91–93 | 做完 | `SkyRites.cs`（配方）、`SkyRiteSystem.cs`（冷却、星雨、陨石、收月） |
| 研究笔记 `C.M4n.`、`C.M4s.` | 做完 | `NodeResearch.cs`（「移脉」「立枢」）、`SkyRites.cs` 里的 `SkyResearch`（「天穹盘」） |
| 调试器 | 做完 | `NodeDebug.cs`（5 个动作）、`SkyDebug.cs`（3 个动作） |
| 图录 | 做完 | `Content/Codex/CodexData.M4D.cs`＋`Codex.M4D.hjson`（中英）；`python tools/codex_check.py`：161 页，1116 个 zh 键和 1116 个 en 键，0 ERROR |
| 文本 | 做完 | `Localization/{zh-Hans,en-US}_Mods.ArcaneResonance.M4D.hjson`（物品、提示、拒绝原因、笔记、仪式名） |

编译：`tools\build_locked.ps1`，0 `error CS`、0 `warning CS`（`已成功生成`）。收尾 `dotnet build-server shutdown` 已跑；`check_mods_folder.ps1`：OK，没有多余 tmod。**注意：本分支的编译覆盖了公共的 `Mods\ArcaneResonance.tmod`（时间戳 2026-12-05 01:21:44），集成者合并后要在 main 重新打包，打包前别进游戏。**

### 2.1 节点移植细则（m4-systems 7.1）

| 项 | 实现 |
|---|---|
| 工具 | 移脉钳。配方：远古操纵机；星尘碎片 10、灵桩 1、铁或铅锭 5（`RecipeGroupID.IronBar`）；研究 `C.M4n.LeyPliers`（由笔记「移脉」解锁） |
| 取下 | **右键**按住 3 秒（`AltFunctionUse`，使用时间 180 刻，`HoldUp` 姿势）。起手时找 4 格内最近的节点；读条中走开超过 5 格、换走钳、节点消失都停；读满发 `NodeMoveMsg.Request` 子类型 0（x、y） |
| 服务器校验 | 发送者活着、`AllowWorldChanges`、手里是钳、两条研究都完成、坐标上有节点、距离 ≤ 8 格（客户端 4 格，留 4 格给延迟）、不在地狱、当日次数 < 2；通过后 `RemoveNode`（灵气底值减回去、列表变、`Version++`、`WorldData` 同步，灵脉按版本号重建）、发令牌、`QuickSpawnItem` 把晶球给发送者，全员收到 `NoticePicked` 特效 |
| 代价 | 强度 −10%，下限 75（`NodeRules.StrengthFloor`，见 9.2）；已比 75 弱的节点强度不变 |
| 次数 | 每游戏日全世界 2 次；白天开始（`dayTime` 由假变真）清零；取下时就计数，令牌超时节点回原位也**不退还**次数 |
| 放下 | **右键**空地（晶球 `AltFunctionUse`，20 刻）；客户端先用同一套规则检查，不行红字写原因，不发包。发 `Request` 子类型 1（令牌、x、y） |
| 放下规则 | 令牌仍在表里；距离 ≤ 20 格（客户端 14）；`WorldGen.InWorld(x, y, 10)`；**不在地狱层**；3×3 无方块无液体；离其他节点 ≥ 60 格（取下的那颗已不在列表，所以可以原地放回）；离有住所的城镇 NPC 的家 ≤ 25 格（各向）则拒 |
| 成功 | `TryTake`（令牌作废）→ `AddNode(x, y, 魔素, 取下时算好的强度, 间距 0)`；全员 `NoticePlaced` 特效；放下者的客户端收到后把对应令牌的晶球删掉 |
| 令牌 | 随机 31 位整数，表内唯一；表项：令牌、原位、魔素、原强度、取下后强度、剩余刻。晶球上存的字段只用于显示，服务器一律读表 |
| 超时 | 剩余 30 分钟（108000 刻，真实时间，见 9.1）；到点（且灵气格已就绪）`RestoreNode` 放回**原强度、原位置**（不看间距和上限，位置在取下时已预留）；全员 `NoticeRestored` 特效；晶球再放：服务器答"灵脉已归位"，该客户端把同令牌的晶球改成空球（令牌 0，提示"空球"） |
| 保留名额 | 待放回的令牌占一个节点名额：`AddNode` 和 Boss 死处节点的上限判断是 `节点数 + 待放回数 ≥ 120` |
| 存读档 | `c.nodetokens` v1：`created`、`movesToday`、`savedAt`（UTC 刻）、令牌列表（魔素按名字存）。读档时把"存档到读档之间的真实时间"也从剩余时间里扣（夹在 0～30 分钟），所以"带着晶球退出、超时后重进"在单机也成立；扣到 0 的令牌在世界第一批就绪的刻里放回节点 |
| 节点位置存读档 | `c.nodes` 原样（取下的节点不在列表里，在令牌表里）。M3 的 `NodeToTag/NodeFromTag` 不变；调试器已有的"节点存读档自检"照用 |

### 2.2 立枢（m4-systems 7.2，RiteKind 90）

| 项 | 实现 |
|---|---|
| 阵型 | 锚定形，镇渊铁桩每边 2 座，粉笔 4 枚（部件是镇渊钉登记的 `AnchorPile`，本组只读，没有再登记） |
| 阵核 | 阶 ≥ 3、**不含熔**（T0 矩阵桩就是这样写的，且熔晶是镇渊钉的阵核）；用掉；新节点魔素 = 阵核第一个魔素（`AspectA`）。星核晶也算（阶 3，第一槽照用） |
| 祭品 | 夜明锭 5、灵桩 2、**律药剂 1**（偏离，见 9.3） |
| 天时 / 地利 | 无 / 阵心离别的节点 ≥ 60 格（`Site`，错了不能开始，没有残印） |
| 其他门槛 | `NPC.downedMoonlord`（`StageLocked`）；笔记「立枢」；`AllowWorldChanges`；每世界 ≤ 12 个（`NodeTokenSystem.Created`）、总数 + 待放回 < 120 |
| 结果 | 强度 = 全世界节点平均强度 × 60%，向下取整；`AddNode`；失败（仪式期间别处立了节点、名额满了）退还祭品、晶体留在阵心 |
| 时长 | 90 秒 |

### 2.3 天穹仪式（m4-systems 8，RiteKind 91–93）

三条共用天穹盘（`RitePartKind.SkyDial`，每侧 1 座，粉笔 4 枚），`RiteForm.Summon`，30 秒，不要阵核，不出残印，地利太空层（`StarCoreRite.InSpace`），门槛 `NPC.downedAncientCultist`，开关 `AllowWorldChanges` 与 `WeatherRituals`，`HostOnlyRituals` 只许房主，各有冷却。

| RiteKind | 名 | 天时 | 祭品 | 做什么 | 冷却（游戏时间，保存、联机同步） |
|---|---|---|---|---|---|
| 91 | 唤陨 | 夜晚 | 陨石锭 10、星尘碎片 3 | `WorldGen.dropMeteor()`；上限满或没落成 → 退祭品、不计冷却、发一句话 | 3 游戏日（259200 刻） |
| 92 | 星雨 | 夜晚 | 落星 5、魔力花 1 | 其后 60 秒，在地表或以上的每位玩家头顶生成弹幕 720，每人 ≤ 10 颗，约每 5.5～6.5 秒一颗；天亮即停 | 1 游戏日 |
| 93 | 终月 | 南瓜月或霜月进行中 | 南瓜 30（南瓜月）或雪块 100（霜月）、恐惧之魂 3、力量之魂 3、视域之魂 3 | `Main.stopMoonEvent()` | 1 游戏日 |

走哪一条：三条同基座，靠"玩家带齐了哪一组祭品"区分（`RiteDiagram.PickRecipe` 第一步），再靠天时（`Time`）。两组祭品都带齐时按注册顺序取第一条（唤陨 → 星雨 → 终月）。

## 3. 联机一句话（m4-systems 第 12 节的期望答案）

| 系统 | 谁算数、谁同步 |
|---|---|
| 节点移植 | 服务器（或单机）校验并改节点列表、令牌表、灵气底值；客户端只发"读完了/放这里"并显示答复；节点列表、灵脉靠 `WorldData` 同步，令牌表只在服务器，客户端看不到 |
| 立枢 | 服务器跑仪式，结束时 `AddNode`，世界数据下发；阵核与祭品照常由仪式框架在服务器结算 |
| 天穹仪式 | 服务器执行并计冷却，冷却随 `WorldData` 下发；陨石方块由原版 `meteor` 自己发；落星是服务器生成的弹幕（原版同步）；月亮事件开关随 `WorldData` |

## 4. 号段与 RiteKind

`ArcaneNet` 220 `NodeMoveMsg.Request`（客户端→服务器，子类型 0 取下 / 1 放下）；221 `NodeMoveMsg.Notice`（服务器→客户端，子类型 0 拒绝 / 1 取下 / 2 放下 / 3 回原位 / 4 立枢，固定 11 字节）；**222 没用**（天穹仪式不需要自己的消息：仪式结果、世界数据、弹幕同步已经够）。`RiteKind` 90、91、92、93 已登记配方；`RitePartKind.SkyDial` 用了；`SummonBell` 没动。

## 5. 选配方

- 立枢：和 T0 矩阵桩一致（锚定形、`阶 ≥ 3 且不含熔`、时间和地利恒真，真代码地利改成"离别的节点 ≥ 60 格"）。镇渊钉（阵核含熔）与立枢（阵核不含熔）互斥，T0 矩阵"锚定形"那三行不变。星核晶阵核放进锚定阵：含熔的是镇渊钉，不含熔的是立枢，`AnchorBasic` 兜底行为不变（`AnchorBasic` 的 `OtherAccepts` 现在多一个会接收的配方，T5-c 要用真 `CoreOk` 重算）。
- 天穹盘是新基座（`SkyDial`），不与任何已有配方同基座。三条之间只靠祭品和天时分。**没有往 `tools/rite_matrix` 加行**：该文件不在 T2-D 的可改清单里（plan 2.4 文件不重叠表）；集成者合并后在矩阵里加 `SkyDial` 一格即可（三条、祭品互不相同；"祭品都带齐"一格落到注册顺序）。
- 静态检查：`RiteRecipes.Register` 对重复 `Kind` 会抛错；90–93 只有本组登记（T0 只预留了枚举）。启动时有没有抛错要进游戏才知道。

## 6. 手测路径（调试器；全部"要进游戏"）

先在服务器设置里开 `DebugTools`。

**A 节点移植**
1. 调试器"节点：全套" → 头顶 3 格出现一个测试节点（土，强度 200，白色光环），背包有移脉钳、立枢材料，单机里笔记已解锁。
2. 站在节点 4 格内，右键按住移脉钳 3 秒 → 光点汇入节点；读满节点消失，背包出现节点晶球（提示：魔素、强度 180、取自格、30 分钟）；聊天栏一句。
3. 空地右键放晶球 → 预览圈绿白（可放）或红（不行）；放下后节点出现，强度 180；灵脉（占卜叉、灵视）重新连。
4. 反例：地狱里的节点按钳 → 红字"地狱的节点不动"；一天第 3 次 → "今天已经移了 2 次"（"补满当日次数"动作清零）；3×3 里有方块、离别的节点不到 60 格、离城镇 NPC 住所不到 25 格 → 红字。
5. **令牌**：取下后不放，"令牌全部过期"（或存档退出、等 30 分钟再进）→ 节点回原位、强度 200（没降）；旧晶球右键 → "灵脉已归位"，变成空球。
6. 存读档：取下 → 退出世界 → 重进，晶球还在；放得下；放下后退出重进，节点位置不变（"节点：报告"看数）。
7. 联机：A 取下，B（另一个客户端）接过晶球放下，A 的晶球放不下；中途进服的客户端看到节点位置与服务器一致。

**B 立枢**：同一个"节点：全套"。锚定阵图（单机里已解锁）：铁桩每边 2、粉笔 4，阵心放地·律晶，带上夜明锭 5、灵桩 2、律药剂 1，阵心离别的节点 60 格以上，90 秒后阵心出现新节点（强度 = 平均 × 60%）。放熔·律晶：预览红字拒绝。放同一世界第 13 次：被拒。

**C 天穹仪式**："天穹仪式：全套"，再用 T1 的"天穹：传送到太空层"，放天穹盘 2 座（每侧 1）、粉笔 4 枚、阵心不放晶体。①只带陨石锭和星尘碎片 → 唤陨，30 秒后天上落一块陨石（聊天栏原版一句）；再做一次 → "天空还在平息"冷却；"天穹仪式：报告"看冷却。②只带落星和魔力花 → 星雨，60 秒内地表的自己头顶落星；③先用 T0 事件动作开南瓜月（或霜月），带南瓜 30（或雪块 100）和三种魂 → 终月，事件结束；没有事件时放终月祭品：预览"时辰或地点不对"。④"天穹仪式：报告"能看到陨石块数与上限；陨石数超过上限时唤陨退还祭品。

## 7. 新页清单

| 页 | 类 | 由哪页 `See` 引出 | 解锁（三态） |
|---|---|---|---|
| `world.transplant` 节点移植 | world | `world.node`（旧页，本组 `CodexData.M4D.cs` 里补了 `See`）、`rite.nodecreate`、`rite.skyrites` | 笔记「移脉」、或包里有移脉钳 / 晶球 |
| `rite.nodecreate` 立枢 | rite | `world.transplant`、`rite.diagram`（旧页，补 `See`）、`rite.skyrites` | 笔记「立枢」或其秘仪 id |
| `rite.skyrites` 天穹仪式 | rite | `rite.weather_wind`、`rite.diagram`（旧页，补 `See`）、`world.transplant` | 笔记「天穹盘」、或包里有天穹盘 |

别名：节点移植、移脉钳、节点晶球、移脉｜立枢｜天穹仪式、天穹盘、唤陨、星雨、终月。文案照 `docs/design/copy-style.md`：引子 ≤ 16 字无数字，Brief ≤ 24 字，英文 Brief ≤ 60 字符，页边 ≤ 40 字；中英数字和条件对过；没有自检的脚本，只用了 `codex_check.py` 查键。

## 8. 需集成（冻结文件，本组没改）

| # | 给谁 / 哪个文件 | 事 |
|---|---|---|
| 1 | `Content/Ritual/RitualNet.cs` 195–207 行 `CooldownOf` | 天穹仪式的冷却提示（"约 N 分钟"）读的是 `RainRiteSystem.CooldownOf`，对 91–93 永远是 0，所以显示"约 1 分钟"。加一行：`SkyRiteSystem.IsSky(kind)` 时返回 `SkyRiteSystem.CooldownOf(kind)`（`using ArcaneResonance.Content.Ritual.Sky;`）。冷却本身没有问题，拦截照常有效（`RiteBlock.Cooldown`） |
| 2 | `RitualNet.ShowBlock` 的 `RiteBlock.Disabled` 文本 | 现在写"Weather rites are turned off in the server settings"，立枢关了 `AllowWorldChanges` 时也走它，文字有点偏；可选 |
| 3 | 主 hjson（`Research.Notes.*`、`Research.Names.*`、`Ritual.Recipes.NodeCreate/CallMeteor/StarShower/FinalMoon.*`） | 这些主键现在用本组 `M4D.*` 里的文本当默认（照 `M3GResearch`）。要搬进主文件时，键名见 `M4D` hjson 的 `Research`、`Recipes`、`Sky.Recipes` |
| 4 | `tools/rite_matrix` | 加 `SkyDial` 一格、改 `NodeCreate` 桩的地利；见第 5 节 |
| 5 | 语言文件比对 | `M4D` 与 `Codex.M4D` 两对文件中英键相同（`codex_check.py` 验了 Codex 一对；`M4D` 一对用 python hjson 对过：56 键对 56 键，无差异） |
| 6 | 打包 | 见第 2 节末的提醒 |
| 7 | 学者传闻（plan 没要求） | 没加（`ScholarRumors` 是冻结文件的登记口，本组没有传闻需求写进 2.4 行） |
| 8 | 图录旧页 | `world.node`、`rite.weather_wind`、`rite.diagram` 的 `See` 是本组在 `CodexData.M4D.cs` 里用 `CodexRegistry.Get(...)?.See(...)` 补的（和 T1 同写法），集成者可挪回各页 |

## 9. 偏离与待定

1. **令牌时限**：m4-systems 写"30 游戏分钟【估算】"。一游戏分钟只有 60 刻（1 秒），30 秒走不到地方就作废，所以用了 30 **真实**分钟（108000 刻，另扣关世界的真实时间）。要改数字：`NodeTokenSystem.TokenTicks`。
2. **强度下限**：设计写"下限 30%"，没写 30% 是谁的。没存原始强度，所以用绝对值 75（约 Boss 节点 250 的 30%）。要按"原始强度 30%"就要在晶球和令牌里多存一个原始强度。
3. **立枢药剂**：设计写"该魔素的药剂"。`RiteRecipe.Offerings` 是无参委托，读不到阵核，而且这个 mod 里没有每种魔素的药剂，所以固定写了律药剂 ×1。要做成跟魔素走，需要集成者给 `Offerings` 加阵核参数，或加一个"每魔素一种药剂"的物品族。
4. **熔晶不能立枢**：照 T0 矩阵桩。放熔晶预览红字写明原因。若想放开，要同时改镇渊钉的选配方。
5. **"不在地狱以下界外"**：读成"不能放进地狱层"（`y ≥ maxTilesY − 200` 拒）。这样移植永远不会往地狱添节点，地狱里的节点也不动，下限 `MinUnderworldNodes = 2` 恒成立。
6. **右键**：设计写"右键"，用了 `AltFunctionUse`；左键什么也不做。
7. **读条距离**：设计"3 格内"，客户端用 4 格（玩家中心到节点中心，身体宽），服务器 8 格。
8. **取下的节点所在灵气格的"倾向"**：移除时灵气底值减回去，但倾向（`Tendency`）不还原（没存原值，`AuraSeeder` 只能整图重播），所以旧位置保留节点的魔素倾向。
9. **星核晶当立枢阵核**：允许（阶 3，不含熔时）。不想浪费星核晶的话，在 `NodeCreateRite.CoreOk` 加 `!core.IsStarCore`，同时改矩阵桩。

## 10. shortcut 清单

| 位置 | 限制 | 何时升级 |
|---|---|---|
| `NodeTokenSystem`（挂钟扣时） | 信任本机时钟，往回拨时钟只会让晶球不过期更久 | 联机服务器上无影响；单机作弊不在范围 |
| `AuraNodeSystem.Unapply` | 夹在 0～1000 的灵气底值，取下再放回不一定逐位还原（节点叠在高灵气格时） | 若有人在意，把每格贡献单独存 |
| `AuraNodeSystem.MoveNode` | 一步搬，没有令牌；调试和以后的工具用，移植本身走两步 | — |
| `SkyRiteSystem.CountMeteorite` | 唤陨前后各整图数一遍（约 900 万次读格，服务器一次小卡顿） | 若有大图卡顿，改成只数原版 `meteor` 落点附近，或只数一遍 |
| 立枢药剂 | 固定律药剂 | 见 9.3 |
| 星雨 | 不检查"在没有屋顶的地方"，只看玩家在地表线以上；弹幕 720 自己负责落点 | — |
| 终月 | 祭品读当前事件；仪式进行中事件自然结束，退祭品时按"当前"事件算（可能退错一种） | 若重要，开始时记下是哪个月 |
| `NodeFx.Preview` | 每 6 刻在光标处生成几颗轨道粒子，不画完整法阵 | 美术/特效轮 |
| 图 | 移脉钳、晶球、天穹盘三张都是美术暂存图，没有按魔素染色的细节 | 美术会话 |

## 11. 没查、没测

- **整个功能都没进游戏**：读条手感、右键两个物品在 240 Hz 下的表现、HoldUp 姿势和 180 刻使用动画在多人里的观感、`QuickSpawnItem(source, item)` 是否把晶球数据（令牌等）原样带出（仓库里晶体和秘印同写法，M3 手测过，所以当作可行）、令牌超时的节点回位、取下—退出—重进、联机里 A 取下 B 放下、星雨每人 ≤ 10 颗的实际数量和落点、唤陨在服务器上的方块同步（原版 `meteor` 末尾发 `SendTileSquare`，只读了代码）、终月在服务器上是否让客户端立即看到天色回落（靠 `WorldData`，没验）。
- 没有测试项目，`NodeTokenSystem` 存读档、令牌过期恢复、挂钟扣时只读了代码。
- `ResearchData.Validate`（笔记棋盘锚点可达）：三张笔记的棋盘形状与 M3 的重装订笔记相同，没有单独跑；`RegisterNote` 自己会做一次 `ValidateNote`，启动时没报错才算过（要进游戏看日志）。
- 没有往选配方矩阵加格，也没有跑矩阵（`tools/rite_matrix` 不在本组范围）。
- 这个会话里没有开别的 python 或 dotnet 进程（`codex_check.py` 跑了一次，已退出）；每次编译后跑了 `dotnet build-server shutdown`。
