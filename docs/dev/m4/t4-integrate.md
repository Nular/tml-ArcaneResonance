# M4 T4 集成报告（秘仪第一批：T4-a 古砖密令 / 静风咒，T4-b 暮帘 / 真名点唱）

> 在 main 上做，基线 `6faa646`，提交前缀 `M4-T4：`。没推送，没进游戏。“行为”结论来自读代码、编译、游戏外跑的选配方矩阵，不是实机。各组细节见 `t4-a.md`、`t4-b.md`。

## 1. 合并与编译

| 顺序 | 分支 | 合并提交 | 编译 |
|---|---|---|---|
| 1 | `m4/t4-a`（`ead9fa7`）古砖密令、静风咒 | `4459ad5` | 0 错误 0 警告 |
| 2 | `m4/t4-b`（`08a10c0`）暮帘、真名点唱 | `c9de4c8`（`tools/rite_matrix/Program.cs` 有文本冲突，手工合并，见第 3 节） | 0 错误 0 警告 |
| 3 | 集成修改：主 hjson、文档更正（`837ad1f`）；接图（`b9818ad`） | 接图后最终编译 | 0 错误 0 警告 |

- **编译方式**：`tools\build_locked.ps1`、`check_mods_folder.ps1` 被本机执行策略拦住，没有绕过。改用同一条命令 `dotnet build --no-incremental`（开编前查过没有别的 dotnet 进程），每次编完 `dotnet build-server shutdown`，一次只跑一个大进程。
- **Mods 目录手查**：本 mod 只有 `ArcaneResonance.tmod` 一个文件（时间戳 2026-12-05 03:12:58，与 `bin\Debug\net8.0\ArcaneResonance.dll` 03:12:57 同刻；dll 里查到 `GlyphFxArt`、`CrystalArtSystem`、`StarCoreTexture`，确认含最终代码）。`enabled.json` 没有分支名条目。两组各自的编译都把分支版 tmod 覆盖过公共 Mods，现在已在 main 重新打包，**可以进游戏**。
- worktree `m4-t4a`、`m4-t4b` 已移除，分支 `m4/t4-a`、`m4/t4-b` 保留。

## 2. 号段与登记表

| 项 | 结论 |
|---|---|
| `RiteKind` | 104 古砖密令、105 静风咒、106 暮帘、107 真名点唱；枚举 71 个成员，数值没有重复；四个 `Kind = RiteKind.X` 各只在一个配方里出现（`GolemEdictRite`、`StillWindRite`、`EmpressRite`、`CultistRite`）。矩阵里的“登记表无同 Kind”检查通过 |
| 网络号 | 没有新号。T4-b 只用 `ArcanaNet.RegisterRequest(TrueNameSong, 1)`（亮数）与 `RegisterEvent(TrueNameSong, 2)`（调试器）；全仓 `Register(Request|Event)` 共 7 处，(Kind, 子类型) 没有重复 |
| 研究 id | `C.M4r.Golem`、`C.M4r.StillWind`、`C.M4r.TwilightVeil`、`C.M4r.TrueNameSong`（与 `Pillar`、`SkySeal`、`DiagramSummon` 无冲突） |
| 图录新页 | `arcana.golem`、`arcana.duke`、`arcana.empress`、`arcana.cultist`；合并后 **184 页、12 类、1282 个 zh 键＝1282 个 en 键，`tools/codex_check.py` 0 ERROR 0 WARN**（T3 后 180 页） |

## 3. 矩阵重编号

两组的新格都从 103 起，撞号。统一后：

| 组 | 格号 | 个数 | 做法 |
|---|---|---|---|
| T4-a | 103–119 | 17 | 不动（先合并） |
| T4-b | **120–132**（报告 `t4-b.md`、`t4b-matrix.md` 里原编 103–115） | 13 | 全部 +17；小节标题写明新旧对应 |

冲突两处，都在 `tools/rite_matrix/Program.cs`：
1. 域表里的桩：静风咒取 T4-a 的真参数（`Pref(...)`、`windless`、`ocean`、`TruffleWorm / WaterBucket / SoulOfFlight`），暮帘取 T4-b 的真参数（`!day && midnight`、`hallow`、`EmpressButterfly / SoulOfLight / Moonglow`），丢掉 T4-a 版本里的暮帘桩和 T4-b 版本里的静风咒桩（T0 桩）。
2. 新增格段：T4-a 在前、T4-b 在后，保留 T4-b 的 `midnight = false;` 收尾。

结果（`tools/rite_matrix`，输出 `docs/dev/m4/t4-matrix.md`）：**`✗` 0 个，`⚠` 0 个，`[ ]` 0 个**；103–132 共 30 格全部在表里且全是 ✓，没有重号；“游戏外检查”全部通过。T3 留下的 3 个 ⚠（静风咒 vs 海雾帷两格、星尘柱 vs 真名点唱一格）都变成“确定”：静风咒和真名点唱都设了 `Preferred = true`，不看登记顺序。

