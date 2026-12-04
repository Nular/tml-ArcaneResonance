# M4 T3 集成第一段报告（第一波：T2-C、T2-A、T2-B、T2-D）

> 在 main 上做，基线 `f2773f6`，提交前缀 `M4-T3：`。没推送，没进游戏。所有“行为”结论来自读代码、编译和游戏外跑的选配方矩阵，不是实机。

## 1. 合并与编译

| 顺序 | 分支 | 合并提交 | 编译（`tools\build_locked.ps1`） |
|---|---|---|---|
| 1 | `m4/t2-c` 贤者之釜、天穹药剂、清明剂 | `2f7472b` | 0 错误 0 警告 |
| 2 | `m4/t2-a` 洞见 | `e27cd84` | 0 错误 0 警告 |
| 3 | `m4/t2-b` 字形（终极、吞池、禁忌） | `3cd6493` | 0 错误 0 警告 |
| 4 | `m4/t2-d` 节点移植、立枢、天穹仪式 | `64b8d16` | 0 错误 0 警告 |
| 5 | 集成修改（见第 2 节）后最终编译、打包 | 本报告所在提交 | 0 错误 0 警告；`Mods\ArcaneResonance.tmod` 时间戳 2026-12-05 01:48:03，与编译同刻 |

四个分支没有文本冲突（文件归属不重叠）。每次编译后都跑了 `dotnet build-server shutdown`，一次只跑一个进程。`tools\check_mods_folder.ps1`：通过，Mods 目录没有多余的 tmod。四个 worktree（`ArcaneResonance-wt\m4-t2a/b/c/d`）已移除，分支保留。

## 2. “待集成”逐条落实

| # | 来源 | 事 | 结果 |
|---|---|---|---|
| 1 | plan 2.5 第 4 步、t2-c 7.3 | 天穹封印祭品：光明之魂 ×10 换成天穹药剂 ×1（设计 m4-systems 10.3 写 ×1） | 做了。`SkySealRite.Offerings()` 用 `CelestialDraught`，常量 `PotionPlaceholderCount` 改名 `PotionCount = 1`；调试器“天穹：全套”走 `Offerings()`，自动跟着变；图录 `arcana.skyseal` 中英“祭品”行改写；矩阵桩同步 |
| 2 | 洞见 | T2-B、T2-C 调的是 T0 桩，合并后确认走 T2-A 真实现 | 确认：全仓只有一个 `InsightApi`（`Common/Players/InsightApi.cs`，函数体是 T2-A 的），没有残留桩。调用点：`ForbiddenPlayer`（`Add(…, Glyph)`、`Tier`）、`M4Potions`（清明剂 `Add(-25, Decay)`）、`M4DebugActions.CycleInsight`。该调试动作里“洞见系统由 T2-A 实现，T0 只有接口桩”的过时提示改成“洞见只存在本人客户端，专用服务器上读不到”。T2-B 和 T2-A 各自都按“每分钟 +6”裁了一次（双裁，结果不变） |
| 3 | 吞池 | 接 T0 累加器 | T2-B 已接：`PoolSwallowPlayer` 每刻 `Player.Limits().AddManaCut(Share)`；`SpellCaster.ManaCutNow` 是唯一读点（`LimitAccumulator.ManaCutNow` 按相乘合成再夹 35%）。我逐点核了：吞池、书芯（`RawCoreCut`）、池调谐没有绕过累加器。给 T2-E：池心坠只写 `PoolSwallowPlayer.BonusShare += 0.05f` |
| 4 | RitualNet 冷却行（t2-d 8.1） | 天穹仪式 91–93 的冷却提示读 `RainRiteSystem` 永远是 0 | `RitualNet.CooldownOf` 加一行：`Sky.SkyRiteSystem.IsSky(kind)` 时返回 `SkyRiteSystem.CooldownOf(kind)` |
| 5 | t2-d 8.2 | “Weather rites are turned off”对立枢也弹，文字偏 | 主 hjson 中英 `Ritual.Rite.Block.Disabled` 改成“天象与改动世界的仪式”（`RitualNet` 里英文默认值同步）。不另开新枚举 |
| 6 | t2-d 8.3、t2-b 7② | 研究名、笔记文本搬进主 hjson | 默认**不搬**：T2-B、T2-D 的主键已用各自 `M4B.*`、`M4D.*` 当默认值，是 M3 的既有做法。T2-C 的 7 条没有中文来源，**搬了**：主 hjson 中英 `Research.Notes.Cauldron.{Name,Body,Gate}`、`Research.Names.B_M4p_{Cauldron,Transmute,Recipe_Celestial,Recipe_Clarity}` |
| 7 | t2-a/b/c 的“旧页引出” | 三态可见性要旧页提到新页 | `CodexData.Register` 末尾补 4 条：`arcana.skyseal`→`potions.celestial`、`research.whisper`→`alchemy.clarity`、`research.forbidden`→`glyph.forbidden`、`arcana.pillar`→`glyph.ultimate`。其余引出各组已自己写了。`codex_check.py`：172 页、1193 个 zh 键＝1193 个 en 键，0 ERROR |
| 8 | t2-c 7.4 | 合并 T2-B 后清明剂配方由禁·一解锁 | 代码路径已齐：T2-B 在 `OnModLoad` 登记 `NoteVeil`，T2-C 在 `PostSetupContent` 里 `NoteIndex(NoteVeil) >= 0` 时加 `RecipeClarity`。`RegisterUnlock` 是追加（与 T2-B 的字形解锁并存）。**要进游戏用调试器确认**，见第 8 节 |
| 9 | t2-a 4.1、6 | HUD 位置 | 默认保留：屏幕上方正中、Y=44（`InsightHud.Anchor`），因为本 mod 没有灵气条 |
| 10 | 选配方矩阵 | T2-D 立枢（90）、唤陨／星雨／终月（91–93）格；T1 的 Fuse vs StarCore 次序格 | 见第 6 节 |
| 11 | 美术暂存 | `docs/art/m4/` 里已有图接进游戏 | 见第 5 节 |
| 12 | t2-c 7.5 | 釜的方块图要有 4 帧动画 | 美术出了 4 帧的方块图后，`PhilosopherCauldronTile` 加 `AnimationFrameHeight = 36` 和 `AnimateTile`（按游戏刻，12 刻一帧，4 帧）；物品尺寸 34×26 改 38×28 |

