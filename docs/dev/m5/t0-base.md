# M5 T0 基线报告

> 依据 `docs/dev/m5/plan.md` 2.2。在 main 上做，基线 `cdaf454`（M5-计划：按评审修订），提交前缀 `M5-T0：`。没推送，没进游戏，没有代码改动。

## 1. 三项检查（0-1）

| 项 | 结果 |
|---|---|
| main 工作区 | `git status --short` 为空（`bin/`、`obj/` 被忽略） |
| `dotnet build --no-incremental` | **0 error CS，0 warning CS**；编前 `Get-CimInstance Win32_Process` 查过没有别的 dotnet 进程；编后 `dotnet build-server shutdown`，再查也是 0 个。`tools\build_locked.ps1`、`check_mods_folder.ps1` 被本机执行策略拦住（M4 同），没有绕过 |
| `tools/rite_matrix` | `dotnet run --project tools\rite_matrix`：**0 ✗、0 ⚠、0 `[ ]`**；M4 的格 103–152、160–199 共 90 个全 ✓；“游戏外检查：全部通过” |
| `python tools/codex_check.py` | 188 页、12 类、1310 个 zh 键＝1310 个 en 键，**0 ERROR 0 WARN** |
| `Mods\` | 本 mod 只有 `ArcaneResonance.tmod`（2026-12-05 04:50:38，与 `bin\Debug\net8.0\ArcaneResonance.dll` 04:50:37 同刻，2 562 109 字节）；`enabled.json` 里本 mod 只有 `ArcaneResonance`，没有分支名条目 |

## 2. 其余项

| # | 项 | 结果 |
|---|---|---|
| 0-2 | `docs/dev/m5/` | 目录已在（`plan.md`、`plan-review.md`）；新写 `decisions.md`（plan 第 7 节 P1–P13 各一行，加一段通用规则摘要，所有 worker 先读） |
| 0-3 | worktree | `git worktree list` 只有 main（`cdaf454`）；`git worktree prune` 已跑，没有残留 |
| 0-4 | 本报告 | 就是这份 |

基线没有红，可以开第一波。

## 3. 给 T1 各组的起点

plan 2.2 没有要求 T0 建 worktree，只要求分支从 T0 之后的 main 开。因为 `git worktree add <路径> <分支>` 要分支已存在，T0 提前建了四个**本地分支**（指向 T0 提交，不推送），**没有建 worktree**，由各组自己建，路径照 2.1：

| 组 | 分支 | 提交前缀 | 报告 | worktree 命令（**末级目录必须叫 `ArcaneResonance`**） |
|---|---|---|---|---|
| A 美术（Sonnet） | `m5/a` | `M5-A：` | `docs/dev/m5/a.md` | `git worktree add ..\ArcaneResonance-wt\m5-a\ArcaneResonance m5/a` |
| B 图录与界面 | `m5/b` | `M5-B：` | `docs/dev/m5/b.md` | `git worktree add ..\ArcaneResonance-wt\m5-b\ArcaneResonance m5/b` |
| C 秘仪 | `m5/c` | `M5-C：` | `docs/dev/m5/c.md` | `git worktree add ..\ArcaneResonance-wt\m5-c\ArcaneResonance m5/c` |
| D 字形、书与世界数值联机 | `m5/d` | `M5-D：` | `docs/dev/m5/d.md` | `git worktree add ..\ArcaneResonance-wt\m5-d\ArcaneResonance m5/d` |

四个分支起点相同，就是本报告所在的提交（`git rev-parse m5/a` 即得）。

**为什么要盯目录名**：M4 T5-a、T5-bc 的 worktree 末级目录叫 `ArcaneResonance-m4-t5a`、`ArcaneResonance-m4-t5bc`，tML 按目录名打包，每次编译往 `Mods\` 写了 `ArcaneResonance-m4-t5a.tmod`（和 `-t5bc`），并把同名条目加进 `enabled.json`，两组只能每次手工清。嵌套成 `...\m5-a\ArcaneResonance` 就不会（M4 T1–T4 各组用的就是这种路径）。仍然要在每次编完手查 `Mods\`。

## 4. 开波前提醒（集成者给 T1 的口径，来自 plan 2.1、2.3）

- 同一时刻只有一个组编译，B、C、D 三组要排队：先写完再集中编译，少编几次。A 只出图，不编译、不改 `.cs`/`.hjson`。
- 每组先读 `docs/dev/m5/decisions.md` 和 plan 对应小节（A：第 4 节；B：2.3、3.3；C：2.3、第 3 节；D：2.3、1.2）。
- C 组第一步是反编译核“柱事件能否重开”，结论写进 `c.md` 第 1 节后再动 S4。
- 共用文件（主 hjson、`Content/Debug/**`、`.csproj`、`build.txt`）只许集成者改，要改写进报告“需集成”。

## 5. 没查 / 风险

- 没进游戏；矩阵与 `codex_check` 是离线检查，不替代手测。
- `Mods\` 里有别的 mod 的 tmod（Calamity、Pokemon Henshin 等），不是本 mod 的，没动。
