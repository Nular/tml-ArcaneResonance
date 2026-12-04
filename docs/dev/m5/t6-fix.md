# M5 T6 修复报告

> 依据 `docs/dev/m5/plan.md` 2.8 T6 一行，评审 `docs/dev/m5/t5a-review.md`、`t5b-review.md`。在 main（基线 `b9aee33`）上做，提交前缀 `M5-T6：`。没进游戏；行为结论来自读代码、编译和游戏外的矩阵。

## 1. 做了什么

| # | 来源 | 改动 | 位置 | 行数 |
|---|---|---|---|---|
| 1 | T5a **必改 M1** | 炉心、磁乱的"每座结界一份计时表"每秒清一次：键不在**醒着的**同种结界里的条目一律删。联机客户端不跑 `OnTrigger`，旧版留着第一座的 0 值，同一格重建后永远没有暖意／磁场减速；现在重建后第二次触发从满值开始 | `Frost/FrostHearthRite.cs`、`Martian/MagnetChaosRite.cs` 各加 `PostUpdateEverything` | +26／+23 |
| 2 | T5b **必改 1** | `c-balance.md`、`d-estimates.md` 里写"还没做"的几处改成和代码一致：天穹封印（S7 已做，冻结最多 180 秒）、炉心／磁乱（事件结束即撤，30／25 分钟只是上限）、四柱（S4 余烬已由服务器判）、双镜（每次施放各 6%）、`d-estimates` 第 18 行；顺手把 S13 行的 `GroupOf` 路径改成 `Content/Ritual/Arcana/VeinChain/ArcanaBossCap.cs` | 两份表 | 7 行 |
| 3 | T5a **S2** | 结界加不上（世界已有 32 座）时，把供品退还给起始者并提示，阵核留在阵心。新 `WardSystem.Refuse(starter, kind)`（退还＋聊天提示，服务器发给起始者）；**8 个**用 `WardSystem.Add` 的仪式都接上（炉心、磁乱，还有镇渊钉、断途石圈、朱月潮汐、守晶叠阵、海雾帷、调律长鸣：同一写法，一并改，每处 +2 行）。新文本键 `Ritual.Rite.WardFull`（主 hjson 中英） | `WardSystem.cs` 及 8 个仪式文件、主 hjson | +20 与 +16 |
| 4 | T5a **S4** | 完成时复查：天穹仪式三条（唤陨、星雨、终月）开头 `StillReady`：冷却还在就退还供品、出"天空还在平息…"（用已有的 `Ritual.Rite.Block.Cooldown` 键，不加新键）；立枢 `Complete` 开头查 `Created ≥ MaxCreated`，满了走原来的退还分支 | `Sky/SkyRites.cs`、`World/Nodes/NodeCreateRite.cs` | +26／+3 |
| 5 | T5a **S7** | 以太冷却不因进服、重进世界而重置：计时改成本人客户端按刻倒数的"剩余刻数"表（`PostUpdate` 每刻减 1），`SaveData`/`LoadData` 按**物品名**存取（`ItemID.Search`），不再 `OnEnterWorld` 清空；最长 7200 刻（120 秒）封顶读档值。换武器不重置本来就是这样（按武器类型各一份，设计如此）。对外接口 `SecondsLeft(Item)` 不变 | `Inlay/AetherWard.cs` | +36／−7 |
| 6 | T5a **S11** | 秘印仪式完成时若起始者已离线：把 `te.Core = default;` 挪进 `if (starter != null && starter.active) { … }` 里，没人领秘印时阵核留在阵心，不再被吞。20 处（`CrystalFork`、`Cultist`、`Domain`、`StillWind`、`Empress`、`FalseSun`、`GearLock`、`GenericArcana.Give`〔通用封锁／镜像／锚定／唤引共用〕、`Golem`、`Hearth`、`PillarResonance`、`WetWood`、`Requiem`、`RustRain`、`SkySeal`、`SleepCloud`、`TrueSight`、`TwinPrism`、`VeinChain`、`Withering`），脚本逐处同一写法替换，每处移 1 行。供品照扣（评审说退还或照扣都可以）；`Grove`、`Burst` 本来就对 | 20 个仪式文件 | 每处 ±1 |
| 7 | T5b 建议 2 | `NotAimed` 灰字只对"核心与某根柱配对"的召唤秘印出（对准失败的四柱秘印）；月亮事件里用通用唤引等别的召唤秘印打小怪，不再每发都出 | `EmberGrant.cs` `Consider` | +10／−2 |
| 8 | T5b 建议 5 | `d.md` 顶部加一行"第 0 节守卫、第 4 节、D6/D7、shortcut 7 已在 T2 撤销，见 `t2-integrate.md` 第 2 节" | `d.md` | +1 |
| 9 | T5b 建议 6 | `handtest.md`：动作名 `M4 进度：拜月教徒` 全部写成真名 `…（开/关）`；H12-13 碎星追踪改成"B 放、A（第三方）看到直线、B 看到追踪" | `handtest.md` | — |
| 10 | T5b 建议 7 | `AuraHud.cs` 两行多一个 Tab，对齐 | `AuraHud.cs` | 2 行 |

