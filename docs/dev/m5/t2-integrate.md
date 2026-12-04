# M5 T2 集成报告（合并 m5/a–d，落实需集成项，统一手测清单）

> 在 main 上做，基线 `6b18577`，提交前缀 `M5-T2：`。没推送，没进游戏。“行为”结论来自读代码、编译、游戏外跑的矩阵和重算器，不是实机。

## 1. 合并与编译

| 顺序 | 分支 | 合并提交 | 编译 |
|---|---|---|---|
| 1 | `m5/a`（`a76cc1d`）美术：7 张重画、5 张暂存 | `140284a` | 0 error CS，0 warning CS |
| 2 | `m5/b`（`3eb3c63`）图录与界面：合页、三态、字形装配版面 | `9324396` | 0 error CS，0 warning CS |
| 3 | `m5/c`（`6579c6e`）秘仪：S4 余烬、S7 冻结、S13、镇印撤销、配方自检 | `8c05f45` | 0 error CS，0 warning CS |
| 4 | `m5/d`（`e5a8e6f`）重算器、秘仪数值表、估算表、字形回拨守卫 | `6315045`（合并后按第 2 节撤守卫，随下一条一起编译） | — |
| 5 | 集成项（第 2–6 节） | `1a562f3` | 0 error CS，0 warning CS |

四个分支之间没有文本冲突。