另外：共振余烬 `EmberBase` 的 `Item.width/height` 20×24 改 26×26（新图 26×26）。

### 2.1 t2-d.md 第 9 节待定项：按报告推荐的默认落实

| # | 待定 | 落实 |
|---|---|---|
| 9.1 | 令牌时限 30 游戏分钟太短 | 保留 30 **真实**分钟（108000 刻，另扣关世界时间）。改数字：`NodeTokenSystem.TokenTicks` |
| 9.2 | 强度下限 | 保留绝对值 75（约 Boss 节点 250 的 30%） |
| 9.3 | 立枢药剂 | 保留固定律药剂 ×1。要跟魔素走，需要 `RiteRecipe.Offerings` 能读阵核，留 M5 |
| 9.4 | 熔晶不能立枢 | 保留（与镇渊钉互斥），矩阵 77、78、80 验证 |
| 9.5 | “不在地狱以下界外” | 保留读成“不能放进地狱层” |
| 9.6 | 右键 | 保留 `AltFunctionUse` |
| 9.7 | 读条距离 | 保留：客户端 4 格，服务器 8 格 |
| 9.8 | 取下的节点倾向不还原 | 保留，shortcut |
| 9.9 | 星核晶当立枢阵核 | 保留允许（阶 3、不含熔），矩阵 79 验证 |
| 8.7 | 天穹仪式的学者传闻 | 不加（plan 没要求） |

## 3. 号段占用表

### 3.1 网络消息（`ArcaneNet`）

