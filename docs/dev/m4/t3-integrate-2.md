# M4 T3 集成第二段报告（第二波：T2-F、T2-E）

> 在 main 上做，基线 `647f486`，提交前缀 `M4-T3：`。没推送，没进游戏。“行为”结论来自读代码、编译、游戏外跑的选配方矩阵，不是实机。第一段见 `t3-integrate.md`。

## 1. 合并与编译

| 顺序 | 分支 | 合并提交 | 编译 |
|---|---|---|---|
| 1 | `m4/t2-f` 装订金阶／精粹阶、以太晶、铸终（`bebf314`） | `356e4b9` | 0 错误 0 警告 |
| 2 | `m4/t2-e` 镶嵌以太、三件饰品、开孔·叁发现（`56b95fe`） | `b388f1d` | 0 错误 0 警告 |
| 3 | 集成修改（第 2 节）后最终编译、打包 | 本报告所在提交 | 0 错误 0 警告；`Mods\ArcaneResonance.tmod` 时间戳 2026-12-05 02:22:53（与 `bin\Debug\net8.0\ArcaneResonance.dll` 02:22:51 同刻） |

两个分支没有文本冲突。每次编译后都跑了 `dotnet build-server shutdown`，一次只跑一个进程。

**编译方式**：`tools\build_locked.ps1` 被本机执行策略拦截（“系统上禁止运行脚本”），没有绕过。该脚本只是在锁下执行 `dotnet build --no-incremental`，所以改用直接执行同一条命令（单人集成，没有别的编译在跑，`%TEMP%\ArcaneResonance.build.lock` 不存在）。结果同一个打包目标。

## 2. “需集成”逐条落实

| # | 来源 | 事 | 结果 |
|---|---|---|---|
| 1 | 指挥已定 | 池心坠在池边被回魔上限吃掉 | **上限不变，不开例外。** 只改文字：池心坠的提示行（中英）改成“离魔力池 6 到 8 格时，每秒多回 2 点魔力（池边 6 格内已是上限，不再加）”；图录 `gear.accessories` 的池心坠一行写明“池边 6 格内坠子不起作用，只在离池 6 到 8 格这一段起作用，要离池才有用”。代码（`AccessoryPlayer.PendantRegen`）没动 |
| 2 | 指挥已定 | 装备区在 A 类顶 1.25 时 20.6%，夹到 20% | 做了，**没改设计表**。`ArcaneZones.GearTotalCap = 0.20` 和 `ClassAScale(classAShare)`：A 类效果不进 `gear` 字段（是触发式），所以把“装备区合计”算成 `Gear`（数值＋律环，已被阶段上限夹过）＋ Σ（设计份额 × 强度）；超过 20% 时所有 A 类强度统一乘 `(20% − Gear) / Σ份额`。份额表放 `InlayEffects.GearShare`（G6 1.5、U1 2.5、U6 2、U8 3、U9 3、R1 1、R2 2、R3 2，取自 m3-systems 5.3.2）；`InlayLoadout.ClassAShare()` 求和；`InlayPlayer.ClassAStrength` 包住 10 处 A 类读点（夜凛、蚀骨、锈蚀、晶泪、圣辉、双瞳、雷引、熔心）。**读的时候才算**，所以不依赖几个 ModPlayer 谁先跑。数字：三孔全 4 阶、律环：6＋4＋10.6＝20.6，夹后 A 类乘 0.941，合计 20.0。P0–H3 的 M3 玩法：两孔时 6 个点以内的份额，剩余空间 ≥ 8，乘 1，不变。调试器“核对：H4 装备区份额”多打一句夹后结果 |
| 3 | t2-e 6.1 | 静谧护符：洞见衰减 ×2 | `InsightPlayer.TickClock` 的 `perHour` 戴护符时乘 `StillnessAmulet.DecayMult`（2） |
| 4 | t2-e 6.2 | 静谧护符：幻觉频率 ×0.5 | `InsightHallucinations.Roll` 戴护符时间隔乘 `HallucinationIntervalMult`（2） |
| 5 | t2-e 6.3 | 静谧护符：溢档生命消耗 1.5% | `ForbiddenPlayer.PayOverflow` 戴护符时用 `StillnessAmulet.OverflowLifeCost`（0.015），否则 `SpellBalance.OverflowLifeCost`（0.03）。三处读点都用 `global::ArcaneResonance.Content.Accessories.…`（`ArcaneResonance` 在这些命名空间里会被解析成 mod 类） |
| 6 | t2-e 6.4 | 以太页引到 `inlay.aether` | `CodexData.M4F.cs` 补 `aspects.aether`、`alchemy.aethercrystal` → `inlay.aether` |
| 7 | t2-e 6.5 | `rite.open` 页剧透第三道门 | 主 `Codex.hjson` 中英“第三道门（叁）”一行改成“不在这里写明。拜月教邪教徒倒下之后见‘第三道门’一页；学者闲话和两孔法杖提示行各有一句谜语”。祭品、地点只留在 `inlay.gate3` 页 |
| 8 | t2-e 6.6 | `OpenSocketRite.cs` 里“M3 打不到所以不可用”的旧注释 | 两处注释改写，不动逻辑 |
| 9 | t2-e 6.7、6.8 | 池心坠回魔、`MaxClassAStrength` | 见 #1、#2。`MaxClassAStrength` 仍是 1.25 |
| 10 | t2-f 5.1、t2-e 6 | 两组 hjson 都是独立文件，主 hjson 不搬 | 照第一段 #6 的默认：不搬 |
| 11 | t2-f 5.2 | 以太晶的图 `CrystalClusterTile_Aether.png` | 暂存图还在 `docs/art/m4/Crystal/`，代码里没有用它的地方（`ArcaneCrystal.cs` 的 `TryColoredFrame` 不在本组文件表里）。进第 5 节缺图清单 |
| 12 | t2-f 5.3 | `CodexData.Rites.cs` 两处改动 | 合并无冲突 |
| 13 | t2-f 5.4–5.9、t2-e 6.9 | 传闻、网络号、调试器、合并次序、打包 | 见下，网络号 223、224 都没用 |

