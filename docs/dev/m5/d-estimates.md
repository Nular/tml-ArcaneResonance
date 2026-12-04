# 估算数集中表（d-estimates，D 组写）

> M5 T1 D 组产出，plan 2.3 D 行③。**这些数一律没动**（P9：设计表里没有写明锚点、只标"估算"的数不动，等用户手测后一次定）。
> 每行只回答三件事：数在哪、现在是多少、手测怎么判过高还是过低、往哪调。位置以分支 `m5/d`（基线 main `6b18577`）为准。
> **没进过游戏，也不是平衡实测。** 配合 `docs/dev/m5/d-balance-table.md`（常量与设计表是否抄写一致）和 DPS 记录动作"木人记录：10 秒 / 60 秒"（第 3 节）使用。
> 格式：中文，UTF-8 无 BOM，CRLF。

## 1. 逐项

| # | 数 | 位置 | 现值 | 来源（谁标的估算） | 手测怎么判、往哪调 | 改动归谁 |
|---|---|---|---|---|---|---|
| 1 | 钩索系数（枯荣轮转，世纪之花二阶段钩索移动） | `Content/Ritual/Arcana/Withering/WitheringRite.cs` `HookSpeed` | 0.8；设计写"钩索 −35%" | `docs/dev/m3/t1-slice.md`：模拟值；`t6-review.md` 3.9 "M5：手测后调系数（★）" | 二阶段对照开关克制，钩索明显慢约三分之一为对；慢不到就把系数往 0.65 调 | C（Ritual） |
| 2 | 蛾魔卵拦截率 | `Content/Ritual/Arcana/FalseSun/FalseSunRite.cs` `EggBlock` | 0.5（设计原文"蛋不孵化"，后续计划改成"产蛋少一半"） | `t5-a.md` shortcut 7；`t6-review.md` "几乎没少就把 `EggBlock` 提到 0.75（★）" | 日食里克制期间蛾魔卵数对比不克制；几乎没少再提到 0.75 | C |
| 3 | 学者"传闻"概率 | `Content/Npcs/ScholarNPC.cs:116` `Main.rand.NextBool(3)` | 每次对话 1/3 说传闻（只要还有没点亮的 Boss；肉后未点亮的多了，所以显得多） | `t4/t5-integrate`；`t6-review.md` "传闻比例手测看一次（★）" | 肉后学者对话里"传闻"出现太多就把 3 调大（5） | D（Npcs） |
| 4 | 不谐潮怪的数值 | `Content/World/DiscordTide/DiscordTideMonsters.cs`：`DiscordGhost` 生命 140／伤害 42／防御 10／击退抗性 0.5；`DiscordGolem` 320／56／20／0.2；`DiscordBat` 90／44／6／0.7；`DiscordShard` 200／30／12／0.3；`OffKeyOne.cs` 走调者 4200／60／18／0（Boss，`balance`、`bossAdjustment` 随难度） | 同左 | `t2-c`、`t6-review.md` 3.9 "潮怪数值没平衡" | 肉后到石巨人前的玩家（装订 4–6 阶）打不打得动、被打几下；生命太厚就降生命，伤害太痛降伤害（原版同阶段小怪：伤害 40–60、防御 10–25 做参照） | D（World） |
| 5 | 不谐潮进度参数 | `DiscordTideSystem.cs`：`Goal` 100、`RiftPoints` 10、`CooldownTicks` 5 游戏日、`TimeoutTicks` 20 分钟、`HotRatio` 0.08、`HotDissonance` 300、`MinSeen` 40、`MinHot` 6、`VictoryCalm` 150 | 同左 | 同上（调试器造潮，没真实世界） | 一场潮多久、冷却 5 天是否太长、开潮条件（热格 6 个）在正常世界是否几乎不触发 | D |
| 6 | 林地生物生成权重 | `Content/World/Grove/GroveCreatures.cs`：林地野兔 `SpawnChance` 0.5（只在林地）；灵火 0.12（白天）／0.3（夜晚） | 同左 | `t2-b.md`（生物权重估的） | 林地里站一会，兔子和灵火出现频率；太少调大，太多拥挤调小 | D |
| 7 | 深池环配方 | `Content/Mana/DeepPool.cs` `DeepPoolUpgrade.AddRecipes`：铜或锡锭 ×15＋神圣锭 ×4，工作台，要三王全灭＋研究 | 同左（源码里写 shortcut：配料是猜的） | `t2-a`；`t6-review.md` "手测看配方可得性（★）" | 三王后材料是否容易拿到（神圣锭 4 个在三王后有没有）；太容易或太难就换材料 | D（Mana） |
| 8 | 深池调谐折减 | `Content/Mana/DeepPool.cs` `ManaPoolTuning.Cut` 0.10、`Yield` 1.2 | 同左 | M3 设计 5.5 | 与书芯减免取较大，不叠（离线表第 7 节已核） | D |
| 9 | 贤者之釜容量 | `Content/Alchemy/PhilosopherCauldron.cs:32` `Capacity` | 100 | `t3-integrate-2`（M4） | 一次融合要的点数与容量的比；容量不够频繁满出就加大 | D（Alchemy） |
| 10 | 点金耗律点数、污染 | `Content/Alchemy/Cauldron/CauldronRecipes.cs` `CauldronLadder`：`In` 10、`Out` 9、`OrderNeed` 5、`Pollute` 20 | 同左；"10 根换 9 根、不谐 +20"是设计数（`In` 10、`Out` 9、`Pollute` 20 已对上），`OrderNeed` 5 只在 `PhilosopherCauldron.cs` 类注释里写"10 锭＋5 点律"，没有设计锚点 | `t6-review.md` 3.9 "点金耗律 5 点" | 做一次点金，釜里要攒几次律才够；太难就降 `OrderNeed` | D |
| 11 | A 类镶嵌等比缩小 | `Common/Players/ArcaneZones.cs` `ClassAScale`（全部 A 类按同一比例乘 `(20%−装备区)／份额总和`） | 设计 18.5%，强度 1.25 时 20.6% 夹到 20%（离线表第 6.2 节核到） | `t3-integrate-2.md` shortcut | 三孔全 4 阶＋律环时某个效果被削太狠就改成"按份额从大到小削" | D（Players） |
| 12 | 池心坠池边失效 | `Content/Accessories/Accessories.cs` `PoolHeartPendant`：`RegenPerSecond` 2、`RegenRange` 8、`SwallowBonus` 0.05；池边 6 格内回魔已到上限，坠子加的 2 点被 `ClampManaRegen` 截成 0 | 同左（文字已写明只在离池 6–8 格有用） | `t2-e.md` 第 62–65 行；`t3-integrate-2.md` 指挥已定 1 | 玩家要池边也有用时，让戴坠子时 `ManaPoolTE.RegenPerSecond` 上限多放 2 点 | D 或集成者（`Content/Mana/ManaPool.cs`、`ArcaneLimits`） |
| 13 | 星蚀形系数 | `Common/Casting/SpellBalance.cs` `FormDamage(Eclipse)` | 3.6（设计 `m4-systems` 2.2 写"整根柱按 3.6 个 22 刻计进 M"） | `t2-b.md`；M4 报告标估算 | 木人记录里带星蚀的页对比 Strike；明显压过 Strike 就降系数（离线表第 4 节只核 Bolt/Strike） | D（Casting） |
| 14 | 逆时占一个读取项 | `GlyphPage` 读取：放在句子前会占该发 `S` 个读取项里的一个，页末判 `CastEmpty` 不能存 | 行为 | `t2-b.md:134` | 觉得占位太凶，改成"不占项"要动 `TakeOne`（`Common/Casting/GlyphPage.cs`） | D |
| 15 | 终极冷却不存档 | `Content/Glyphs/UltimateCaster.cs` `UltimatePlayer.Cooldown`：不存档，`OnEnterWorld` 清零 | 30 秒（`SpellBalance.UltimateCooldownTicks` 1800） | `t2-b.md`（设计 `m4-systems` 3.2） | 进世界后第一发终极总是可用：对"冷却只限 3 秒爆发"无影响，手测只看一次；介意就改存档（加一个 `SaveData`） | D |
| 16 | 虚步落点回退 | `Content/Glyphs/GlyphVoidProj.cs` `OnLand`：落点在方块里时沿来路每步半格回退，最多 8 步（4 格），找不到就不移，且没有任何提示 | 8 步 | `t2-b.md:133` | 玩家抱怨"没动"时增加步数或加提示 | D |
| 17 | 暮帘窗口 | `Content/Ritual/Arcana/Empress/EmpressRite.cs` `MidnightFrom` 10800、`MidnightTo` 21600（夜晚中间三分之一，按 `Main.time`） | 同左 | `t4-b`（设计只写"午夜前后"） | 夜里造阵，时间窗口够不够；太窄就放宽 | C |
| 18 | 镇印存在时间 | `FrostHearthRite.EffectTicks` 108000 刻（30 分钟）；`MagnetChaosRite.EffectTicks` 90000 刻（25 分钟） | 同左，但事件一结束就撤（M5-C 已做：`WardSystem.RegisterKind(isOver)`），30/25 分钟只是上限 | `t5a.md` shortcut 1；M5-C 已改"事件结束即撤"，上限仍是估算 | 镇印在事件结束后还在，下一次同类事件是否误触发 | C |
| 19 | 磁乱小怪减速、飞碟 | `MagnetChaosRite` `MoveKeep` 0.85、`SaucerKeep` 0.8、`BubbleBlock` 0.5 | 同左 | `t5a.md`（设计 −15%、−20%、一半） | 手测看火星小怪是否明显慢；常量与设计一致，只看感觉 | C |
| 20 | 松露虫 1 条 | `StillWindRite` 祭品：松露虫 ×1、水桶 ×2、飞翔之魂 ×5 | 1 | `t4-a.md` 第 183 行 #9 | 一次布阵少一次召公爵的机会，嫌贵就换祭品（同一处） | C |
| 21 | 通用四式数值 | 见 `c-balance.md` 第 3 节第 34–37 行：封锁定身 90 刻、Boss −10%、镜幕 8 秒、锚定 `Pull` 0.20、唤引拉 2 秒 | 同左 | `t5-bc.md` | 通用秘印无设计数，只看"比专属弱、不改 Boss 机制" | C |

