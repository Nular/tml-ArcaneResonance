# Worktree 命名与收尾规矩

## 1. 为什么要定这个规矩

tModLoader 打包 `.tmod` 时按**文件夹名**当 mod 内部名，不是按 `.csproj` 或程序集名。如果某个
worktree 的文件夹直接叫 `s3c`（不是嵌套在 `ArcaneResonance` 子目录里），在那个 worktree 里
`dotnet build` 一旦走到打包步骤，就会往 `Mods\` 里生成一个 `s3c.tmod`：体积和真正的
`ArcaneResonance.tmod` 差不多，但内部名是 `s3c`，和程序集名 `ArcaneResonance` 不一致。
玩家进游戏会看到报错：“模组名称 s3c 与程序集名称 ArcaneResonance 不匹配”。

2026-12-03 发生过一次：`ArcaneResonance-wt\s3c` 直接用 `s3c` 当文件夹名，build 后产出
`Mods\s3c.tmod`（1226130 字节），把真正的 `ArcaneResonance.tmod` 顶没顶替倒没有，但多出一个
会报错的坏 mod。已清理：删掉 `s3c.tmod`，确认 `enabled.json` 没混进 `s3c`/`s3`/`s4`/`s5`
这些分支名条目，再把已经合并进 main 的 `s3`、`s3c`、`s4`、`s5` 四个 worktree 移除。

## 2. 规矩

- 新建 worktree 时，路径必须是 `...\<名字>\ArcaneResonance` 这种嵌套形式，让实际 build 目录的
  文件夹名等于 `ArcaneResonance`，例如：

  ```powershell
  git worktree add ..\ArcaneResonance-wt\s3c\ArcaneResonance m3/s3c
  ```

  不要直接 `git worktree add ..\ArcaneResonance-wt\s3c m3/s3c`（文件夹名就是 `s3c`）。
- 每个任务收尾前，跑一次 `tools\check_mods_folder.ps1`，确认 `Mods\` 目录没有这种误打包的
  `.tmod`，`enabled.json` 里也没有混进分支名条目。
- 已合并进 main、确认没有未提交改动的 worktree，用 `git worktree remove <路径>` 移除；对应分支
  保留，不删。
- 一个 worktree 还有未提交改动时，不要移除，先停下来问清楚怎么处理。

## 3. 检查脚本

`tools\check_mods_folder.ps1`：只读，不改任何文件。

```powershell
powershell -File tools\check_mods_folder.ps1
```

它会：

1. 读 `Mods\enabled.json`，把其中列出的 mod 名和 `ArcaneResonance` 当作"已知"。
2. 对 `Mods\` 下每个 `.tmod`：不在"已知"名单里，且（文件名像分支代号，例如 `a1`、`s3c`、
   `r5b`、`codex`、`copy2`）或（名字很短且体积和 `ArcaneResonance.tmod` 接近），就报警，列出来
   人工确认、手动删。
3. 同时检查 `enabled.json` 里有没有混进分支代号样式的条目。

shortcut：只按文件名长度和字母数字规律猜分支名，没去解析 `.tmod` 文件头里真正的内部 name
字段。以后如果真的有短名字、体积又接近的正规 mod 被误报，再升级成读 `.tmod` 二进制头精确比对。
