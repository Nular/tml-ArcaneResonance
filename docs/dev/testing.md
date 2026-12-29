# 编译与验证

[文档导航](../README.md) · [当前工作](current.md) · [开局试玩](first-steps.md) · [工作树与打包](worktree-rules.md)

在仓库根目录用 PowerShell 执行。只改文档时，检查链接、示例、编码和提交范围即可。改了模组 C# 时，先编译，再运行依赖程序集的检查。

## 第一次在本机运行

| 依赖 | 如何核对 |
| --- | --- |
| .NET 8 SDK、tModLoader 1.4.4.9 | [主项目](../../ArcaneResonance.csproj)优先导入 `%USERPROFILE%\Documents\My Games\Terraria\tModLoader\ModSources\tModLoader.targets`，找不到时再查上一级目录。确认目标文件和游戏程序集存在。 |
| 两个离线测试项目 | [RiteMatrix](../../tools/rite_matrix/RiteMatrix.csproj) 与 [BalanceCheck](../../tools/balance_check/BalanceCheck.csproj) 的 `TmlDir` 指向本机安装路径。换机器时核对路径和 `Libraries` 子目录版本。单次运行可追加 `-p:TmlDir="实际安装目录"`。负对照脚本会复制原项目文件，需确认文件里的路径也能用。 |
| Python 3 | 图录检查需要 `hjson`。缺少时在当前 Python 环境运行 `python -m pip install hjson`。布局估算只用标准库。 |

## 只生成程序集

```powershell
dotnet msbuild ArcaneResonance.csproj -restore -t:Compile -t:CopyFilesToOutputDirectory -p:UseSharedCompilation=false -nologo -verbosity:minimal
```

这条命令只编译并复制输出。两个测试项目都读取 `bin/Debug/net8.0/ArcaneResonance.dll`，不会替你重编模组。若命令失败，先查编译错误和引用路径，旧 DLL 仍有可能让测试通过。

## 按改动选检查

| 改了什么 | 命令 | 怎样判断 |
| --- | --- | --- |
| 玩法、存档、结算、界面逻辑 | `dotnet run --project tools/rite_matrix -p:UseSharedCompilation=false` | [程序入口](../../tools/rite_matrix/Program.cs)运行矩阵和各回归组。看失败项、末尾汇总和原命令退出码。 |
| 矩阵用例或失败判定 | `python -X utf8 tools/rite_matrix/check_exit.py` | [负对照](../../tools/rite_matrix/check_exit.py)在临时副本故意改错三项。子进程应只报这三项失败，退出 1。外层脚本确认后退出 0。 |
| 战锤动作、升级、攻速和伤害 | 运行上面的矩阵，再执行 `python -X utf8 tools/hammer_balance.py` | [战锤回归](../../tools/rite_matrix/VigilRegression.cs)在离线地形里逐刻调挥击和接触判定，模拟命中回调。[形态回归](../../tools/rite_matrix/VigilFormsRegression.cs)覆盖蓄力松手、台阶旁的矮史莱姆、震波跨缝、密集怪群、锤印落点、移动靶和旧锤迁移。独立脚本比较 432 组单目标节奏和不同攻击距离的伤害。[实战清单](../design/vigil-hammer.md)另查引擎伤害、音画手感、服务器同步和真实命中率。 |
| 数值、倍率或上限 | `dotnet run --project tools/balance_check` | [数值复算](../../tools/balance_check/Program.cs)区分未解释偏差与[已知差异](m5/d.md)。强弱和手感仍需试玩。 |
| 图录、路线和双语文案 | `python -X utf8 tools/codex_check.py` | [图录检查](../../tools/codex_check.py)核对条目、提示、步骤和双语键。看警告，另查图录外的 HJSON。加 `--catalog` 可列出条目。 |
| 界面布局与缩放 | `python -X utf8 tools/ui_layout_audit.py` | [布局估算](../../tools/ui_layout_audit.py)用样本行高和尺寸筛查溢出。矩阵里的 [UiRegression](../../tools/rite_matrix/UiRegression.cs) 和 [ResearchUiRegression](../../tools/rite_matrix/ResearchUiRegression.cs) 检查布局、点击和切换笔记。[GlyphFeedbackRegression](../../tools/rite_matrix/GlyphFeedbackRegression.cs) 检查连锁首帧、字形卡、错误格子及双语解锁提示。 |