## 2. `SpellBalance` 里标 `[estimate]` 的整段（不是单个数）

源码在 `Common/Casting/SpellBalance.cs` 的注释里自己标了 `[estimate]` 或 "tuned in M5"。**这些都没有设计锚点，一个都没改**；木人记录能给出"整页链的 DPS ÷ 锚点"，但不能分到单个数，所以只能整段观察。

| 段 | 内容 | 手测怎么看 |
|---|---|---|
| 书基础 | `BaseDamage` 12、`UseTime` 22（"tap ≈ 31 DPS，介于紫晶杖和钻石法杖之间"） | 木人记录：Bolt 敲击 DPS（装订 1） |
| M2 效果（A2） | 治疗 `HealAmount`／`HealBank`，汲取 `DrainMana`／`DrainBank`，困惑、浸湿、拉扯、标记（`MarkDamageTaken` 0.08）、中毒、碎裂（`ShatterDefense` 8）、生根（0.5／Boss 0.1）、浮空、净化（`PurifyBonus` 0.25）、牵引、光球、洞察、羽落；增强 `AreaScale` 1.35、`SplitDamage` 0.4、`ChainDamage` 0.6、`SeekRange`／`SeekTurn`、`DelayDamage` 1.15、`DelayTicks` 40 | 每个效果各单独放一页，看数值是否"够用但不超过设计"；表里的 `DelayDamage`、`ArrangeCap` 已与设计一致 |
| M3-g5 印位与六个新效果 | 回响（0.06／36 刻／0.5）、超载（120 刻／×6.0／耗魔 ×5.0）、契约（3%／50%／+3%）、射线、环绕、召唤（`FamiliarShots` 9）、霜凝／雾隐／晶刺／腐朽／雷殛／灵缚 | 回响与契约折合 +3% 已在离线表第 8 节核；其余看手感 |
| M4 终极、吞池、禁忌 | `UltimateCooldownTicks` 1800、`UltimateSeconds` 3、`UltimateBossShare` 0.06；四形状（焚日 6 击、碎星 16 枚、星云坠 2 秒吸＋炸、星陨 5 颗）；吞池 `PoolSwallowShare` 0.20；禁忌的洞见点数、逆时 `RewindDelayTicks` 180／`RewindDamage` 0.5／`RewindSlow` 0.8、虚步、群盲 120 刻、噬灵 5 魔力、星蚀 20 刻一击、名之缄 0.5 | 木人记录：带终极的页 30 秒窗口内 DPS；Boss 上不超过 6% 最大生命要在 Boss 战里看（木人不是 Boss） |
| 配伍反应 | 冻结 60 刻（Boss 减速 90 刻、0.15）、蒸腾 `VaporShare` 0.3、燎原 6 格／4 个／180 刻、溃甲 +4 防御 150 刻 | 每条反应放一次看是否触发、数量级是否合理 |

