# M5 计划只读评审

> 对象：`docs/dev/m5/plan.md`（main `42b7fde`）。对照：`docs/design/chosen-design.md` 11.1、`docs/dev/m4/plan.md`、`review.md`、`review-fix.md`、`plan-review.md`（格式）、`docs/art/m4/manifest.md`、`docs/dev/m3/m3-handtest.md`、`t6-review.md`、`t7-fix.md`。
> 只读：没改代码和计划，没编译，没进游戏，没跑 `tools/rite_matrix`。下面写"读到的真实代码"的地方，都是 `git grep`、读文件得来；没读到的写"未核"。
> 计划没有行号，位置一律写节号（`§`）。代码位置写 `文件:行`。
> 结论：**必改 10 条，建议 13 条，12 个待定问题 9 个同意（P1 要按必改改细节）、2 个有条件同意、1 个反对**（逐条见第 3 节）。预算不离谱（第 2 节 B）。

---

## 1. 必改

| # | 位置 | 问题 | 依据 | 建议改法 |
|---|---|---|---|---|
| 1 | §3.1（S4 B 方案的"判定位置""条件""残印也给"）、§1.2 S4 行、§7 P1 | **服务器不知道"这个秘印的行"，B 方案按写法做不出来。** ①秘印施放包只带 `SigilData` 和准星（`SigilSystem.cs:81-84`、`:200-204`），没有物品类型或行号。②现有处理函数 `PillarResonanceRite.Cast`（`:212-221`）只看"形态=唤引、非残印、核心和最近的柱匹配 ≥2 个魔素"，不看是哪件秘印物品；任何唤引形、魔素对得上的秘印都会被当成这根柱的秘印。③`Cast` 在 `:214` 对残印直接 `return false`，所以"残印也给"放进这个函数的 `TryApplyPillar` 前后都不会执行。④§3.1 说"四个都是同一行"能凑齐四枚，也不对：余烬是按行发的物品（`PillarSigils.cs:68` `Row.Ember()`，`maxStack 1`），四个同一行只会得到同一种余烬 | 上列代码 | 在计划里写死数据来源：**行 = `NearestPillar(caster, CastAim)` 那根柱的行**（不看物品行），条件改为"形态=唤引、核心与该柱匹配 ≥2、柱活着、事件在进行"，残印的判断放在 `:214` 之前单独走（或单独加一个"领余烬"回调，不挂在 `TryApplyPillar` 上）。同步改验收②的说法（"同一根柱放 4 次只得 1 枚"）和 §3.1 的现状描述 |
| 2 | §3.1 条件"柱活着"与验收⑥、§6 风险表 | **S4 可能造成软锁，计划没写。** 现状只要月亮事件在，放任何柱秘印都给余烬。改成"必须对准活着的柱"后，一根柱先被打死（常见：玩家先清一根柱），这一行的余烬在本次事件里再也拿不到。验收⑥写"事件结束后再开，重新可拿"，但原版里拜月教徒能否重打、柱事件能否重开，M4 评审标成"未核实"项，计划没核（`m4/plan.md` 风险表、`plan-review.md` 末段）。拿不到 4 枚余烬，天穹封印做不出来，M4 的门就卡死 | `PillarSigils.cs:62-73`（现状）、`SigilSystem.cs:218-219`（只遍历活着的 NPC） | 先反编译核实"柱事件能否重开"。**核不到或不能重开时**，把条件放宽成"事件在进行，且对准的柱活着，或这一行的柱已被击杀"（死柱也给一次），并在 §6 加一条风险。验收加一条"先打死一根柱，再放它那一行的秘印，仍能得到余烬" |
| 3 | §3.2（S7 b 方案）、§0 一页结论、§7 P2 | **S7 的机制写得自相矛盾。** ①"最长 180 秒"和"封顶后减益按原来 60 秒走完"合起来是最多 240 秒；§3.2 表格、验收②用 180+60，§0 和 P2 写"最长 180 秒"。②正文说"把 `buffTime` 写回 `CounterTicks`"，同时又说专家 48、大师 39；`SigilSystem.TryApply` 已按难度缩短时长（`SigilSystem.cs:243` 之后），写回常量 `60*60` 会把专家和大师的时长改回 60 秒。③封顶写成常量 `180*60` 又说"同比例缩"，二者不能同时成立 | `SkySealRite.cs:70`（`CounterTicks`）、`CounterLinks.cs:166-198`（`CounterLinkSync`，每 10 刻按核心的剩余时间给部件补减益） | 改成"冻结期间每刻把核心和各部件上这个减益的 `buffTime` 加 1（抵消原版的减 1），冻结满 `HoldCap` 刻后停手"，不写回常量，难度缩放自然保留。`HoldCap` 写明是否随难度缩（推荐不缩，常量 180 秒）。统一所有节的说法："冻结最多 180 秒，之后再走完剩余时间" |
| 4 | §2.3 D 组 ④、§2.4 文件归属 | **分组冲突：`AbyssBand` 的位置不在 D 的目录里。** D④ 把 `AbyssBand` 列入自己的位置回拨守卫，但文件是 `Content/Ritual/Anchor/AbyssBand.cs`，属于 `Content/Ritual/**`（C 独占）。D 的独占清单里没有 `Content/Ritual/**` | `git ls-files` | `AbyssBand` 划给 C（并入 C⑤ 的清单），D④ 只剩 `GlyphChill`、`GlyphHexes`、`GlyphHexesM3`、`GlyphReactions`（都在 `Content/Glyphs/*.cs`，核对过） |
| 5 | §2.3 B①、C①⑨、D 的"图录文字同改"、§2.4、§2.1"文本"条 | **分组冲突：图录数据文件三方都要改。** B 独占 `Content/Codex/**`，只把 `CodexData.*Arcana*.cs` 让给 C。但①B 的合页要给 `arcana.pillar`、`arcana.skyseal` 加入口，这两页就在 `CodexData.M4Arcana.PillarResonance.cs`、`CodexData.M4Arcana.SkySeal.cs`（C 的文件）；②C 的 S7 也要改 `arcana.skyseal` 的文字；③D 改字形、镶嵌、釜、饰品的常量，对应的图录页在 `CodexData.M3A…M4F.cs`（B 的文件）。§2.1 的"本地化跟着代码目录走"没说图录 hjson 算谁 | `git ls-files Content/Codex` | 按文件定死：B 只改面板、`CodexSynthesisTreeView` 同类的新类、`CodexPlayer/Index`；两个 Arcana 页的入口和文字全归 C（B 只交出合页类名和打开方法）；D 改常量时对应的 `CodexData.M3*/M4*` 非 Arcana 文件和 `Codex.*.hjson` 归 D（本轮 B 不碰这些数据文件）。写进 §2.4 |
| 6 | §2.3 HT 组、§5.4 第 3、4 条 | **同一轮互相等对方交接。** HT 与 A–D 同在 T1 并行，但 5.4-3 要求"每条调试器动作名在代码里真有"，而 B、D 在 T1 里才新增动作（三态报告、木人记录），E、F 在 T3 才有；§5.1 要求 HT 读"A–F 各组报告的手测怎么看"，那些报告此时还没写。5.4-4 把 M5 新条目推给集成者，等于 HT 交出的是半成品，集成者在 T2、T4 还要二次编辑同一个文件 | §2.3 表、§2.5、§2.7 | HT 在 T1 只做"M1–M4 旧来源去重成清单骨架"，M5 条目与动作名核对放到 T2（集成者）和 T4 并入时一次做完；或者干脆把 HT 整体挪到 T4 之后（见建议 4） |
| 7 | §2.6 F 组、§7 P4 | **`Mod.Call` 的调用时机没写，第 2 条命令可能整个不生效。** 本 mod 的 `GlobalNPC.AppliesToEntity` 读 `Signatures.Has`（`MirrorGlare.cs:42`），所以签名必须在 `OnModLoad` 里登记，注释写明"OnModLoad 在任何 NPC 初始化之前"（`SigilSystem.cs:87`、`Signatures.cs:101`）。别的 mod 从 `PostSetupContent` 调 `RegisterSignature`，晚于 NPC 初始化，`MirrorGlare` 等全局类可能已经对这个 NPC 判过"不适用"（tML 缓存时机我没核实，F 组第一步要反编译核）。另外 `AspectRegistry` 在 `PostSetupContent` 冻结（`AspectRegistry.cs:69-70` 会抛异常）、`Signatures` 登记表是普通字典、世界随机签名（`SignatureWorld.Rolled`）按世界加载时抽，调用在游戏中途到达都会出问题。计划只写了"入参校验" | 上列代码 | F 组任务写明：①只接受别的 mod 在自己的 `Load`/`OnModLoad`（我方先加载）期间的调用；②之后的调用返回 `false`；③先核 `AppliesToEntity` 在晚登记时的行为，核不通就改 `MirrorGlare` 等为 `lateInstantiation` 判断；④`modcall.md` 写出这个时机 |
| 8 | §1.2 洞见 HUD 行、§2.3 B⑤、§4.3 第 4 行、§2.6 E④ | **前提错误，会让 worker 白做。** ①"`InsightEye.png`、幻觉人影、`FlowRunes.png` 代码没用"不对：`InsightHud.cs:94` 读 `InsightEye`，`InsightHallucinations.cs:321、326` 读 `HallucinationFigureA`、`FlowRunes`。②"洞见 HUD 位置写死在顶部正中，要改成按屏幕宽算"不对：`InsightHud.cs:28` 已经是 `Main.screenWidth / 2 - IconW / 2, 44`；要查的只有"和别的 HUD 是否重叠"。③E④"各档粒子总数硬顶"已存在：`FxQuality.cs:24-32` 的表 `ParticleCap 300/1000/2500/5000` 和 `HardParticleCap` | 上列代码 | 删 B⑤ 的"接图"和"改比例"，只留重叠核对；§4.3 第 4 行删除；E④ 改为"核对各弹幕绘制是否读 `FxQuality.Particles/TrailLength`"，不再另设上限 |
| 9 | §2.3 A⑤、§1.2 S11 行、§7 P7 | **统一 `tools/art/*.py` 为 CRLF 在 git 里不会产生改动。** `git ls-files --eol` 显示这些文件在索引里全是 LF（`i/lf`），`core.autocrlf=true`（`C:/Dev/Git/etc/gitconfig`），没有 `.gitattributes`。工作区里 19 个文件是 LF，是因为写入时就是 LF；换成 CRLF 后提交，git 仍存成 LF，提交为空，且新 worktree 检出时自动成 CRLF。"19 个 LF 文件转 CRLF"作为 A 组的验收项无法用 git 验证 | `git ls-files --eol tools/art/m4_build.py` 等 | 删掉 A⑤ 和 P7，或改成"只在主工作区转换，不提交，不算验收"。`tools/gen_placeholders.py` 混合换行同理。M4 评审 S11 判为"可不改"，这里同意不改 |
| 10 | §1.2（"前几期留给 M5 的项"）、§1.3 | **有几项"留给 M5"的东西没进表，也没写"不做"。** ①`t6-review.md:151`：矩阵与真配方没有机器对照，建议 M5 前加游戏内动作"报告会选哪条配方"；②`t6-review.md:161`：7 个没有任何 `See` 引出的页（`arcana.brain`、`herbs.lingering`、`research.n_glyph3` 等），"待解锁"态永远出不来，建议 M5 补 `See`；③`m3/t2-c.md:78`：怪物图鉴分类整理，写"M5 图鉴整理"；④`t6-review.md` 3.9 的 t2-f 与 `m3-systems.md:770`：非物品使用来源的持续弹幕换手后按新手持物算，"M5 再给弹幕打标记"；⑤**音效**：`chosen-design.md` 11.2 估约 80 个音效、12 节第 10 条定"≤ 2 MB"，仓库里音频文件 0 个（`git ls-files` 无 `.ogg/.wav/.mp3`），代码只用原版 `SoundID`。M5 计划没有一个字提到音效 | 上列文档 | ①②③④ 各加一行，判"做/不做"和组。⑤ 必须在 §1.3 写成明确决定（做、不做、或进待定问题 P13），并写进 `chosen-design.md` 11.1 的回写项。我的倾向：②做（B 组，几行），①做（C 组，小），③④不做，⑤列待定问题让用户定，因为用户曾专门提过音效质量 |