`t4-a-matrix.md`、`t4b-matrix.md` 是各组的旧输出，格号是旧的，保留作历史；以 `t4-matrix.md` 为准。

## 4. “需集成”逐条落实

| # | 来源 | 事 | 结果 |
|---|---|---|---|
| 1 | t4-a 8 / t4-b 7 | 主 hjson 中英：`Ritual.Recipes.{GolemWrit,StillWind,TwilightVeil,TrueNameSong}.{Name,Success}`；`Research.Names.C_M4r_{Golem,StillWind,TwilightVeil,TrueNameSong}` | 已加（`Localization/zh-Hans/…` 与 `en-US/…` 各 +8 键，位置在天穹封印之后）；中文用两组报告里给的文字，英文取代码里的默认值，两边键集合相同 |
| 2 | t4-a 8 | 研究提示：静风咒挂在“灵脉”笔记，笔记正文加一句暗示 | `Notes.Ley.Body` 中文加“风若停了，龙卷在海上也站不稳。”，英文加 “When the wind dies, even a sea-borne twister cannot stand.”。古砖密令走扫描，没有笔记，暗示在图录 Hint 和学者传闻里 |
| 3 | 两组 | 学者传闻 | 已登记，不用改：古砖密令 `Rumor.Bricks` + `RegisterBoss(Golem)`；静风咒 `Rumor.Calm` + `RegisterBoss(DukeFishron)`；暮帘 `Rumor.Night`（权重 2）；真名点唱 `Rumor.Names`（另有 `GetChat` 钩点亮真名书 1 枚） |
| 4 | 两组 | 图录别名与 P 键跳转 | 已在各组 `CodexData.M4Arcana.*.cs` 里：别名（古砖密令、石巨人；静风咒、猪龙鱼公爵；暮帘；真名点唱，各含“…秘印”）；`.Item<秘印>()` 与 `.Npc(...)`（石巨人 5 个部件、公爵与鲨鱼龙、女皇与草蛉、教徒与分身信徒弓手），所以悬停物品或怪按 P 能跳；三态可见性靠 `.See` 引出（旧页 `arcana.overview`、`plantera`、`weather_wind`、`pirate`、`domain`、`research.n_lightlaw`、`research.truename`、`npc.scholar` 都已指向新页）。`CodexData.cs` 里四个 `M4Arcana*()` 都已调用 |
| 5 | 两组 | 调试器入口 | 已全部用 `ArcaneDebugger.RegisterAction` 登记（名字以“古砖：”“静风：”“暮帘：”“点唱：”开头，古砖 2、静风 3、暮帘 4、点唱 3，共 12 个），“报告会选哪条配方”是 T0 通用动作 |
| 6 | t4-a 8 | `plan.md` 3.2 / 3.3、`m4-systems.md` 10.5 的“384 箭、385 龙卷”写反了 | 已更正为 385 龙卷箭（公爵生出）、384 龙卷（箭死后生出）、386 大龙卷；古砖密令祭品“太阳石”改写为“太阳盘块 ×10”（太阳石是石巨人战利品）；`m4-systems` 补一句龙卷本体也减半 |
| 7 | t4-a 8 | 公爵祭品里的水桶，若 T2-C 做了海水药剂就换 | 仓库里没有海水药剂（全 `Content` 搜 `SeaWater` 无命中），**保持水桶 ×2** |
| 8 | t4-b 7（请确认） | 把唤引阵图 `DiagramSummon` 也挂到“真名”笔记解锁上，否则第一次打教徒前做不出真名点唱 | **照做，保留**（不改）。理由：m4-systems 10.4 要求战前能做；改回“三星同照”只会让它变成重打才能用。若以后觉得太早，改 `TrueNameSongRite.PostSetupContent` 那一行和图录 Hint |
| 9 | t4-b 7 | `K7`（`ProjectileTweak` 的 `when`） | 不需要，不加 |
| 10 | 两组 | 重新打包 | 已在 main 打包（第 1 节） |
| 11 | t4-a / t4-b | 执行策略拦脚本 | 同第 1 节，没绕过 |

两个 `Localization/*/Mods.ArcaneResonance.hjson` 的键集合不同：en 比 zh 多 57 个自动键，这是 `f2773f6` 之前就有的（tML 加载时写进 en 的），与本批无关。其余 64 对 `zh-Hans_*` / `en-US_*` 用 `hjson` 解析后逐份比对，键集合全部一致；52 个 M4 文件没有空值。tML 若在游戏里加载后改写了 hjson，要单独提交（照 `8bf48a8`）。