## 3. 手测用的 DPS 记录动作

调试器多了两项（右键切到它，左键运行；联机时走 `DebugAction` 消息，服务器上执行）：

| 动作 | 做什么 | 怎么读 |
|---|---|---|
| "木人记录：10 秒" | 找 60 格内的木人，没有就在身前 8 格造一个；打木人第一下开始计时，10 秒后回一行：下数、总伤害、DPS、阶段、该阶段锚点、÷锚点、落在哪一档 | 随手 0.76–0.83、认真 0.84–0.93、Bolt 满投入 0.95–1.19、Strike 满投入 1.33–1.67、Strike＋延迟到 1.92（`m3-systems` 5.4）。低于 0.6 或高于 2.0 标 ✗ |
| "木人记录：60 秒" | 同上，60 秒窗口 | 同上；60 秒更接近"连续输出"，包含蓄力段 |

读数是**单体木人**：分裂、连锁、阵、环绕对多个敌人的加成不在里面；木人不是 Boss，所以 10% 单发账本和秘印、终极的 6% 上限不起作用。它给用户的是"把设计表放在手边对一下"，不是平衡结论。

## 4. 没做、没查

- 没进游戏，所有"手测怎么判"都是读码得来的建议。
- 第 1 节里 C、D 以外的文件（`Content/Ritual/**` 归 C）我只列了位置，没改；归 C 的数值由 C 组的 `c.md` 与集成者决定。
- `SpellBalance` 第 2 节只列了段落，没有逐个常量和设计比对（没有设计锚点可比）。
- 没逐条核对 `t*.md` 报告里的 shortcut 与代码是否仍一致，只取了 plan 1.2 点名的那些。
