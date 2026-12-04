# M5 执行计划：打磨阶段

> 条目 it_c6b9e36e。只写文档，不改代码，不建分支，不编译，不推送。
> 基线：main `55273bf`（M1–M4 全部完成，评审修复已合入，已推 dev）。
> 依据：`docs/design/chosen-design.md` 第 11.1 节 M5 行与 11.3 节；`docs/dev/m4/plan.md`（格式）；`docs/dev/m4/review.md`、`review-fix.md`；`docs/dev/m3/t6-review.md` 第 3.9 节、`t7-fix.md` 第 3 节；`docs/dev/m3/m3-handtest.md`；`docs/art/m4/manifest.md`；`docs/dev/m3/r4-codex.md`、`r4-frametime.md`；`docs/dev/m4/t0-base.md` 至 `t5-integrate.md` 各报告的 shortcut 清单；`docs/design/m3-systems.md` 5.4、`m4-systems.md` 11。
> 用户要求：M1–M5 做完后**一次性手测**，中途不停。所以本计划没有用户手测环节，拿不准的事按第 7 节的推荐默认推进；最后交出统一手测清单（第 5 节）。
> 标注：**【估算】**＝时长、条数是估计；**【待核】**＝文件行号、原版机制、外部 mod 接口凭记忆或读报告得来，动手前先核。
> 术语：轮次 **T0–T4**，分支前缀 `m5/`，提交前缀 `M5-<代号>：`。"余烬"＝共振余烬，"柱"＝天界柱。

目录：0 一页结论 ｜ 1 范围 ｜ 2 分组 ｜ 3 两个设计问题（S4、S7） ｜ 4 美术清单与做法 ｜ 5 统一手测清单的计划 ｜ 6 风险 ｜ 7 待定问题 ｜ 8 预算与时间线

---

## 0. 一页结论

| 项 | 结论 |
|---|---|
| M5 是什么 | 不加玩法，只做：补图、修界面、定两个设计问题、调数、修联机细节、调特效性能、开一个 `Mod.Call` 口、出统一手测清单。chosen-design 11.1 的 M5 行共 5 项，全部覆盖（第 1.1 节） |
| 已有的底子 | 全仓 `Content/` 386 个 `.cs`、318 张 `.png`；`Common/Configs/` 有 `ArcaneClientConfig.cs`、`ArcaneServerConfig.cs`；`FrameClock`、`FxQuality`、`FxSafety` 已在；`codex_check.py` 已读 `TextPrefix`；`tools/rite_matrix` 90+ 格全 ✓ |
| 还没有的 | 仓库里**没有** `Mod.Call` 入口，也**没有**任何 Calamity 引用（我 grep 过 `override object Call(`、`Calamity`、`weakReferences`，都没有结果）；四柱合页界面；`docs/dev/m5/` |
| 分组 | T0 基线（集成者）→ **T1 第一波 5 组**（A 美术、B 图录与界面、C 秘仪、D 字形与世界数值联机、HT 手测清单文档）→ T2 集成 → **T3 第二波 2 组**（E 特效性能、F `Mod.Call`）→ T4 集成 → T5 只读评审 → T6 修复、打包、推送。组之间按目录独占文件，共用文件只归一个组（第 2.4 节） |
| 两个设计问题 | **S4**（余烬来源）：推荐改成**服务器按"这一发真的对准了对应的柱"发**，每人每柱每次事件一枚；**S7**（射线出现前不倒计时）：推荐**做**，克制减益在第一束射线出现前冻结，最长 180 秒（第 3 节、第 7 节 P1、P2） |
| 美术 | 7 张要重画或补：`BindDebuff`、`AnchorDebuff`（占位）、`LeyPliers`、`GenericMirrorSigil`、星云一族 3 张（`PillarNebulaSigil`、`EmberNebula`、`UltNebulaProj`）；四柱合页底图已有，要接界面。**画之前先上网找参考并量比例**（第 4 节） |
| 手测 | 一份 `docs/dev/m5/handtest.md`，按游戏进度排成 12 段，约 120 条【估算】，★ 约 45 条先测；联机、英文、240 Hz 各自成段（第 5 节） |
| 预算【估算】 | worker 时间约 **2 610 分钟（约 43.5 小时）**，墙钟约 **1 200 分钟（约 20 小时）**，不含用户手测（第 8 节） |
| 最大风险 | 所有改动都**没有进游戏的机会**：平衡、性能、联机只能靠离线计算器和调试器给用户的手测造入口。对策是每个数值改动都写进变更表并设偏差门槛，每项都有手测条目（第 6 节） |

---

## 1. 范围

### 1.1 chosen-design 11.1 的 M5 行逐项

原文：平衡与实测（锚点 DPS、每个克制）、联机压力测试、特效性能调优、`Mod.Call` 接口（让别的 mod 登记签名）、Calamity 弱引用兼容；可选：契约召唤、世界壁符文。

| 原文 | 本计划怎么做 | 组 |
|---|---|---|
| 平衡与实测（锚点 DPS） | worker 不能进游戏，所以做两样：**离线计算器**（读常量，重算 m3-systems 5.4 与 m4-systems 11 的全部格，和设计表比）；**游戏内 DPS 记录动作**（调试器：召木人、记 10 秒/60 秒伤害、对锚点打勾），给用户手测用。只有离线表显示某格偏离锚点超过 ±15% 才改常量 | D（字形、书、区上限），C（秘仪） |
| 平衡与实测（每个克制） | 每个克制写一行"数值、窗口、估算来源、手测怎么看"，把各报告里标"估算"的数集中成表；离线能判的（上限、叠加、单发 ≤ 10%/6%）逐个核 | C |
| 联机压力测试 | 读码审计加守卫（位置回拨、客户端先扣）；手测清单专设联机段（两个客户端，一个中途进服）。**压力**不做自动化，写进手测：8 只调试器怪、2 个客户端同时放秘印 | C、D、HT |
| 特效性能调优 | 第二波：给特效系统加**每系统耗时计数**（调试器打印），移交 M3 留下的 S3（射线、环绕、使灵按档位减层），查 M4 报告点名的慢点（`SkyRiteSystem.CountMeteorite` 约 900 万次读格） | E |
| `Mod.Call` 接口 | 第二波：新建入口，4 条命令（第 7 节 P4），附 `docs/dev/m5/modcall.md` | F |
| Calamity 弱引用兼容 | **不加 Calamity 代码依赖**（第 7 节 P5）：只在手测清单里留一段"和 Calamity 一起加载"的共存检查 | HT |
| 可选：契约召唤、世界壁符文 | **不做**（chosen-design 11.3 第 1 项，省 3 周；第 7 节 P6） | — |

### 1.2 前几期留给 M5 的项（逐条，不漏）