---

## 2. 建议

### A. 分组与流程

| # | 位置 | 建议 |
|---|---|---|
| 1 | §8.2"可压缩的地方" | 与 §2.6 矛盾：2.6 说 E 的独占文件里"T1 的组已合并，没有并发"，8.2 却说 E、F 可在 B 或 A 没合时先开。E 要改 `Content/Glyphs/*.cs`、`Content/Ritual/**`、`Content/World/**` 的 `PreDraw`，这些是 C、D 的文件，必须等 C、D 合并后才能开；F 要读最终的 `Signatures`、`AspectSystem`。把 8.2 那句改成"E、F 必须等 C、D 合并，可以不等 A、B、HT" |
| 2 | §2.3 C 组 | C 组工作量最重：S4、S7、S13、双镜、11 处守卫、镇印、`c-balance.md`（M1–M4 约 40 个秘仪逐行）、矩阵、图录数字，共 9 项，预算 420 分钟。⑦（`c-balance.md`）是纯文档，可以交给 D（D 本来就写 `d-estimates.md`）或并进 HT，C 只留代码项 |
| 3 | §2.8 T5 | 150 分钟装不下。⑧ 是 M4 评审"没细读"的整块（Duke、Empress、Golem、Frost、Martian 的秘仪和弹幕、星核晶、以太、立枢、天穹仪式三条、洞见绘制、镶嵌 U11），M4 评审自己用 150 分钟只读了一半；①–⑦ 还有 M5 全部变更表。拆成两个只读 worker（M4 未读部分 / M5 变更），各 150，或把⑧ 缩到只读联机和乘区相关文件 |
| 4 | §8.1 HT 150 分钟 | 偏低：要读 §5.1 的约 30 份文档、去重、给每条配调试器捷径、按 5.4 逐条核动作名。按必改 6 的改法（HT 挪到 T2 之后由集成者并行做），建议给 240 分钟。条数估计也偏低：`m3-handtest.md` 已有 83 条（M1–M3），M4 评审 22 条，再加 M4 各组报告和 M5 新条目，去重后很可能 150–200，不是约 120 |
| 5 | 项目的省钱约定（`pref.workflow.credit_saving`，2026-12-04：积分少、尽量少开会话、简单活用 Sonnet 低思考、M5 有计划但不再单独评审计划） | 计划是 7 个组加 3 次集成加 T5 评审，会话数比约定多。可合并：HT 并入 T2 集成者；F 与 E 合成一个会话（二者互不碰文件，顺序做）；A（只画图、改脚本、写对比图）用 Sonnet。这样少 2 个会话，总工时不变 |
| 6 | §2.4 归属表 | 有主人缺失的文件：`Common/Research/**`（`M4Ids.cs`、`ResearchConditions.cs`、`SignatureClues.cs`）、`Common/CommonRegistries.cs`、`Common/HeldItems.cs`、`Common/StaticInitCheck.cs`、根目录 `ArcaneResonance.cs`（F 在 T3 才拥有）。加一行"其余未列文件：T1 期间不动，要动报 `question`" |