**阈值检查**：没有一项超过约 40 行的单点改动（最大是 S7，+36／−7）；没有一项改联机协议（S2 的提示走原版聊天，S4 的冷却键复用）。S11 是 20 处机械同写法，合计 ≈ 40 行，作为一项做了。T5a S5（立枢"已创造数"要加 `NetSend`/`NetReceive`）要改世界同步数据，按规则留后。

## 2. 未做（逐条）

| 来源 | 项 | 原因 |
|---|---|---|
| T5a S1 | 后加入的客户端暖期／磁场计时从头开始 | 没在选定范围；要用同步的 `ActiveTicks` 推已过刻数，改两个仪式的 `WhileActive`，留后（M1 已让它至少是干净的从头开始） |
| T5a S3 | 炉心回血 `MaxRegen - lifeRegen` 算式 | 没选；评审自己判"属结界短时效果，不计上限"，只是算式给人封顶的错觉，留后改注释 |
| T5a S5 | 立枢"已创造数"不同步 | 要写进世界数据 `NetSend`/`NetReceive`，动联机协议，**留后** |
| T5a S6 | 唤陨失败提示不分"上限满／没落成" | 没选 |
| T5a S8 | 洞见幻觉可能短暂盖住敌人 | 没选；改检查频率和淡出速度会改观感，要先手测 |
| T5a S9 | 立枢与移植的落点规则不一致 | 设计问题，等用户定 |
| T5a S10 | 立枢阵核排除磁魔素 | 设计问题，等用户定 |
| T5a §5 | 石巨人铭文免疫不看距离 | 没选；设计原文如此 |
| T5b 建议 1 | E 判读保护表三行"层和"漏数注释外的层 | 没选；超出约 10%，文档微调 |
| T5b 建议 3 | `PerfProjectileDraw` 关闭时不是严格零 | 没选；只是 `e.md` 与类注释的措辞 |
| T5b 建议 4 | `PillarCastSeen` 订阅者抛异常会中断施放 | 没选；现在只有一个订阅者 |

## 3. 手测复测（已加入 `handtest.md`）

新增 11e 小节 H11-28–H11-32：炉心／磁乱同格重建（H11-28★）、天穹仪式与立枢同时完成（H11-29）、以太冷却跨进服（H11-30★）、通用唤引不再灰字（H11-31）、结界满 32 座（H11-32，难构造，读码为准）；联机段加 H12-25（★ 炉心／磁乱重建，客户端）、H12-26（起始者断线，阵核留在阵心）。全表现在 **177 条，★ 116 条**，无重号。

## 4. 检查

| 项 | 结果 |
|---|---|
| `dotnet build --no-incremental` | **0 error CS，0 warning CS**；编前查过没有别的 `dotnet` 进程；编后 `dotnet build-server shutdown`。`tools\build_locked.ps1`、`check_mods_folder.ps1` 被执行策略拦住，没有绕过 |
| `tools/rite_matrix` | 0 ✗、0 ⚠、0 `[ ]`，"游戏外检查：全部通过"（本批没改配方，也没改矩阵） |
| `python tools/codex_check.py` | 188 页，1320 zh 键＝1320 en 键，0 ERROR 0 WARN |
| 语言文件 | 76 对 `zh-Hans_*`／`en-US_*` 键集合全部一致；主 hjson 新增 `Ritual.Rite.WardFull` 中英都有，中英只差原有的 57 个 en 自动键 |
| `Mods\` | 只有 `ArcaneResonance.tmod`（06:27:29，dll 06:27:28，之后没再改代码）；`enabled.json` 本 mod 只有 `ArcaneResonance` |
| 编码 | 改过的 `.cs`、`.md`、`.hjson`：保持原 BOM 状态（无 BOM）、CRLF、裸 LF 为 0（脚本逐文件核过）；`chosen-design.md` 本次没动 |

## 5. 没查 / 风险

- **全部没进游戏**。最该先看：H11-28／H12-25（M1 的重建）、H11-30（以太冷却存档：`ItemID.Search.GetName/TryGetId` 对 mod 物品名的往返，读码推的）。
- S2 的聊天提示在服务器用 `ChatHelper.SendChatMessageToClient`，单人用 `Main.NewText`；没验。
- S11 的"没人领秘印"路径只能靠联机断线构造（H12-26）。
- 评审中 T5a 的"没读的部分"仍然没读。
