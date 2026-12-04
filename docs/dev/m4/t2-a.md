# M4 T2-A 洞见组报告

> 分支 `m4/t2-a`，基线 main `f2773f6`，前缀 `M4-T2A：`。依据：`docs/dev/m4/plan.md` 2.1、2.4 的 T2-A 行；`docs/design/m4-systems.md` 1.1–1.7、2.2 表；`docs/dev/m4/t0-base.md`、`t1-slice.md`。
> 没进游戏、没合并、没推送。编译 0 错误 0 警告（`tools\build_locked.ps1`），`tools\check_mods_folder.ps1` 通过，`tools/codex_check.py` 161 页 1116 键中英一致、0 错。

## 1. 改了哪些文件

| 文件 | 状态 | 内容 |
|---|---|---|
| `Common/Players/InsightApi.cs` | 改（T0 桩 → 函数体） | `Get`/`Add`/`Tier`、新增 `TierOf`；公开签名不变 |
| `Common/Configs/ArcaneClientConfig.cs` | 改（只加 3 项） | `HallucinationStrength`（0–100，默认 100）、`HallucinationInBossFights`（默认关）、`WhisperSound`（默认开）；用 `LabelKey`/`TooltipKey` 指向本组 hjson |
| `Content/Research/Insight/InsightPlayer.cs` | 新 | 存档 `a.insight` v1、衰减、清明暂停、每分钟字形上限、档位事件、网络接收 |
| `Content/Research/Insight/InsightPlayer.Whisper.cs` | 新 | 低语、每日上限、签名谜语 |
| `Content/Research/Insight/InsightHallucinations.cs` | 新 | 幻觉 4 种：状态（刻）与绘制层（只读） |
| `Content/Research/Insight/InsightHud.cs` | 新 | 眼形图标与悬停 |
| `Content/Research/Insight/InsightSystem.cs` | 新 | 登记：消息 214、`OnNoteComplete`、`OnFirstScan`、调试器 2 个动作 |
| `Content/Research/Insight/InsightText.cs` | 新 | 取 `M4A.*` 文本（同 `F1Text`） |
| `Content/Codex/CodexData.M4A.cs` | 改（T0 空文件） | 3 页、别名、两处旧页引出 |
| `Localization/{zh-Hans,en-US}_Mods.ArcaneResonance.M4A.hjson`、`…Codex.M4A.hjson` | 新 | 低语 20 句、档位、悬停、配置文本、3 页 |

没动任何冻结文件或集成者文件。

## 2. 做了什么（对照 m4-systems 第 1 节）

