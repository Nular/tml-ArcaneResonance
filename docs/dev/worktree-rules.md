# 工作树与打包

[验证指南](testing.md) · [开发约定](conventions.md)

## 路径

tModLoader 打包时会用源码目录末级名称作为模组内部名。本项目的程序集名为 `ArcaneResonance`。若工作树直接叫 `s3c`，就可能生成内部名与程序集不符的 `s3c.tmod`，导致加载失败。

创建工作树时把用途写在上一级目录。下面从当前提交新建分支和工作树，名称可换成自己的任务名。

```powershell
git worktree add -b fix/first-rite ..\ArcaneResonance-wt\first-rite\ArcaneResonance HEAD
```

## 区分编译和打包

- 只跑离线回归时，按[验证指南](testing.md)生成调试程序集即可。
- 要进游戏验证时，在末级名为 `ArcaneResonance` 的源码目录运行 `pwsh -File tools/build_locked.ps1`。各工作树共用玩家的 `Mods` 目录，[打包脚本](../../tools/build_locked.ps1)用锁串行执行构建，后打包的版本会覆盖同名文件。记下实际打包的分支和提交。

## 收尾

在仓库根目录运行只读检查。若游戏使用别的目录，可给脚本传 `-ModsDir`。

```powershell
pwsh -File tools/check_mods_folder.ps1
```

[检查脚本](../../tools/check_mods_folder.ps1)会查看 `enabled.json` 和 `.tmod` 的名称、体积。它不会解析文件头或删除文件。报告可疑文件时，先核实来源和启用状态，短名称的正规模组也可能被误报。

用 `git worktree list` 查看工作树，逐个确认工作区状态和合并情况。已合并且干净的临时工作树可用 `git worktree remove <路径>` 移除，保留分支。仍有未提交内容时保留现场，先确认归属和处理方式。