| 来源 | 项 | 判 | 组 |
|---|---|---|---|
| M4 评审 S10 | `BindDebuff.png`、`AnchorDebuff.png` 占位；四柱合页图未接界面 | 做 | A、B |
| M4 评审 S4 | 余烬来源 | 第 3.1 节，待定问题 P1 | C |
| M4 评审 S7 | 射线出现前不倒计时 | 第 3.2 节，待定问题 P2 | C |
| M4 评审 S11 | `tools/art/*.py` 换行统一 | 做：19 个 LF 文件转 CRLF（第 7 节 P7） | A |
| M4 manifest「最不满意的 3 张」 | `LeyPliers`、`GenericMirrorSigil`、星云一族 | 做 | A |
| M4 review-fix 第 4 节 | 位置回拨只在非客户端做：`GlyphChill`、`GlyphHexes`、`GlyphHexesM3`、`GlyphReactions`、`AbyssBand`、`GearLockRuneProj`、`MagnetChaosRite`、`RequiemSigil`、`SleepCloudProj`、`CounterKitRuntime`、`RainbowSlowGlobal` | 做，但其中 `MagnetChaosRite`、`RainbowSlowGlobal` 注释写了"每端各算"，先核再决定 | C（`Content/Ritual/**`）、D（`Content/Glyphs/*.cs`） |
| M3 t7-fix S1 | `InlayWorld` `ServerTake` 顺序 | 做 | D |
| M3 t7-fix S3 | 射线、环绕、使灵按 `FxQuality` 减层 | 做 | E |
| M3 t7-fix S4 | 双镜 `SharedCap` 共享预算 | 做（先看离线能否算出 12% 是否成立） | C |
| M3 t7-fix S13 | `ArcanaBossCap` 不计 K1 部件 | 做：部件算进母体预算 | C |
| M3 t6 3.9 | 钩索系数 0.8 是模拟值；潮怪数值没平衡；生物权重估的；深池环配方估的；蛾魔卵 `EggBlock` 0.75；学者传闻 `NextBool(3)` | 并入"估算数集中表"（第 2.3 节 C、D 组） | C、D |
| M4 t2-b | 星蚀形系数 3.6、逆时占读取项、终极冷却不存档、虚步退 8 步 | 并入估算表；终极冷却不存档只在手测里看一次 | D |
| M4 t2-c/e、t3-integrate-2 | 釜容量 100、点金耗律 5 点、`ClassAScale` 等比缩小、池心坠池边 6 格不起作用 | 并入估算表 | D |
| M4 t4-a/b、t5a、t5-bc | 暮帘窗口 10800–21600、炉心 30 分钟/磁乱 25 分钟镇印、磁乱小怪减速 15%、松露虫 1 条、通用四式数值 | 并入估算表；镇印"事件结束即撤"要改 `WardSystem`（共用文件，归 C） | C |
| M4 t2-a | 洞见 HUD 位置写死在顶部正中、眼形用矩形画 | 做：位置可配、接 `InsightEye.png`（若 A 审计确认图未接） | B |
| M3 r4-codex | 研究桌、字形装配的文字没改成缩放 1；`guide.glossary` 让太多页同时浮出 | 做；三态行为要有"报告"动作（第 2.3 节 B 组） | B |
| M4 评审 | 三态实际行为没人验证过 | 做：调试器动作按进度列"隐藏/待解锁/已解锁"页数 | B |
| M2 plan 4.6 | 学者、女巫坐下与攻击帧是占位 | A 组审计后定（第 4.3 节） | A |
| M4 t3-integrate | 天穹仪式两套祭品都带时按登记顺序取唤陨 | 不做；写进手测"已知限制" | HT |

### 1.3 不做

新秘仪、新页、新字形、新物品、新机制；契约召唤；世界壁符文；Calamity 代码依赖；换字体（第 7 节 P8）；`ArcaneZones` 五张表和 m3-systems 5.4 阶梯的改动（只在离线表显示偏离超过 ±15% 时才动，并要写进变更表）。

---

## 2. 分组

### 2.1 通用规则（每个 worker 的任务说明里都写上）

照 `docs/dev/m4/plan.md` 2.1，只列和 M4 不同的地方：