- **数值**：存 `float` 0–100（存档按 ×10 取整）。来源：禁忌笔记 +10（`M4Ids.ForbiddenNotes`）；月亮事件 6 种首次扫描各 +1（四柱、拜月教徒、月亮领主头/手/核心/自由之眼算一种，键存档，只算一次）；`InsightSource.Glyph` 每现实分钟合计最多 +6（由 `Add` 夹，T2-B 只管传逐字形值）。
- **衰减**：读世界时钟（距黎明的时刻）每刻的变化，每游戏小时（3600 时钟刻）−1，睡在床上 −5。睡觉时时钟变快，按时钟走所以自然对。回拨或跳过超过 2 小时不算。
- **清明**：`Add(负, Decay)` 立刻减，并 60 秒内拒绝一切增长（T2-C 的清明剂调 `Add(p, -25, InsightSource.Decay)` 即可）。我自己的衰减不走 `Add`，不触发暂停。
- **解锁门**：`NoteVeil`（禁·一）完成前，除 `Debug` 外所有增长被拒（设计 1.6"之前洞见恒为 0"）。之前扫到的月亮事件物品记在 `pendingScans`，禁·一完成时一并加。
- **档位**：30/60/90 起为闻/见/溢；变档时调 `InsightApi.RaiseTierChanged`，升档在聊天栏说一句。
- **HUD**：眼形图标（15×7 格像素，代码画，虹膜按档位着色，见档以上有呼吸），悬停显示数值、档位、清明剩余秒数。没有进过禁·一且洞见为 0 时不显示；大面板打开时隐藏；`FrameClock.HoldMouse` 挡住点击。
- **幻觉 4 种**：人影（走到 12 格内散）、方块符文（用 `FxTextures.Runes`，依次亮起、3 秒淡去）、远处光点（`FxTextures.Glow`，颜色取随机基础魔素）、压低的耳语声（`Item29` 降调）。见档每 40–80 秒、溢档每 15–30 秒，同屏最多 3 个。亮度 ≤ 40% × 配置强度；Boss 战默认不生成且已有的淡出。
- **8 格保护**：生成前查一次，之后每 10 刻查一次（敌对 NPC 与敌弹，碰撞盒向外各扩 8 格）；靠近就以 0.1/刻淡出。不画在玩家 4 格内。
- **低语**：闻档起每 4 分钟（计数只在闻档以上走）一句，从 20 句池抽；点数 1–3，见 ×1.5、溢 ×2，向下取整，每游戏日最多 30 点，随机加到一种已发现魔素上。每游戏日第一句 30% 改成签名谜语（本世界已登记签名、是 Boss、玩家没读到第 2 魔素的，用学者的 `Scholar.AspectHint.*`，线索走 `SignatureClues.Reveal(…, ClueSource.Note)`）。游戏日以"夜末到黎明的时钟回绕"判定。
- **图录 3 页**：`research.insight`（禁·一完成后开）、`research.whisper`（洞见到过 30 后开，存档标志 `EverHearing`）、`research.forbidden`（拜月教徒击败后开）。引出：`research.notes`→`research.forbidden`，`glyph.seal`→`research.insight`，三页互相 `See`。别名已登记。

## 3. 联机：谁算数、谁同步

洞见是个人进度，只在本人客户端算，存在 `InsightPlayer`，**不同步**，服务器不判。`Get`/`Tier` 对非本机玩家和专用服务器返回 0。幻觉与低语全在本机，不发包。唯一的包：消息 **214**（服务器→本人客户端，`float` + `byte` 来源），只供调试器在联机时改洞见；`Add` 在服务器上被调用时转发它，客户端拒绝来源值超界或 |量| > 200 的包。215 空着。

## 4. 偏离与取舍

1. **HUD 位置**：设计写"灵气条旁"，但本 mod 没有灵气条（`AuraHud` 是持工具时的一行字）。图标放在屏幕上方正中、y=44（`InsightHud.Anchor`）。集成者想挪，改这一处。
2. **洞见要求 `NoteVeil`**：设计 1.6 说明了，T0 的 `CycleInsight` 用 `Debug` 来源绕过门，所以不受影响。
3. **签名谜语**会同时打出"线索"那一行（`SignatureClueStore` 自己打印，含魔素名）。谜语行在它之前。要不要去掉线索行，要改 `SignatureClueStore`（不是本组文件），默认保留。
4. **`ClueSource`**：谜语用 `Note`（文本"某页笔记暗示…"），没有新增枚举值（`SignatureClues.cs` 不归本组）。
5. 低语每日计数 `wp`/`rid` 存档，只在游戏里"看到黎明"时清零，读档跳日不重置（shortcut）。

## 5. shortcut 清单

- `InsightHud`：位置写死在顶部正中；眼形用矩形画，没有贴图（美术清单"HUD 眼形图标 3 档 1 张表"可替换，换时改 `DrawEye`）。
- 人影是几块矩形拼的占位；美术清单"幻觉人影 2、流动符文 1"没出图，符文用特效系统生成的符文表。
- 幻觉位置用窗口大小除缩放估视野；人影找地面最多扫 ±25 格，找不到就换一个位置，8 次都不行 5 秒后再试。
- 敌人判定沿用 `FxSafety.EnemyInside` 的口径（`!friendly && lifeMax > 5`，另排除城镇 NPC），不看 `dontTakeDamage`。
- 低语的签名谜语候选用 `Signatures.Registered`，里面有 T0 的四柱桩签名；它们不是 Boss（不是 `boss`、不在 `ShouldBeCountedAsBoss`），所以被过滤。
- 本组没有测试项目，没写测试。