若把长输出存到变量，紧接着保存 `$LASTEXITCODE`，再筛选关心的行。判断成功时看原命令的结果，尤其注意负对照的两层退出码。

## 在哪一组补回归

| 场景 | 用例入口 |
| --- | --- |
| 战锤输入、挥击、护佑、刻字和升阶 | [战锤回归](../../tools/rite_matrix/VigilRegression.cs) |
| 蓄力松手、不同形态、地形、旧锤和多人收发 | [形态回归](../../tools/rite_matrix/VigilFormsRegression.cs) |
| 减防、叠痕、和弦与完整引爆 | [铭痕回归](../../tools/rite_matrix/EtchRegression.cs)，离线世界没有真实服务器，联机血量仍要双端看 |
| 书锤连招在联机两端增删状态 | [联机连招回归](../../tools/rite_matrix/ComboNetRegression.cs)，截取引擎实际发出的减益包，再模拟服务器回发 |
| 面板布局、界面缩放、调试菜单的搜索和高亮 | [UiRegression](../../tools/rite_matrix/UiRegression.cs) |
| 同刻多发、嵌套触发的伤害和后续法术 | [GlyphVolleyRegression](../../tools/rite_matrix/GlyphVolleyRegression.cs) |
| 秘印多段伤害与原版无敌状态 | [RitualDamageRegression](../../tools/rite_matrix/RitualDamageRegression.cs) |
| 连锁首帧、快装、伤害与扣费、字形卡和双语解锁提示 | [GlyphFeedbackRegression](../../tools/rite_matrix/GlyphFeedbackRegression.cs) |
| 研究桌布局、两排魔素、点击范围和查看笔记时保留棋盘 | [ResearchUiRegression](../../tools/rite_matrix/ResearchUiRegression.cs) |
| 棱镜学字、催长授粉、杂交种子、安眠香云与装订材料 | [野外观察](../../tools/rite_matrix/FieldStudyRegression.cs) · [魔法花园](../../tools/rite_matrix/GardenMagicRegression.cs) · [收成与图录](../../tools/rite_matrix/GardenRouteRegression.cs) |
| 蜂王冲刺、真名观察、镜弧折射、首领免疫与首次状态包 | [招式与免疫](../../tools/rite_matrix/FieldCounterRegression.cs) · [状态收发](../../tools/rite_matrix/ComboNetRegression.cs) |
| 调律塔引潮、断线退款、关隙和击杀两种打法、远方队友 | [不谐潮](../../tools/rite_matrix/TideRegression.cs) |
| 三种杂交花熬药、星核、四柱、首束死亡射线 | [备料与阵图](../../tools/rite_matrix/FirstSkyRegression.cs) · [共振与余烬](../../tools/rite_matrix/PillarResonanceRegression.cs) · [封印与射线](../../tools/rite_matrix/SkySealCounterRegression.cs) |
| 首次试射、组合记账、研究扣点、水面结冰 | [FirstStepsRegression](../../tools/rite_matrix/FirstStepsRegression.cs) |
| 重装订后合读、主动插顿、双终极、存读与收发 | [RebindRegression](../../tools/rite_matrix/RebindRegression.cs) |
| 战后推荐、共用书斋、残页与选址灵气 | [AfterBossRegression](../../tools/rite_matrix/AfterBossRegression.cs) |
| 祈雨条件、法阵摆法、暂停、费用与见证 | [FirstRiteRegression](../../tools/rite_matrix/FirstRiteRegression.cs) |
| 草药生长和采收、陶锅投料、装水竞争与出药 | [FirstBrewRegression](../../tools/rite_matrix/FirstBrewRegression.cs) |
| 晶种选址、升阶、试种卡片和同步 | [CrystalRegression](../../tools/rite_matrix/CrystalRegression.cs) |
| 苔庭对灯蛾、多人归属和晚加入 | [实战](../../tools/rite_matrix/GardenCareRegression.cs) · [世界生长](../../tools/rite_matrix/DailySigilRegression.cs) |
| 光标祭品、退款、矿种和双层阵图 | [手持与光标](../../tools/rite_matrix/CursorOfferingRegression.cs) · [开孔与摆阵](../../tools/rite_matrix/OreRouteRegression.cs) |
| 余烬追击和死亡射线 | [四种法术](../../tools/rite_matrix/SkyEmberRegression.cs) · [首束与下一束](../../tools/rite_matrix/SkySealCounterRegression.cs) |
| 日常秘印、镜幕拦弹、移动控制、镇印计时和烛台 | [日常](../../tools/rite_matrix/DailySigilRegression.cs) · [实战](../../tools/rite_matrix/NaturalEffectsRegression.cs) · [镇印](../../tools/rite_matrix/WardRegression.cs) · [安魂钟](../../tools/rite_matrix/RequiemRegression.cs) |
| 唤灵灯、召唤、学字形、三位来客的招式和奖励 | [公共流程](../../tools/rite_matrix/CallingRegression.cs) · [双萼灯蛾](../../tools/rite_matrix/TwinbloomRegression.cs) · [汲星鳐](../../tools/rite_matrix/StarwellRegression.cs) · [错页馆长](../../tools/rite_matrix/CuratorRegression.cs) |
| 秘印选路、换核、天时变化、物品提示与克制归属 | [FirstSigilRegression](../../tools/rite_matrix/FirstSigilRegression.cs) |
| 仪式账单、资源结算、旧档与跨世界记录 | [M6Regression](../../tools/rite_matrix/M6Regression.cs) |