| 号 | 用途 | 组 | 状态 |
|---|---|---|---|
| 214 | 洞见（服务器→本人客户端，调试器用） | T2-A | 已用 |
| 215 | 洞见保留 | T2-A | 空 |
| 216 | `PoolPay` 吞池付费 | T2-B | 已用 |
| 217 | `PoolEmpty` 池空回复 | T2-B | 已用 |
| 218 | 釜请求（融合、点金、熬药） | T2-C | 已用 |
| 219 | 釜确认和特效 | T2-C | 已用 |
| 220 | 节点移植请求（子类型 0 取下 / 1 放下） | T2-D | 已用 |
| 221 | 节点移植通知（0 拒绝 1 取下 2 放下 3 回原位 4 立枢） | T2-D | 已用 |
| 222 | 节点移植保留 | T2-D | 空（天穹仪式不需要自己的号） |
| 223 | 饰品 | T2-E | 预留，未用 |
| 224 | 星核与铸终 | T2-F | 预留，未用 |
| 225–254 | M5 | — | 空 |

### 3.2 `RiteKind`（90–127）

| 号 | 名 | 状态 |
|---|---|---|
| 90 | NodeCreate 立枢 | T2-D 已登记 |
| 91 / 92 / 93 | CallMeteor 唤陨 / StarShower 星雨 / FinalMoon 终月 | T2-D 已登记 |
| 94 | StarCore 星核 | T1 已登记 |
| 95 | Rebind8 精粹阶 | 预留，T2-F |
| 96 | GroveAltar | M3 |
| 98–101 | ForgeUltSolar/Vortex/Nebula/Stardust 铸终 | 预留，T2-F |
| 104–107, 109–111 | 古砖密令、静风咒、暮帘、真名点唱、湿木咒、炉心、磁乱结界 | 预留，T4/T5 |
| 108 | SkySeal 天穹封印 | T1 已登记 |
| 112–114 | PillarSolar/Vortex/Nebula | 预留，T5-b |
| 115 | PillarStardust | T1 已登记 |
| 116–119 | BindBasic/MirrorBasic/AnchorBasic/SummonBasic | 预留，T5 |
| 120–127 | M5 | 空 |

`RitePartKind`：`SummonBell`（T1 用）、`SkyDial`（T2-D 用）。

### 3.3 其他

| 项 | 占用 |
|---|---|
| `GlyphId` 49–59 | T2-B 全部有定义行：49 焚日、50 碎星、51 星云坠、52 星陨（终极）；53 吞池；54 逆时、55 虚步、56 群盲、57 噬灵、58 星蚀、59 名之缄（禁忌） |
| `GlyphRunes.png` | 52 帧（832×16），帧索引 41–51＝GlyphId 49–59，已换成美术图 |
| 研究前缀（代码里实际用到的） | `A.M4i.`（5 张禁忌笔记、6 个禁忌字形，T2-B）、`A.M4u.`（4 个终极字形、吞池字形、吞池笔记 `Note.Swallow`，T2-B）、`B.M4p.`（大业 `Cauldron`、点金 `Transmute`、配方 `Recipe.Celestial`、`Recipe.Clarity`，T2-C）、`C.M4n.`（笔记 `Note.Transplant`、`Note.Create`，`LeyPliers`、`RiteCreate`，T2-D）、`C.M4s.`（笔记 `Note.Sky`、`SkyDisc`、`RiteMeteor`、`RiteShower`、`RiteFinalMoon`，T2-D）、`B.M4x.`（星核笔记与仪式，T1）、`C.M4r.`（`DiagramSummon`、`Pillar`、`SkySeal`，T1）；`A.M4b.`、`B.M4e.` 没人用 |
| 存档键 | `a.insight` v1（T2-A）、`c.nodetokens` v1（T2-D）、晶体键 `c`（T0）；字形书存档由 T2-B 改（一本一个终极，`MaxSealSlots = 2`） |
| `ArcaneZones` 数组 | 未动（T2-C 天穹药剂读 `PotionCapNow`，T2-B 读 `BodyCapNow`） |

## 4. 语言文件