## 6. 待集成

| 给谁 | 事 |
|---|---|
| T2-B | ① 洞见代价调 `InsightApi.Add(p, 逐字形值, InsightSource.Glyph)`，每分钟 +6 的夹在 `Add` 里，不用再夹；② 溢档反噬（扣 3% 最大生命、低于 30% 本发不放）由 T2-B 做，图录"洞见"页和 HUD 悬停的溢档说明已按设计写好，若 T2-B 改了，要同步改 `Codex.M4A.hjson`、`M4A.hjson` 的 `Hud.Tier.T3`；③ 图录"禁忌研究"页写了 5 张笔记的名字、出现条件和解锁（照 m4-systems 1.6），笔记的实际名字和条件以 T2-B 登记为准，不一致要改 `Codex.M4A.hjson` 的 `forbidden` 页。 |
| T2-C | 清明剂：`InsightApi.Add(p, -25, InsightSource.Decay)`，我会自动开 60 秒暂停。图录 `research.whisper` 页没写"清明剂"页链接，T2-C 的 `alchemy.clarity` 页由 `research.whisper` 引出（计划 4.2）：`research.whisper` 需要 `.See("alchemy.clarity")`，本组不知道它是否存在，没加；T2-C 在自己的 `CodexData.M4C.cs` 里写 `CodexRegistry.Get("research.whisper")?.See("alchemy.clarity")` 即可（`M4A()` 先于 `M4C()` 注册）。 |
| T2-E | 静谧护符读 `InsightApi.Get(Main.LocalPlayer)`（只在本机有值）。 |
| 集成者 | ① HUD 位置（上面偏离 1）；② 美术：眼形 3 档图、人影 2 张、符文 1 张若要替换，见 shortcut；③ 主 hjson 不用改（配置文本在本组 hjson，经 `LabelKey`）；④ 本分支的构建覆盖了 `Mods\ArcaneResonance.tmod`，在 main 合并后要重新打包，别直接用。 |
| 学者传闻 | 没加（计划 T2-A 行没要求）。 |

## 7. 手测路径（单机，调试器）

1. 调试器切到"洞见：设为 0/30/60/90（循环）"（T0），点到 30、60、90：每升一档聊天栏有一句；HUD 眼出现，悬停看数值。
2. 切到"洞见全套"：洞见加满、周围 8 只蓝史莱姆、立刻一句低语。站在史莱姆中间等 15–30 秒，看四种幻觉**不出现在它们或它们弹幕 8 格内**；靠近的会淡出。
3. 开 Boss（M4 召唤）：幻觉消失；配置里打开"Boss 战中的幻觉"后继续出现。配置"幻觉强度"拉到 0：全无。
4. 睡一觉：洞见按每游戏小时 −5 退。
5. 研究桌做完"禁·一"（T2-B 登记后）：洞见 +10，之前扫过的月亮事件之物一并加。
6. 图录：三页的开放条件；`research.notes` 与 `glyph.seal` 上有引出。
7. 联机：调试器改洞见，客户端图标变化（消息 214）。

## 8. 没查 / 没测

- 全部没进游戏：HUD 位置与悬停、幻觉的画面（人影形状、符文位置、光点）、240 Hz 下是否闪、睡觉衰减、低语与谜语文本、配置页的 `LabelKey`（`$` 前缀写法按 tModLoader 文档，没在游戏里看到标签）、联机包 214。
- `Main.GameViewMatrix.Zoom` 用来估视野，缩放不是 1 时的位置没试。
- 未反编译原版，`Player.sleeping.isSleeping`、`Main.dayTime/time` 按 tModLoader 1.4.4 公开字段使用，编译通过。
- 20 句低语中文按 `copy-style.md` 写过，没做第 14 节逐条自检的第二遍；英文只对照意思。
