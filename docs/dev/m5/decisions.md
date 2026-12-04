# M5 已定事项（所有 worker 先读这一页）

> 来源：`docs/dev/m5/plan.md` 第 7 节（待定问题全部已定，按推荐默认推进，不问用户；只有用户在最终手测后推翻才改。P13 是唯一待用户定的）。细节和理由看 plan 对应章节。

| # | 问题 | 已定 |
|---|---|---|
| P1 | S4 余烬来源（plan 3.1） | 服务器按“这一发对准的那根柱”发；行取自 `NearestPillar` 的柱，不取自物品；每人每柱每次事件 1 枚，残印也给，走单独的领余烬回调。C 组第一步先反编译核“柱事件能否重开”，核不到或不能重开就用放宽版（死柱也给一次）。“只在真克制时给”否决（`TryApplyPillar` 每柱每事件只成功一次，别人先克制你就没有） |
| P2 | S7 射线出现前不倒计时（plan 3.2） | 做：在 `CounterLinkSync` 里每刻给核心和部件的减益加 1 刻，不写回常量；`HoldCap` 常量 180 秒，不随难度缩，之后再走完剩余时间；射线一出现 `SlowOneRay` 摘除一切 |
| P3 | 四柱合页的形态（plan 3.3） | 图录内的专页，由 `arcana.pillar` 进入，按 `CodexSynthesisTreeView` 的做法；入口文件归 C，B 只交出类名和打开方法；状态只显示“本事件已领取” |
| P4 | `Mod.Call` 命令范围 | 4 条：`Version`、`RegisterAspects`、`RegisterSignature`、`RegisterBossClue`。三个条件：①只接受别的 mod 在自己 `Load`/`OnModLoad` 期间的调用，之后返回 `false`；②魔素用名字（字符串）不用整数 id；③`Version` 返回整数版本号。读接口不做 |
| P5 | Calamity 兼容 | 不加代码依赖，只在手测清单里留一条“和 Calamity 一起加载不崩、阶段上限仍按原版旗标”。T4 回写 chosen-design 11.1 时写明这是收窄 |
| P6 | 契约召唤、世界壁符文 | 不做 |
| P7 | `tools/art/*.py` 换行方向 | 已删除（git 索引里全是 LF，转换不产生提交），不做；编号保留 |
| P8 | 字体 | 不换字体。但研究桌、字形装配的文字改缩放 1（B 组③）仍要做 |
| P9 | 数值变更门槛 | 偏离设计表里**写明的锚点** ±15% 才改常量；设计表里没有锚点、只标“估算”的数一律不动，进 `c-balance.md`、`d-estimates.md`，等用户手测后一次定 |
| P10 | 性能目标 | `FxQuality` 中档下单系统每刻 ≤ 0.3 ms（`PerfProbe` 读数，【估算】）；不设“总帧时间”目标。读数超目标的先降档位层数，不删特效 |
| P11 | M5 加不加新内容 | 不加。只修、换、接；想加东西写进报告“建议”。音效例外，由用户定（P13） |
| P12 | 联机压力怎么测 | 手测：两个客户端同机 + 8 只调试器怪 + 同时放秘印；没有联机的自动化手段。写进手测第 12 段 |
| P13 | 音效 | **待用户最终手测后定**；默认 M5 不做，仍用原版 `SoundID`。T4 回写 chosen-design 11.1 时写“音效未做，待用户定” |

## 通用规则摘要（全文 plan 2.1）

- worktree：`git worktree add ..\ArcaneResonance-wt\m5-<代号>\ArcaneResonance m5/<分支>`，**末级目录必须叫 `ArcaneResonance`**（`docs/dev/worktree-rules.md`），否则编译会生成多余的 `ArcaneResonance-<目录名>.tmod` 并改 `enabled.json`（M4 T5-a、T5-bc 的教训）。合并后 `git worktree remove`，分支保留。
- 编译：`dotnet build --no-incremental`，不绕执行策略；开编前用 `Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'"` 查没有别的 dotnet；编完 `dotnet build-server shutdown`；手查 `Mods\` 里本 mod 只有 `ArcaneResonance.tmod`、`enabled.json` 没有分支名条目。同一时刻只有一个组编译。
- 不加玩法；每个数值改动写一行变更：`位置｜旧值→新值｜依据｜图录或 tooltip 是否同改`；改常量与改图录同一提交。
- 只改本组的文件（plan 2.4）；共用文件写进报告“需集成”。
- 每个组报告要有“手测怎么看”一节（调试器入口、预期、最早可测进度、★ 与否）和 `shortcut` 清单。
- 编码：新 `.cs`/`.md`/`.hjson` UTF-8 无 BOM、CRLF、0 裸 LF；改已有文件保持原 BOM；含中文的 `.ps1` 带 BOM；PowerShell 变量名不要只差大小写，函数别叫 `Rd`。
- 提交前缀 `M5-<代号>：`，只 `git add` 自己的路径，不推送，不进游戏；超出预计时长 50% 报 `question`。