- 逐份比对：`Localization/zh-Hans_*` 与 `en-US_*` 共 52 对，加主 hjson 一对，用 `hjson` 解析后比键集合。**M4 的所有文件（M4A–M4D、Codex.M4A–M4D、M4Arcana*、M4StarCore）中英键集合完全一致，没有空值。**
- 主 hjson 有 57 个“只在 en-US 的键”：`Buffs.GlyphReaction*`、`Configs.*.Tooltip`、`Items.*.Tooltip`、`NPCs.*.TownNPCMood.*` 等，都是 tML 自己写回的自动键（值为空串、键名或原版中文心情句）。这批在 `f2773f6` 就有（同样 57 个），不是 M4 引入的，**没动**。
- `Traits.hjson` 两边各有 2 个空值（`Radiance.Core`、`Heft.Core`），也是旧的。
- `tools/codex_check.py`：172 页、12 类、1193 个 zh 键＝1193 个 en 键，0 ERROR。
- 打包后没进游戏加载，所以 tML 是否会改写 hjson 没法看；进游戏加载一次后，如果 `git status` 里出现 hjson 改动，单独提交（照 `8bf48a8`）。

## 5. 美术

### 5.1 接进游戏的（替换了占位图，19 个文件）

| 来源 `docs/art/m4/` | 去向 `Content/` | 备注 |
|---|---|---|
| `Arcana/PillarSolarSigil` `PillarVortexSigil` `PillarNebulaSigil` `PillarStardustSigil` | `Ritual/Arcana/PillarResonance/` 同名 | 30×30，尺寸同占位 |
| `Arcana/SkySealSigil` | `Ritual/Arcana/SkySeal/SkySealSigil.png` | 30×30 |
| `Debuffs/SkySealDebuff` | `Ritual/Arcana/SkySeal/SkySealDebuff.png` | 32×32 |
| `Debuffs/PillarDebuff` | `Ritual/Arcana/PillarResonance/PillarResonanceDebuff.png` | **改名**（类名是 `PillarResonanceDebuff`） |
| `Embers/Ember{Solar,Vortex,Nebula,Stardust}` | `Ritual/Arcana/PillarResonance/` 同名 | 20×24 变 26×26，`EmberBase` 的物品宽高同改 |
| `Cauldron/CelestialDraught`、`Insight/ClarityDraught` | `Potions2/` 同名 | 20×26 |
| `Cauldron/PhilosopherCauldronItem` | `Alchemy/PhilosopherCauldronItem.png` | 34×26 变 38×28，物品宽高同改 |
| `Cauldron/PhilosopherCauldronTile` | `Alchemy/PhilosopherCauldronTile.png` | 54×36 变 54×144（4 帧），加动画（第 2 节 #12） |
| `Pedestals/SummonBellItem`、`SummonBellTile` | `Ritual/Arcana/Shared/` 同名 | 16×30、18×36 |
| `UI/Aspect_Aether` | `UI/Aspects.png` 第 18 帧（索引 17，x=680） | 整图仍 720×44，其余 17 帧没动 |
| `Glyphs/GlyphRunes_M4` | `Glyphs/GlyphRunes.png` 第 42–52 帧（索引 41–51，x=656 起） | 整图仍 832×16，前 41 帧没动 |

已经相同、不用动：`LeyPliers`、`NodeOrb`、`SkyDiscItem`、`SkyDiscTile`（T2-D 已直接用了暂存图）。

做法：`wire_art.py`（临时脚本，没入库）复制文件，合成两张表时先清空目标区再叠图；没有改别的像素。

### 5.2 缺图清单（交美术会话）

**A. 暂存图有，但代码里还没有用它的地方（要写代码才能接，不是换图）**

| 暂存图 | 缺什么 | 归谁 |
|---|---|---|
| `Crystal/StarCoreCrystal.png` + `_Zones.png` | 星核晶物品现在走普通晶体贴图。三面按 A/B/C 魔素色分别乘色的绘制代码没有 | 集成者或 T2-F |
| `Insight/InsightEye.png`（3 帧） | `InsightHud.DrawEye` 现在用矩形画眼，要改成贴图 | T2-A 的 shortcut |
| `Insight/HallucinationFigureA/B.png`、`FlowRunes.png` | `InsightHallucinations` 现在用矩形、特效符文表；要换成这三张 | T2-A 的 shortcut |
| `Glyphs/UltSunProj` `UltStarProj` `UltNebulaProj` `UltMeteorProj`、`VoidDotProj`、`EclipsePillar` | T2-B 的终极和禁忌特效全是代码画（符文帧＋光晕），没有读这 6 张 | T2-B 的 shortcut |
| `Codex/PillarSpreadPage.png` | 图录“四柱合页”界面还没写 | 待定 |
| `Fx/FxReference.png` | 参考图，不进游戏 | — |

