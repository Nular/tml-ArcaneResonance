# M3 T7：T6 评审修复报告

基线 `829aded`，修复提交 `b50fbda`，本报告与合并手测清单随后一个提交。工作在 `main` 上，没有进游戏。

## 1. 必改（4 条）

| # | 结果 | 说明 |
|---|---|---|
| M1 旧魔力池档 | **不改代码** | 按用户决定，开发期不写一次性迁移，重建角色即可。已核对 `ArcaneSave.Read`：存档版本低于当前且没有传 `migrate` 时，只写一条警告并返回 false，不调用 `read`。所以旧档读取不报错、不坏档，只是魔力池存量读成 0（`ManaPoolTE.SaveVersion=2`）。 |
| M2 锈蚀雨甲叠加 | 已修 | `RustMetalGlobalNPC.ModifyIncomingHit`（`RustRainFieldProj.cs`）：目标身上有 `RustRainDebuff`（克制）时，不再叠加领域的 −15，合计最多 15。图录锈蚀雨秘印效果行（中英）改为"合计最多去掉 15 点"。评审另提的"Boss 体节不吃领域"改动更大，没选。 |
| M3 棱镜折射 | 已修，选方案① | `InlayPlayer.PrismRatio` 0.70 → 0.18（0.18/6 = 3% 输出，B 类大小）。理由：只改一个常量，不动伤害区分类，不影响其它镶嵌；方案②（改记 A 类、进伤害区）要动乘区表和上限，还要重做数值。同步改了中英 `M3F.hjson` 描述、`Codex.M3F.hjson` 第 41 行、`InlayPlayer.cs` 和 `InlayEffectProjs.cs` 的注释。 |
| M4 原版叫法 | 已修 | `Codex.M3E.hjson`「光之魂」→「光明之魂」（2 处）。全文搜索同类错：`Codex.M3C.hjson`「世纪花」→「世纪之花」（2 处）；`Codex.hjson`「血肉墙」→「血肉之墙」（7 处），`CodexIndex` 别名 `arcana.wall` 同步。`DiscordTideDebug.cs` / `TuningDebug.cs` 里仅调试用的「世纪花」没动。 |

## 2. 建议（14 条）：已做

| # | 做了什么 |
|---|---|
| S2 | 只改报告说法：`ProbeDrop` 保持 0.5。T5-A 报告里"比设计强"应读作"最多少放克制期间被挡的那几只，上限是体节数"。 |
| S5 | `DiscordRift.cs` 的 `NPC.ai[0]--` 处加注释：调律长鸣的 `TuneToll` 依赖这个写法。 |
| S6 | 海雾帷、M3E、M3F 图录文案里去掉"玩家"。 |
| S7 | 「失谐游魂」→「不谐游魂」（M3C hjson 和 `DiscordTideMonsters.cs` 注释）。 |
| S9 | 随 M4 改了「世纪花」→「世纪之花」。 |
| S11 | 主 zh hjson 补 `Items.ArcaneDebugger.Modes.PageTest`、`PageTestDone` 两条键。 |
| S12 | `tools/art/m3r3_tuning.py` 行尾统一为 LF（与该目录其它脚本一致）。 |
| S14 | 删掉 `DiscordLand.QueueRestore` 里外圈重复的 `AddDissonance` 循环：唯一调用者 `PurifyRite.Complete` 已清整个 `PurifyRadius`，外圈（40～80 格）原来被扣两次 500，图录和设计写的是一次 500。 |

## 3. 建议：留到 M5 或不改

| # | 处理与理由 |
|---|---|
| S1 `InlayWorld` ServerTake 顺序 | M5。只有篡改客户端才会碰到，不是手测项；要调整 `Apply` 的先后，风险比收益大。 |
| S3 射线/环绕/使灵按 `FxQuality` 减层 | M5。要改三个弹幕的 `PreDraw`，应在手测 B1-18 看过实机观感后一起定。 |
| S4 双镜 `SharedCap` 共享预算 | M5。要把预算移进导演弹幕，先看手测 B1-8 的实际表现（评审的 12% 只是读代码推断，未实测）。 |
| S8 感叹号 | 不改。M2 克制台词已用"！"，按评审的备注保持一致。 |
| S10「符文片」命名 | 不改。要动物品名与研究名，是体系设计的定名决定；评审建议 M4 开工前定。 |
| S13 `ArcanaBossCap` 不计 K1 部件 | 接受，M5 统一把 K1 部件算进母体预算时一起处理。 |

## 4. 校验

- `tools\build_locked.ps1` 全量编译：0 个 CS 错误、0 个 CS 警告（提交 `b50fbda` 之后的文档提交前再跑一次，结果见 §5）。
- 打包：每次编译随带打出 `ArcaneResonance.tmod`；`tools\check_mods_folder.ps1` 结果见 §5。
- 中英 hjson 键对比：除主 `Mods.ArcaneResonance.hjson` 英文多出的约 57 条 tML 自动键（T3 之前就有，不是回退）外，其余 38 组一致。
- 选配方矩阵：45 例 0 ✗；30 行网格 0 不符。
- 编码：新文件 UTF-8 无 BOM、CRLF、0 裸 LF；既有文件 BOM 状态按 HEAD。

## 5. 最终编译、打包与推送

- 写完两份文档后再次 `tools\build_locked.ps1`：0 个警告、0 个错误，退出码 0；`ArcaneResonance.tmod` 时间 22:42:10（编译完成前 5 秒内刚打出）。
- `tools\check_mods_folder.ps1`：OK，Mods 目录没有疑似误打包的 tmod。
- 推送（`git push origin main:dev`，只允许快进）的结果写在工作汇报里，因为它发生在本报告提交之后。

## 6. 合并手测清单

`docs/dev/m3/m3-handtest.md`：调试器捷径开头，★ 在前，联机复测标【联机】，83 条。