### 2.1 按报告推荐落实的待定项

| 项 | 落实 |
|---|---|
| 铸终要求“工件格是空的” | 保留（防止和融晶抢同一格） |
| 金阶地利仍按地表 | 保留，shortcut |
| 铸终不拦已学会的字形 | 保留，shortcut |
| 开孔·叁阵核“含虚” | 保留（代码、图录一致），不改成设计的“腐晶” |
| 以太镶孔强度不随阶和品质变 | 保留，shortcut |

## 3. 号段占用表（第二段后）

### 3.1 网络消息（`ArcaneNet`）

第一段表不变。**223（饰品）：没用**，三件饰品全在本机，不占号。**224（星核与铸终）：没用**，铸终和精粹阶都是服务器跑的仪式。两个号仍空，M5 可用。

### 3.2 `RiteKind`

| 号 | 名 | 组 |
|---|---|---|
| 95 | Rebind8 精粹阶 | T2-F 已登记（`RebindRiteTiers.Build(…, kind: RiteKind.Rebind8)`；第 8 档不传 kind 会抛错，防止公式 68+8−3 算出 73＝融晶） |
| 98 / 99 / 100 / 101 | ForgeUltSolar / Vortex / Nebula / Stardust 铸终 | T2-F 已登记 |
| 其余 | 同第一段 | — |

### 3.3 其他