## 5. 接图（t3-integrate-2.md 第 6 节 A 类）

图从 `docs/art/m4/` 复制进 `Content/`（原图不动）。

| 图 | 做了什么 | 位置 |
|---|---|---|
| 星核晶 `StarCoreCrystal.png` + `_Zones.png` | `CrystalArt.StarCoreTexture(data)`：读灰阶图和区对照图（红＝A 面、绿＝B 面、蓝＝C 面，白描边和区外的星芒保持灰），三个面各乘对应魔素色，按 (A,B,C) 缓存成运行时贴图；`TryItemArt` 对星核晶先走这条。`CrystalArtSystem.Unload` 释放缓存 | `Content/Alchemy/ArcaneCrystal.cs`、两张 png |
| 以太晶有色帧 `CrystalClusterTile_Aether.png` | `TryColoredFrame` 加以太分支（帧 2）；新增 `AetherSheet`、`ColoredSheet(frame)`、`ColoredSource(frame)`，物品图（`TryItemArt`）和方块（`Crystals.cs` `PreDraw`）都改用它们，不再按魔素色乘色 | `ArcaneCrystal.cs`、`Crystals.cs` |
| 洞见眼 `InsightEye.png` | `InsightHud.DrawEye` 改画 36x22 贴图：闻/见/溢三帧对应 tier 1/2/3，tier 0（静）画第 1 帧压暗灰；删掉原来的矩形网格和 `Iris` 色表；图标大小 15x7 格 × 2 px → 36x22 | `InsightHud.cs` |
| 幻觉人影 `HallucinationFigureA/B.png` | `DrawFigure` 改画贴图（脚在底边中点，随机 A/B，按所在侧翻转，透明度仍是 ≤ 40% 白）；`Ghost` 加 `Variant` | `InsightHallucinations.cs` |
| 流符 `FlowRunes.png` | `DrawRunes` 改用 4 帧符文图（原来是特效系统生成的 8 帧符文） | 同上 |
| 终极 `UltSunProj`、`UltStarProj`、`UltNebulaProj`、`UltMeteorProj` | 焚日：小日贴图代替符文；碎星：星屑贴图代替火花并随 `Age` 转；星云坠：云团贴图随吸拢长大、炸开时放大淡出；星陨：陨星贴图，头在左下，所以转角＝飞行角 − 135° | `UltimateProjs.cs` |
| 禁忌 `VoidDotProj`、`EclipsePillar` | 虚步：虚点贴图代替符文；星蚀：24x96 柱图从脚往上平铺到高度 h，横向拉到光束宽度，画在日蚀盘之下 | `GlyphVoidProj.cs`、`GlyphEclipseProj.cs` |
| 贴图读取 | 终极与禁忌六张统一由 `GlyphFxArt`（新文件）懒加载，图放 `Content/Glyphs/Fx/` | `Content/Glyphs/GlyphFxArt.cs` |

**没接上的：**

| 图 | 原因 |
|---|---|
| `Codex/PillarSpreadPage.png`（四柱合页底图） | 仓库里没有“四柱合页”这页界面，要写新的图录视图（图录目前只有合成树页 `CodexSynthesisTreeView` 用 560x400 底图）；不硬做，等 M5 或美术/界面会话定版式 |
| `Fx/FxReference.png` | 参考图，本来就不进游戏 |

## 6. 还剩的缺图（对照 `docs/art/m4/` 59 张，按文件名在 `Content/` 里找）

整图 59 张里，44 张文件名已在 `Content/`，另 `GlyphRunes_M4.png`（并进 `GlyphRunes.png`，832x16）、`Aspect_Aether.png`（并进 `Aspects.png` 第 18 帧）、`PillarDebuff.png`（在 `PillarResonanceDebuff.png`）已接，所以真正还没用的是：

| 类 | 图 | 归 |
|---|---|---|
| 秘印物品 | `GenericAnchorSigil`、`GenericBlockSigil`、`GenericMirrorSigil`、`GenericSummonSigil`、`WetWoodSigil` | T5-a（湿木咒）、T5-b、T5-c |
| 镇印图标 | `HearthWard`、`MagnetWard` | T5-a |
| 克制减益图标 | `HearthDebuff`、`MagnetDebuff`、`WetWoodDebuff` | T5-a |
| 界面 | `PillarSpreadPage`（第 5 节） | M5 / 界面 |
| 参考 | `FxReference`（不进游戏） | — |

plan 4.1 里“特效贴图 5 张”和“预览 GIF 6 个”仍按降级处理：暮帘幕布、古砖符文、静风圈这批都是代码画的，不缺图。T4 四个秘仪没有留下占位图。

## 7. 手测路径（调试器；★ 先看；需要 `DebugTools` 开）