## 实机与收尾

需要打包时按[工作树与打包](worktree-rules.md)操作。默认在游戏外验证，记录哪些场景仍需客户端观察。

- 战锤先按[开局试玩](first-steps.md#先挥锤)试初锤，再按[战锤试玩清单](../design/vigil-hammer.md#试玩时优先回答的问题)复查地形和联机。对照[半速特效演示](../art/preview/vigil-hammer.mp4)检查动作衔接，实际命中和亮度需在世界里观察。
- 叠痕与引爆用奥术调试器的“铭痕全套”取装备，按[试玩表](../design/etch.md#试玩时看什么)复查。
- 新角色和双人开局按[试玩步骤](first-steps.md)走。小屏点击、并发仪式、魔力池、旧档和跨世界线索见[实机复查](m6/a.md)。
- 按[照料苔庭](first-steps.md#照料苔庭)和[两盏唤灵灯](first-steps.md#两盏唤灵灯)测试远行、召唤和多人掉落。[来客演示](../art/preview/rites-and-visitors.mp4)按实际 AI 帧离屏绘制，真实玩家的移动和网络延迟另测。
- [从授粉到蜂王](first-steps.md#从授粉到蜂王)核对落点、采收哪一株、读档与真名观察。困难模式走[守塔](first-steps.md#守塔和战利品)和[四柱与天穹](first-steps.md#四柱与天穹)。[演示](../art/preview/field-to-sky.mp4)使用实际贴图和特效代码离屏绘制，花园分步，战斗半速。完整客户端中还要观察场景光照、视角与网络延迟。
- 验证中后期内容时，从[分进度手测清单](m5/handtest.md)选对应首领或事件。它保留了早期预期，涉及开局、界面或结算时用上面两份新记录复核。
- 收尾运行只读检查 `pwsh -File tools/check_mods_folder.ps1`。分开说明编译、离线检查、打包和实际进入游戏的结果。