**B. 暂存图有，对应的系统还没做（后面几轮接）**

| 暂存图 | 等谁 |
|---|---|
| `Accessories/OrderRing` `PoolHeartPendant` `StillnessAmulet` | T2-E |
| `Crystal/CrystalClusterTile_Aether.png` | T2-F |
| `Arcana/LihzahrdEdictSigil` `StillWindSigil` `DuskVeilSigil` `TrueNameCarolSigil` `WetWoodSigil` `MagnetWard` `HearthWard` `GenericBlockSigil` `GenericMirrorSigil` `GenericAnchorSigil` `GenericSummonSigil` | T4、T5 |
| `Debuffs/LihzahrdEdictDebuff` `StillWindDebuff` `DuskVeilDebuff` `TrueNameCarolDebuff` `WetWoodDebuff` `MagnetDebuff` `HearthDebuff` | T4、T5 |

**C. 代码里是占位或借用图、暂存里没有对应图**

| 项 | 现状 |
|---|---|
| `CelestialBuff` 的 buff 图标（32×32） | T2-C 借护心 buff 的图标（shortcut 6），没有专属图 |
| 6 个预览 GIF（天穹封印、四柱共振、终极 ×4） | plan 4.1 写“worker 用代码录帧”，T1、T2-B 都没做 |
| 终极字形物品图（4 张） | plan 写“无新图（就是符文帧）”，物品用符文帧＋光晕画；若要独立贴图要加 |

## 6. 选配方矩阵（`tools/rite_matrix`，输出 `docs/dev/m4/t3-matrix.md`）

结果：全部表格 0 个 ✗；游戏外检查“全部通过”。矩阵新增 16 格（编号 76–91）：

- 立枢 76–80：地·律／星核晶被收下，熔晶被拒（镇渊钉赢），祭品只带立枢时选立枢并由 `Refusal` 拒绝熔晶。正反两种注册顺序结果一致。
- 天穹盘 81–88：只带一套祭品，选对应的那条（白天、没有月亮事件、不在太空层也一样，由天时地利拦成“预览写原因”）。**唤陨、星雨、终月两套祭品都带时**，天时地利相同，靠登记顺序（唤陨→星雨→终月）。三条在 `SkyRites.OnModLoad` 里一次登记，顺序固定，所以不算“依赖加载顺序”，矩阵里标“登记顺序固定”，只验正序。
- **T1 的 Fuse vs StarCore 次序格**（89–91）：七曜台上，两套祭品都带、夜晚、太空层、灵气 ≥ 500、两颗阶 3 普通晶体，两条配方都满足，原来谁先登记谁赢（矩阵里星核仪式在前，游戏里按 tML 加载顺序，没核）。**加了区分条件**：`RiteRecipe.Preferred`（新增 bool，`RiteDiagram.PickAmong` 最后一步先取 `Preferred`，再取第一个非 `Fallback`），星核仪式设 `Preferred = true`。理由：星核仪式要夜晚＋太空层，条件更窄；融晶全天候。没有给融晶加“不在太空层”，因为 T2-F 的以太晶要在太空层融（光＋灵）。白天、不在太空层的两格仍选融晶。
- 立枢桩的祭品改成真值（夜明锭 ×5、灵桩 ×2、律药剂 ×1），天穹封印桩的祭品改成天穹药剂。

仍有 3 个 ⚠（T0 时就有，不是 ✗）：静风咒 vs 海雾帷在“无风且雨”和“无风、雨都不满足”两个世界里顺序相关；星尘柱 vs 真名点唱在地牢、两套祭品都带时顺序相关。这三格归 T4-a（静风咒）、T4-b（真名点唱）：T1 报告第 230 行已经写了“真名点唱的配方要避开星尘柱的 律·虚＋地牢”。

## 7. 联机（各组一句话，我核过代码里的方向）

