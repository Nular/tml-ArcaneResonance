# M3 S2：能量链最小闭环

分支 `m3/s2`，worktree `C:\Dev\projects\misc_prj\tml_prj\ArcaneResonance-wt\s2`，从新的 main（342bb63，已含 S1）开出。
按 `docs/design/m3-systems.md` 第 2.4、2.4.1、2.4.3 节和第 7 节 S2 行实现：R1＋R2＋R3＋可见性（R4 已删，净化只清不谐、不返还灵气，本次没有改净化任何一处代码）。
`dotnet build --no-incremental`：0 error CS，0 warning CS。**没进游戏测，没测联机。**

## 范围与实现

- **R1 汲取**（`Content/Mana/ManaPool.cs`）：`ManaPoolTE.FillFromBlooms` 按本池扫到的花**各自的灵气格**分组；每格前 `FreeBloomsPerCell=6` 朵不抽灵气、照常产魔力；第 7 朵起每朵每周期（2 秒）向 `AuraSystem` 申请抽 `ExtraDrainPerCycle=0.5` 点，按格累加小数到整数才真正抽（`AuraSystem.AddAura` 在"抽后仍 ≥100"才成功，拒绝时保留累计值等下次）；当周期里这笔抽取没有成功，那些"多出来的"花当周期不产魔力。新增 `LastGain`（本周期实际汲取的魔力点数，同步给客户端，供悬停显示）。
- **R2 施法/炼金/仪式抽灵气**（`Common/Aura/AuraSystem.cs`）：单一入口 `AddDissonance` 里新增 `DrainForDissonance`：只在 `delta>0`（新增不谐，不含净化的负值）时按 `delta/2` 累加小数，凑够整数、且抽后仍 ≥100 才真正抽；`Dissonance.Pollute`（单人/服务端直接路径）和 `Dissonance.HandleReport`（服务端收到客户端报告）都走同一个 `AddDissonance`，所以两条路径都自动获得这个副作用，不用分别改。`SpellBalance.Pollution` 和调用处加了说明：传入的 `mana` 必须保持"未乘装订耗魔倍率"——核实后发现**现在 `SpellBalance.ManaMultiplier` 本来就没有接到 `SpellChain.BaseMana`/`ManaCost` 上**（S1 只做了显示），所以这条暂时是自动满足的；写了注释作为以后接上倍率时的护栏，没有改行为。
- **R3 不谐拖慢恢复**（`Common/Aura/AuraFlow.cs`）：灵气的**负偏差**（drain）的衰减改成"每 m 步才做一次"，`m=1+⌊该格不谐/250⌋`，用 `(步计数+格下标)%m==0` 错开；扩散（diffuse）和正偏差（盈余）的衰减不受影响。新增 `AuraFlow.Reset()`，世界切换时清步数计数器。
- **可见性**（2.4.2，只做 R1/R2/R3 相关部分，调谐／R7/R8 部分留给做 R7 时一起加）：
  - 灵气 HUD（`Content/Ritual/AuraHud.cs`，持有仪式类工具才显示的那行）：灵气后面加趋势箭头（↑/↓，和上一帧同格比较）；不谐 ≥250 时追加"（恢复 ×1/m）"；整行颜色现在综合灵气（灵枯橙、浓金）和不谐（高紫）取最醒目的一种，不再只看不谐。另外新增一条**不依赖持什么道具**的提醒：站在不谐 ≥300 的格里，约每 20 秒一次聊天提示指向净化（设计说"给一次提示"，这里做成有冷却的提醒，更实用也不算吵，在报告里说明这个理解）。
  - 产能花悬停（`Content/Mana/ManaBloom.cs`）：成熟花显示本格灵气、本格成熟花数 `n/6`，超过 6 朵加"（在抽灵气）"；未成熟的花，灵气 <50（`DrainedAura`）时加"（停滞：灵气不足）"。
  - 魔力池悬停（`Content/Mana/ManaPool.cs`）：原有"魔力 x/y | 产能花 n"后面加"本轮(2秒)汲取 g"。
