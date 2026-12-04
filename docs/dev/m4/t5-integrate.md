# M4 T5 集成报告（T5-a 三个事件秘仪，T5-bc 四柱三行与四个通用秘仪）

> 在 main 上做，基线 `9fad5bb`，提交前缀 `M4-T5：`。没推送，没进游戏。“行为”结论来自读代码、编译、游戏外跑的选配方矩阵，不是实机。各组细节见 `t5a.md`、`t5-bc.md`（注意 T5-a 的报告文件名是 `t5a.md`）。

## 1. 合并与编译

| 顺序 | 分支 | 合并提交 | 编译 |
|---|---|---|---|
| 1 | `m4/t5-a`（`1a7e636`）湿木咒、炉心、磁乱结界 | `3d8945b`（无冲突） | 0 error CS，0 warning CS |
| 2 | `m4/t5-bc`（`8a2b93d`）四柱三行、通用封锁／镜像／锚定／唤引 | `7fdd18a`（`tools/rite_matrix/Program.cs` 两处文本冲突，手工合并，见第 3 节） | 0 error CS，0 warning CS |
| 3 | 主 hjson 键、plan 祭品更正（`6414534`） | 最终编译 | 0 error CS，0 warning CS |

- **编译方式**：`tools\build_locked.ps1`、`check_mods_folder.ps1` 被本机执行策略拦住，没有绕过。每次开编前用 `Get-CimInstance Win32_Process` 查过没有别的 `dotnet` 进程；直接 `dotnet build --no-incremental`；编完 `dotnet build-server shutdown`。一次只跑一个大进程。
- **最终包**：`Mods\ArcaneResonance.tmod` 时间戳 2026-12-05 04:09:03，`bin\Debug\net8.0\ArcaneResonance.dll` 04:09:02。dll 里查到 `WetRainProj`、`FrostHearthPlayer`、`MagnetNpc`、`BindDebuff`、`AnchorPlayer`、`MirrorCurtainProj`、`SummonProj`、`BasicsNote`，含两组最终代码。**这个包可以进游戏。**

## 2. worktree 与 Mods 目录

两组的 worktree（`..\ArcaneResonance-m4-t5a`、`..\ArcaneResonance-m4-t5bc`）末级目录名不是 `ArcaneResonance`，违反 `docs/dev/worktree-rules.md`：在里面编译会让 tML 按目录名打出 `ArcaneResonance-m4-t5a.tmod`、`ArcaneResonance-m4-t5bc.tmod`，并往 `enabled.json` 加同名条目。两组每次编完都手工清掉了。

