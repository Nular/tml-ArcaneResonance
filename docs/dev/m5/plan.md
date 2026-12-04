# M5 执行计划：打磨阶段

> 条目 it_c6b9e36e（初版 `42b7fde`），it_6922cffb（按 `docs/dev/m5/plan-review.md`〔main `3ab2ea5`〕修订：必改 1–10 全部落实，建议 1–13 全部采纳，待定问题定稿；逐条见第 9 节）。只写文档，不改代码，不建分支，不编译，不推送。
> 基线：main `55273bf`（M1–M4 全部完成，评审修复已合入，已推 dev）。
> 依据：`docs/design/chosen-design.md` 第 11.1 节 M5 行与 11.3 节；`docs/dev/m4/plan.md`（格式）；`docs/dev/m4/review.md`、`review-fix.md`；`docs/dev/m3/t6-review.md` 第 3.9 节、`t7-fix.md` 第 3 节；`docs/dev/m3/m3-handtest.md`；`docs/art/m4/manifest.md`；`docs/dev/m3/r4-codex.md`、`r4-frametime.md`；`docs/dev/m4/t0-base.md` 至 `t5-integrate.md` 各报告的 shortcut 清单；`docs/design/m3-systems.md` 5.4、`m4-systems.md` 11；`docs/dev/m5/plan-review.md`。
> 用户要求：M1–M5 做完后**一次性手测**，中途不停。所以本计划没有用户手测环节，拿不准的事按第 7 节**已定**的默认推进；最后交出统一手测清单（第 5 节）。
> 标注：**【估算】**＝时长、条数是估计；**【待核】**＝文件行号、原版机制、外部 mod 接口凭记忆或读报告得来，动手前先核。
> 修订标记：正文里 `[评审 必改N]`、`[评审 建议N]`、`[裁定]` 标出改动来源。
> 术语：轮次 **T0–T6**，分支前缀 `m5/`，提交前缀 `M5-<代号>：`。"余烬"＝共振余烬，"柱"＝天界柱。

目录：0 一页结论 ｜ 1 范围 ｜ 2 分组 ｜ 3 两个设计问题（S4、S7）与合页界面 ｜ 4 美术清单与做法 ｜ 5 统一手测清单的计划 ｜ 6 风险 ｜ 7 待定问题 ｜ 8 预算与时间线 ｜ 9 评审修订记录

---

## 0. 一页结论

| 项 | 结论 |
|---|---|
| M5 是什么 | 不加玩法，只做：补图、修界面、定两个设计问题、核数、修联机细节、调特效性能、开一个 `Mod.Call` 口、出统一手测清单。chosen-design 11.1 的 M5 行共 5 项，全部覆盖（第 1.1 节） |
| 已有的底子 | `Content/` 下 386 个 `.cs`、318 张 `.png`（全仓 457 个 `.cs`、656 张 `.png`，评审数）；`Common/Configs/` 有 `ArcaneClientConfig.cs`、`ArcaneServerConfig.cs`；`FrameClock`、`FxQuality`（已有 `Particles()`、`TrailLength()` 和各档粒子上限表）、`FxSafety` 已在；洞见 HUD、幻觉已读 `InsightEye`、`HallucinationFigureA`、`FlowRunes`；`RecipeReport`（调试器"报告会选哪条配方"）已在；`tools/rite_matrix` 90+ 格全 ✓ |
| 还没有的 | 仓库里**没有** `Mod.Call` 入口，也**没有**任何 Calamity 引用（`override object Call(`、`Calamity` 的 grep 都无结果，评审复核同）；四柱合页界面；`docs/dev/m5/` 之外的 M5 产物 |
| 分组 | T0 基线（集成者）→ **T1 第一波 4 个组**（A 美术〔Sonnet〕、B 图录与界面、C 秘仪、D 字形与世界数值联机）→ T2 集成（集成者，**含手测清单 240 分钟**）→ **T3 第二波 1 个会话**（E 特效性能后接 F `Mod.Call`）→ T4 集成 → **T5 两个只读评审**（T5a 读 M4 没读的部分、T5b 读 M5 变更）→ T6 修复、打包、推送。组之间按目录独占文件，共用文件只归一个组（第 2.4 节） |
| 两个设计问题 | **S4**（余烬来源）：改成**服务器按"这一发对准的那根柱"发**，行取自柱不取自物品，每人每柱每次事件一枚；C 组第一步先反编译核"柱事件能否重开"，核不到或不能就用放宽条件。**S7**（射线出现前不倒计时）：**做**，在 `CounterLinkSync` 里每刻给核心和部件的减益加 1 刻，冻结最多 180 秒，之后再走完剩余时间（第 3 节） |
| 美术 | 7 张要重画或补：`BindDebuff`、`AnchorDebuff`（占位）、`LeyPliers`、`GenericMirrorSigil`、星云一族 3 张（`PillarNebulaSigil`、`EmberNebula`、`UltNebulaProj`）；四柱合页底图已有，要接界面。**画之前先上网找参考并量比例**（第 4 节） |
| 手测 | 一份 `docs/dev/m5/handtest.md`，按游戏进度排成 13 段（联机独立成段），去重后约 150–200 条【估算】，★ 约 50–60 条先测；英文、240 Hz 各自成段（第 5 节） |
| 预算【估算】 | worker 时间约 **2 800 分钟（约 47 小时）**，墙钟约 **1 450 分钟（约 24 小时）**，不含用户手测（第 8 节） |
| 最大风险 | 所有改动都**没有进游戏的机会**：数值、性能、联机只能靠读码、离线重算和调试器给用户的手测造入口。离线计算器只能发现"常量与设计表抄写不一致"，**不是平衡实测**。对策是每个数值改动都写进变更表并设偏差门槛，每项都有手测条目（第 6 节） |

---

## 1. 范围

### 1.1 chosen-design 11.1 的 M5 行逐项

原文：平衡与实测（锚点 DPS、每个克制）、联机压力测试、特效性能调优、`Mod.Call` 接口（让别的 mod 登记签名）、Calamity 弱引用兼容；可选：契约召唤、世界壁符文。

| 原文 | 本计划怎么做 | 组 |
|---|---|---|
| 平衡与实测（锚点 DPS） | worker 不能进游戏，所以做两样：**离线重算**（读常量，重算 m3-systems 5.4 与 m4-systems 11 的全部格，和设计表比；只能发现抄写不一致）；**游戏内 DPS 记录动作**（调试器：召木人、记 10/60 秒伤害、对锚点打勾），给用户手测用。只有离线表显示某格偏离设计表里**写明的锚点**超过 ±15% 才改常量；设计表里没有锚点、只标"估算"的数一律不动，进估算表 | D（字形、书、区上限），C（秘仪） |
| 平衡与实测（每个克制） | 每个克制写一行"数值、窗口、估算来源、手测怎么看"，把各报告里标"估算"的数集中成表（`c-balance.md`，**由 D 写** [评审 建议2]）；离线能判的（上限、叠加、单发 ≤ 10%/6%）逐个核 | D（表）、C（代码） |
| 联机压力测试 | 读码审计加守卫（位置回拨、客户端先扣）；手测清单专设联机段（两个客户端，一个中途进服）。**压力**没有联机的自动化手段，写进手测：8 只调试器怪、2 个客户端同时放秘印 [评审 P12] | C、D、集成者 |
| 特效性能调优 | 第二波：给特效系统加**每系统耗时计数**（调试器打印）；移交 M3 留下的 S3（射线、环绕、使灵按档位减层，直接用 `FxQuality.Particles/TrailLength`）；查 M4 报告点名的慢点（`SkyRiteSystem.CountMeteorite` 约 900 万次读格）；抽查判读保护（chosen-design 6.3） | E |
| `Mod.Call` 接口 | 第二波：新建入口，4 条命令（第 7 节 P4），附 `docs/dev/m5/modcall.md` | F |
| Calamity 弱引用兼容 | **不加 Calamity 代码依赖**（第 7 节 P5）：只在手测清单里留一段"和 Calamity 一起加载"的共存检查；T4 回写 chosen-design 11.1 时写明这是对"弱引用兼容"默认的收窄 | 集成者 |
| 可选：契约召唤、世界壁符文 | **不做**（chosen-design 11.3 第 1 项，省 3 周；第 7 节 P6） | — |

### 1.2 前几期留给 M5 的项（逐条，不漏）