两组报告的完整路径在 `t4-a.md`（第 2、3 节与调试器说明）和 `t4-b.md` 第 5 节，这里是集成后的最短版：

1. ★ **古砖：全套**（石巨人 / 公爵已败的世界）：神庙地利要阵心 2x2 里有背景墙 `LihzahrdBrickUnsafe`，用“古砖：脚下铺神庙墙”；白天布封锁阵（锁链桩每边 2、粉笔 8）。预览应写古砖密令；放秘印：砖环 15 秒，环内机关弹幕出现就消失，自己不被机关弹幕打。用“召唤：石巨人”：头的火球激光约少四成。
2. ★ **静风：全套**：先“静风：传送到海边”，再“静风：全套”（已含无风、水·风阵核）；海边布领域阵。“静风：刮风（看预览拒绝）”之后预览红字、不能开始。召公爵放秘印：龙卷箭与龙卷寿命减半。另试 T3 留下的那一格：晴天、风大、海边、背包空，应选静风咒（不是海雾帷）。
3. ★ **暮帘：全套**：世纪之花已败、神圣之地、夜里中段（调试器可切午夜／正午）；放秘印后她身上的彩虹弹慢 20%；切到正午应出“日光太盛，暮帘无用”，克制停。
4. ★ **点唱：全套**：地牢砖 ≥ 60 块的地方布唤引阵；新角色（真名书没亮）预览红字“现在亮了 N 枚，要 4 枚”，不能开始；扫信徒（2）、弓手（1）、学者那句（1）后能开。教徒分身阶段收招两次后描金边消失。
5. **选配方矩阵**：调试器“报告会选哪条配方”四个阵心各对一次，对照 `t4-matrix.md` 的 103–132 格。
6. **接图**（本次新增，全部没进游戏看过）：
   - 星核晶：调试器发一颗星核晶，背包和地上看三个面各是三种魔素色，右上星芒是灰白；
   - 以太晶：放一颗以太晶到地上，看有色帧（左半金白、右半青白），物品图是同一张；
   - 洞见眼：调洞见到 tier 1、2、3，眼的颜色依次变；tier 0 灰暗；悬停仍显示数值；
   - 幻觉：洞见到“见”档以上，等人影（A/B 两种）和方块上的符文出现，亮度 ≤ 40%；
   - 终极与禁忌：焚日（小日）、碎星（16 枚星屑转着飞）、星云坠（云团吸拢再炸开）、星陨（陨星头朝下落）、虚步（虚点）、星蚀（柱）各放一次，看贴图方向、大小、有没有盖住原来的光。
7. 第 1–3 条是 T3 未验项里和本批相关的；其余仍见 `t3-integrate.md`、`t3-integrate-2.md` 第 8 节。

## 8. 没查 / 风险

- **全部没进游戏**：四个秘仪的仪式、克制、预览红字、联机路径（亮数请求、中途进服看克制）、特效观感、图录页显示、悬停 P 键。
- **接图的观感没看**：星核晶着色的明暗（灰阶乘色，最亮处是纯魔素色，暗面可能偏暗）、以太晶有色帧的缝、洞见眼大小（36x22，比原来 30x14 大一倍多，位置还在屏幕上方中央）、星蚀柱横向拉伸后的边、星云坠与焚日贴图的大小，都只在编译层面通过。
- 星核晶贴图是运行时 `GetData / SetData` 现建的，只在主线程绘制时建；`Unload` 里用 `QueueMainThreadAction` 释放。没验证热重载。
- 星核晶只改了物品图；星核晶在阵心悬浮显示（`RiteCoreFx`）、方块上的显示不在这次范围。
- 幻觉人影的朝向（`Side > 0` 翻转）按“图默认朝右”猜的，没有看图。
- `ClassAScale`、池心坠等 T3 遗留见 `t3-integrate-2.md`；本批没有改数值，没有新增伤害来源。
- `tools\build_locked.ps1`、`check_mods_folder.ps1` 没用（执行策略）；Mods 目录手查。

## 9. 提交

| 提交 | 内容 |
|---|---|
| `4459ad5` | 合并 `m4/t4-a` |
| `c9de4c8` | 合并 `m4/t4-b`（矩阵冲突手工解决，T4-b 格号改 120–132） |
| `837ad1f` | 主 hjson 补键、灵脉笔记暗示、plan / m4-systems 龙卷号与祭品更正 |
| `b9818ad` | 接入 A 类暂存图 |
| 本报告所在提交 | 报告、`t4-matrix.md` |

shortcut：见 `t4-a.md` 第 10 节、`t4-b.md` 第 8 节，本批没有新增限制，接图部分只有一条：星核晶贴图按“灰阶 × 魔素色”相乘，不做色相修正，手测觉得暗面太暗时改成在区内用 Lerp。