| 项 | 占用 |
|---|---|
| 研究前缀 | `A.M4b.`：`Note.RebindGold`、`Note.RebindQuint`（T2-F，代码里在 `M3cResearchIds.M4All`）。T2-E 没新增研究 id（镶嵌、以太沿用 M3 的“镶嵌”研究）。`B.M4e.` 仍没人用 |
| 镶嵌效果 | `InlayEffect.Aether = 24`（`Count` 24→25），B 类，阶段索引 7（月后） |
| 学者传闻（`ScholarRumors.Register`，完整键 `Mods.ArcaneResonance.M4F.Rumor.*`、`M4E` 里 3 句） | T2-F 3 条（`Rumor.Gold`、`Rumor.Pillar`、`Rumor.Quint`），T2-E 3 句（开孔·叁） |
| 图录新页 | T2-F 5 页：`rite.rebind_gold`、`rite.rebind_quint`、`aspects.aether`、`alchemy.aethercrystal`、`alchemy.ultforge`；T2-E 3 页：`inlay.gate3`、`inlay.aether`、`gear.accessories`。合并后 180 页 |
| 新物品 | T2-E：律环 `OrderRing`、池心坠 `PoolHeartPendant`、静谧护符 `StillnessAmulet`；T2-F：无（铸终产出 T2-B 的终极字形物品） |
| 调试器动作 | T2-F：“装订：一路到精粹阶”“铸终：全套”；T2-E：“镶嵌与饰品全套”“核对：H4 装备区份额”“核对：减伤合计上限（开/关）” |
| 存档键 | 无新增（镶嵌数据存的是件，不存效果号） |

## 4. 语言文件、图录检查、选配方矩阵

- **中英键集合**：`Localization` 下 56 对 `zh-Hans_*`／`en-US_*`（含 M4 的 18 对）用 `hjson` 解析后逐份比对，**键集合全部一致**；M4 文件无空值。新合入的 `M4E`、`Codex.M4E`、`M4F`、`Codex.M4F` 都在内。本段又改了 4 份 M4E 文本和 2 份主 `Codex.hjson`，改后重比，一致。
- `tools/codex_check.py`：**180 页、12 类、1254 个 zh 键＝1254 个 en 键，0 ERROR**（第一段 172 页、1193 键；T2-F 加 5 页、T2-E 加 3 页）。
- **选配方矩阵**（`tools/rite_matrix`，输出 `docs/dev/m4/t3-matrix-2.md`）：**全部表格 0 个 ✗**；游戏外检查“全部通过”（含 T2-F 加的“登记表无同 Kind”“号公式 68+8−3＝73＝融晶、Rebind8＝95”“铸终与融晶同带”“以太晶月后才起反应”）。仍是 3 个 ⚠（静风咒 vs 海雾帷两格、星尘柱 vs 真名点唱一格），第一段已写，归 T4。T2-E 没改矩阵：开孔·叁只改了 `Site` 一行的太空层判定，矩阵里没有这一格的案例。
- tML 若在游戏里加载后改写 hjson，要单独提交（照 `8bf48a8`）。

## 5. `downedTowerSolar` 联机同步（读代码）

结论：**同步，不用补。** 反编译 tModLoader 1.4.4.9（`C:\NGame\steam\steamapps\common\tModLoader\tModLoader.dll`）：

| 位置 | 内容 |
|---|---|
| `Terraria.NetMessage` 消息 7（`WorldData`）写端 | `bitsByte16[2] = NPC.downedTowerSolar;` 紧挨 `[3]=Vortex、[4]=Nebula、[5]=Stardust` |
| `Terraria.MessageBuffer` 读端 | `NPC.downedTowerSolar = bitsByte17[2];` |

所以进服时客户端会收到四柱旗标；服务器上日耀柱倒下后只要发一次 `WorldData`（原版死亡处理会发），客户端也会更新。铸终的门槛（`() => NPC.downedTowerSolar`）、金阶的 `BindingStage` 门槛在客户端和服务器读到同一个值。`downedMoonlord` 在同一包里（`bitsByte14[0]`）。**没实机验**：中途杀柱后其它客户端立刻看到旗标。

## 6. 缺图清单

对照 plan 4.1 表和代码里的贴图路径。方法：`docs/art/m4/` 的 56 张暂存图逐张在 `Content/` 里按文件名找并比对字节；`git diff` 自 plan 提交（`822456f`）起新增或改动的 `Content/**/*.png`，逐张看是不是暂存图。结果：**新增、改动的 png 全是美术图（或合进 `GlyphRunes.png`、`Aspects.png` 两张表），没有剩下的占位 png 文件**；代码里所有写成 `"ArcaneResonance/…"` 的贴图路径都能找到文件（38 条，另 4 条是目录前缀）。T2-E 的三张饰品图是暂存图原样复制，不是占位。