### B. 方案与数值

| # | 位置 | 建议 |
|---|---|---|
| 7 | §3.2 S7 | 不必新建 `SkySealHold : GlobalNPC`。`CounterLinkSync.PostUpdateNPCs`（`CounterLinks.cs:166`）已经每刻扫描所有联动 Boss 并读核心的减益剩余时间，在同一函数里对"有 K10 联动、无射线已出"的核心加 1 刻即可，少一个类，顺序也确定。要加"射线已出"状态时读 `SlowOneRay` 是否摘过减益（它摘掉后核心上没有 `SkySealDebuff`，冻结自然停止） |
| 8 | §2.3 C③（S13） | 预算基准没定：`ArcanaBossCap.GroupOf`（`ArcanaBossCap.cs:26-47`）按母体的 `lifeMax` 算 6%。月总的头、手、自由之眼有各自的生命值；把部件命中记到母体的 6% 里，等于拿母体血量去限部件的伤害。先定"部件命中折成占部件自己最大生命的百分比，再记入母体预算"还是"直接用母体 `lifeMax`"，并在 `c-balance.md` 写出理由 |
| 9 | §3.3 合页界面 | 余烬状态"读本人背包里是否有余烬"有漏洞：余烬做天穹封印时会被消耗（`SkySealRite.cs:134-138`），放进箱子或猪猪存钱罐里的也读不到。显示成"未得"会误导。要么只读背包加"已持有天穹封印秘印"，要么去掉"未得/已得"，只显示"本事件已领取"（需要本地一个标志，不进存档） |
| 10 | §2.3 D① | `tools/balance_check` 要像 `tools/rite_matrix` 那样引用已编译的 `ArcaneResonance.dll`（`RiteMatrix.csproj` 里的 `HintPath ..\..\bin\Debug\net8.0\ArcaneResonance.dll`），所以必须先编译才能跑；D 组任务里写明，也写明每个 worktree 路径不同。另外离线计算器是用常量重算"由这些常量推出来的表"，只能发现抄写不一致，不能发现平衡问题，§0 和 §6 风险1 不要把它说成"平衡实测" |
| 11 | §2.6 E②（S3） | 档位系数不必另造（"低档减半、中档 ×0.75"）：`FxQuality.cs` 已有 `Particles(count)` 和 `TrailLength(len)`，按档位缩放（低 300/高 2500 即 0.12，`TrailScale` 0.5/0.75/1/1.5）。直接用它们，保持全 mod 一致 |
| 12 | §2.6 E（特效范围） | chosen-design 6.3 的判读保护（亮度 ≤ 85%、敌人碰撞箱内 ≤ 60%、全屏闪光 ≤ 0.15 秒 ≤ 30%、扭曲 ≤ 0.6 秒且 Boss 战 ×0.5、队友特效 ×0.5、敌弹描边开关）是"特效性能调优"之外的另一项硬规则，M4 评审没读特效。E 或 T5 应抽查 M4 新弹幕和绘制是否守这几条，计划只查了 `Draw` 里不推进状态 |
| 13 | §5.2 手测排序、§5.3 规模 | ①段 11 太杂（三态、重叠、240 Hz、特效三档、存读档、联机、英文、计数器、`Mod.Call`、Calamity 共存），建议至少把"联机"拆成独立的第 12 段，因为联机项要主机加客户端、测试成本不同。②段 11 的图录条目要补"右侧导航点击不丢"（用户 12-04 反馈第 4 条，`r4-codex.md` 修过，没有手测条目）。③`m3-handtest.md` E 节列了 S1、S3、S4、S8、S10、S13：S8、S10 已判"不改"和"M4 已改名铭片"（`m4/t0-base.md` 0-14），清单里只需写"确认物品名显示为铭片"。④按"最早可测的进度"核对排段：史莱姆皇后、海盗、日食在打完肉山后就能测（计划放在机械 Boss 或世纪之花之后），只是排序不影响测试，但每条要写清最早可测的进度，避免用户为凑条件反复推进存档 |