- **编译方式**：`tools\build_locked.ps1`、`check_mods_folder.ps1` 被本机执行策略拦住，没有绕过。每次开编前用 `Get-CimInstance Win32_Process` 查没有别的 `dotnet` 进程；`dotnet build --no-incremental`；编完 `dotnet build-server shutdown`。
- **最终包**：`Mods\ArcaneResonance.tmod` 05:23:12，`bin\Debug\net8.0\ArcaneResonance.dll` 05:23:11，最后一次代码改动之后打的。**这个包可以进游戏。**
- **worktree**：`m5-a`、`m5-b`、`m5-c`、`m5-d` 四个都已 `git worktree remove`，空的上级目录也删了；`git worktree list` 只剩 main；分支 `m5/a`–`m5/d` 保留。
- **`Mods\`**：本 mod 只有 `ArcaneResonance.tmod` 一个文件；`enabled.json` 本 mod 只有 `ArcaneResonance`。

## 2. 裁定：D 的四处字形回拨守卫（撤销）

**问题**：D 给 `GlyphChill`、`GlyphHexes`、`GlyphHexesM3`、`GlyphReactions` 加了“只在非联机客户端回拨”的守卫，与 `c.md` 3.5 的反编译结论相反（客户端也跑 NPC 移动，服务器同步的是速度，只在服务器回拨会让怪在客户端按全速往前走再被拉回）。

**核查**：对 `git diff 6b18577 HEAD` 逐处看：`GlyphChill.PostAI`（`npc.position -= npc.velocity * slow`）、`GlyphHexes` 的 `GlyphRooted` 生根、`GlyphHexesM3` 的霜凝／晶刺定身／灵缚拉回与绳圈（对 `npc.Center`、`npc.velocity` 的写入）、`GlyphReactions` 的冻结反应 Boss 减速，**回拨的全是 NPC**，没有弹幕或别的东西。

**处理**：按你的裁定撤掉，和其他 10 处一致（每端各算）。做法：这四个文件整份恢复成 `6b18577` 的版本（`git checkout 6b18577 -- <四个文件>`，D 在它们里的改动只有守卫和一个 `using Terraria.ID;`），没有留半截。D 报告里 `d.md` 第 4 节、手测 D6、D7、shortcut 7 的相关说法因此作废；手测清单已按“撤守卫后”写（H12-15、H12-16）。这样和 M4 S5 那三处（Bind、Domain、Anchor，C 已删）在联机里的行为一致。

**风险**：没有实机；联机里被减速的怪是否仍抖要看 H12-15、H12-16。抖的话问题不在守卫（`c.md` 手测 10）。

## 3. “需集成”逐条落实

| # | 来源 | 项 | 结果 |
|---|---|---|---|
| 1 | a.md 4.1 | 天穹药剂 Buff 图标 | `docs/art/m5/new/CelestialDraughtBuff.png` 复制到 `Content/Potions2/`；`M4Potions.cs` 的 `CelestialBuff.Texture` 改指它，删了“借护心图标”的 shortcut 注释 |
| 2 | a.md 4.2 | 四张终极字形石板图 | `SunfallGlyphItem`、`StarshatterGlyphItem`、`NebulaFallGlyphItem`、`StarfallGlyphItem` 复制到 `Content/Glyphs/`；`UltimateItems.cs`：去掉 `Texture` 重写（走类名同名图），`PreDrawInInventory/InWorld` 改成**先画光晕再返回 `true`**（石板由引擎画），原来只画符文的 `DrawRune` 改名 `DrawGlow` 并只剩光晕 |
| 3 | a.md 4.3、b.md ① | `PillarSpreadPage.png` | B 已复制到 `Content/UI/`，A 没动，无事 |
| 4 | b.md 3 | **合页接线** | ① `CodexData.M4Arcana.PillarResonance.cs` 的 TODO 换成 `.PillarSpread()`；② `arcana.skyseal` 页也加 `.PillarSpread()`（合页里有天穹封印圈）；③ `EmberGrant.Apply` 里 `Given` 和 `Already` 两个分支各调 `PillarSpreadState.Mark(row)`（单人直接走同一个 `Apply`，联机是客户端收到服务器消息时走它）。C 的 `EmberGrant.Claimed(row)` 保留，不删；两处各管各的显示 |
| 5 | b.md 4.1 | **HUD 居中除以 `UIScale`** | `Content/Ritual/AuraHud.cs`：新局部 `uiWidth = Main.screenWidth / Main.UIScale`，两行文字的居中与右缘夹取都用它；`Content/Research/Insight/InsightHud.cs`：`Anchor` 用 `Main.screenWidth / Main.UIScale / 2f`。两处都画在 `InterfaceScaleType.UI` 层，改前在界面缩放 ≠ 1 时偏右。**未实测**，见手测 H11-2 |
| 6 | c.md 5.2 | `c-balance.md` 的 S13 行 | 第 6 节原来的“待集成者填”换成完整一行（K1 部件按母体 `lifeMax` × 0.06 记入母体 6% 预算；旧写法；离线能核；手测看什么） |
| 7 | c.md 5.6 | `docs/dev/m4/review-fix.md` 的 S5 | 行末补“**已被 M5-C 撤回**：这三处的守卫已删，恢复每端各算……见 `c.md` 3.5”；顺手在 S7 行补“M5-C 已补做冻结” |
| 8 | c.md 5.1 | 合页入口接线 | 同第 4 条 |
| 9 | c.md 5.3、b.md、d.md 8 | 打包 | 已打（第 1 节） |
| 10 | c.md 5.4、d.md 8、a/b | `handtest.md` | 已写（第 5 节） |
| 11 | d.md 8 | `tools/balance_check` 编译后跑 | 跑了，退出码 0：260 格，没有解释的 ✗ 0，已知差异 ≠ 1（H1 A 类份额 4.5% vs 4.0%，偏差 +12.5% < 15%，D 看过并保留）；`d-balance-table.md` 重写了一份（只有时间戳不同） |
| 12 | d.md 8 | 别组的联机守卫 | 见第 2 节 |
| 13 | d.md 6 | 碎星追踪的第三方观感、余烬服务器判定 | 余烬已由 C 的 S4 解决；碎星追踪列入手测 H12-13，留给 E 组改 `UltimateProjs.cs` 绘制时看一眼，不同时改 |
| 14 | b.md 2 | `settings.server`、`aspects.points`、`records.arcana` 的正文把后期页起手点成“待解锁” | **不改**（B 标为建议，这三页不是 B 的文件，怕误改文案）；手测 H11-5 看是否碍事 |
| 15 | b.md 4.2 | 字形装配在界面缩放 1.45 下放不下（旧版同） | **不改**，不是“修、换、接”范围；列入手测已知限制 |
| 16 | a.md 7 | 建议：`DomainDebuff` 重画、`GenericMirrorSigil` 第二轮 | **不做**，留给用户手测后定 |

主 hjson：四组都没有要加的键（B 的 `UI.Spread.*` 在 `Codex.hjson` 主文件里已自己加了中英），所以这次**没改主 hjson**。

## 4. 检查

| 项 | 结果 |
|---|---|
| `dotnet build --no-incremental` | 0 error CS，0 warning CS（五次） |
| `tools/rite_matrix` | 0 ✗、0 ⚠、0 `[ ]`；103 起 90 格全 ✓；“游戏外检查：全部通过”（C 加了 S4 七格、S7 两格的检查） |
| `python tools/codex_check.py` | 188 页，**1320 zh 键＝1320 en 键**（B 加了 10 个 `UI.Spread.*`），0 ERROR 0 WARN |
| 语言文件 | 75 对 `zh-Hans_*`／`en-US_*` 逐份 `hjson` 解析比对，键集合全部一致；主 hjson 中英只差 T4 之前就有的 57 个 en 自动键 |
| `tools/balance_check` | 第 3 节 #11：没有解释的 `[ ]`／✗ 为 0 |
| 编码 | 本次改动的 `.cs`、`.md`、`.hjson` 保持无 BOM、CRLF，裸 LF 为 0（用脚本核过一遍） |
| 配方自检动作 | 只能在游戏里跑，**没跑**（C 也没跑） |

## 5. 统一手测清单

`docs/dev/m5/handtest.md`：

- **结构**：第 0–12 段（准备、开局→史莱姆王前、克眼、邪恶 Boss 等、肉山后、机械 Boss 前、世纪之花后、石巨人/公爵/女皇、教徒后、南瓜/霜/火星、月亮事件到月总、跨系统、联机），**联机独立成第 12 段**，英文、240 Hz 在第 11 段内各标【英】【240】。每条有编号 `H<段>-<序>`、前置（调试器动作原名）、预期、最早可测进度、出处（旧编号）。
- **规模**：**164 条**，★ **108 条**。比 plan 估的“★ 50–60”多：M1、M2 的老清单本来就几乎全是 ★，原样继承；用户时间紧就按文末“只有 90 分钟时测哪 20 条”。
- **覆盖 M1–M5**：M1 §5、M2 §3、M3 手测、M4 review §3 与各组手测路径、M5 B/C/D/A 的“手测怎么看”全收进去，文末有“出处覆盖表”；E、F 的位置留在 H11-19、H11-20（T4 并入）。
- **动作名核对**：用脚本把清单里所有反引号包住的动作名和代码里 138 个 `RegisterAction` 字符串对了一遍，除了写成“`召唤：…`”这类省略写法的 5 处，**全部找得到**；内置老模式（`解锁全部 M1 研究` 等）不是 `RegisterAction`，按 `m3-handtest.md` A1 的名字写，进游戏后以实际名为准。
- **未核**：`图录：…` 两个动作名按 `CodexDebug.cs` 原文；模式号会随合并变，清单写的是名字。

## 6. 没查 / 风险

- **全部没进游戏**。本次新接的东西最需要先看：终极字形物品石板图（`PreDraw` 返回 `true` 后光晕和石板的叠法）、天穹药剂 Buff 图标、两个 HUD 在界面缩放 145% 下的位置、合页真实领取时圈是否亮。
- `PillarSpreadState` 只在单人直发和联机客户端收到服务器消息时 `Mark`；调试器"每按一次多点亮一根柱"用的是它的 `Forced`，两条路径互不影响。
- 撤守卫（第 2 节）是按反编译结论和你的裁定做的，没有实机对比“抖”与“回弹”哪个更难看。
- 余烬（S4）的联机路径、S7 冻结的净变化为 0、镇印撤销、配方自检的输出、K1 部件预算，仍只有 C 的读码依据。
- 清单 ★ 太多（108），已写 20 条最小集。
- `tools\build_locked.ps1`、`check_mods_folder.ps1` 没用（执行策略）；`Mods\` 手查。

## 7. 提交

| 提交 | 内容 |
|---|---|
| `140284a`、`9324396`、`8c05f45`、`6315045` | 合并 `m5/a`、`m5/b`、`m5/c`、`m5/d` |
| `1a562f3` | 集成项：合页接线、5 张暂存图接线、HUD 除以 `UIScale`、撤 D 的四处字形回拨守卫、S13 行、S5 注记 |
| 本报告所在提交 | `handtest.md`、`t2-integrate.md`、重算器表时间戳 |

shortcut：本次集成没有新增限制；手测清单 E、F 两段待 T4 并入。