| 来源 | 项 | 判 | 组 |
|---|---|---|---|
| M4 评审 S10 | `BindDebuff.png`、`AnchorDebuff.png` 占位；四柱合页图未接界面 | 做 | A、B（界面类）、C（入口接线） |
| M4 评审 S4 | 余烬来源 | 第 3.1 节，待定问题 P1（已定） | C |
| M4 评审 S7 | 射线出现前不倒计时 | 第 3.2 节，待定问题 P2（已定） | C |
| M4 manifest「最不满意的 3 张」 | `LeyPliers`、`GenericMirrorSigil`、星云一族 | 做 | A |
| M4 review-fix 第 4 节 | 位置回拨只在非客户端做：`GlyphChill`、`GlyphHexes`、`GlyphHexesM3`、`GlyphReactions`（在 `Content/Glyphs/*.cs`，归 D）；`AbyssBand`（在 `Content/Ritual/Anchor/`）、`GearLockRuneProj`、`MagnetChaosRite`、`RequiemSigil`、`SleepCloudProj`、`CounterKitRuntime`、`RainbowSlowGlobal`（在 `Content/Ritual/**`，归 C）[评审 必改4] | 做，但 `MagnetChaosRite`、`RainbowSlowGlobal` 注释写了"每端各算"，先核再决定 | C、D |
| M3 t7-fix S1 | `InlayWorld` `ServerTake` 顺序 | 做 | D |
| M3 t7-fix S3 | 射线、环绕、使灵按 `FxQuality` 减层 | 做 | E |
| M3 t7-fix S4 | 双镜 `SharedCap` 共享预算 | 做（先看离线能否算出 12% 是否成立） | C |
| M3 t7-fix S13 | `ArcanaBossCap` 不计 K1 部件 | 做：部件命中**直接按母体 `lifeMax`** 记入母体 6% 预算，与现有 `ArcanaBossCap.GroupOf` 一致，理由写进 `c-balance.md`（S13 行由集成者从 `c.md` 抄入）[裁定 建议8] | C |
| M3 t7-fix S8、S10 | 感叹号；"符文片"命名 | 不改；S10 在 M4 T0 已改显示名"铭片"，手测只写"确认物品名显示为铭片" | HT（集成者） |
| M3 t6 3.9 | 钩索系数 0.8 是模拟值；潮怪数值没平衡；生物权重估的；深池环配方估的；蛾魔卵 `EggBlock` 0.75；学者传闻 `NextBool(3)` | 并入"估算数集中表" | D |
| M4 t2-b | 星蚀形系数 3.6、逆时占读取项、终极冷却不存档、虚步退 8 步 | 并入估算表；终极冷却不存档只在手测里看一次 | D |
| M4 t2-c/e、t3-integrate-2 | 釜容量 100、点金耗律 5 点、`ClassAScale` 等比缩小、池心坠池边 6 格不起作用 | 并入估算表 | D |
| M4 t4-a/b、t5a、t5-bc | 暮帘窗口 10800–21600、炉心 30 分钟/磁乱 25 分钟镇印、磁乱小怪减速 15%、松露虫 1 条、通用四式数值 | 并入估算表；镇印"事件结束即撤"要改 `WardSystem`（归 C） | C（代码）、D（表） |
| M4 t2-a | 洞见 HUD 与别的 HUD 是否重叠 | **只核对**：`InsightHud.cs:28` 已按屏幕宽居中（`Main.screenWidth / 2 - IconW / 2, 44`），`InsightEye`、`HallucinationFigureA`、`FlowRunes` 都已被代码读取，不是"图有代码没用" [评审 必改8] | B |
| M3 r4-codex | 研究桌、字形装配的文字没改成缩放 1；`guide.glossary` 让太多页同时浮出 | 做；三态行为要有"报告"动作（B 组） | B |
| M4 评审 | 三态实际行为没人验证过 | 做：调试器动作按进度列"隐藏/待解锁/已解锁"页数 | B |
| M3 t6-review.md:151 | 矩阵与真配方没有机器对照 | **做**：先核 M4 T0 的 `RecipeReport`（`M4DebugActions.cs:48、241`）做到哪一步，只补它没有的：新调试动作"配方自检"，对每个已登记配方用它自己的阵核与祭品跑一遍真 `PickAmong`，不选自己的标 ✗ [裁定 必改10①] | C |
| M3 t6-review.md:161 | 7 个没有任何 `See` 引出的页（`arcana.brain`、`herbs.lingering`、`research.n_glyph3` 等），"待解锁"态永远出不来 | **做**：在 B 自己的新文件 `CodexData.M5B.cs` 里用 `CodexRegistry.Get(…)?.See(…)` 补引出，不改别人的数据文件 [裁定 必改10②] | B |
| M2 plan 4.6 | 学者、女巫坐下与攻击帧是占位 | A 组审计后定（第 4.3 节） | A |
| M4 t3-integrate | 天穹仪式两套祭品都带时按登记顺序取唤陨 | 不做；写进手测"已知限制" | 集成者 |

### 1.3 不做 [裁定 必改10]

- 新秘仪、新页、新字形、新物品、新机制；契约召唤；世界壁符文；Calamity 代码依赖；换字体（P8）。
- **`tools/art/*.py` 换行统一**：不做。`git ls-files --eol` 显示这些文件在 git 索引里全是 LF，`core.autocrlf=true`、无 `.gitattributes`，工作区转 CRLF 提交后仍存成 LF，是空提交；M4 评审 S11 本来就判"可不改"（第 9 节必改 9）。
- **怪物图鉴分类整理**（`docs/dev/m3/t2-c.md:78` "M5 图鉴整理"）：不做，不影响功能。
- **"非物品使用来源的持续弹幕换手后按新手持物算，M5 再给弹幕打标记"**（`m3-systems.md:770`）：不做，手测"换手"一条里看一次，出问题再开项。
- **音效**：**M5 不做**，仍用原版 `SoundID`。依据：chosen-design 11.2 估约 80 个音效，12 节第 10 条定"≤ 2 MB"，仓库里音频文件 0 个（评审 `git ls-files` 无 `.ogg/.wav/.mp3`）。这是新资源不是旧项，不算 M5 的"修、换、接"。**列为待定问题 P13，留给用户最终手测后定**；T4 回写 chosen-design 11.1 时写进"音效未做，待用户定"。
- `ArcaneZones` 五张表和 m3-systems 5.4 阶梯的改动（只在离线表显示偏离设计锚点超过 ±15% 时才动，并要写进变更表）。

---

## 2. 分组

### 2.1 通用规则（每个 worker 的任务说明里都写上）

照 `docs/dev/m4/plan.md` 2.1，只列和 M4 不同的地方：