- **AuraDrain 开关**（`Common/Configs/ArcaneServerConfig.cs` 新增 `AuraDrain`，默认开）：关掉时 R1、R2 都不抽灵气（退回 M2 行为），R3（不谐拖慢恢复）和不谐本身的 `Dissonance` 开关各自独立，不受这个开关影响。
- **老世界一次性提示**（`AuraSystem.cs`）：`AuraSystem.SaveVersion` 2→3，新增 `drainNoticeGiven`。读到 v1/v2 存档（没有这个字段）判定为"还没告诉过"，世界加载后只要有玩家在线就广播一次聊天提示（单人 `Main.NewText`，联机 `ChatHelper.BroadcastChatMessage`，和 `AuraNodeSystem` 的 Boss 节点提示同一写法），之后置位、随存档写回。全新世界（没有旧存档）默认已经"告诉过"，不会弹。
- **调试器**（`Content/Debug/ArcaneDebugger.cs`）新增 `Aura100` 模式：把当前格灵气和自然值都设成 100，贴着灵枯线，配合连续施法手测 R2 的下限。

## 改动文件

- `Common/Aura/AuraFlow.cs`：R3 的分步衰减
- `Common/Aura/AuraSystem.cs`：`DrainEnabled`、`DrainForDissonance`、一次性提示（存档 v3）
- `Common/Casting/SpellBalance.cs`：`Pollution` 的护栏注释
- `Common/Configs/ArcaneServerConfig.cs`：新增 `AuraDrain`
- `Content/Debug/ArcaneDebugger.cs`：新增 `Aura100` 模式
- `Content/Glyphs/SpellCaster.cs`：`Pollute` 调用处注释
- `Content/Mana/B2System.cs`：`B2Text` 的英文兜底文本
- `Content/Mana/ManaBloom.cs`：悬停文本（本格灵气/花数/停滞/汲取中）
- `Content/Mana/ManaPool.cs`：R1 的分格逻辑、`LastGain`、悬停文本
- `Content/Ritual/AuraHud.cs`：趋势箭头、颜色、恢复速率、独立的高不谐提醒
- `Localization/zh-Hans|en-US/Mods.ArcaneResonance.hjson`：以上新文本，中英都加

编码：全部 UTF-8 无 BOM、CRLF、裸 LF 为 0（与 HEAD 一致，已用 `UTF8Encoding($false)` 规范化并复核）。

## 已知限制 / 风险