下面是“还没图”的，分三类。

**A. 暂存图有，代码里还没用它（要写代码才能接）**——与第一段 5.2 A 类相同，T2-E、T2-F 没有增减：

| 暂存图 | 缺什么 |
|---|---|
| `Crystal/StarCoreCrystal.png` + `_Zones.png` | 星核晶物品三面按魔素色着色的绘制代码 |
| `Crystal/CrystalClusterTile_Aether.png` | **T2-F 以太晶**：物品只是照魔素色（236,238,255）着色，有色帧要在 `ArcaneCrystal.cs` 的 `CrystalArt.TryColoredFrame` 加光、灵之外的以太分支（该文件不在 T2-F 文件表里） |
| `Insight/InsightEye.png` | `InsightHud.DrawEye` 现在画矩形 |
| `Insight/HallucinationFigureA/B.png`、`FlowRunes.png` | `InsightHallucinations` 现在画矩形 |
| `Glyphs/UltSunProj` `UltStarProj` `UltNebulaProj` `UltMeteorProj` `VoidDotProj` `EclipsePillar` | T2-B 终极和禁忌特效全是代码画 |
| `Codex/PillarSpreadPage.png` | “四柱合页”界面没写 |

**B. 暂存图有，对应系统还没做（T4、T5）**：`Arcana/` 的 `LihzahrdEdictSigil` `StillWindSigil` `DuskVeilSigil` `TrueNameCarolSigil` `WetWoodSigil` `MagnetWard` `HearthWard` `GenericBlock/Mirror/Anchor/SummonSigil`（11 张）；`Debuffs/` 的 `LihzahrdEdict` `StillWind` `DuskVeil` `TrueNameCarol` `WetWood` `Magnet` `Hearth`（7 张）。

**C. plan 4.1 写了、暂存里没有，代码里也还没有**：

| 项 | 现状 |
|---|---|
| 秘仪特效贴图 5 张（天穹光柱、暮帘幕布、古砖密令符文、静风圈、湿雨帘） | 没有图；天穹光柱现在是代码画 |
| 镇印图标 2 张（炉心、磁乱结界） | 暂存里有 `HearthWard`、`MagnetWard`，系统待 T4、T5 |
| `CelestialBuff` 的 buff 图标 | T2-C 借护心 buff 图标（第一段 5.2 C） |
| 预览 GIF 6 个 | 没做 |
| 以太魔素图标 | 已在 `Aspects.png` 第 18 帧（第一段接入），本段无变化 |
| 铸终、精粹阶 | plan 写“无新图”，T2-F 用符文帧和已有 `GlyphBookTier8.png`，符合 |

## 7. 联机（两组各一句，我读过代码的方向）

| 系统 | 谁算数、谁同步 |
|---|---|
| 精粹阶／金阶装订 | 服务器跑仪式（`Produce` 仍是 `TryRebind(newTier)`），书是物品，经物品同步 |
| 以太晶融合 | 服务器跑融晶；太空层判定读 `StarCoreRite.InSpace`；月后判定读 `NPC.downedMoonlord`（`WorldData` 同步） |
| 铸终 | 服务器跑仪式，不需要新消息；`downedTower*` 见第 5 节 |
| U11 以太 | 本人客户端在 `PreKill` 判定，只救自己；生命值走原版 `PlayerLifeMana` |
| 律环 | 本人客户端加装备区；不发包 |
| 池心坠 | 吞池份额走 `PoolPay`（T2-B）；回魔 2 点本人客户端加，池不付这一份 |
| 静谧护符 | 洞见本来就只在本人客户端；三项读点都读本人；不发包 |
| 开孔·叁 | 仪式服务器权威；学者传闻和谜语是本地文本 |

## 8. 手测路径（单人，调试器）

按顺序，★ 先看：