- **worktree**：`git worktree add ..\ArcaneResonance-wt\m5-<代号>\ArcaneResonance m5/<分支>`。末级目录必须叫 `ArcaneResonance`（`docs/dev/worktree-rules.md`）。合并后 `git worktree remove`，分支保留。
- **编译**：M4 里 `tools\build_locked.ps1`、`check_mods_folder.ps1` 被本机执行策略拦住过（T5 集成、评审修复，T4 各组也提过），**不绕过**。做法照 M4 T5 集成：开编前用 `Get-CimInstance Win32_Process` 查没有别的 `dotnet`；`dotnet build --no-incremental`；编完 `dotnet build-server shutdown`；手查 `Mods\` 里只有 `ArcaneResonance.tmod`。脚本能跑就用脚本。同一时刻只有一个组编译。
- **不加玩法**。每个改动落在三类之一：修错、换数、接图。想加东西就写进报告"建议"，不做。
- **每个数值改动写一行变更**：`位置｜旧值→新值｜依据｜图录或 tooltip 里的数字是否同改`，汇总到本组报告第 2 节。图录文字、tooltip、hjson 里引用了这个数的，**同一提交里一起改**（中英两份）；图录数据文件的归属见 2.4。
- **没有进游戏的机会**：每个组报告都要有"手测怎么看"一节，格式同 `docs/dev/m4/t5-integrate.md` 第 6 节，写调试器入口、预期、**最早可测的游戏进度**、★ 与否；集成者据此并入统一清单。
- **只改本组的文件**（第 2.4 节）。共用文件只许集成者改；要改就写进报告"需集成"。
- **文本**：本组新键放自己的 `Localization/zh-Hans|en-US_Mods.ArcaneResonance.M5<字母>.hjson`；改旧键就改旧键所在的文件（归属见 2.4，有争议先报 `question`）。中文照 `docs/design/copy-style.md`。
- **编码**：新 `.cs`/`.md`/`.hjson` 用 UTF-8 无 BOM、CRLF、0 裸 LF；改已有文件保持原 BOM 状态；含中文的 `.ps1` 带 BOM；写文件用 `UTF8Encoding($false)`；PowerShell 变量名不要只差大小写，函数别叫 `Rd`。`.py` 不作要求（1.3）。
- **提交**：本分支提交，前缀 `M5-<代号>：`，简短中文，只 `git add` 自己的路径，不推送，不进游戏。报告写 `docs/dev/m5/<代号>.md`，单列 `shortcut` 清单。
- 超出预计时长 50% 就报 `question`，写清做到哪、还剩什么。
- **特效、联机、240 Hz** 三条 M4 通用验收照用（M4 plan 2.6 的 7 条）。
- **省会话** [裁定 建议5]：A 组用 Sonnet；E、F 一个会话；手测清单并入集成者会话；集成者全程复用同一个会话。

### 2.2 T0 基线（集成者，main，预计 30 分钟）

| # | 内容 |
|---|---|
| 0-1 | main 工作区干净；`dotnet build` 0 error CS 0 warning CS；`tools/rite_matrix` 0 ✗；`python tools/codex_check.py` 0 ERROR；`Mods\` 里只有一个 `ArcaneResonance.tmod` |
| 0-2 | 建 `docs/dev/m5/`；把第 7 节的**已定**默认逐条写成 `docs/dev/m5/decisions.md`（一页，每条一行），所有 worker 都读它 |
| 0-3 | `git worktree list` 只剩 main；`git worktree prune` |
| 0-4 | 报告 `docs/dev/m5/t0-base.md`（三项检查结果、时间戳） |

T0 没有代码改动；基线有红的话先报 `question`，不开第一波。

### 2.3 T1 第一波（4 组并行；会编译的是 B、C、D 三组，A 只出图）

分支前缀 `m5/`，从 T0 之后的 main 开。

| 组 | 范围 | 预算（分钟） | 验收 |
|---|---|---|---|
| **A 美术**（**Sonnet**）| 第 4 节全部。步骤：①占位图审计（对照 `docs/art/m4/manifest.md` 59 张与 `Content/` 里实际使用，找出 359 字节副本，写 `docs/dev/m5/art-audit.md`；注意先核代码是否真的没读：`InsightEye`、幻觉人影、`FlowRunes` 已被读，不再列）；②每张图画前上网找参考并量比例（第 4.2 节）；③重画；④同名替换进 `Content/`；⑤出对比图 `docs/art/preview/m5-full.png`（新旧并排、1 倍与 2 倍、天空与夜晚两种底）。**不改任何 `.cs`、`.hjson`，不动 `tools/art/*.py` 的换行** | 300 | 分支 `m5/a`，前缀 `M5-A：`，报告 `a.md`；pixel-guide 第 6 节自检表逐条过；`docs/art/m5/manifest.md` 与 `refs.md`；不进游戏，所以写明"1 倍观感未验" |
| **B 图录与界面** | ①**四柱合页界面类**（第 3.3 节）：新类与"打开合页"方法，**B 只交出类名和打开方法，不改 `arcana.pillar`、`arcana.skyseal` 两页的数据文件**（接线归 C）；`PillarSpreadPage.png` 从 `docs/art/m4/Codex/` 复制到 `Content/UI/`（A 不碰这张）；②**三态核对**：读 `CodexPlayer.Reveal`/`IsVisible`，加调试器动作"图录：按当前进度列各章 隐藏/待解锁/已解锁 页数"，对照 `r4-codex.md` 第 1 节三条规则；按"教徒前应看不到月总、四柱、星核晶三页"逐页核；`guide.glossary` 一次浮出太多页的问题照 `r4-codex.md` 的建议改正文（在 `Codex.hjson` 主文件，B 独占）；③**字体与缩放**：研究桌、字形装配（`Content/Glyphs/UI/**`）的文字改整数缩放、行高取整、落点取整，用 `UiDraw.Text`（`UiKit.cs:84`）现成的取整；④**重叠审计**：codex、研究桌、字形装配、洞见 HUD、灵气 HUD 在 1366×768 与 1920×1080 两个尺寸下逐面板按"坐标算一遍"核，列出越界与重叠；悬停小卡不被屏幕边缘裁；洞见 HUD **只核对和别的 HUD 是否重叠，不改位置算法、不接图**；⑤**补 `See`**：7 个无引出页（`t6-review.md:161`），写在新文件 `Content/Codex/CodexData.M5B.cs` 里，对已登记的页 `CodexRegistry.Get(…)?.See(…)`；⑥`tools/codex_check.py`：补查 `Brief` 键；⑦新方块悬停行 240 Hz 复核（M4 的 6 种新方块） | 360 | 分支 `m5/b`，前缀 `M5-B：`，报告 `b.md`；合页类在 1366×768 不越界；三态动作的输出与 `r4-codex.md` 规则一致；7 页都能被某一页引出；`codex_check.py` 0 ERROR 0 WARN；中英键集合一致 |
| **C 秘仪** | 独占 `Content/Ritual/**`（含 `Content/Ritual/Counters/**`）。**第一步（动手写代码前）**：反编译核实"柱事件能否重开"（拜月教徒能否重打、四柱能否在同一世界里再次出现）【待核，M4 评审标"未核实"】，结论写进 `c.md` 第 1 节，决定 S4 用严格版还是放宽版（第 3.1 节）。①**S4**；②**S7**（在 `CounterLinkSync.PostUpdateNPCs`，不新建类）；③**S13**；④**双镜 `SharedCap`**：先离线算 12% 是否成立，成立就把预算挪进导演弹幕；⑤**位置回拨守卫**：`AbyssBand`、`GearLockRuneProj`、`MagnetChaosRite`、`RequiemSigil`、`SleepCloudProj`、`CounterKitRuntime`、`RainbowSlowGlobal`、`BindRite`、`DomainRite`、`AnchorRite`（后三者 M4 已改，核对即可）。先读"每端各算"的注释再决定，不盲加；⑥**镇印事件结束即撤**：`WardSystem` 加"事件结束即撤"，炉心、磁乱改用它（t5a shortcut 1）；⑦**配方自检**调试动作（见 1.2）；⑧`tools/rite_matrix` 加 S4 的格并重跑；⑨**两个 Arcana 页**（`arcana.pillar`、`arcana.skyseal`，在 `CodexData.M4Arcana.PillarResonance.cs`、`…SkySeal.cs`）：加合页入口（调用 B 交出的类）、S4/S7 的文字、本组改动的数字，其余 Arcana 页数字同改（文件归属见 2.4） | 420 | 分支 `m5/c`，前缀 `M5-C：`，报告 `c.md`；矩阵 0 ✗；S4、S7 验收见第 3 节；每个守卫改动写"为什么对"一句；配方自检动作对全部已登记配方 0 ✗ |
| **D 字形、书与世界数值联机** | 独占 `Content/Glyphs/*.cs`（不含 `UI/`）、`Common/Casting/**`、`Content/Inlay/**`、`Content/Alchemy/**`、`Content/Mana/**`、`Content/Accessories/**`、`Content/Potions2/**`、`Content/Npcs/**`、`Content/World/**`、`Common/Players/**`、`Common/Aura/**`、`Common/Data/**`、`Common/Aspects/**`、`Common/Save/**`、`Common/World/**`、`Common/Npcs/**`、`Common/Configs/**`、新 `tools/balance_check/**`。①**离线重算器**：新 `tools/balance_check/`（`dotnet` 控制台，**像 `tools/rite_matrix` 那样引用已编译的 `ArcaneResonance.dll`**〔`RiteMatrix.csproj` 里 `HintPath ..\..\bin\Debug\net8.0\ArcaneResonance.dll`〕，所以**必须先编译才能跑**，每个 worktree 路径不同，`HintPath` 要按本 worktree 写），读 `SpellBalance`、`ArcaneZones`、`ArcaneLimits`、`BindingStage` 的常量，重算 m3-systems 5.4 三张表、m4-systems 11.1 区合计、吞池 35% 相乘合成、装备区 18.5% ≤ 20%；输出 `docs/dev/m5/d-balance-table.md`，设计值对不上的格标 ✗。**它只能发现"常量与设计表抄写不一致"，不是平衡实测**，报告里不许写成"平衡实测" [评审 建议10]；②**DPS 记录动作**：调试器"木人记录"：召木人（`TargetDummy`）、记 10/60 秒伤害、对锚点打勾；③**数值变更**：只对设计表**写明锚点**且 ✗ 超过 ±15% 的格改常量；"估算数"不动，集中成两张表：**`docs/dev/m5/c-balance.md`**（每个秘仪一行：数值、窗口、估算来源、离线能否核、手测看什么；M1–M4 的秘仪，四柱四行、通用四式各按一行；**S13 一行由集成者从 `c.md` 抄入**）和 **`docs/dev/m5/d-estimates.md`**（钩索 0.8、潮怪、生物权重、深池环、釜容量、点金耗律、`ClassAScale`、池心坠、星蚀 3.6、逆时、`NextBool(3)` 等）；④**位置回拨守卫**：`GlyphChill`、`GlyphHexes`、`GlyphHexesM3`、`GlyphReactions`（`AbyssBand` 不在这里，归 C）；⑤`InlayWorld.ServerTake` 顺序（M3 S1）；⑥联机一句话审计：新系统逐个写"谁算数、谁同步"，对照 m4-systems 第 12 节找出差异；⑦终极冷却是否存档、虚步落点的手测提示；⑧本组改常量时，对应的**非 Arcana 图录数据文件**（`CodexData.M3*/M4*` 非 Arcana 的）与 `Codex.M3*/M4*` 非 Arcana 的 hjson 同改（B 本轮不碰这些文件） | 450 | 分支 `m5/d`，前缀 `M5-D：`，报告 `d.md`；重算器输出表 ✗ 为 0 或每格有"不改的理由"；每个常量改动写变更行；`ArcaneZones` 五张表无变动（除非有 ±15% 的 ✗）；`c-balance.md` 每个秘仪都有一行 |

手测清单**不在 T1**：改由 T2 集成者做（2.5），原因见第 9 节必改 6。

### 2.4 文件归属（T1 期间）

| 文件或目录 | 唯一拥有者 |
|---|---|
| `Content/**/*.png`（只限第 4 节清单与审计加入清单的图）、`docs/art/**` | A |
| `Content/UI/PillarSpreadPage.png` | B（A 不碰） |
| `Content/Codex/` 下的**面板与逻辑类**（`CodexPanel`、`CodexPlayer`、`CodexIndex`、`CodexRichText`、`CodexSystem`、`CodexSynthesisTreeView` 同类的新类）、新 `CodexData.M5B.cs`、`Codex.hjson` 主文件（`guide.*`、`UI.*`）、`Content/Research/**`、`Content/Glyphs/UI/**`、`Content/UI/**`（图除外）、`Common/UiKit.cs`、`Common/ArcaneUi.cs`、`Common/FrameClock.cs`、`Common/HoverLine.cs`、`Common/F1Text.cs`、`tools/codex_check.py` | B |
| `Content/Ritual/**`、`Content/Codex/CodexData.*Arcana*.cs` 与 `Codex.*Arcana*.hjson`（**含 `arcana.pillar`、`arcana.skyseal` 两页的入口与文字**；命名以 `git ls-files` 为准【待核】）、`Common/BossFight.cs`、`Common/Net/**`、`tools/rite_matrix/**` | C |
| `Content/Glyphs/*.cs`、`Common/Casting/**`、`Content/Inlay/**`、`Content/Alchemy/**`、`Content/Mana/**`、`Content/Accessories/**`、`Content/Potions2/**`、`Content/Npcs/**`、`Content/World/**`、`Common/Players/**`、`Common/Aura/**`、`Common/Data/**`、`Common/Aspects/**`、`Common/Save/**`、`Common/World/**`、`Common/Npcs/**`、`Common/Configs/**`、新 `tools/balance_check/**`；**非 Arcana 的图录数据文件** `CodexData.M3A…M4F.cs`、`CodexData.Rites.cs` 等与对应 `Codex.M3*/M4*.hjson`（只改被改常量引用的数字）；`docs/dev/m5/c-balance.md`、`d-estimates.md`、`d-balance-table.md` | D |
| 主 hjson（`Mods.ArcaneResonance.hjson`）、`Content/Debug/**`（各组用 `RegisterAction` 在自己目录登记）、`build.txt`、`.csproj`、`docs/design/**`、`docs/dev/m5/handtest.md`、`docs/dev/m5/` 下除各组自己报告之外的文件 | 集成者 |
| **其余未列文件**：`Common/Research/**`（`M4Ids.cs`、`ResearchConditions.cs`、`SignatureClues.cs`）、`Common/CommonRegistries.cs`、`Common/HeldItems.cs`、`Common/StaticInitCheck.cs`、根目录 `ArcaneResonance.cs`、`tools/art/**`、`tools/gen_placeholders.py` | T1 期间不动，要动报 `question`；`ArcaneResonance.cs` 在 T3 归 F；`tools/art/**` 可由 A 新增 `m5_*.py`，不改旧文件 [评审 建议6] |
| 图录文字里的数字要改，但数据文件不是本组的 | 写进报告"需集成"，由 T2 集成者改 |

第二波的归属见 2.6。`Common/Fx/**`、`Content/Glyphs/Fx/**`（只有图）T1 期间**没人动**，留给 E。

### 2.5 T2 集成（集成者，main；合并 150 分钟＋手测清单 240 分钟）

| 步 | 内容 |
|---|---|
| 1 | 按 **C → D → B → A** 顺序 `--no-ff` 合并（C 先，因为 S4 改了网络消息；A 不碰代码，最后）；每合一个编译一次。**C、D 合完即通知开第二波 E+F**（E 要改 C、D 的绘制方法，必须等它们合并；不必等 A、B）[评审 建议1] |
| 2 | 语言文件：每份 hjson 中英键集合比对；`codex_check.py`；`tools/rite_matrix`；编译后跑 `tools/balance_check`，✗ 应为 0 |
| 3 | 落实各组"需集成"：主 hjson 键、图录数字、`c-balance.md` 的 S13 行；调试器动作入口核对（每组的"手测怎么看"在合并后的调试器里都有入口） |
| 4 | 缺图核对：对照 `a.md` 的清单，核 `Content/` 里文件名 |
| 5 | 打包，核对 `Mods\ArcaneResonance.tmod` 时间戳；`Mods\` 里不留分支 tmod；写 `docs/dev/m5/t2-integrate.md` |
| 6 | **手测清单**（240 分钟，与 E+F 并行；不编译）：写 `docs/dev/m5/handtest.md`，结构与验收见第 5 节。读全部来源，去重，按游戏进度排，标 ★，每条带调试器捷径、预期、最早可测进度、出处；动作名全部对照合并后的代码核一遍 [裁定 必改6、建议4] |

### 2.6 T3 第二波（E+F 一个会话，先 E 后 F；会编译）

E、F 互不碰文件，在**同一个会话里顺序做**，省一个会话 [裁定 建议5]。必须等 C、D 合并；可以不等 A、B。

| 部分 | 范围 | 独占 | 预算（分钟） | 验收 |
|---|---|---|---|---|
| **E 特效性能** | ①**耗时计数**：新 `Common/Fx/PerfProbe.cs`（`Stopwatch` 按系统累计，默认关；调试器动作"性能：开始/打印前 10"）；挂在逐刻跑的系统上：灵气格更新、不谐扩散、调律塔网、`SigilSystem` 扫描、`CounterLinkSync`、洞见幻觉、四类弹幕绘制；②**S3**：射线、环绕、使灵的 `PreDraw` 按档位减层，**直接用 `FxQuality.Particles(count)` 与 `TrailLength(len)`，不另造系数** [评审 建议11]；③`SkyRiteSystem.CountMeteorite` 改成只数一遍或只数落点附近（t2-d shortcut）；④**核对各弹幕绘制是否读 `FxQuality.Particles/TrailLength`**，没读的补上；**不另设粒子总数硬顶**（`FxQuality.cs` 的 `ParticleCap 300/1000/2500/5000` 与 `HardParticleCap` 已有）[评审 必改8]；⑤`Draw` 里不推进状态的复核（M3 r4-frametime 清单对 M4 新文件重跑一遍：M4 新增的弹幕、方块、HUD）；⑥**判读保护抽查**（chosen-design 6.3：亮度 ≤ 85%、敌人碰撞箱内 ≤ 60%、全屏闪光 ≤ 0.15 秒且 ≤ 30%、扭曲 ≤ 0.6 秒且 Boss 战 ×0.5、队友特效 ×0.5、敌弹描边开关）对 M4 新弹幕与绘制逐个核 [评审 建议12] | `Common/Fx/**`；`Content/Glyphs/*.cs`、`Content/Ritual/**`、`Content/World/**` 里的 `PreDraw`/`Draw` 方法（**只许改绘制方法与 `FxQuality` 读点**，T1 的 C、D 已合并，没有并发） | 240 | 分支 `m5/ef`，前缀 `M5-EF：`，报告 `e.md`；计数器关着时零开销（一个静态 bool）；低档下三类弹幕层数符合 `FxQuality` 表；`Draw` 不推进状态；判读保护抽查表每个弹幕一行 |
| **F `Mod.Call`** | 第 7 节 P4 的 4 条命令；新 `Common/Api/**`；`ArcaneResonance.cs` 里 `Call` 重写；`docs/dev/m5/modcall.md`（命令、参数类型、返回值、**调用时机**、示例）；一个调试器动作"Mod.Call 自测"用样例数据各调一次。**调用时机** [评审 必改7]：本 mod 的 `GlobalNPC.AppliesToEntity` 读 `Signatures.Has`（`MirrorGlare.cs:42`），所以签名必须在 `OnModLoad` 里登记（`SigilSystem.cs:87`、`Signatures.cs:101` 注释写明"`OnModLoad` 在任何 NPC 初始化之前"）；`AspectRegistry` 在 `PostSetupContent` 冻结（`AspectRegistry.cs:69-70` 会抛异常）；世界随机签名（`SignatureWorld.Rolled`）按世界加载时抽。所以：①**只接受别的 mod 在自己的 `Load`/`OnModLoad`期间的调用（对方要在自己的 `build.txt` 里引用本 mod，tML 才保证本 mod 先加载）**；②之后的调用一律返回 `false`；③**先核**（反编译 tML）`AppliesToEntity` 在晚登记时的行为，核不通就把 `MirrorGlare` 等改成 `lateInstantiation` 判断；④`modcall.md` 写出这个时机。入参校验：类型、范围、名字存在、重复登记；错误一律返回 `false` 或错误串，不抛异常 | `Common/Api/**`、`ArcaneResonance.cs`、`docs/dev/m5/modcall.md` | 180 | 同分支，报告 `f.md`；坏参数 12 种各一个自测；时机外调用返回 `false` 有自测；登记的签名能被 `Signatures.Match` 用上（调试器桩验）；不读不写 Calamity |

两部分预算合计 420，合并成一个会话后扣掉共享的读码与编译准备 60，按 **360** 计（第 8 节）。

### 2.7 T4 集成（集成者，预计 90 分钟）

合并 E+F 分支；编译；矩阵、`codex_check.py`、`balance_check`；把 E 的耗时计数和 F 的自测并进手测清单（`handtest.md` 的"跨系统"段）；`docs/design/chosen-design.md` 11.1 的 M5 行回写实际做了什么：**Calamity 收窄为"不加代码依赖，只做共存手测"**、**音效 M5 未做，待用户定（P13）**、契约召唤与壁符文不做；`docs/dev/m4/plan.md` 不动；打包；`docs/dev/m5/t4-integrate.md`。

### 2.8 T5 只读评审（两个 worker，各 150 分钟）、T6 修复与推送 [裁定 建议3]

| 轮 | 内容 | 预算（分钟） |
|---|---|---|
| T5a | 只读：**M4 评审没细读的整块**——Duke、Empress、Golem、Frost、Martian 的 `*Rite.cs`/`*Proj.cs`，星核晶、以太、立枢、天穹仪式三条、洞见幻觉绘制、镶嵌 U11（M4 review 第 4 节列为"未细读"）；重点读联机与乘区相关文件，读不完的写"没读"。报告 `docs/dev/m5/t5a-review.md`，分"必改/建议" | 150 |
| T5b | 只读：**M5 变更**——①S4、S7 实现对照第 3 节验收（含 C 的反编译结论与选了严格版还是放宽版）；②所有数值变更表（B–F）逐行核：旧值→新值是否被设计允许，图录文字是否同改；③位置回拨守卫逐个看"每端各算"的注释有没有被误删；④`Mod.Call` 的调用时机与入参校验；⑤`PerfProbe` 关闭时零开销；⑥编码（新增与改动的 `.cs/.hjson/.md` 裸 LF 0、BOM 状态不变）；⑦`handtest.md` 与各报告"手测怎么看"互相对得上（每条捷径在调试器里真有）；⑧E 的判读保护抽查表抽 5 行复核。报告 `docs/dev/m5/t5b-review.md`，分"必改/建议" | 150 |
| T6 | 集成者修必改；更新 `handtest.md`；打包；`git push origin main:dev`（快进） | 120 |

---

## 3. 两个设计问题与合页界面

### 3.1 S4：余烬从哪来（待定问题 P1，已定：B，按评审改细节）

**现状**（读 `PillarSigils.cs:62-73`、`PillarResonanceRite.cs:212-221`、`SigilSystem.cs:81-84、200-204`）：

- `PillarSigilBase.Shoot` 在使用者客户端发余烬，条件只有 `NPC.LunarApocalypseIsUp`（`PillarSigils.cs:66-71`）；不看这一发对准了哪根柱、有没有克制到、是不是残印。
- 秘印施放包只带 `SigilData` 和准星，**没有物品类型或行号**，所以服务器不知道"这个秘印是哪一行"。
- 现有处理函数 `PillarResonanceRite.Cast` 只看"形态＝唤引、非残印（`:214` 对残印直接 `return false`）、核心与最近的柱匹配 ≥ 2 个魔素"，不看是哪件秘印物品。
- 余烬是**按行**发的物品（`Row.Ember()`，`maxStack 1`）。所以现状的漏洞是：月亮事件里做四件**不同行**的秘印，朝任何方向放，就能凑齐四种余烬去换天穹封印；四件同一行只会得到同一种余烬（评审纠正了初版的说法）。设计 10.1 写的就是"不管有没有克制"，所以这是设计问题，不是实现错误。

**选项**

| 选项 | 做法 | 优点 | 缺点 |
|---|---|---|---|
| A 不改 | 现状 | 零成本 | "柱还在时你确实来过"的原意落空 |
| **B 已定** | 服务器（或单机）在施放处理里判：这一发准星对准的那根柱（`SigilSystem.NearestPillar`，`:214-219`）**就是余烬的行**（行取自柱，不取自物品）；条件见下；**残印也给**（不卡死，M4 plan 风险 10 已定）；不要求克制成功 | 堵住"任意四件秘印凑满"；必须真的走到每一根柱；不依赖克制成功，所以柱已被别人克制过也能拿 | 要新增一条网络消息；要拆开 `Cast` 里残印的早退 |
| C 只在真克制时给 | `SigilSystem.PillarCounterApplied`（`:260`）触发时发 | 最严 | `TryApplyPillar` 每柱每事件只成功一次（`:239`），别人先克制，你就没有；残印拿不到，门链会被卡死 |

**B 的细节**（数字都是定死的，不是估算）：

| 项 | 值 |
|---|---|
| 判定位置 | 服务器或单机，在 `RegisterPillarCast` 登记的处理函数里（`SigilSystem.cs:208-211`、`:275-282`）。**残印的判断放在 `PillarResonanceRite.Cast` 的 `:214` 早退之前单独走**：新增一个"领余烬"回调（`EmberGrant.Consider(caster, sigil, tower)`），**不挂在 `TryApplyPillar` 上**（那个函数对残印不会被调用） |
| 严格版条件（柱事件能重开时用） | `NPC.LunarApocalypseIsUp`；形态＝唤引（残印也算）；`NearestPillar(caster, CastAim)` 非空、活着；秘印核心与**该柱**的签名匹配 ≥ 2 个魔素；这个玩家本次事件还没拿过**该柱这一行**。**不看物品行** |
| 放宽版条件（C 第一步核不到，或核到柱事件**不能**重开时用）[评审 必改2] | 在严格版之外再加一种：**这一行的柱本次事件已被击杀**（服务器在事件中记 `pillarFallen`：柱 NPC 死亡时按类型记，事件结束清空），且秘印核心与该柱签名匹配 ≥ 2，则**不要求对准**，死柱也给一次。解决"先打死一根柱，该行余烬再也拿不到，天穹封印做不出来，M4 的门卡死" |
| 配额 | 每人每行每次事件 1 枚；记账键 `(玩家名, 行)`，事件结束（`!LunarApocalypseIsUp`）清空；用玩家名不用槽位（重连后槽位会变，M4 review-fix S2 同理） |
| 发放 | 单机：直接 `QuickSpawnItem`。联机：服务器发 `ArcanaMsg.Event` 的新子类型 `EmberGrant`（行号 1 字节）给使用者客户端，客户端 `QuickSpawnItem`。本 mod 不是 SSC，服务器改不了客户端背包，沿用 `ClientRefunds` 的"服务器判、客户端执行"模型 |
| 背包已有 | 客户端发放前查背包（不含存钱罐）已有同行余烬就不再发（余烬 `maxStack 1`，一次一个） |
| 提示 | 没对准对应的柱（严格版）：灰字"这一发没有对准对应的柱，没有余烬"；已拿过：灰字"这根柱的余烬已经在你手里"；事件外：沿用现有"柱不在" |
| 去掉 | `PillarSigils.cs:66-71` 的客户端发放整段 |
| 联机一句话 | 服务器判定并记账，使用者客户端领取，别的客户端不参与 |

**验收**：①调试器单人开月亮事件，做四个不同行的秘印（核心各配对应的柱），各对准对应柱放，得 4 枚；②**同一根柱放 4 次，只得 1 枚**；③朝空地放，0 枚，有提示（严格版）；④同一人同一柱放两次，第二次无余烬；⑤残印（核心配对）放对柱，有余烬；⑥事件结束后再开，重新可拿；⑦联机：第二个客户端中途进服后放，余烬出现在**它**的背包，不在主机背包；⑧`tools/rite_matrix` 加一格"核心不配对的秘印对准柱"，不发；⑨**先打死一根柱，再放它那一行的秘印，仍能得到余烬**（放宽版必过；严格版下若柱事件能重开，改测"重开后可拿"）。

### 3.2 S7：克制窗口在射线出现前冻结（待定问题 P2，已定：做，机制按评审改）

**现状**：M4 评审把 `CounterTicks` 从 40 秒放到 60 秒（`SkySealRite.cs:70`），"射线出现前不倒计时"没做，原因是怕写不好会让克制永不过期（`review-fix.md` 第 2 节第 2 条）。60 秒是否够，没有实测。

**选项**

| 选项 | 做法 | 缺点 |
|---|---|---|
| a 不改 | 60 秒 | 头在别的攻击、自由之眼都还没出时，克制白白过期并进入适应 |
| **b 已定** | 克制减益在**第一束射线出现前**冻结，**冻结最多 180 秒**，之后再走完剩余时间；射线一出现，`SlowOneRay` 照旧摘掉核心和所有部件上的减益（`SkySealRite.cs:152-169`），冻结自然结束 | 在 `CounterLinkSync` 里多约 30 行 |
| c 改成按射线数计 | 减益不设时长，只摘一次 | 永不过期的风险，不接受 |

**b 的做法**（评审 必改3、建议7）：**不新建 `GlobalNPC`**。`CounterLinkSync.PostUpdateNPCs`（`Content/Ritual/Counters/CounterLinks.cs:166`）本来就每刻扫描所有联动 Boss，并读核心的减益剩余时间、每 10 刻给部件补减益。在同一函数里，对"有 K10 联动、核心身上有 `SkySealDebuff`"的核心：**每刻把核心和各部件（`CounterLinks.IsPartOf`）上这个减益的 `buffTime` 加 1 刻**（抵消原版的减 1），并给这个核心的冻结计数 +1；冻结计数达到 `HoldCap` 后停手，减益按剩余时间自然走完。**不写回 `CounterTicks` 常量**，所以 `SigilSystem.TryApply` 已按难度缩短的时长（专家 48、大师 39）原样保留。冻结计数按核心 `whoAmI` 记，核心死亡或事件结束清掉。"射线已出"不另设状态：`SlowOneRay` 摘掉减益后核心上没有 `SkySealDebuff`，冻结自然停止。**不改 NPC 的 `ai[]`**。加 1 与原版减 1 的先后顺序要读 tML 的 `NPC.UpdateNPC_BuffApplyEffects`/`UpdateBuffs`【待核】，保证净变化为 0，不是 +1。

| 项 | 值 |
|---|---|
| 克制时长（冻结前） | 60 秒（专家 48、大师 39，随难度比例，沿用） |
| `HoldCap` | **常量 180 秒，不随难度缩**；写成 `const int HoldCapTicks = 180 * 60` |
| 总时长上限 | 冻结最多 180 秒，之后再走完剩余的 60/48/39 秒，即最长约 240/228/219 秒 |
| 结束条件 | 射线出现（`SlowOneRay` 摘掉减益），或冻结满 `HoldCap` 后剩余时间走完，或核心死亡 |
| 联机一句话 | 服务器算冻结，客户端不参与；客户端本地减益倒计时的显示可能比服务器短，不影响效果（效果在服务器的弹幕生成里） |

**图录与 tooltip**：`arcana.skyseal` 页中英文那句"60 秒（专家 48、大师 39）"改成"射线出现前不计时，最多再等 3 分钟"【文字以 C 组为准，照 `copy-style.md`】。

**验收**：①调试器放天穹封印后什么射线都不触发，等 70 秒：减益还在；②等到 180 秒再多 60 秒（专家 48、大师 39）：减益消失；③中途头放射线：下一束变慢、减益立即摘除；④核心被打死：冻结表清空；⑤联机：客户端的 NPC 上看到减益在，但没有效果差异；⑥专家模式下封顶后剩余时间是 48 秒，不是 60 秒（证明没写回常量）。

### 3.3 四柱合页界面（B 组出类，C 组接线）

| 项 | 做法 |
|---|---|
| 位置 | 图录里 `arcana.pillar` 页上一个"合页"按钮（或关键词链接），打开一页 560×400 的专页，底图 `PillarSpreadPage.png`（四角各一颗柱色菱形宝石，没有文字、圆圈和连线，M4 manifest 已按用户规矩画好）。**B 交出类名和打开方法，C 在 `CodexData.M4Arcana.PillarResonance.cs`、`…SkySeal.cs` 里接入口** |
| 画什么 | 代码画：四根柱各一个圆圈（共 4 个，放在四角宝石旁），每个圆圈里放对应秘印的图标；圆圈之间连到中央的"天穹封印"圆圈（共 1 个，所以一共 5 个圆圈，4 条线）；每个圆圈悬停出小卡：秘印名、魔素对（日耀 火·律、星旋 风·律、星云 乱·虚、星尘 律·虚）、领取状态、克制效果一句 |
| 领取状态 [裁定 建议9] | **只显示"本事件已领取"**，用客户端**本地标志**（收到 `EmberGrant` 或单机发放时置位，`!LunarApocalypseIsUp` 时清零），**不进存档**；**不读背包**（余烬做天穹封印时会被消耗〔`SkySealRite.cs:134-138`〕，放进箱子或存钱罐的也读不到，显示"未得"会误导）。重连或重进世界后标志丢失，显示为"未领取"，这是已知限制，写进 `shortcut` |
| 三态 | 本事件已领取＝亮；未领取＝灰；天穹封印圆圈在四个都已领取前为"待解锁"灰态（沿用 `CodexPlayer` 三态） |
| 参考 | 同目录的 `CodexSynthesisTreeView.cs`（合成树页，同样 560×400 底图、代码画圆圈）；字体缩放 1，落点取整 |
| 联机 | 纯本机界面，不同步 |
| 不做 | 不画柱的血条或护盾值（那是 Boss 战里的信息，图录不读世界状态） |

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
| 学者、女巫坐下与攻击帧 | M2 plan 4.6 | 先核是否已补；没补则追加，预算内做不完就列入"没做" |
| 贤者之釜方块动画 | t3-integrate 写"4 帧 12 刻一帧，不随魔素量变化" | 不做 |

~~洞见眼形图、幻觉人影、`FlowRunes`~~：**已删除**。这三项代码已在读（`InsightHud.cs:94`、`InsightHallucinations.cs:321、326`），不是"图有代码没用"（第 9 节必改 8）。

A 组预算 300 分钟含上表追加项的审计，追加项总数超过 6 张就停在 6 张，其余写进报告"没做"。

---

## 5. 统一手测清单的计划（`docs/dev/m5/handtest.md`，由 T2 集成者写）

### 5.1 来源（要读全）

| 期 | 来源 |
|---|---|
| M1 | `docs/dev/m1/m1-8-review-fix.md` 第 5 节（M1 手测至今没做，2026-12-01 状态仍待测） |
| M1＋M2 | `docs/dev/m2/m2-8-review-fix.md` 第 3 节（已并入 `m3-handtest.md` B3，核对是否齐） |
| M3 | `docs/dev/m3/m3-handtest.md`（83 条，含调试器捷径表；E 节的 S8、S10 只写"确认物品名显示为铭片"） |
| M4 | `docs/dev/m4/review.md` 第 3 节（22 条）；`t1-slice.md` 第 6 节；`t2-a` 第 7 节、`t2-b` 第 4 节、`t2-c` 第 8 节、`t2-d` 第 6 节、`t2-e` 第 7 节、`t2-f` 第 4 节；`t3-integrate-2.md` 第 8 节；`t4-a`（段名以文件为准）、`t4-b` 第 5 节、`t4-integrate` 第 7 节；`t5a` 第 2 节、`t5-bc` 第 8 节、`t5-integrate` 第 6 节；`review-fix.md` 第 6 节（没验项）；`t3-integrate`、`t4-integrate` 的"没查"节 |
| M5 | B–F 各组报告的"手测怎么看"；本计划第 3 节两个设计问题的验收；T5a、T5b 评审里的"手测重点" |

### 5.2 排序规则

按**游戏进度**排成 **13 段**（0–12）；每段内先 ★ 后非 ★。**联机独立成第 12 段**（要一台主机加一个客户端，成本不同）[评审 建议13①]；英文、240 Hz 在第 11 段内各一小节，不混在别的段里。

**每条写"最早可测的游戏进度"**，不按"通常何时会做"排：例如史莱姆皇后、海盗、日食在打完肉山后就能测，段里写明，用户可以提前顺手测，不必为凑条件反复推进存档 [评审 建议13④]。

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
| 11 | 跨系统（单人） | 图录三态与字体（含 **右侧导航点击不丢**，用户 2026-12-04 反馈第 4 条，`r4-codex.md` 修过、至今无手测条目）、界面重叠（1366×768 与 1920×1080）、240 Hz、特效三档、存读档、**英文**小节、性能计数器、`Mod.Call` 自测、Calamity 共存、已知限制清单 |
| 12 | **联机**（两个客户端，一个中途进服） | 全部【联机】条目集中于此：拦弹幕、阵心认法阵、柱护盾同步、余烬领取、被封锁怪抖动、镇印中途进服、`TuningNet`、掉线不丢物品、联机压力（8 只调试器怪＋2 个客户端同时放秘印）等；每条写"在第几段的游戏状态下做" |

### 5.3 每条的格式

`编号 H<段>-<序>｜★｜前置（调试器动作的原名，见 `m3-handtest.md` A 节与各组"全套"）｜做什么｜预期（写数）｜【联机】/【英】｜最早可测进度｜出处（旧编号）`。出处必填，用来反查旧文档。

★ 的判据（从高到低）：①从未进过游戏、链路最长的主链（天穹封印、星核、四柱、真名点唱）；②联机；③存档与旧档；④数值估算（"几乎没少就调"类）；⑤观感。其余不标。

规模【估算】：`m3-handtest.md` 已有 83 条，M4 评审 22 条，再加 M4 各组报告和 M5 新条目，去重后约 **150–200 条**，★ 约 **50–60 条**；平均 3 分钟一条，★ 约 3 小时，全表约 8–10 小时 [评审 建议4]。集成者在文末写一个"只有 90 分钟时测哪 20 条"的最小集。

### 5.4 验收（T2 集成者）

1. 来源表第 5.1 节每份文档在 `handtest.md` 文末"出处覆盖表"里有一行，写"收进几条、舍几条、舍的理由"。
2. 无重复条目（同一件事只留一条，出处里列全部旧编号）。
3. 每条的调试器动作名都对照**合并后的代码**核过（`rg "RegisterAction"`），查不到的写"需 M5-X 组新增"并指向组；因为 B、C、D 的新动作此时已合并，不再有"动作还没写出来"的问题。
4. M5 新条目（S4、S7、合页、`Mod.Call`、性能计数器）在 T2 先并入 B、C、D 的，T4 再并入 E+F 的（第二次只加不重排）。
5. 编码：UTF-8 无 BOM、CRLF。

---

## 6. 风险

| # | 风险 | 影响 | 对策 |
|---|---|---|---|
| 1 | **整个 M5 没有进游戏**：数值、性能、联机、观感都靠读码和离线重算 | 调数调错，或"修"出新问题 | 数值改动只在离线表偏离设计锚点 ±15% 时才做；离线重算器只发现抄写不一致，**不称"平衡实测"**；每个改动留变更行与手测条目；T5b 逐行核变更表；不加玩法 |
| 2 | 美术"丑"没有判据 | 重画 3 轮仍不满意 | 每张最多 3 轮；对比图与参考比例表同交；最不满意的 2 张进报告；用户手测时一次性看 |
| 3 | S4 加了一条网络消息 | 联机里余烬丢或重复 | 服务器记账键用玩家名；客户端发放前查背包；矩阵加格；手测联机段专列 |
| 4 | **S4 软锁** [评审 必改2]：改成"必须对准活着的柱"后，一根柱先被打死，这一行余烬本次事件再也拿不到，天穹封印做不出来，M4 的门卡死 | 玩家卡进度 | C 第一步反编译核"柱事件能否重开"；核不到或不能重开就用放宽版（死柱也给一次，3.1）；验收⑨专测 |
| 5 | S7 的冻结每刻写 `buffTime` | 减益永不过期、或与 `CounterLinkSync` 每 10 刻补减益互相打架、或把专家/大师的时长改回 60 秒 | 冻结只在 `CounterLinkSync` 里、只加 1 刻、封顶 180 秒、不写回常量（验收⑥）；射线一出现 `SlowOneRay` 摘除一切；加 1 与原版减 1 的先后顺序读反编译 |
| 6 | 位置回拨守卫改了 20 来处老代码，有的注释写"每端各算"是有意的 | 误改后联机里怪抖动或位置不同步 | 逐个先读注释；`MagnetChaosRite`、`RainbowSlowGlobal` 默认不改；改的每一处写"为什么对"；T5b 逐个核注释未被误删 |
| 7 | `Mod.Call` 是对外接口，参数来自别的 mod；**调用晚于 `OnModLoad` 时签名不生效或抛异常** [评审 必改7] | 坏参数让本 mod 崩；第 2 条命令整个失效 | 只接受别的 mod 在自己 `Load`/`OnModLoad` 期间的调用，之后返回 `false`；先核 `AppliesToEntity` 在晚登记时的行为；全部入参校验；12 种坏参数自测 |
| 8 | T1 里 B、C、D 三组都要编译，规则又是"同一时刻只有一个组编译" [评审 建议 §2C] | 排队，T1 实际比最长的组还长 | 墙钟里加 90 分钟排队余量（第 8 节）；各组先写完再集中编译，少编译几次 |
| 9 | 本地化与图录数据文件被多组都要改 | 合并冲突 | 2.4 按文件定死归属：Arcana 页文件归 C，非 Arcana 页归 D，面板与 `Codex.hjson` 主文件归 B；其余走"需集成" |
| 10 | 图录数字与代码常量不同步 | 图录说谎（M3 评审出过） | 规则：改常量与改图录同提交；T5b 抽查全部变更行 |
| 11 | 执行策略拦脚本 | 编译与打包不走锁脚本 | 不绕过；按 2.1 手动流程；`Mods\` 手查 |
| 12 | 手测清单太长 | 用户测不完 | 13 段、★ 优先、90 分钟最小集；每条带捷径与最早可测进度 |
| 13 | 范围蔓延 | 变成新一期 | 2.1 "不加玩法"；超 50% 预算报 `question`；新想法进报告"建议" |
| 14 | 音效缺失（P13） | 手测时发现整个 mod 没有自己的声音 | 已列待定问题 P13，T4 回写 chosen-design；用户最终手测后定 |

---

## 7. 待定问题（全部**已定**，按推荐默认推进，不问用户；只有用户在最终手测后推翻才改。P13 是唯一待用户定的）

| # | 问题 | 选项 | 定稿 |
|---|---|---|---|
| P1 | **S4** 余烬来源 | A 不改 / **B 服务器按"这一发对准的柱"发（行取自柱，每人每柱每次事件 1 枚，残印也给）** / C 只在真克制时给 | **已定 B**，细节按评审改：行来自 `NearestPillar` 的柱，残印走单独的领余烬回调，C 第一步核"柱事件能否重开"，核不到或不能重开用放宽版（死柱也给一次）。C 方案否决：`TryApplyPillar` 每柱每事件只成功一次，别人先克制你就没有。细节第 3.1 节 |
| P2 | **S7** 射线出现前不倒计时 | a 不改（60 秒） / **b 冻结到第一束射线，冻结最多 180 秒** / c 无限 | **已定 b**，机制改成"在 `CounterLinkSync` 每刻加 1 刻，不写回常量，`HoldCap` 常量 180 秒不随难度缩，之后再走完剩余时间"。细节第 3.2 节 |
| P3 | 四柱合页的形态 | **图录内的专页，由 `arcana.pillar` 进入，按 `CodexSynthesisTreeView` 的做法** / 独立窗口 / 不做 | **已定 图录专页**。注意入口文件归 C、状态只显示"本事件已领取"（第 3.3 节） |
| P4 | `Mod.Call` 的命令范围 | **4 条**（`Version`、`RegisterAspects`、`RegisterSignature`、`RegisterBossClue`）/ 更多 / 只有 `Version` | **已定 4 条，带三个条件**：①**调用时机**：只接受别的 mod 在自己 `Load`/`OnModLoad` 期间的调用，之后返回 `false`；②**魔素用名字（字符串）不用整数 id**：复合魔素的 id 在 `PostSetupContent` 冻结时才定（`AspectRegistry.cs:10`），别的 mod 拿不到稳定的整数；`RegisterAspects(kind, type, aspectNames[])`、`RegisterSignature(npcType, aspectNames[], form, buffType, ticks)`、`RegisterBossClue(npcType, aspectName)`；③**`Version` 返回整数版本号**，方便对方判断接口是否可用。读接口不做，没人要 |
| P5 | Calamity 兼容 | **不加代码依赖，只做共存手测** / 弱引用读 Boss 旗标当可选研究钥匙 | **已定 不加依赖**。仓库无任何 Calamity 引用；candidates.md 标【未核实对方 API】；`Mod.Call` 已让对方补丁 mod 自己接。这是对 chosen-design 12 节第 11 条默认（"不依赖，弱引用兼容"）的收窄，**T4 回写 11.1 时写明**。手测加一条"和 Calamity 一起加载不崩、阶段上限仍按原版旗标" |
| P6 | 契约召唤、世界壁符文 | **不做** / 做 | **已定 不做**（chosen-design 11.3 第 1 项，省约 3 周；"可选"项） |
| P7 | ~~`tools/art/*.py` 换行方向~~ | — | **已删除** [裁定]：git 索引里全是 LF，转换不产生提交（1.3）。编号保留不重排，避免改动其他引用 |
| P8 | 字体 | **不换字体**（R4 已把 `MouseText` 位图字改整数缩放与取整落点） / 换字体 | **已定 不换**。先看用户手测后字形是否仍"粗细不均"再决定是否开新项；但 B③"研究桌、字形装配的文字改缩放 1"仍要做，那是同一反馈（2026-12-04 第 3 条）的遗留项 |
| P9 | 数值变更门槛 | **偏离设计锚点 ±15% 才改** / 凡"估算"数都按直觉调 | **已定 ±15%**。门槛对照的是设计表里写明的锚点；设计表里没有锚点、只标"估算"的数一律不动，进 `c-balance.md`、`d-estimates.md`，等用户手测后一次定 |
| P10 | 性能目标 | **FxQuality 中档下单系统每刻 ≤ 0.3 ms（`PerfProbe` 读数）** / 不设目标 | **已定 设读数目标，删掉"总帧时间不高于 M3 基线"**（没有基线数据，无法验收）。E 先出读数，把数写进报告，用户手测时对照；数字是【估算】。读数超目标的先降档位层数，不删特效（用户明确要特效炫） |
| P11 | M5 加不加新内容 | **不加** / 加 | **已定 不加**。M5 只修、换、接。1.2 里补进表的旧项不算新内容；**音效例外**，它是新资源，由用户定（P13） |
| P12 | 联机压力怎么测 | **两个客户端同机 + 8 只调试器怪 + 同时放秘印，手测** / 自动化 | **已定 手测**。措辞改为"**没有联机的自动化手段**"（仓库有 `tools/rite_matrix` 和 `tools/hook_sim`，但都不涉及联机收发）。写进手测第 12 段 |
| P13 | **音效** | **M5 不做，仍用原版 `SoundID`** / 只做少量关键音效（建议 ≤ 10 个：终极字形 4、天穹封印、四柱共振、真名点唱等；体积 ≤ 2 MB，沿用 chosen-design 12 节第 10 条）/ 全量约 80 个 | **待用户定，留给用户最终手测后定**。默认：M5 不做。仓库音频文件 0 个，代码只用原版 `SoundID`；chosen-design 11.2 估约 80 个。用户曾专门提过音效质量，所以不替用户定；T4 回写 chosen-design 11.1 时写明"音效未做，待用户定" |

---

## 8. 预算与时间线

### 8.1 每组预算（分钟）【估算】

| 轮 | 组 | 预算 | 能否并行 | 会不会编译 |
|---|---|---|---|---|
| T0 | 基线（集成者） | 30 | 否 | 是 |
| T1 | A 美术（Sonnet） | 300 | 与 B、C、D 并行 | 否（只出图） |
| T1 | B 图录与界面 | 360 | 并行 | 是 |
| T1 | C 秘仪 | 420 | 并行 | 是 |
| T1 | D 字形、书与世界数值联机 | 450（含 `c-balance.md`、`d-estimates.md`） | 并行 | 是 |
| T2 | 集成第一波（合并 150＋手测清单 240） | 390 | 手测与 T3 并行 | 是（合并时） |
| T3 | E+F 一个会话 | 360（E 240＋F 180，扣共享 60） | 与 T2 的手测并行 | 是 |
| T4 | 集成第二波 | 90 | 否 | 是 |
| T5 | T5a、T5b 两个只读 worker | 150＋150＝300 | 两个并行 | 否 |
| T6 | 修复、打包、推送 | 120 | 否 | 是 |
| 合计 | | **2 820**（约 47 小时，取整说"约 2 800"） | | |

会话数：worker 7 个（A、B、C、D、E+F、T5a、T5b）加集成者 1 个，共 8 个；初版是 8 个 worker（含 HT、E、F 各一）加集成者，共 9 个。合并 HT、E+F 省 2 个，T5 拆开多 1 个，净少 1 个 [裁定 建议5]。

### 8.2 墙钟

| 段 | 墙钟（分钟） |
|---|---|
| T0 | 30 |
| T1（最长的 D 450，加 B、C、D 三组编译排队余量 90） | 540 |
| T2 合并 | 150 |
| T3 E+F（保守按合并全部完成后才开；手测清单在集成者会话里与它并行，不加墙钟） | 360 |
| T4 | 90 |
| T5（两个并行） | 150 |
| T6 | 120 |
| 合计 | **1 440**（约 24 小时，取整说"约 1 450"） |

可压缩的地方：A 不占编译，可以更早收；**E+F 必须等 C、D 合并，可以不等 A、B** [评审 建议1]，若 C、D 合得早，E+F 可以在 B、A 还没合时就开，实际能省 60–90 分钟。

### 8.3 与 M4 的比例

M4 计划约 55 小时墙钟、91.5 小时 worker。M5 按 24 小时、47 小时算，约为 M4 的一半，因为没有新系统、没有新秘仪，只有修、换、接。这是推算，M3、M4 没有可校准的"打磨类任务"实际耗时数据；评审给的同口径数是 worker 约 2 800 分钟、墙钟约 1 450 分钟（纯凭结构推算）。

---

## 没做、没查

- 没编译、没进游戏、没跑 `tools/rite_matrix`、没跑 `codex_check.py`；第 0 节的 `.cs`/`.png` 计数和"`Mod.Call`、Calamity 无引用"来自初版我在 main 上数的和 grep 的，以及评审的复核（Content 下 386/318，全仓 457/656）。
- 没有逐行读 `SigilSystem.cs`、`WardSystem`、`CodexPlayer`、`CodexSynthesisTreeView`、`PerfProbe` 相关的现有代码；第 2.3 节里对这些文件的描述来自 M3、M4 报告、评审的代码引用，以及我读到的 `PillarSigils.cs:30-110`、`SkySealRite.cs:55-175`、`CounterLinks.cs:156-166`、`PillarResonanceRite.cs:141-214`、`FxQuality.cs` 的 grep；行号标【待核】的以动手时为准。
- **没有反编译**：柱事件能否重开（C 第一步）、`buffTime` 加 1 与原版减 1 的先后顺序（C）、`GlobalNPC.AppliesToEntity` 在晚登记时的缓存行为（F）。三项都按"未核"写成 worker 第一步。
- 第 4.2 节的参考图候选（锁、锚、钳、手镜、星云）是推荐，没有上网核对能否找到；A 组第一步就是核。
- 没读：M4 各 `t*-matrix.md`、`m4-systems.md` 第 1–10 节（只读了 11 节）。
- 工时数字是估算，没有"打磨类"任务的实际数据；手测条数 150–200 是用 83＋22＋M4 各组报告推的，不是数出来的。

---

## 9. 评审修订记录

依据 `docs/dev/m5/plan-review.md`（main `3ab2ea5`）。裁定来自指挥：必改 1–9 照评审改法写入，必改 10 的①②做、③④⑤不做（音效列 P13），建议 1–13 全部采纳，待定问题全部按评审意见定稿标"已定"，预算与墙钟按评审第 2 节 C 更新。

### 9.1 必改

| # | 问题 | 怎么改的 | 改在哪 |
|---|---|---|---|
| 1 | S4 的 B 方案按写法做不出来：服务器不知道秘印行；`Cast` 不看物品；残印在 `:214` 早退；"四个同一行"凑不齐 | 行取自 `NearestPillar` 的柱；条件改为"形态＝唤引、核心与该柱匹配 ≥ 2、柱活着、事件在进行"；残印走单独的领余烬回调，放在 `:214` 之前，不挂 `TryApplyPillar`；现状描述改成"做四件不同行的秘印朝任何方向放就凑满"；验收②改成"同一根柱放 4 次只得 1 枚" | 3.1、1.2、P1 |
| 2 | S4 可能软锁（一根柱先被打死则该行余烬拿不到） | C 第一步反编译核"柱事件能否重开"；核不到或不能重开用放宽版（该行的柱已被击杀，死柱也给一次，服务器记 `pillarFallen`）；验收加⑨；风险表加第 4 条 | 3.1、2.3 C、6 |
| 3 | S7 机制自相矛盾（180 与 180+60、写回常量会冲掉难度缩放、封顶常量与"同比例缩"） | 改成"冻结期间每刻给核心与部件上的减益加 1 刻，冻结满 `HoldCap` 后停手，不写回常量；`HoldCap` 常量 180 秒不随难度缩"；全文统一说法"冻结最多 180 秒，之后再走完剩余时间"；验收加⑥ | 3.2、0、P2 |
| 4 | `AbyssBand` 在 `Content/Ritual/Anchor/`，不在 D 的目录 | 划给 C（并入 C⑤），D④ 只剩 4 个 `Content/Glyphs/*.cs` 文件 | 1.2、2.3 |
| 5 | 图录数据文件 B、C、D 三方冲突 | B 只改面板与逻辑类、新 `CodexData.M5B.cs`、`Codex.hjson` 主文件；两个 Arcana 页的入口与文字、所有 Arcana 页数字归 C；非 Arcana 图录数据与 hjson 归 D（本轮 B 不碰）；写进 2.4 并加归属规则 | 2.3、2.4、3.3 |
| 6 | HT 在 T1 与 A–D 互相等对方交接 | **裁定**：HT 从 T1 移出，由 T2 集成者在合并后一并做，预算 240 分钟；动作名对照合并后的代码核；M5 新条目在 T2 并入 B/C/D 的、T4 并入 E+F 的 | 2.3、2.5、5.4、8 |
| 7 | `Mod.Call` 调用时机没写，第 2 条命令可能整个不生效 | F 写明：只接受别的 mod 的 `Load`/`OnModLoad` 期间调用，之后返回 `false`；先核 `AppliesToEntity` 晚登记行为，核不通改 `lateInstantiation`；`modcall.md` 写时机；风险表加第 7 条 | 2.6 F、P4、6 |
| 8 | 前提错误：洞见图已被读；HUD 已居中；粒子上限已有 | B⑤ 改成只核对重叠、不接图不改位置；4.3 删洞见眼形、人影、`FlowRunes`；E④ 改成"核对是否读 `FxQuality.Particles/TrailLength`"，不另设上限；1.2 洞见 HUD 行改写 | 1.2、2.3 B、4.3、2.6 E |
| 9 | 统一 `tools/art/*.py` 为 CRLF 在 git 里不产生改动 | **删掉**：A⑤、P7、1.2 的 S11 行；1.3 写"不做"及依据；2.1 编码条删 `.py` 要求；P7 保留编号标"已删除" | 1.3、2.1、2.3 A、P7 |
| 10 | 几项"留给 M5"没进表 | ①配方自检动作：**做**，归 C（先核 `RecipeReport` 做到哪一步，只补没有的）；②7 个无 `See` 的页：**做**，归 B（`CodexData.M5B.cs`）；③怪物图鉴整理、④持续弹幕换手标记：**不做**，写入 1.3；⑤音效：**M5 不做**，仍用原版 `SoundID`，写入 1.3 并列 **P13「留给用户最终手测后定」**；T4 回写 chosen-design 11.1 时写明 | 1.2、1.3、2.3、2.7、P13 |

### 9.2 建议（全部采纳）

| # | 怎么改的 | 改在哪 |
|---|---|---|
| 1 | 8.2 改成"E+F 必须等 C、D 合并，可以不等 A、B"；2.5 步骤 1 写 C、D 合完即通知开第二波 | 2.5、2.6、8.2 |
| 2 | `c-balance.md` 交给 D（连同 `d-estimates.md`）；C 只留代码项；S13 一行由集成者从 `c.md` 抄入 | 2.3、2.4、1.2 |
| 3 | T5 拆成 T5a（M4 未读部分）与 T5b（M5 变更），各 150 | 2.8、8 |
| 4 | HT 预算 240 分钟，条数估计改为 150–200，★ 约 50–60，时长改 ★ 约 3 小时、全表约 8–10 小时 | 2.5、5.3、8 |
| 5 | HT 并入 T2 集成者；E 与 F 一个会话；A 用 Sonnet；会话数由 9 减到 8 | 2.1、2.3、2.6、8.1 |
| 6 | 2.4 加"其余未列文件"一行（`Common/Research/**`、`CommonRegistries.cs`、`HeldItems.cs`、`StaticInitCheck.cs`、`ArcaneResonance.cs`）：T1 期间不动，要动报 `question` | 2.4 |
| 7 | S7 放进 `CounterLinkSync.PostUpdateNPCs`，不新建 `GlobalNPC` | 3.2、2.3 C |
| 8 | S13：部件命中直接按母体 `lifeMax` 记入母体 6% 预算，与 `ArcanaBossCap.GroupOf` 一致，理由写进 `c-balance.md` | 1.2、2.3 |
| 9 | 合页只显示"本事件已领取"，本地标志，不进存档，不读背包 | 3.3 |
| 10 | `balance_check` 引用已编译的 `ArcaneResonance.dll`，须先编译，每个 worktree 路径不同；不称"平衡实测"（0、1.1、6 风险 1 同改） | 2.3 D、0、6 |
| 11 | E② 直接用 `FxQuality.Particles/TrailLength`，不另造系数 | 2.6 E |
| 12 | E 抽查判读保护（chosen-design 6.3），T5b 再抽 5 行复核 | 2.6 E⑥、2.8 |
| 13 | ①联机独立成第 12 段，段 11 去掉联机；②段 11 补"右侧导航点击不丢"；③M3 E 节 S8、S10 只写"确认物品名显示为铭片"；④每条写最早可测进度 | 5.2、5.3、1.2 |

### 9.3 预算

按评审第 2 节 C 更新：worker 约 2 800 分钟（表合计 2 820）、墙钟约 1 450 分钟（表合计 1 440）。差别来自 HT 240（原 150）、T5 拆成两个各 150、D 加 `c-balance.md`、T1 加三组编译排队余量 90。逐项在 8.1、8.2。

### 9.4 待定问题

P1–P12 全部标"已定"并按评审意见定稿（P1、P2、P3、P4 带条件、P5 补 T4 回写、P7 删除、P8 补遗留项、P9 补一句、P10 删后半句、P12 改措辞）；新增 **P13 音效**，唯一待用户定（最终手测后）。