- **worktree 打包成了 `s2.tmod`，不是 `Mods\ArcaneResonance.tmod`**：worktree 目录直接叫 `s2`（没有再嵌一层 `ArcaneResonance` 子目录），tModLoader 的构建按目录名定了 mod 内部名，所以 `Mods\` 目录下多出一个 `s2.tmod`（1.16MB），`ArcaneResonance.tmod` 本身没被覆盖（时间戳仍是 main 那次打包的）。这和原来预期的"worktree 编译会覆盖 ArcaneResonance.tmod"不一样，如实记录。`s2.tmod` 是构建产物，不建议手动删除后又需要它来验证 0 错误 0 警告；如果不想让它出现在游戏的 mod 列表里，回主目录重新打包一次 main 之前，可以手动删掉这个文件。
- **调谐槛（R7/R8）的可见性没做**：第 2.4.2 节魔力池悬停表里的"调谐魔素、是否与格倾向一致"依赖 R7 的调谐槛，S2 没有槛可显示，留给做 R7 时一起加。
- **R1 的"6 朵免抽"按每个池自己扫到的花分组，不是全局按灵气格**：一朵花同时在两个池范围内时，两个池各自处理一次（沿用 `ManaPool.cs` 原有的 shortcut 注释），所以紧邻的两个池理论上可能让同一批花被当成"两份 6 朵"算两次免抽。按现有代码规模判断是可接受的既有简化，不是本次新增的问题。
- **耗魔倍率尚未接到实际耗魔上**：确认 `SpellBalance.ManaMultiplier`（S1 加的表）目前只用于书的提示行显示，没有乘进 `SpellChain.BaseMana`/`SpellCaster.ManaCost`。这不是本任务的范围，但如果以后要接上，要记得 `SpellBalance.Pollution` 的输入必须继续用接之前的基础耗魔（已加注释）。
- 不谐 ≥300 的聊天提醒做成"约 20 秒一次的冷却提醒"，不是严格的"只提示一次"，报告里说明了这个理解上的取舍。
- 打包会覆盖本地构建产物（`s2.tmod`，见上）；main 的 `ArcaneResonance.tmod` 未受影响。

## 手测步骤（照第 7 节 S2 那行）

准备：服务器设置打开"调试工具"（DebugTools）。用调试器的 `Kit`/`KitM2` 拿到魔力池、产能花种子等物品；用 `PlaceNode` 在头顶放一个灵气节点（用于"节点格"的测试）。

1. **节点格 12 朵花**：找或放一个节点，在同一个灵气格里种 12 朵产能花都养熟，旁边放一个魔力池。设计表给的是"魔力/秒"（节点格约 5.18），池每 2 秒结算一次，所以悬停魔力池看到的"本轮(2秒)汲取"应接近 `5.18×2≈10` 点；节点格灵气应从约 375 回落到约 348 附近（悬停产能花查看"本格灵气"）。
2. **普通地表 12 朵挤一格**：远离节点的地表，12 朵种在同一格，灵气应落在约 123；"本轮汲取"应接近 `1.81×2≈4` 点。
3. **12 朵分两格（每格 6 朵）**：同样 12 朵，分两个相邻灵气格各 6 朵，产出应和"现状"（M2，无 R1 影响）一致，即不触发任何免抽之外的惩罚。
4. **连续施法后的不谐与恢复**：找一块灵气较高的格子（如地下，Base≈230），连续施法几十次，观察不谐上升（聊天或 HUD 持仪式类工具时看"不谐"数字）；不谐到 250 后，悬停仪式工具查看 HUD，应出现"（恢复 ×1/2）"；继续到 500 应是"×1/3"。
5. **净化后恢复**：对同一格做一次净化（字形、秘仪或调试器直接 `Dissonance400` 反向验证——调试器没有"减不谐"模式，可改用仪式或字形净化），确认不谐下降后 HUD 的恢复倍率立刻变回 ×1（或消失），灵气数值本身没有跳升（净化前后灵气数字不变，只是恢复速度变了）。
6. **灵枯下限**：用调试器 `Aura100` 把当前格压到 100，单人持续施法（Bolt 连打），确认灵枯（HUD "（灵枯）"或 `SpellFactor` 的 −10%）不会出现，不谐正常累积。
7. **H5 耗魔倍率下不谐不过 300**：当前没有装订到 H5 的实际耗魔倍率生效（见"已知限制"），所以这一条目前等同于按基础耗魔算的单人连续施法不谐不过 300（设计表里单人 108 点的平衡值），已经满足；等以后耗魔倍率真的接上耗魔计算后要重新核对 `SpellCaster.cs` 里传给 `Pollution` 的 `mana` 是否仍是未放大的值（已加注释提醒）。
8. **节点格叠加（12 朵花＋有人施法，第 2.4.3 节 #7，设计标注"未模拟"）**：在步骤 1 的节点格旁继续连续施法，记录灵气是否仍能稳定在一个值附近（即两种抽取同时作用下不会把灵气打穿到 0 或剧烈震荡），把观察结果记下来（本次实现未做额外模拟，交给手测）。
9. **老世界提示**：用一个 main 收尾之前（S1 之前、没有本次改动）的旧存档进入世界，应看到一次聊天提示（内容见 `Ritual.Hud.DrainNotice`）；退出重进不应再弹第二次。

以上 9 步本次均未在游戏里执行（这是代码交付，不是手测环节），留给下一步真正进游戏验证。