### C. 预算结论（要求 5）

不离谱。2610 分钟由 12 项相加得到，核对无误（30+300+360+420+420+150+150+240+180+90+150+120）；墙钟 1200 同样加得上。同类参照：M4 约 91.5 小时 worker、55 小时墙钟，M5 为 43.5 和 20 小时，比例合理。偏差在三处：HT 偏低（建议 4）、T5 偏低（建议 3）、墙钟偏乐观。墙钟乐观在于 T1 里 B、C、D 三个组都要编译，但 §2.1 规定"同一时刻只有一个组编译"，三组各自在 360–420 分钟里要排队编译多次，实际 T1 会比 420 分钟长。我的估法是总 worker 约 2800 分钟（HT 加 90、T5 加 150）、墙钟约 1450 分钟（约 24 小时），纯凭上述结构推算，没有"打磨类"实测数据。

---

## 3. 待定问题逐条意见（§7 P1–P12）

| # | 意见 | 理由 |
|---|---|---|
| P1 S4 | **同意 B，但按必改 1、2 改写细节** | 方向对：堵住"不对准任意放"。但数据来源（行从柱来）、残印分支、软锁三处计划都没做到，见必改 1、2。C 方案（只在真克制时给）同意计划的否决：`TryApplyPillar` 每柱每事件只成功一次（`SigilSystem.cs:239`），别人先克制，你就没有 |
| P2 S7 | **同意 b，机制改成"每刻加 1 刻"** | 60 秒没有实测，克制白白过期会让 Boss 战的核心机制失效；有封顶就不会永不过期。机制细节见必改 3、建议 7 |
| P3 合页形态 | **同意图录专页** | 与 `CodexSynthesisTreeView` 同底图尺寸，M4 底图已按"无字无圈无线"画好。注意必改 5（`arcana.pillar` 入口的文件归属）和建议 9（余烬状态的读法） |
| P4 `Mod.Call` | **有条件同意 4 条命令** | 范围合理，chosen-design 11.1 点名"登记签名"。条件：①必改 7 的调用时机；②`RegisterAspects`、`RegisterSignature`、`RegisterBossClue` 里的 `aspectIds[]` 改成魔素**名字**（字符串）：魔素的复合项按名字登记、id 在 `PostSetupContent` 冻结时才定（`AspectRegistry.cs:10`），别的 mod 拿不到稳定的整数 id；③`Version` 返回整数版本号，方便对方判断接口是否可用 |
| P5 Calamity | **同意"不加代码依赖，只做共存手测"** | 仓库无任何 Calamity 引用（`git grep -il calamity` 无结果）；chosen-design 12 节第 11 条默认是"不依赖，弱引用兼容"，这是对设计默认的收窄，要在 T4 回写 11.1 时写明（计划 §2.7 已有回写项，把这条写进去） |
| P6 契约召唤、壁符文 | **同意不做** | chosen-design 11.3 第 1 项，且与"M5 只修不加"一致 |
| P7 `.py` 换行 | **反对，建议删除这一条** | git 索引里全是 LF，转换不产生提交，见必改 9 |
| P8 字体 | **同意不换** | 用户 12-04 反馈第 3 条已由 R4 做整数缩放和取整落点；先看手测再说。但 B③"研究桌、字形装配的文字改缩放 1"仍要做，那是同一反馈的遗留项 |
| P9 ±15% 门槛 | **同意** | 没有实机数据，不凭感觉调。补一句：门槛对照的是设计表里写的锚点；设计表里没有锚点的数（只标"估算"的）一律不动，进 `c-balance.md`、`d-estimates.md` 等用户手测 |
| P10 性能目标 | **有条件同意，删掉后半句** | "单系统每刻 ≤ 0.3 ms"可作为读数目标；"总帧时间不高于 M3 基线"没有基线数据，计划自己也写了（P10 理由栏），无法验收，删掉，改成"E 组先出读数，把数写进报告，用户手测时对照" |
| P11 不加新内容 | **同意** | 与 §1.3 一致。必改 10 里的 5 项"补进表"不算新内容（都是旧项目），音效例外：它是新资源，由用户定 |
| P12 联机压力 | **同意手测** | 仓库已有 `tools/rite_matrix` 和 `tools/hook_sim`，但都不涉及联机收发，所以"没有测试工程"在联机这一项上成立。计划里这句话改成"没有联机的自动化手段" |