| 系统 | 谁算数、谁同步 |
|---|---|
| 洞见 | 本人客户端算、存；只有调试器在专用服务器上用 214 把值发给本人；其他玩家看不到，服务器不判 |
| 吞池 | 客户端先少扣并记账，每秒一个 `PoolPay`，服务器验距离（12 格）、间隔、数量后扣池，不追讨；池空回 `PoolEmpty` |
| 终极字形 | 冷却、6% 和 10% 两本账都在本人客户端；弹幕客户端权威；星云坠的吸引由服务器或单人执行 |
| 禁忌字形 | 虚步用原版传送消息；群盲走原版减益同步；噬灵的灵、名之缄的生命只在本机 |
| 贤者之釜 | 釜的 TE 服务器权威（`TileEntitySharing`）；融合、点金、熬药走 218，服务器重查距离、水、魔素后发物品，219 广播特效 |
| 节点移植 | 服务器校验并改节点表、令牌表、灵气底值；客户端只发请求；令牌表只在服务器；节点列表靠 `WorldData` 同步 |
| 立枢、天穹仪式 | 服务器跑仪式；冷却随 `WorldData`；陨石方块由原版 `meteor` 自己发；落星是服务器生成的弹幕 |

## 8. 未实测项（全部没进游戏）

1. 编译与矩阵之外的所有行为：釜的融合、点金（10 块铅锭换 9 块锡锭、背包满不吞锭）、熬药；节点取下、放下、令牌过期回原位、存读档；立枢；唤陨、星雨、终月；洞见 HUD、幻觉（8 格保护）、低语；终极字形（第 1 段松手不放、蓄满放、30 秒冷却）；吞池联机扣池；禁忌字形（虚步传送、噬灵的 `target.life <= 0`）。
2. 清明剂配方是否真的在完成“禁·一”后亮起（第 2 节 #8，两个组的登记顺序只读了代码）。
3. 新图在游戏里的观感，尤其是釜方块的 4 帧动画（`AnimationFrameHeight`、`AnimateTile` 是按 tML 惯用法写的，没跑）和 1× 缩放下的方块缝。
4. 动画 3×2 方块在 240 Hz 下的表现；新方块悬停行不闪。
5. 身体、装备、药剂三区在 H4/H5 下用调试器“满投入”装备的实测（plan 2.5 验收）：没做。已知的上限是代码读数：身体区 T2-B 最多 30%（`BodyCapNow()` 33%）；药剂区天穹药剂 +10%。
6. hjson 能否被 tML 正确读入、键是否多余或缺失，要进游戏看日志。
7. 一进游戏就会报错的地方：`RiteRecipes.Register` 对重复 `Kind` 会抛错，90–93 只有 T2-D 登记；`ResearchData.RegisterNote` 的 `ValidateNote`（棋盘锚点必须是基础魔素）对新增的 10 张笔记自检。启动日志没报错才算过。

## 9. 给第二波的提醒（T2-F、T2-E）

- T2-E：池心坠 `PoolSwallowPlayer.BonusShare += 0.05f`（`UpdateAccessory` 里，每刻自动清零）；静谧护符读 `InsightApi.Get(Main.LocalPlayer)`（只在本机有值）；三张饰品图已在 `docs/art/m4/Accessories/`，等你的组写完类再复制。
- T2-F：终极字形物品用 `UltimateItems.ItemTypeOf(GlyphId.Sunfall/Starshatter/NebulaFall/Starfall)`；以太晶要在太空层融光＋灵，所以别给融晶加“不在太空层”；星核仪式已是 `Preferred`；`CraftRites.cs` 本次没动；`CrystalClusterTile_Aether.png` 已在暂存。
- 两个组都从这个提交开分支。

## 10. shortcut

| 位置 | 限制 | 何时升级 |
|---|---|---|
| `RiteRecipe.Preferred` | 只设了星核仪式一条；两条都 `Preferred` 又同时满足时仍按登记顺序 | 以后别的“窄条件对宽条件”格再用 |
| 釜方块动画 | 4 帧，12 刻一帧，不随魔素量变化 | 美术出魔素量对应的帧时再做 |
| 缺图清单 A 类 | 美术图有，代码没用 | 各组按第 5.2 节接 |
| 天穹仪式两套祭品都带 | 按登记顺序取唤陨 | 若要玩家选，要给 `RiteRecipe` 加选择界面，留 M5 |