- **worktree**：`git worktree add ..\ArcaneResonance-wt\m5-<代号>\ArcaneResonance m5/<分支>`。末级目录必须叫 `ArcaneResonance`（`docs/dev/worktree-rules.md`）。合并后 `git worktree remove`，分支保留。
- **编译**：M4 里 `tools\build_locked.ps1`、`check_mods_folder.ps1` 被本机执行策略拦住过（T5 集成、评审修复，T4 各组也提过），**不绕过**。做法照 M4 T5 集成：开编前用 `Get-CimInstance Win32_Process` 查没有别的 `dotnet`；`dotnet build --no-incremental`；编完 `dotnet build-server shutdown`；手查 `Mods\` 里只有 `ArcaneResonance.tmod`。脚本能跑就用脚本。同一时刻只有一个组编译。
- **不加玩法**。每个改动落在三类之一：修错、换数、接图。想加东西就写进报告"建议"，不做。
- **每个数值改动写一行变更**：`位置｜旧值→新值｜依据｜图录或 tooltip 里的数字是否同改`，汇总到本组报告第 2 节。图录文字、tooltip、hjson 里引用了这个数的，**同一提交里一起改**（中英两份）。
- **没有进游戏的机会**：每个组报告都要有"手测怎么看"一节，格式同 `docs/dev/m4/t5-integrate.md` 第 6 节，写调试器入口、预期、★ 与否；HT 组据此并入统一清单。
- **只改本组的文件**（第 2.4 节）。共用文件只许集成者改；要改就写进报告"需集成"。
- **文本**：本组新键放自己的 `Localization/zh-Hans|en-US_Mods.ArcaneResonance.M5<字母>.hjson`；改旧键就改旧键所在的文件（归属跟着引用它的代码目录走，有争议先报 `question`）。中文照 `docs/design/copy-style.md`。
- **编码**：新 `.cs`/`.md`/`.hjson` 用 UTF-8 无 BOM、CRLF、0 裸 LF；改已有文件保持原 BOM 状态；含中文的 `.ps1` 带 BOM；写文件用 `UTF8Encoding($false)`；PowerShell 变量名不要只差大小写，函数别叫 `Rd`。**`.py` 统一 CRLF**（第 7 节 P7）。
- **提交**：本分支提交，前缀 `M5-<代号>：`，简短中文，只 `git add` 自己的路径，不推送，不进游戏。报告写 `docs/dev/m5/<代号>.md`，单列 `shortcut` 清单。
- 超出预计时长 50% 就报 `question`，写清做到哪、还剩什么。
- **特效、联机、240 Hz** 三条 M4 通用验收照用（M4 plan 2.6 的 7 条）。

### 2.2 T0 基线（集成者，main，预计 30 分钟）

| # | 内容 |
|---|---|
| 0-1 | main 工作区干净；`dotnet build` 0 error CS 0 warning CS；`tools/rite_matrix` 0 ✗；`python tools/codex_check.py` 0 ERROR；`Mods\` 里只有一个 `ArcaneResonance.tmod` |
| 0-2 | 建 `docs/dev/m5/`；把第 7 节的默认逐条写成 `docs/dev/m5/decisions.md`（一页，每条一行），所有 worker 都读它 |
| 0-3 | `git worktree list` 只剩 main；`git worktree prune` |
| 0-4 | 报告 `docs/dev/m5/t0-base.md`（三项检查结果、时间戳） |

T0 没有代码改动；基线有红的话先报 `question`，不开第一波。

### 2.3 T1 第一波（5 组并行；会编译的只有 B、C、D 三组）

分支前缀 `m5/`，从 T0 之后的 main 开。

| 组 | 范围 | 预算（分钟） | 验收 |
|---|---|---|---|
| **A 美术** | 第 4 节全部。步骤：①占位图审计（对照 `docs/art/m4/manifest.md` 59 张与 `Content/` 里实际使用，找出 359 字节副本、"图有代码没用"的项，写 `docs/dev/m5/art-audit.md`）；②每张图画前上网找参考并量比例（第 4.2 节）；③重画；④同名替换进 `Content/`；⑤`tools/art/*.py` 19 个 LF 文件转 CRLF，`python -m py_compile` 逐个过，`tools/gen_placeholders.py`（混合换行）一并统一；⑥出对比图 `docs/art/preview/m5-full.png`（新旧并排、1 倍与 2 倍、天空与夜晚两种底）。**不改任何 `.cs`、`.hjson`** | 300 | 分支 `m5/a`，前缀 `M5-A：`，报告 `a.md`；pixel-guide 第 6 节自检表逐条过；`manifest` 补一份 `docs/art/m5/manifest.md`；不进游戏，所以写明"1 倍观感未验" |
| **B 图录与界面** | ①**四柱合页界面**（第 3.3 节）：新类，接进 `arcana.pillar`、`arcana.skyseal` 的 `See`；`PillarSpreadPage.png` 从 `docs/art/m4/Codex/` 复制到 `Content/UI/`（A 不碰这张）；②**三态核对**：读 `CodexPlayer.Reveal`/`IsVisible`，加调试器动作"图录：按当前进度列各章 隐藏/待解锁/已解锁 页数"，对照 `r4-codex.md` 第 1 节三条规则；按"教徒前应看不到月总、四柱、星核晶三页"逐页核；`guide.glossary` 一次浮出太多页的问题照 `r4-codex.md` 的建议改正文；③**字体与缩放**：研究桌、字形装配（`Content/Glyphs/UI/**`）的文字改整数缩放、行高取整、落点取整，用 `UiDraw.Text` 现成的取整；④**重叠审计**：codex、研究桌、字形装配、洞见 HUD、灵气 HUD 在 1366×768 与 1920×1080 两个尺寸下逐面板按"坐标算一遍"核，列出越界与重叠；悬停小卡不被屏幕边缘裁；⑤洞见 HUD：位置现在写死在顶部正中（`Content/Research/Insight/**`），改成按屏幕宽的比例算，避免和别的 HUD 重叠；不加配置项（`ArcaneClientConfig` 归 D）；若 A 的审计确认 `InsightEye.png` 没接，就在这里接图；⑥`tools/codex_check.py`：补查 `Brief` 键；⑦新方块悬停行 240 Hz 复核（M4 的 6 种新方块） | 360 | 分支 `m5/b`，前缀 `M5-B：`，报告 `b.md`；合页在 1366×768 不越界；三态动作的输出与 `r4-codex.md` 规则一致；`codex_check.py` 0 ERROR 0 WARN；中英键集合一致 |
| **C 秘仪** | 独占 `Content/Ritual/**`。①**S4**（第 3.1 节）；②**S7**（第 3.2 节）；③**S13**：K1 部件（月总头/手/自由之眼、机械骷髅王手臂、世纪之花钩索、石巨人头拳）算进母体的 `ArcanaBossCap`；④**双镜 `SharedCap`**：先离线算 12% 是否成立，成立就把预算挪进导演弹幕；⑤**位置回拨守卫**：`MagnetChaosRite`、`RequiemSigil`、`SleepCloudProj`、`GearLockRuneProj`、`CounterKitRuntime`、`RainbowSlowGlobal`、`BindRite`、`DomainRite`、`AnchorRite`（后三者 M4 已改，核对即可）。先读"每端各算"的注释再决定，不盲加；⑥**镇印事件结束即撤**：`WardSystem` 加"事件结束即撤"，炉心、磁乱改用它（t5a shortcut 1）；⑦**克制估算数集中表**：`docs/dev/m5/c-balance.md`，每个秘仪一行（M1–M4 的秘仪，四柱四行、通用四式各按一行算；数值、窗口、估算来源、离线能否核、手测看什么）；⑧`tools/rite_matrix` 加 S4 的格并重跑；⑨M5 的所有改动对应的图录页（`CodexData.*Arcana*.cs`）数字同改 | 420 | 分支 `m5/c`，前缀 `M5-C：`，报告 `c.md`；矩阵 0 ✗；S4 验收见第 3.1 节；S7 验收见第 3.2 节；每个守卫改动写"为什么对"一句；`c-balance.md` 每个秘仪都有一行 |
| **D 字形、书与世界数值联机** | 独占 `Content/Glyphs/*.cs`（不含 `UI/`）、`Common/Casting/**`、`Content/Inlay/**`、`Content/Alchemy/**`、`Content/Mana/**`、`Content/Accessories/**`、`Content/Potions2/**`、`Content/Npcs/**`、`Content/World/**`、`Common/Players/**`、`Common/Aura/**`、`Common/Data/**`、`Common/Aspects/**`、`Common/Save/**`、`Common/World/**`、`Common/Npcs/**`、`Common/Configs/**`。①**离线计算器**：新 `tools/balance_check/`（`dotnet` 控制台，读 `SpellBalance`、`ArcaneZones`、`ArcaneLimits`、`BindingStage` 的常量，重算 m3-systems 5.4 三张表、m4-systems 11.1 区合计、吞池 35% 相乘合成、装备区 18.5% ≤ 20%）；输出 `docs/dev/m5/d-balance-table.md`，设计值对不上的格标 ✗；②**DPS 记录动作**：调试器"木人记录"：召木人（`TargetDummy`）、记 10/60 秒伤害、对锚点打勾；③**数值变更**：只对 ✗ 超过 ±15% 的格改常量；"估算数"集中成表 `d-estimates.md`（钩索 0.8、潮怪、生物权重、深池环、釜容量、点金耗律、`ClassAScale`、池心坠、星蚀 3.6、逆时、`NextBool(3)` 等）；④**位置回拨守卫**：`GlyphChill`、`GlyphHexes`、`GlyphHexesM3`、`GlyphReactions`、`AbyssBand`；⑤`InlayWorld.ServerTake` 顺序（M3 S1）；⑥联机一句话审计：新系统逐个写"谁算数、谁同步"，对照 m4-systems 第 12 节找出差异；⑦终极冷却是否存档、虚步落点的手测提示 | 420 | 分支 `m5/d`，前缀 `M5-D：`，报告 `d.md`；计算器输出表 ✗ 为 0 或每格有"不改的理由"；每个常量改动写变更行；`ArcaneZones` 五张表无变动（除非有 ±15% 的 ✗） |
| **HT 手测清单** | **只写文档**：`docs/dev/m5/handtest.md`，按第 5 节的结构。读全部来源（第 5.1 节），去重，按游戏进度排，标 ★，每条带调试器捷径、预期、出处。不改代码，不编译 | 150 | 分支 `m5/ht`（只含这一个文件），前缀 `M5-HT：`；第 5.4 节的验收 |

### 2.4 文件归属（T1 期间）

| 文件或目录 | 唯一拥有者 |
|---|---|
| `Content/**/*.png`（只限第 4 节清单与审计加入清单的图）、`docs/art/**`、`tools/art/**`、`tools/gen_placeholders.py` | A |
| `Content/UI/PillarSpreadPage.png` | B（A 不碰） |
| `Content/Codex/**`（`CodexData.*Arcana*.cs` 除外）、`Content/Research/**`、`Content/Glyphs/UI/**`、`Content/UI/**`（图除外）、`Common/UiKit.cs`、`Common/ArcaneUi.cs`、`Common/FrameClock.cs`、`Common/HoverLine.cs`、`Common/F1Text.cs`、`tools/codex_check.py` | B |
| `Content/Ritual/**`、`Content/Codex/CodexData.*Arcana*.cs`（命名以 `git ls-files` 为准【待核】）、`Common/BossFight.cs`、`Common/Net/**`、`tools/rite_matrix/**` | C |
| `Content/Glyphs/*.cs`、`Common/Casting/**`、`Content/Inlay/**`、`Content/Alchemy/**`、`Content/Mana/**`、`Content/Accessories/**`、`Content/Potions2/**`、`Content/Npcs/**`、`Content/World/**`、`Common/Players/**`、`Common/Aura/**`、`Common/Data/**`、`Common/Aspects/**`、`Common/Save/**`、`Common/World/**`、`Common/Npcs/**`、`Common/Configs/**`、新 `tools/balance_check/**` | D |
| `docs/dev/m5/handtest.md` | HT |
| 主 hjson（`Mods.ArcaneResonance.hjson`）、`Codex.hjson`、`Content/Debug/**`（各组用 `RegisterAction` 在自己目录登记）、`build.txt`、`.csproj`、`docs/design/**`、`docs/dev/m5/` 下除各组自己报告之外的文件 | 集成者 |
| 本地化文件 | 跟着引用它的代码目录走；同一文件两组都要改，先报 `question` |

第二波的归属见 2.6。`Common/Fx/**`、`Content/Glyphs/Fx/**`（只有图）T1 期间**没人动**，留给 E。

### 2.5 T2 集成（集成者，main，预计 150 分钟）

| 步 | 内容 |
|---|---|
| 1 | 按 C → D → B → A → HT 顺序 `--no-ff` 合并（C 先，因为 S4 改了网络消息；A、HT 不碰代码，最后）；每合一个编译一次 |
| 2 | 语言文件：每份 hjson 中英键集合比对；`codex_check.py`；`tools/rite_matrix`；`tools/balance_check` 跑一遍，✗ 应为 0 |
| 3 | 落实各组"需集成"：主 hjson 键、调试器动作入口核对（每组的"手测怎么看"在合并后的调试器里都有入口） |
| 4 | 缺图核对：对照 `a.md` 的清单，核 `Content/` 里文件名 |
| 5 | 打包，核对 `Mods\ArcaneResonance.tmod` 时间戳；`Mods\` 里不留分支 tmod；写 `docs/dev/m5/t2-integrate.md` |

### 2.6 T3 第二波（2 组，在 T2 之后；会编译）

| 组 | 范围 | 独占 | 预算（分钟） | 验收 |
|---|---|---|---|---|
| **E 特效性能** | ①**耗时计数**：新 `Common/Fx/PerfProbe.cs`（`Stopwatch` 按系统累计，默认关；调试器动作"性能：开始/打印前 10"）；挂在逐刻跑的系统上：灵气格更新、不谐扩散、调律塔网、`SigilSystem` 扫描、`CounterLinkSync`、洞见幻觉、四类弹幕绘制；②**S3**：射线、环绕、使灵的 `PreDraw` 按 `FxQuality` 减层（低档层数减半、中档 ×0.75，高档不变【估算】）；③`SkyRiteSystem.CountMeteorite` 改成只数一遍或只数落点附近（t2-d shortcut）；④粒子上限：`FxQuality.Particles` 各档的总数硬顶（低 / 中 / 高 / 极高各一个数，写进变更表）；⑤`Draw` 里不推进状态的复核（M3 r4-frametime 清单对 M4 新文件重跑一遍：M4 新增的弹幕、方块、HUD） | `Common/Fx/**`；`Content/Glyphs/*.cs` 与 `Content/Ritual/**` 与 `Content/World/**` 里的 `PreDraw`/`Draw` 方法（**只许改绘制方法与 `FxQuality` 读点**，T1 的组已合并，没有并发） | 240 | 分支 `m5/e`，前缀 `M5-E：`，报告 `e.md`；计数器关着时零开销（一个静态 bool）；低档下三类弹幕层数符合表；`Draw` 不推进状态 |
| **F `Mod.Call`** | 第 7 节 P4 的 4 条命令；新 `Common/Api/**`；`ArcaneResonance.cs` 里 `Call` 重写；`docs/dev/m5/modcall.md`（命令、参数类型、返回值、调用时机、示例）；一个调试器动作"Mod.Call 自测"用样例数据各调一次；入参校验：类型、范围、id 存在、重复登记，错误一律返回 `false` 或错误串，不抛异常 | `Common/Api/**`、`ArcaneResonance.cs`、`docs/dev/m5/modcall.md` | 180 | 分支 `m5/f`，前缀 `M5-F：`，报告 `f.md`；坏参数 12 种各一个自测；登记的签名能被 `Signatures.Match` 用上（用调试器桩验）；不读不写 Calamity |

E 与 F 互不碰文件，可并行；它们的合并只由集成者做。

### 2.7 T4 集成（集成者，预计 90 分钟）

合并 E、F；编译；矩阵、`codex_check.py`、`balance_check`；把 E 的耗时计数和 F 的自测并进手测清单（`handtest.md` 第 11 段）；`docs/design/chosen-design.md` 11.1 的 M5 行回写实际做了什么；`docs/dev/m4/plan.md` 不动；打包；`docs/dev/m5/t4-integrate.md`。

### 2.8 T5 只读评审、T6 修复与推送

| 轮 | 内容 | 预算（分钟） |
|---|---|---|
| T5 | 1 个只读 worker：①S4、S7 实现对照第 3 节的验收；②所有数值变更表（A–F）逐行核：旧值→新值是否被设计允许，图录文字是否同改；③位置回拨守卫逐个看"每端各算"的注释有没有被误删；④`Mod.Call` 入参校验；⑤`PerfProbe` 关闭时零开销；⑥编码（新增与改动的 `.cs/.hjson/.md` 裸 LF 0、BOM 状态不变；`tools/art/*.py` 全 CRLF）；⑦`handtest.md` 与各报告"手测怎么看"互相对得上（每条捷径在调试器里真有）；⑧**M4 评审没读的部分**：Duke、Empress、Golem、Frost、Martian 的 `*Rite.cs`/`*Proj.cs`、星核晶、以太、立枢、天穹仪式三条、洞见幻觉绘制、镶嵌 U11（M4 review 第 4 节列为"未细读"）。报告 `docs/dev/m5/t5-review.md`，分"必改/建议" | 150 |
| T6 | 集成者修必改；更新 `handtest.md`；打包；`git push origin main:dev`（快进） | 120 |

---

## 3. 两个设计问题

### 3.1 S4：余烬从哪来（待定问题 P1，推荐 B）

**现状**（读 `PillarSigils.cs:62-73`）：`PillarSigilBase.Shoot` 在使用者客户端发余烬，条件只有 `NPC.LunarApocalypseIsUp`；不看这一发对准了哪根柱、有没有克制到、是不是残印。所以月亮事件里随便做四个四柱秘印，甚至四个都是同一行、都朝空地放，就能凑齐四枚余烬去换天穹封印。设计 10.1 写的就是"不管有没有克制"，所以这是设计问题，不是实现错误。

**选项**

| 选项 | 做法 | 优点 | 缺点 |
|---|---|---|---|
| A 不改 | 现状 | 零成本 | 月亮事件里四个任意秘印凑满，"柱还在时你确实来过"的原意落空 |
| **B 推荐** | 服务器（或单机）在秘印施放处理里判：这一发的准星对准的柱（`SigilSystem.NearestPillar`）**类型等于这个秘印的行**，且柱活着、事件在进行，就给这个玩家这一行的余烬；每人每行每次事件一枚；**残印也给**（不卡死，M4 plan 风险 10 已定）；不要求克制成功 | 堵住"任意四个"和"四个同一行"；不依赖克制成功，所以柱已被别人克制过也能拿；四种秘印都要做，四根柱都要走到 | 要新增一条网络消息（服务器→使用者客户端，发余烬）；要在已有处理函数里多一次判断 |
| C 只在真克制时给 | `SigilSystem.PillarCounterApplied`（`:260`）触发时发 | 最严 | 每根柱每次事件只能克制一次，别人先克制就没你的；残印拿不到，门链会被卡死 |

**B 的细节**（数字都是定死的，不是估算）：

| 项 | 值 |
|---|---|
| 判定位置 | 服务器或单机，在 `RegisterPillarCast` 登记的处理函数里（`SigilSystem.cs:208-211`、`:275-282`），**在** `TryApplyPillar` 之前或之后都行，与它的结果无关 |
| 条件 | `NPC.LunarApocalypseIsUp`；`NearestPillar(player, CastAim)` 非空且类型与这个秘印的行相同；这个玩家本次事件还没拿过这一行 |
| 配额 | 每人每行每次事件 1 枚；记账键 `(玩家名, 行)`，事件结束（`!LunarApocalypseIsUp`）清空；用玩家名不用槽位（重连后槽位会变，M4 review-fix S2 同理） |
| 发放 | 单机：直接 `QuickSpawnItem`。联机：服务器发 `ArcanaMsg.Event` 的新子类型 `EmberGrant`（行号 1 字节）给使用者客户端，客户端 `QuickSpawnItem`。本 mod 不是 SSC，服务器改不了客户端背包，沿用 `ClientRefunds` 的"服务器判、客户端执行"模型 |
| 背包已有 | 客户端发放前查背包（不含存钱罐）已有同行余烬就不再发（余烬 `maxStack 1`，一次一个） |
| 提示 | 没对准柱：灰字"这一发没有对准对应的柱，没有余烬"；已拿过：灰字"这根柱的余烬已经在你手里"；事件外：沿用现有"柱不在" |
| 去掉 | `PillarSigils.cs:66-71` 的客户端发放整段 |
| 联机一句话 | 服务器判定并记账，使用者客户端领取，别的客户端不参与 |

**验收**：①调试器单人开月亮事件，做四行秘印，各对准对应柱放，得 4 枚；②四个都对准同一根柱，只得 1 枚；③朝空地放，0 枚，有提示；④同一人同一行放两次，第二次无余烬；⑤残印放对柱，有余烬；⑥事件结束后再开，重新可拿；⑦联机：第二个客户端中途进服后放，余烬出现在**它**的背包，不在主机背包；⑧`tools/rite_matrix` 加一格"四行各对准错的柱"，不发。

### 3.2 S7：克制窗口在射线出现前冻结（待定问题 P2，推荐做）

**现状**：M4 评审把 `CounterTicks` 从 40 秒放到 60 秒（`SkySealRite.cs:70`），"射线出现前不倒计时"没做，原因是怕写不好会让克制永不过期（`review-fix.md` 第 2 节第 2 条）。60 秒是否够，没有实测。

**选项**

| 选项 | 做法 | 缺点 |
|---|---|---|
| a 不改 | 60 秒 | 头在别的攻击、自由之眼都还没出时，克制白白过期并进入适应 |
| **b 推荐** | 克制减益在**第一束射线出现前**冻结，**最长 180 秒**封顶；射线一出现，`SlowOneRay` 照旧摘掉核心和所有部件上的减益（`SkySealRite.cs:152-169`），冻结自然结束 | 多约 40 行；需要一个 `GlobalNPC` |
| c 改成按射线数计 | 减益不设时长，只摘一次 | 永不过期的风险，不接受 |

**b 的做法**：新 `SkySealHold : GlobalNPC`（放 `Content/Ritual/Arcana/SkySeal/`），只在服务器或单机的 `PostAI` 里跑：核心身上有 `SkySealDebuff` 且已冻结滴答数 < `HoldCapTicks`（`180 * 60`）时，把核心与各部件（`CounterLinks.IsPartOf`）上这个减益的 `buffTime` 写回 `CounterTicks`，并给这个核心的冻结计数 +1；达到封顶后不再写回，减益按原来的 60 秒走完。冻结计数按核心 `whoAmI` 记，核心死亡或事件结束清掉。**不改 NPC 的 `ai[]`**。

| 项 | 值 |
|---|---|
| 克制时长（冻结前） | 60 秒（专家 48、大师 39，随难度比例，沿用） |
| 冻结封顶 | 180 秒（专家、大师同比例缩，沿用 `CounterTicks` 的难度换算） |
| 结束条件 | 射线出现（`SlowOneRay` 摘掉减益），或封顶后再走完 60 秒，或核心死亡 |
| 联机一句话 | 服务器算冻结，客户端不参与；客户端本地减益倒计时的显示可能比服务器短，不影响效果（效果在服务器的弹幕生成里） |

**图录与 tooltip**：`arcana.skyseal` 页中英文那句"60 秒（专家 48、大师 39）"改成"射线出现前不计时，最多再等 3 分钟"【文字以 C 组为准，照 `copy-style.md`】。

**验收**：①调试器放天穹封印后什么射线都不触发，等 70 秒：减益还在；②等到 180 秒再多 60 秒：减益消失；③中途头放射线：下一束变慢、减益立即摘除；④核心被打死：冻结表清空；⑤联机：客户端的 NPC 上看到减益在，但没有效果差异。

### 3.3 四柱合页界面（B 组）

| 项 | 做法 |
|---|---|
| 位置 | 图录里 `arcana.pillar` 页上一个"合页"按钮（或关键词链接），打开一页 560×400 的专页，底图 `PillarSpreadPage.png`（四角各一颗柱色菱形宝石，没有文字、圆圈和连线，M4 manifest 已按用户规矩画好） |
| 画什么 | 代码画：四根柱各一个圆圈（共 4 个，放在四角宝石旁），每个圆圈里放对应秘印的图标；圆圈之间连到中央的"天穹封印"圆圈（共 1 个，所以一共 5 个圆圈，4 条线）；每个圆圈悬停出小卡：秘印名、魔素对（日耀 火·律、星旋 风·律、星云 乱·虚、星尘 律·虚）、余烬状态（未得/已得，读本人 `ModPlayer`，S4 的新记账不进存档，读背包里是否有余烬）、克制效果一句 |
| 三态 | 余烬未得＝灰；已得＝亮；天穹封印圆圈在四枚齐全前为"待解锁"灰态（沿用 `CodexPlayer` 三态） |
| 参考 | 同目录的 `CodexSynthesisTreeView.cs`（合成树页，同样 560×400 底图、代码画圆圈）；字体缩放 1，落点取整 |
| 联机 | 纯本机界面，不同步 |
| 不做 | 不画柱的血条或护盾值（那是 `Boss` 战里的信息，图录不读世界状态） |

---

## 4. 美术清单与做法

### 4.1 清单

| # | 文件（当前路径） | 现状 | 要求 |
|---|---|---|---|
| 1 | `Content/Ritual/Arcana/BasicBind/BindDebuff.png` | 359 字节，通用领域图标副本 | 32×32 黑框 buff 图标；主题"封锁"：一把锁被锁链缠住，铁蓝；与 `SkySealDebuff` 同一套 buff 图标画法 |
| 2 | `Content/Ritual/Arcana/BasicAnchor/AnchorDebuff.png` | 359 字节，占位 | 32×32 黑框 buff 图标；主题"锚定"：一只下沉的船锚，深海蓝绿；与秘印图 `GenericAnchorSigil` 同色系 |
| 3 | `Content/World/Nodes/LeyPliers.png`（40×28） | 美术自评"像两把交叉的工具，钳口与手柄区别不够" | 钳口、枢轴、手柄三段分明；钳口镶青色晶尖；1 倍下一眼是"钳" |
| 4 | `Content/Ritual/Arcana/BasicMirror/GenericMirrorSigil.png`（30×30） | 美术自评"银白底上手镜，斜光不明确，1 倍像一团白" | 镜框与镜面有明显的深浅差；斜光至少 2 条，位置明确；底色不要接近白 |
| 5 | `Content/Ritual/Arcana/PillarResonance/PillarNebulaSigil.png`（30×30） | 美术自评"粉紫云团偏圆润、结构少，不如另外三根柱利落" | 与日耀（太阳盘+光芒）、星旋（螺线）、星尘（十字星）同一水准：云团要有明确的轮廓分层和 3 点以上星点；1 倍下与另三种分得开 |
| 6 | `Content/Ritual/Arcana/PillarResonance/EmberNebula.png`（26×26） | 同上 | 与另三枚余烬（火苗、螺旋环、四芒星）风格一致，粉紫云团有结构 |
| 7 | `Content/Glyphs/Fx/UltNebulaProj.png`（40×40） | 同上 | 吸拢后炸开的云团弹体；与另三个终极弹体分得开 |
| 8 | `Content/UI/PillarSpreadPage.png`（B 组复制自 `docs/art/m4/Codex/`） | 已按规矩画好 | A 只在 B 提出版式调整时出一版；默认不动 |

### 4.2 画之前的做法（用户硬规矩：先上网找参考，量比例，再画，不凭想象）

每张图按这五步，写进 `docs/art/m5/refs.md`（每张一节）：

1. **找参考**：用 `tools/art/fetch_refs.py`、`analyze_refs.py` 现成脚本，从 Terraria 官方 wiki（terraria.wiki.gg）和精灵图站取同类原版图。候选参考【待核，找不到就换同类】：1 的锁与锁链（原版"锁箱""血月钥匙"类）；2 的船锚（原版"锚"类家具与海盗装饰）；3 的钳（原版"电线切割器"、"扳手"、"促动器"工具图的钳头比例，另找真实钳的照片取钳口:手柄长度比）；4 的手镜（原版"魔镜"、"冰雪魔镜"、"手机"的镜面比例与高光写法）；5–7 的星云（星云碎片、星云柱的美术图、星云烈焰、星云奥秘的粉紫分层写法）。
2. **量比例**：每张写一行表：长宽比、主体占画布比、轮廓分段（例如钳：钳口 : 枢轴 : 手柄 ≈ x : y : z）、颜色数、高光位置。量法用 `analyze_refs.py` 或 `before_after.py`，数字进表。
3. **画**：载入 `terraria-pixel-art` 技能与 `docs/art/pixel-guide.md`；1 美术像素＝2×2 贴图像素；alpha 只用 0/255；光从左上；描边用材质最暗色；每张颜色数 ≤ 20。字符网格手画，不凭生成。
4. **自检**：与原版同类并排，天空与夜晚两种底，2 倍与 1 倍各看一次；觉得丑就重画，**每张最多 3 轮**，仍不满意就在报告里写"最不满意的 2 张"，不无限返工。
5. **交付**：新旧并排对比图 `docs/art/preview/m5-full.png`，和参考图、比例表放同一份 `refs.md`。用户最终手测时能在游戏里看到，也能在这张图里先看。

### 4.3 审计后可能追加的图（A 组第 1 步定，不预先承诺）

| 候选 | 来源 | 默认 |
|---|---|---|
| 天穹药剂的 buff 图标（现借用护心图标） | t2-c shortcut 6 | 追加 |
| 终极字形物品图（现用符文帧加光晕画） | t2-b shortcut | 追加（4 张） |
| `GlyphRunes.png` 第 41–51 帧（t2-b 写"脚本占位"，M4 art 已出 `GlyphRunes_M4.png`，是否已并入未核） | t2-b、manifest | 先核，已并入则不动 |
| `InsightEye.png`、幻觉人影 2 张、`FlowRunes.png`（美术有，t2-a 写"代码没用"） | t2-a shortcut、t3-integrate 缺图清单 A 类 | 只列清单，接图的代码改动交 B 组（`Content/Research/Insight/**`） |
| 学者、女巫坐下与攻击帧 | M2 plan 4.6 | 先核是否已补；没补则追加，预算内做不完就列入"没做" |
| 贤者之釜方块动画 | t3-integrate 写"4 帧 12 刻一帧，不随魔素量变化" | 不做 |

A 组预算 300 分钟含上表追加项的审计，追加项总数超过 6 张就停在 6 张，其余写进报告"没做"。

---

## 5. 统一手测清单的计划（`docs/dev/m5/handtest.md`）

### 5.1 来源（HT 组要读全）

| 期 | 来源 |
|---|---|
| M1 | `docs/dev/m1/m1-8-review-fix.md` 第 5 节（M1 手测至今没做，2026-12-01 状态仍待测） |
| M1＋M2 | `docs/dev/m2/m2-8-review-fix.md` 第 3 节（已并入 `m3-handtest.md` B3，核对是否齐） |
| M3 | `docs/dev/m3/m3-handtest.md`（83 条，含调试器捷径表） |
| M4 | `docs/dev/m4/review.md` 第 3 节（22 条）；`t1-slice.md` 第 6 节；`t2-a` 第 7 节、`t2-b` 第 4 节、`t2-c` 第 8 节、`t2-d` 第 6 节、`t2-e` 第 7 节、`t2-f` 第 4 节；`t3-integrate-2.md` 第 8 节；`t4-a`（段名以文件为准）、`t4-b` 第 5 节、`t4-integrate` 第 7 节；`t5a` 第 2 节、`t5-bc` 第 8 节、`t5-integrate` 第 6 节；`review-fix.md` 第 6 节（没验项）；`t3-integrate`、`t4-integrate` 的"没查"节 |
| M5 | A–F 各组报告的"手测怎么看"；本计划第 3 节两个设计问题的验收 |

### 5.2 排序规则

按**游戏进度**排成 12 段；每段内先 ★ 后非 ★；联机、英文、240 Hz 不混在段里，各自成段，段内条目标出"在第几段的游戏状态下做"。

| 段 | 进度 | 内容 |
|---|---|---|
| 0 | 准备 | 包校验（`Mods\` 只有一个 tmod）、开 `DebugTools`、两个客户端怎么起、Calamity 共存要不要开（可选）、存档备份 |
| 1 | 开局到史莱姆王前 | M1 底座：观测棱镜、研究桌、字形书、陶锅、祈雨、重山印 |
| 2 | 克眼 | 镜光帷幕、字形链 |
| 3 | 邪恶 Boss、蜂王、骷髅王、巨鹿 | M2 秘仪 |
| 4 | 肉山 | 镇渊钉、净化、不谐扩散、爆发类 |
| 5 | 机械 Boss、世纪花前 | M3 前半：装订仪式、镶嵌、锈蚀雨、齿轮卡锁、碎晶 |
| 6 | 世纪之花后、事件 | M3 后半：调律塔、林地、不谐潮、海盗、日食、旧日军团 |
| 7 | 石巨人、公爵、女皇 | M4 T4 批：古砖密令、静风咒、暮帘 |
| 8 | 教徒后 | 真名点唱、洞见与禁忌字形、终极字形、吞池、星核晶、贤者之釜、节点移植、立枢与天穹仪式 |
| 9 | 南瓜月、霜月、火星 | 湿木咒、炉心、磁乱结界、通用四式 |
| 10 | 月亮事件到月总 | 四柱、**S4**、天穹封印、**S7**、四柱合页界面 |
| 11 | 跨系统 | 图录三态与字体、界面重叠（1366×768 与 1920×1080）、240 Hz、特效三档、存读档、**联机段**（两个客户端，一个中途进服）、**英文段**、性能计数器、`Mod.Call` 自测、Calamity 共存 |

### 5.3 每条的格式

`编号 H<段>-<序>｜★｜前置（调试器动作的原名，见 `m3-handtest.md` A 节与各组"全套"）｜做什么｜预期（写数）｜【联机】/【英】｜出处（旧编号）`。出处必填，用来反查旧文档。

★ 的判据（从高到低）：①从未进过游戏、链路最长的主链（天穹封印、星核、四柱、真名点唱）；②联机；③存档与旧档；④数值估算（"几乎没少就调"类）；⑤观感。其余不标。

规模【估算】：去重后约 120 条，★ 约 45 条；★ 平均 3 分钟，全表平均 3 分钟，★ 约 2.5 小时，全表约 6 小时。HT 组在文末写一个"只有 90 分钟时测哪 20 条"的最小集。

### 5.4 HT 组验收

1. 来源表第 5.1 节每份文档在 `handtest.md` 文末"出处覆盖表"里有一行，写"收进几条、舍几条、舍的理由"。
2. 无重复条目（同一件事只留一条，出处里列全部旧编号）。
3. 每条的调试器动作名在代码里真有（`rg "RegisterAction"` 或读 `m3-handtest.md` A 节），查不到的写"需 M5-X 组新增"并指向组。
4. M5 的新条目（S4、S7、合页、`Mod.Call`、性能计数器）由集成者在 T2、T4 并入，HT 组留好空位和格式。
5. 编码：UTF-8 无 BOM、CRLF。

---

## 6. 风险

| # | 风险 | 影响 | 对策 |
|---|---|---|---|
| 1 | **整个 M5 没有进游戏**：平衡、性能、联机、观感都靠读码和离线计算 | 调数调错，或"修"出新问题 | 数值改动只在离线表偏离 ±15% 时才做；每个改动留变更行与手测条目；T5 评审逐行核变更表；不加玩法 |
| 2 | 美术"丑"没有判据 | 重画 3 轮仍不满意 | 每张最多 3 轮；对比图与参考比例表同交；最不满意的 2 张进报告；用户手测时一次性看 |
| 3 | S4 加了一条网络消息 | 联机里余烬丢或重复 | 服务器记账键用玩家名；客户端发放前查背包；矩阵加格；手测联机段专列 |
| 4 | S7 的冻结写回 `buffTime` | 减益永不过期、或与 `CounterLinkSync` 每 10 刻补减益互相打架 | 封顶 180 秒；只在服务器写；射线一出现 `SlowOneRay` 摘除一切；验收 ①–⑤ |
| 5 | 位置回拨守卫改了 20 来处老代码，有的注释写"每端各算"是有意的 | 误改后联机里怪抖动或位置不同步 | 逐个先读注释；`MagnetChaosRite`、`RainbowSlowGlobal` 默认不改；改的每一处写"为什么对"；T5 逐个核注释未被误删 |
| 6 | `Mod.Call` 是对外接口，参数来自别的 mod | 坏参数让本 mod 崩 | 全部入参校验，返回 `false`，不抛；12 种坏参数自测 |
| 7 | 5 组并行、3 组编译 | 内存与 `Mods\` 里分支 tmod 污染 | 同一时刻一个编译；末级目录必须叫 `ArcaneResonance`；T2 核 `Mods\` 与 `enabled.json` |
| 8 | 本地化文件被两组都要改 | 合并冲突 | 归属跟着代码目录走；争议先报 `question`；各组只用自己的 `M5<字母>` 新文件 |
| 9 | 图录数字与代码常量不同步 | 图录说谎（M3 评审出过） | 规则：改常量与改图录同提交；T5 评审抽查全部变更行 |
| 10 | 执行策略拦脚本 | 编译与打包不走锁脚本 | 不绕过；按 2.1 手动流程；`Mods\` 手查 |
| 11 | 手测清单太长 | 用户测不完 | 12 段、★ 优先、90 分钟最小集；每条带捷径 |
| 12 | 范围蔓延 | 变成新一期 | 2.1 "不加玩法"；超 50% 预算报 `question`；新想法进报告"建议" |

---

## 7. 待定问题（全部按推荐默认推进，不问用户；只有用户在最终手测后推翻才改）

| # | 问题 | 选项 | 推荐默认与理由 |
|---|---|---|---|
| P1 | **S4** 余烬来源 | A 不改 / **B 服务器按"对准对应柱"发（每人每行每次事件 1 枚，残印也给）** / C 只在真克制时给 | **B**。堵住"任意四个秘印凑满"，又不卡死残印玩家；C 会让柱被别人先克制后你拿不到。细节第 3.1 节 |
| P2 | **S7** 射线出现前不倒计时 | a 不改（60 秒） / **b 冻结到第一束射线，最长 180 秒** / c 无限 | **b**。克制白白过期的代价是整个 Boss 战的核心机制失效；b 有封顶不会永不过期；约 40 行。细节第 3.2 节 |
| P3 | 四柱合页的形态 | **图录内的专页，由 `arcana.pillar` 进入，按 `CodexSynthesisTreeView` 的做法** / 独立窗口 / 不做 | **图录专页**。与合成树页同底图尺寸，M4 底图已按此画；独立窗口要新面板和新输入处理，重叠风险更大 |
| P4 | `Mod.Call` 的命令范围 | **4 条**（`Version`、`RegisterAspects`、`RegisterSignature`、`RegisterBossClue`）/ 更多 / 只有 `Version` | **4 条**。chosen-design 11.1 点名"让别的 mod 登记签名"；`RegisterAspects(kind, type, aspectIds[])` 让别的 mod 的物品、NPC、方块带魔素；`RegisterSignature(npcType, aspectIds[], form, buffType, ticks)` 登记克制，效果由对方 mod 自己的减益实现；`RegisterBossClue(npcType, aspectId)` 登记扫描线索。读接口（取阶段、魔素 id）不做，没人要 |
| P5 | Calamity 兼容 | **不加代码依赖，只做共存手测** / 弱引用读 Boss 旗标当可选研究钥匙 | **不加依赖**。仓库里没有 Calamity 引用；candidates.md 里这条标【未核实对方 API】；要先拿到对方程序集再核，几十分钟起步且一旦 API 变就要跟；`Mod.Call` 已让对方补丁 mod 自己接。手测加一条"和 Calamity 一起加载不崩、阶段上限仍按原版旗标" |
| P6 | 契约召唤、世界壁符文 | **不做** / 做 | **不做**。chosen-design 11.3 的第 1 项，省约 3 周；"可选"项 |
| P7 | `tools/art/*.py` 换行方向 | **统一 CRLF** / 统一 LF | **CRLF**。现状 CRLF 29 个、LF 19 个、混合 1 个（`tools/gen_placeholders.py`）；项目规则新 `.cs/.hjson/.md` 都是 CRLF；仓库 `core.autocrlf=true`。注意：M3 T7 S12 曾把 `m3r3_tuning.py` 改成 LF"与该目录其它脚本一致"，当时 `m3r3_*` 系列是 LF，这次统一方向与之相反，需要在 A 组报告里写明 |
| P8 | 字体 | **不换字体**（R4 已把 `MouseText` 位图字改整数缩放与取整落点） / 换字体 | **不换**。换要自带字库，包体涨，中英覆盖和 tML 加载要验证；先看用户手测后字形是否仍"粗细不均"，再决定是否开新项 |
| P9 | 数值变更门槛 | **偏离设计锚点 ±15% 才改** / 凡"估算"数都按直觉调 | **±15%**。没有实机数据，不凭感觉调；估算数只集中成表（`c-balance.md`、`d-estimates.md`），留给用户手测后一次定 |
| P10 | 性能目标 | **FxQuality 中档下单系统每刻 ≤ 0.3 ms（`PerfProbe` 读数）；总帧时间不高于 M3 基线** / 不设目标 | **设**，数字是【估算】，没有 M3 基线的实测数据，E 组先出读数再回写。读数超目标的先降档位层数，不删特效（用户明确要特效炫） |
| P11 | M5 加不加新内容 | **不加** / 加 | **不加**。M5 只修、换、接 |
| P12 | 联机压力怎么测 | **两个客户端同机 + 8 只调试器怪 + 同时放秘印，手测** / 自动化 | **手测**。没有测试工程，也没有服务器无头跑法；写进手测第 11 段 |

---

## 8. 预算与时间线

### 8.1 每组预算（分钟）【估算】

| 轮 | 组 | 预算 | 能否并行 | 会不会编译 |
|---|---|---|---|---|
| T0 | 基线（集成者） | 30 | 否 | 是 |
| T1 | A 美术 | 300 | 与 B、C、D、HT 并行 | 否（只出图与脚本） |
| T1 | B 图录与界面 | 360 | 并行 | 是 |
| T1 | C 秘仪 | 420 | 并行 | 是 |
| T1 | D 字形、书与世界数值联机 | 420 | 并行 | 是 |
| T1 | HT 手测清单 | 150 | 并行 | 否 |
| T2 | 集成第一波 | 150 | 否 | 是 |
| T3 | E 特效性能 | 240 | 与 F 并行 | 是 |
| T3 | F `Mod.Call` | 180 | 并行 | 是 |
| T4 | 集成第二波 | 90 | 否 | 是 |
| T5 | 只读评审 | 150 | 否 | 否 |
| T6 | 修复、打包、推送 | 120 | 否 | 是 |
| 合计 | | **2 610**（约 43.5 小时） | | |

### 8.2 墙钟

| 段 | 墙钟（分钟） |
|---|---|
| T0 | 30 |
| T1（取最长的 C、D） | 420 |
| T2 | 150 |
| T3（取最长的 E） | 240 |
| T4 | 90 |
| T5 | 150 |
| T6 | 120 |
| 合计 | **1 200**（约 20 小时） |

可压缩的地方：A、HT 不占编译，可以更早收；E、F 若 T1 的 C、D 合并得早，可以在 B 或 A 还没合时就开（它们不碰 A、B、HT 的文件）；T5 评审可以在 T4 集成时先读已合并的 T2 部分。

### 8.3 与 M4 的比例

M4 计划约 55 小时墙钟、91.5 小时 worker。M5 按 20 小时、43.5 小时算，约为 M4 的三分之一到一半，因为没有新系统、没有新秘仪，只有修、换、接。这是推算，M3、M4 没有可校准的"打磨类任务"实际耗时数据。

---

## 没做、没查

- 没编译、没进游戏、没跑 `tools/rite_matrix`、没跑 `codex_check.py`；第 0 节的"全仓 386 个 `.cs`、318 张 `.png`"和"`Mod.Call`、Calamity 无引用"是我这次在 main 上数的和 grep 的。
- 没有逐行读 `SigilSystem.cs`、`WardSystem`、`CodexPlayer`、`CodexSynthesisTreeView`、`InsightHud`、`PerfProbe` 相关的现有代码；第 2.3 节里对这些文件的描述来自 M3、M4 报告和我读到的 `PillarSigils.cs:30-110`、`SkySealRite.cs:55-175`、`SigilSystem.cs` 的 grep，行号标【待核】的以动手时为准。
- 第 4.2 节的参考图候选（锁、锚、钳、手镜、星云）是推荐，没有上网核对能否找到；A 组第一步就是核。
- 没读：M4 各 `t*-matrix.md`、`plan-review.md`、`m4-systems.md` 第 1–10 节（只读了 11 节）。
- 工时数字是估算，没有"打磨类"任务的实际数据。