1. ★ **装备区夹 20%**：调试器“镶嵌与饰品全套”，戴律环，握 3 孔法杖，镶夜凛、圣辉、熔心三颗 4 阶晶体；运行“核对：H4 装备区份额”，应读到“被累加器夹到 20”“A 类强度乘 0.941”。再对木人比伤：A 类触发（熔心池、圣辉标记）比没夹前略弱。
2. ★ **静谧护符三项**：戴上，调试器把洞见调到 20 以上，看衰减是不戴的两倍（用游戏内一小时）；幻觉出现间隔变长；洞见到溢档（需要）放禁忌字形，扣血 1.5% 而非 3%。
3. ★ **精粹阶**：调试器“装订：一路到精粹阶”，书一档档升；精粹阶在太空层、阵核是以太晶；拿掉一样祭品应红字提示。升档前后书的页、书芯、印位不变。
4. ★ **铸终**：“铸终：全套”，太空层，工件格留空；60 秒后得终极字形物品，阵核还给。
5. **以太晶**：月后，光晶＋灵晶，太空层、灵气 800；月亮领主前不起反应；在地面红字“以太晶只在太空层成形”。
6. **以太镶**：以太晶镶 3 孔法杖，被打到致命留 1 点生命、1 秒无敌，120 秒内再致命会死。
7. **池心坠**：魔力池放好，距池 6 到 8 格站着多回 2 点；6 格内无额外回魔；字形书装吞池印再少 5 个点（总 ≤ 35%）。**读提示行和图录文字对得上**。
8. **减伤合计截 15%**：“核对：减伤合计上限（开/关）”，握坚壁镶嵌法杖，合计等于 `MaxDamageReduction()`。
9. **图录**：搜“第三道门”“以太”“铸终”“金阶”“精粹阶”，页能开；`aspects.aether`、`alchemy.aethercrystal` 页末能点到“以太之镶”；`rite.open` 页第三道门一行只写谜语指引。
10. **开孔·叁**：七曜台每边 3 座、粉笔 14 枚，阵核 3 阶含虚，2 孔法杖，飞到太空层最高处（Y 格 ≤ 地表深度 ×0.35）。
11. **第一段未实测项**仍在（`t3-integrate.md` 第 8 节）：清明剂配方在“禁·一”后亮起、釜 4 帧动画、启动日志不报错。

## 9. 号段与合并提交

| 提交 | 内容 |
|---|---|
| `356e4b9` | 合并 `m4/t2-f` |
| `b388f1d` | 合并 `m4/t2-e` |
| 本报告所在提交 | 集成修改（装备区夹 20%、静谧护符三读点、图录文字、`See`、旧注释）、报告、`t3-matrix-2.md` |

两个 worktree（`ArcaneResonance-wt\m4-t2e`、`m4-t2f`）已移除，分支保留。

## 10. 没查或有风险

- **没进游戏**：夹 20% 的实际数、护符三项、以太救命、精粹阶升档、铸终产物、以太晶融合、传闻出现、图录页显示都只在编译和矩阵层面验证。
- `ClassAScale` 只缩放 A 类“触发式”效果的强度；装备区里 `AddGear` 的那一部分（数值、律环）本来就被 `GearCapNow` 夹过，没变。若以后有别的 A 类效果，要加进 `InlayEffects.GearShare`，否则不计入合计。
- 夹 20% 用的是固定 20%（H4/H5 的装备区上限），不随阶段上限变；M3 阶段 A 类合计到不了 20%，所以不影响 M3。
- `tools\build_locked.ps1` 没用（执行策略）。如果以后要用，要用户在本机放行。
- 静谧护符读点读的是 `Main.LocalPlayer`（幻觉）、`Player`（洞见、溢档），都是本人。
- 没做：第 6 节 A 类的“要写代码才能接”的图（归美术会话和各组的 shortcut）。

## 11. shortcut

| 位置 | 限制 | 何时升级 |
|---|---|---|
| `InlayEffects.GearShare` | 份额表手抄自 m3-systems 5.3.2，改数值要两处同改 | 效果表改成数据驱动时 |
| `ArcaneZones.ClassAScale` | 所有 A 类效果等比缩小，不区分谁更重要 | 手测觉得某个效果被削太狠时，改成按份额从大到小削 |
| 池心坠 | 池边 6 格内不起作用，已写进文字 | 玩家反馈要池边也有用时，让戴坠子时 `ManaPoolTE.RegenPerSecond` 多放 2 点 |