| 项 | 结果 |
|---|---|
| worktree | 两个都已 `git worktree remove`，目录已不存在；`git worktree list` 只剩 main；分支 `m4/t5-a`、`m4/t5-bc` 保留 |
| `Mods\` | 本 mod 只有 `ArcaneResonance.tmod` 一个文件，没有 `ArcaneResonance-m4-t5a/bc.tmod` |
| `enabled.json` | 用 `ConvertFrom-Json` 解析正常，30 个条目，没有重复，没有 `ArcaneResonance-m4-t5a`、`ArcaneResonance-m4-t5bc`，末项仍是 `PokemonHenshin`、`ArcaneResonance`。文件长度 603 字节（T4 时是 604，差一个结尾换行，是两组手工还原时留下的，不影响读取） |

## 3. 矩阵与号段

| 项 | 结论 |
|---|---|
| 格号 | T4：103–132；T5-a：133–152（20 格）；T5-bc：160–199（40 格）。三段不重号，合并后无需重编号 |
| 冲突两处 | `tools/rite_matrix/Program.cs`：① 新增格段（T5-a 在前、T5-bc 在后，两段都保留）；② 游戏外检查块（两边各开了一个 `{ … }` 块、共用结尾的 `}`，保留两块，补一个 `}` 隔开）。三个通用桩的祭品以 T5-bc 为准 |
| 矩阵结果 | 重跑 `tools/rite_matrix`，输出 `docs/dev/m4/t5-matrix.md`：**✗ 0 个，⚠ 0 个，`[ ]` 0 个**；103–152、160–199 共 90 格全在表里，全是 ✓，没有重号；“游戏外检查全部通过” |
| `RiteKind` 109–119 | 枚举 71 个成员，数值无重复。109 湿木咒、110 炉心、111 磁乱结界各一个配方；112–115 四柱四行由 `PillarResonanceRite.Rows` 循环登记；116–119 通用四式各一个配方（`GenericRite.Recipe`）。没有两个配方同 Kind（`RiteRecipes.Register` 重复 Kind 会抛，加上矩阵的“登记表无同 Kind”检查通过）。110、111 在各自文件里出现两次，一次是配方，一次是 `WardData`（镇印种类），不是重复 |
| 网络号 | 两组都没有新网络号 |
| 研究 id | `C.M4r.WetWood`、`FrostHearth`、`MagnetChaos`、`Basics`（笔记）、`BasicBind`、`BasicMirror`、`BasicAnchor`、`BasicSummon`，与已有的 `Pillar`、`SkySeal`、`DiagramSummon` 等无冲突 |
| 图录 | `tools/codex_check.py`：**188 页、12 类、1310 个 zh 键＝1310 个 en 键，0 ERROR 0 WARN**（T4 后 184 页，T5-a 加 3 页，T5-bc 加 `arcana.basics` 1 页） |

## 4. “需集成”逐条落实

| # | 来源 | 事 | 结果 |
|---|---|---|---|
| 1 | t5a 9、t5-bc 10A | 主 hjson 中英键 | 两个 `Localization/*/Mods.ArcaneResonance.hjson` 各加 64 行：`Research.Names` 8 条（`C_M4r_WetWood`、`FrostHearth`、`MagnetChaos`、`Basics`、`BasicBind`、`BasicMirror`、`BasicAnchor`、`BasicSummon`）；`Research.Notes.Basics`（Name、Body、Gate）；`Ritual.Recipes` 10 条（`WetWood`、`FrostHearth`、`MagnetChaos`、`PillarSolar`、`PillarVortex`、`PillarNebula`、`BindBasic`、`MirrorBasic`、`AnchorBasic`、`SummonBasic`，各 Name、Success）。中文取两份报告里写好的文字，英文取代码里的默认值。用 `hjson` 解析比对：新增后中英键集合仍只差 T4 时就有的那 57 个 en 自动键（zh 0 个独有），本批新键两边都有 |
| 2 | t5a 9 | 笔记里的暗示 | 三个事件秘仪走扫描门槛，不挂笔记，暗示在图录 Hint、学者传闻和扫描解锁台词里，**不再往笔记正文加句子** |
| 3 | t5a 9 | 调试器入口 | 已在各组目录里 `RegisterAction` 登记（湿木咒 2、炉心 3、磁乱 3，通用四式各“全套”，四柱“全套”改成发四柱的物品），不用改 |
| 4 | t5a 9、8 | 祭品替身：炉心“热汤”→鱼菇汤，磁乱“乱·律药剂”→律药剂 | 保留；`plan.md` 3.2 两行的祭品更正为实际值 |
| 5 | t5a 9 | 原版中文名（T6 名单） | 哀木、冰雪女王、火星军官、火星探测器、鱼菇汤、陨石锭等沿用；“力场球（护盾）”和“淘气礼物”没核，留给 T6 |
| 6 | t5a 9 | 图录引出页 | 不用改，三页在各自的 `CodexData.M4Arcana.*.cs` 里用 `CodexRegistry.Get(…)?.See(…)` 加好 |
| 7 | t5-bc 10B | 矩阵冲突 | 第 3 节 |
| 8 | t5-bc 10C、t5a 9 | 打包、`Mods\` 里不留分支 tmod | 第 1、2 节 |
| 9 | t5-bc 10D | 没有要集成的共用文件 | 确认：`SigilSystem.cs`、`RiteRecipes.cs`、`CodexData.cs` 本批都没改 |
| 10 | t5-bc 9 | 两个减益图标是占位 | `Content/Ritual/Arcana/BasicBind/BindDebuff.png`、`BasicAnchor/AnchorDebuff.png`（都是通用领域图标副本，359 字节）。留给美术会话换，换同名文件即可 |

## 5. 缺图（对照 `docs/art/m4/` 59 张，按文件名在 `Content/` 里找）

| 图 | 状态 |
|---|---|
| T5-a 六张（`WetWoodSigil`、`WetWoodDebuff`、`HearthWard`、`HearthDebuff`、`MagnetWard`、`MagnetDebuff`） | 已在 `Pumpkin/`、`Frost/`、`Martian/` |
| 通用四张秘印（`GenericBlockSigil`、`GenericMirrorSigil`、`GenericAnchorSigil`、`GenericSummonSigil`） | 已在 `BasicBind/`、`BasicMirror/`、`BasicAnchor/`、`BasicSummon/` |
| `GlyphRunes_M4`、`Aspect_Aether`、`PillarDebuff` | 已并入 `GlyphRunes.png`、`Aspects.png`、`PillarResonanceDebuff.png`（文件名不同，不是缺） |
| `Fx/FxReference.png` | 参考图，不进游戏 |
| **`Codex/PillarSpreadPage.png`（四柱合页底图）** | **唯一还没接的**：仓库里没有“四柱合页”这页界面（T4 报告第 5 节同一结论），等 M5 或界面会话定版式 |
| `BindDebuff.png`、`AnchorDebuff.png` | 有占位图，需要美术会话画真图标（美术清单里原本没有这两张） |

T4、T5 的暂存图已全部用上（除上表两项）。

## 6. 手测路径（调试器；★ 先看；需要 `DebugTools` 开）

完整版见 `t5a.md` 第 2 节与调试器入口、`t5-bc.md` 第 8 节。集成后的最短版：

1. ★ **选配方**：每个新秘仪阵心各用“报告：站在阵心，说出会选哪条配方”对一次（湿木咒、炉心、磁乱结界、四柱四行、通用四式），对照 `t5-matrix.md`。
2. ★ **四柱**：“M4 进度：拜月教徒”开，“四柱共振：全套”，铃座每边 2、粉笔 6，换阵核做日耀（火·律）、星旋（风·律）、星云（乱·虚）、星尘（律·虚）；“事件：月亮事件”开四根柱，“柱：报告四根柱的护盾值”（100），指向柱放秘印，每根降到 75；联机时第二个客户端看到同值。
3. ★ **湿木咒**：夜雨、地表，南瓜月（`Main.startPumpkinMoon`）里放秘印，雨心 60 格内的哀木火焰丢弃约三成、伤害 ×0.7；先扫描哀木才有研究。
4. ★ **炉心**：霜月、`startSnowMoon`，阵心 100 格内有敌对怪时镇印点燃，保暖回血头 180 秒；女王走进 60 格时冰弹慢 25%，范围内玩家不被冻住。
5. ★ **磁乱结界**：高处布阵；火星暴乱里军官的护盾打掉后，再生的一半造不出（军官多露 3 秒）；飞碟核心速度 ×0.8。
6. **通用四式**：“封锁／镜像／锚定／唤引：全套”各放一次：封锁定身 1.5 秒（Boss 只慢 10%）、镜幕吸收非 Boss 敌弹、锚圈 20 秒范围内怪慢 20% 且自己免击退、铃 2 秒拉拢后爆一次；笔记「五形之余」在教徒之后可在研究台看到。
7. **图录**：搜“湿木咒”“炉心”“磁乱结界”“五形之余”，页能开；悬停哀木、冰雪女王、火星军官按 P 跳页；`arcana.pillar` 现在写四柱通用。
8. **240 Hz**：新法阵类弹幕的转速和 60 Hz 一样（计时在 `AI`）。
9. T4 和 T3 留下的未验项见 `t4-integrate.md`、`t3-integrate*.md`。

## 7. 没查 / 风险

- **全部没进游戏**：九个秘仪（含四柱四行）的仪式、克制、预览红字、特效观感、保暖回血、小怪减速、联机路径（镇印中途进服、护盾值同步）、图录页显示、悬停 P 键。
- 通用四式的 `noKnockback`、`BindDebuff` 拉回位移对飞行怪和 Boss 的效果、`Collision.TileCollision` 是否会让怪卡进方块，都是读代码推的，没实机（见 `t5-bc.md` 第 9 节）。
- 选配方的已知情形：三套以上柱祭品且阵核没人接时，按登记顺序选日耀（矩阵格 199）；镜光帷幕与通用镜像两套祭品都带、阵核没人要时选通用镜像（格 184），提示玩家用 火·律 阵核。
- T5-a 的镇印醒着时间是固定值（炉心 30 分钟、磁乱 25 分钟），事件提前结束时镇印会多留一会儿，见 `t5a.md` 第 7 节 shortcut 1。
- 两个减益图标是占位。
- `tools\build_locked.ps1`、`check_mods_folder.ps1` 没用（执行策略）；`Mods\` 手查。
- 本次我没有改任何 C# 代码；集成只改了 `tools/rite_matrix/Program.cs`（冲突合并）、两个主 hjson、`plan.md`。

## 8. 提交

| 提交 | 内容 |
|---|---|
| `3d8945b` | 合并 `m4/t5-a` |
| `7fdd18a` | 合并 `m4/t5-bc`（矩阵冲突手工合并） |
| `6414534` | 主 hjson 补键（中英各 64 行）、`plan.md` 祭品更正 |
| 本报告所在提交 | 报告、`t5-matrix.md` |

`t5a-matrix.md`、`t5bc-matrix.md` 是各组的旧输出，保留作历史；以 `t5-matrix.md` 为准。

shortcut：本次集成没有新增限制；两组各自的限制见 `t5a.md` 第 7 节、`t5-bc.md` 第 11 节。