---

## 4. 对照项核对记录（只列核对结果）

| 核对项 | 结果 |
|---|---|
| chosen-design 11.1 M5 行 5 项（平衡与实测、联机压力、特效性能、`Mod.Call`、Calamity）+ 可选 2 项 | 全部在 §1.1，同意判法 |
| M4 评审 S4、S7、S10、S11 | 全进表：S4、S7 见必改 1–3；S10 进 A、B；S11 见必改 9 |
| M4 评审第 4 节"没细读"清单 | 进了 T5⑧，预算不足见建议 3 |
| M4 review-fix 第 4 节的 11 个位置回拨文件 | 全进表，但 `AbyssBand` 归属错（必改 4）；其余 10 个目录归属核对无误：`MagnetChaosRite`、`RequiemSigil`、`SleepCloudProj`、`GearLockRuneProj`、`CounterKitRuntime`、`RainbowSlowGlobal` 在 `Content/Ritual/**`，`GlyphChill`、`GlyphHexes`、`GlyphHexesM3`、`GlyphReactions` 在 `Content/Glyphs/*.cs` |
| M3 t7-fix 第 3 节 S1、S3、S4、S8、S10、S13 | S1、S3、S4、S13 进表；S8（不改）、S10（M4 已改名）不用做，见建议 13③ |
| M3 t6-review 3.9 shortcut 清单 | 大部分并入估算表；漏项见必改 10 |
| §1.1 对仓库状态的陈述 | 无 `override object Call(`（核实）；无 Calamity 引用（核实）；`ArcaneClientConfig`、`ArcaneServerConfig`、`FrameClock`、`FxQuality`、`FxSafety`、`UiDraw.Text`（`UiKit.cs:84`）都在。"386 个 `.cs`、318 张 `.png`"是 `Content/` 下的数，全仓是 457 和 656，不影响结论 |
| §2.4 归属表里的路径 | 都存在；`Content/Debug/**` 归集成者但各组按 `ArcaneDebugger.RegisterAction`（`ArcaneDebugger.cs:84`）在自己目录登记，可行（`CauldronDebug.cs` 先例） |
| `tools/art` 换行统计 | LF 19、CRLF 27、混合 1（`gen_placeholders.py`），与计划数字（CRLF 29）略有出入，不影响判断 |
| 手测清单是否覆盖 M1–M5 | 有来源表、有段落，覆盖 M1–M5；排序大体按游戏进度，细节见建议 13 |

## 5. 没查

- 没反编译原版：柱事件能否重开、tML 为 `GlobalNPC` 缓存适用性的时机，都按"未核"写在必改 2、7 里。
- 没读各 `t*-a/b/c` 的手测小节来核对条数（用脚本按标题统计没有取得可信数字），建议 4 的"150–200 条"是用 83 + 22 加上 M4 各组报告推的，不是数出来的。
- 没读 `m4-systems.md` 第 1–10 节、各 `t*-matrix.md`，没读 `WardSystem`、`CodexPlayer`、`CodexSynthesisTreeView` 的实现。
- 没编译、没进游戏、没跑矩阵；`SkySealRite.cs`、`SigilSystem.cs`、`PillarSigils.cs`、`PillarResonanceRite.cs`、`CounterLinks.cs`、`ArcanaBossCap.cs`、`FxQuality.cs`、`Signatures.cs` 读了相关段落。
