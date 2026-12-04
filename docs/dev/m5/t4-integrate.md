# M5 T4 集成报告（合并 m5/ef：E 特效性能、F `Mod.Call`）

> 在 main 上做，基线 `e58cfb9`，提交前缀 `M5-T4：`。没推送，没进游戏。“行为”结论来自读代码、编译、游戏外跑的矩阵，不是实机。各组细节见 `docs/dev/m5/e.md`、`f.md`、`modcall.md`。

## 1. 合并与编译

| 项 | 内容 |
|---|---|
| 分支 | `m5/ef`（head `d12bd82`）：E `9cf9e00`（特效性能与判读保护）＋ F `d12bd82`（`Mod.Call`），共 46 个文件 |
| 合并提交 | `292ce2c`（`--no-ff`，没有冲突） |
| 编译 | `dotnet build --no-incremental`：**0 error CS，0 warning CS**。编前用 `Get-CimInstance Win32_Process` 查过没有别的 `dotnet` 进程；编后 `dotnet build-server shutdown`。`tools\build_locked.ps1`、`check_mods_folder.ps1` 被本机执行策略拦住，没有绕过 |
| 最终包 | `Mods\ArcaneResonance.tmod` 06:04:20，`bin\Debug\net8.0\ArcaneResonance.dll` 06:04:19；合并之后没有再改代码。**这个包可以进游戏** |
| `Mods\` | 本 mod 只有 `ArcaneResonance.tmod` 一个文件；`enabled.json` 里本 mod 只有 `ArcaneResonance` |
| 临时工作目录 | `..\ArcaneResonance-wt\m5-ef\ArcaneResonance` 已 `git worktree remove`，空的上级目录也删了；`git worktree list` 只剩 main；分支 `m5/ef` 保留（`m5/a`–`m5/d` 也都在） |

## 2. 检查

| 项 | 结果 |
|---|---|
| `tools/rite_matrix` | **0 ✗、0 ⚠、0 `[ ]`**；103 起 90 格全 ✓；“游戏外检查：全部通过”（本批没有改配方） |
| `python tools/codex_check.py` | 188 页，**1320 zh 键＝1320 en 键**，0 ERROR 0 WARN（本批没有改图录） |
| **中英文本条数对齐** | 76 对 `zh-Hans_*`／`en-US_*`（比 T2 多一对 `M5F`：`Api.CounterLine`）用 `hjson` 解析逐份比对，**键集合全部一致**；主 hjson（`Localization/zh-Hans/…`、`en-US/…`）中英只差 T4 之前就有的 57 个 en 自动键，zh 没有独有键。空值只有两个，在 `Traits.hjson`（`Radiance.Core`、`Heft.Core`），中英同样为空，是 M3 时就有的，不是本批新增 |
| `tools/balance_check` | 退出码 0（没有解释的 ✗ 为 0）；重算器重写的表只有时间戳不同，我没提交 |
| 编码 | 本次改动的 `.md`、`.hjson`：UTF-8 无 BOM、CRLF、裸 LF 为 0。**`docs/design/chosen-design.md` 例外**：这个文件在仓库里整份是 LF（`git ls-files --eol` 显示 `i/lf w/lf`，806 行全是 LF，M4 T3 也是同样处理），我按原样保持 LF，没有改成 CRLF，也没有混入 CRLF |

## 3. E、F 的“需集成”

| # | 来源 | 项 | 结果 |
|---|---|---|---|
| 1 | f.md 7 | 把 F1、F2 并入 `handtest.md` “跨系统”段 | 做了，见第 4 节 |
| 2 | e.md 10 | 无 | 确认：调试器动作由 `PerfProbeSystem.OnModLoad`、`ApiSystem.OnModLoad` 自己登记（`性能：开始`、`性能：打印前 10`、`性能：停止并清零`、`Mod.Call 自测`，已对过代码里的 `RegisterAction` 字符串） |
| 3 | f.md 7 | 主 hjson、`.csproj`、`docs/design/**` 无改动 | 确认，F 的文本全在新文件 `M5F.hjson`；`docs/design/chosen-design.md` 是 plan 2.7 要求回写的，见第 5 节 |
| 4 | e.md 5.3 | 终极字形与蚀、虚空点叠加亮度超 1.0（六个弹幕，层和 1.3–2.4） | **没改**（E 组没改，理由：大招要炫）；登记为手测 H11-25（★），请用户自己看，嫌亮就把各层系数除以层和 |
| 5 | e.md 5.1 | 敌弹描边开关 `EnemyProjectileOutline` 只有配置项、没有读点 | **不做**；设计里它是“叠加光效不能画在敌弹之上，做不到才加”，只有 `TrueNameCarolProj`、`GearLockRuneProj` 两个小标记画在敌弹之上；手测若发现被遮再做 |
| 6 | f.md 1.3 | 建议：`Mod.Call` 窗口可放宽到别的 mod 的 `PostSetupContent` | **不做**（按 P4 已定收紧）；写进了 `chosen-design.md` 5.5 的说明里（“可以放宽，见 f.md 1.3”）等用户以后定 |
| 7 | e.md 8 | `PerfProbe` 在专服上读的是服务器的计数器 | 记入手测 H11-19（“单机或房主端用”） |

## 4. 手测清单并入（`docs/dev/m5/handtest.md`）

第 11 段 11d 节原来是占位，现改名“特效性能与 Mod.Call（M5-E、M5-F，T4 已并入）”，写入：

| 编号 | ★ | 内容 | 出处 |
|---|---|---|---|
| H11-19 | ★ | `性能：开始`／`性能：打印前 10`／`性能：停止并清零`；档位高→低→中各打印一次；P10 目标中档下单系统每刻 ≤ 0.3 ms，✗ 的记数字 | E1–E3 |
| H11-20 | ★ | `Mod.Call 自测`：47 项全过；与别的 mod 一起加载再测；看 `client.log` | F1–F3 |
| H11-21 | | Calamity 共存（原有，编号保留） | P5 |
| H11-22 | ★ | 低档与高档含射线、环绕的字形链：低、中档射线少一层、没有远端光晕，环绕只有 1 枚（中档 5 枚时 2 枚）带彗尾，判定不变 | E4 |
| H11-23 | ★ | 天穹仪式叫陨石：不再卡一下；落地、退还、冷却规则不变 | E5 |
| H11-24 | | 低档与高档的装饰环、终极火花数量 | E6、E9 |
| H11-25 | ★ | **终极字形与蚀、虚空点的亮度由用户自己看** | E7；e.md 5.3 |
| H11-26 | | 肉山墙上铁链只在屏幕内画 | E8 |
| H11-27 | | （可选，要自己配测试 mod）`OnModLoad` 里调 `modcall.md` 示例，`PostSetupContent` 里再调一次 | F4、F5 |

另：H11-9 里“E 组做按档位减层，T4 并入后再核”改成“E 已做按档位减层，见 H11-22”；文末“出处覆盖表”的 M5 E、F 一行改成实际对应；开头的说明改成“已在 T4 并入”。全表现在 **170 条，★ 113 条**（T2 时 164／108），无重号。

## 5. 回写 `docs/design/chosen-design.md`

| 位置 | 改动 |
|---|---|
| 5.5 末段（“其他 mod 的 Boss：只吃通用效果”） | 把“以后可用 `Mod.Call`”改成“**M5 已做 `Mod.Call` 接口（版本 1）**”，列四条命令的签名，写三条约定（调用时机只在对方 `Load`/`OnModLoad`；魔素用名字；坏参数返回 `false` 不抛异常）、反编译核实的依据与可放宽的余地，指向 `modcall.md` |
| 11.1 M5 行 | 保留原文，追加“M5 实际做了”：平衡只做了离线重算和木人记录（**不称平衡实测**）、联机审计与手测、`PerfProbe` 与档位减层、`Mod.Call`、**Calamity 收窄为“不加代码依赖，只做共存手测”**、**契约召唤与世界壁符文不做**、**音效 M5 未做、待用户最终手测后定**（P13）、另做的图录三态等 |
| 12 节 #11（Calamity） | 追加“M5 收窄为不加代码依赖，只做共存手测；`Mod.Call` 已做，见 5.5” |
| 12 节 #13（契约召唤、世界壁符文） | 追加“M5 已定：不做（11.3 第 1 项，省约 3 周）” |

## 6. 没查 / 风险

- **全部没进游戏**：`PerfProbe` 没有任何读数（P10 的 0.3 ms 目标要用户手测对照）；`Mod.Call` 自测 47 项是 F 在游戏外用同一份决策代码跑过的，**游戏内还没跑**；没有别的 mod 真实调用过本接口。
- 六个终极类弹幕叠加亮度 > 1.0 没改（H11-25）。
- E 没逐层加和 M3 及更早的弹幕、世界特效（`e.md` 9）。
- `Mod.Call` 的 `LiveTarget` 写入是一行一调、靠读码，自测验不到“真实表真的收到”。
- `tools\build_locked.ps1`、`check_mods_folder.ps1` 没用（执行策略）；`Mods\` 手查。
- 本次集成没有改任何 C# 代码，只改了 `handtest.md`、`chosen-design.md` 和新写本报告。

## 7. 提交

| 提交 | 内容 |
|---|---|
| `292ce2c` | 合并 `m5/ef` |
| 本报告所在提交 | `handtest.md` 并入 E、F、`chosen-design.md` 回写、`t4-integrate.md` |

shortcut：本次集成没有新增限制；E、F 各自的限制见 `e.md` 第 8 节、`f.md` 第 5 节。
