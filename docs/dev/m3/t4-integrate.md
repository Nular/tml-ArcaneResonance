# M3 T4 集成：T4-a、T4-b 合并

> 条目 it_1885103b。基线 main `ce07eee`。不推送，没进游戏。编译走 `tools\build_locked.ps1`（`--no-incremental`，每次清产物后完整重编，见 `t3-integrate-2.md` 第 1 节）。

## 1. 合并

| 顺序 | 分支 | 头 | 合并提交 | 完整编译 |
|---|---|---|---|---|
| 1 | `m3/t4-a` 毁灭者锈蚀雨、机械骷髅王齿轮卡锁 | `5737dac` | `749bd9f` | 0 error CS 0 warning CS |
| 2 | `m3/t4-b` 史莱姆皇后碎晶音叉、通用领域 | `962aee7` | `9b54415` | 0 error CS 0 warning CS |

T4-b 合并时只有一个冲突：`tools/rite_matrix/Program.cs`（两边都往里加自己的配方、情形和列）。已手工合并：`Part` 映射同时认 `Chain` 和 `Burst`；阵核列表同时有"乱·律 T3"和"律·土 T3"；格子条件两边合一；封锁形、爆发形两组并存；T4-a 的情形原来也叫 6–10，与 T4-b 的 6–18 重号，改成 19–23。合并后 `tools/rite_matrix` 编译 0 错误，运行通过。

需集成提交 `474a338`；最终编译 0 error CS、0 warning CS；`Mods\ArcaneResonance.tmod` 时间戳 21:18:33 是本次编译所打；`tools\check_mods_folder.ps1` 通过。t4a、t4b 两个 worktree 已移除，分支保留。

## 2. 选配方矩阵（全部秘仪一起）

`tools/rite_matrix` 现在 8 组：领域形（石座）、镜像形、封锁形、爆发形、净化基座、七曜台，加两个专项（七曜台两套祭品、净化基座两套祭品）。覆盖：

| 形 | 配方 |
|---|---|
| 领域形 9 | 重山印、炉心篝火、安眠香云、朱月潮汐（M1/M2）；枯荣轮转、锈蚀雨、海雾帷、调律长鸣（M3；后两条还没有真实现，用 T5 参数表里的桩）；通用领域（`Fallback`） |
| 镜像形 4 | 镜光帷幕、真视之眼（M1/M2）；双镜棱光、伪日轮（T5 桩） |
| 封锁形 4 | 脉锁链、安魂钟、断途石圈（M2）；齿轮卡锁（T4-a） |
| 爆发形 2 | 通用爆发（M2）；碎晶音叉（T4-b） |
| 净化基座 2 | 净化、林地祭坛 |
| 七曜台 8 | 重装订·锡阶、开孔·壹、开孔·贰、融晶、地利融晶·光、地利融晶·灵、淬晶、铸符 |

结果：

1. **29 行"打算做的配方 × 阵核"格子，一行十一列左右，没有一格选到别的配方**（逐格自动核对，`mismatches=0`）。行名＝格内结果：带齐某条配方自己的祭品、天时地利按它自己的，无论阵核是什么都选中它；阵核不对时由 `Evaluate` 报"条件不合"或成残印，而不是被别的配方抢走。
2. **通用领域只在没别的可选时被选。** 情形 11–18 全部符合：乱·律阶 3 没有领域形签名要它、背包空 → 通用领域；土·水阶 3 同时带重山印祭品或锈蚀雨祭品或枯荣轮转祭品 → 选各自的，不选通用领域；生·虚阶 3 背包空、夜晚地下丛林 → 枯荣轮转（通用领域拒绝这颗阵核）；阶 1 的晶体 → 通用领域成残印。
3. **注册顺序无关。** 必测情形表加了一列"反注册顺序"（把配方表整个倒过来再选）；全部情形 `✗` 数为 0。所以 T5 的配方不论谁先注册，都不会改变这些结论。通用领域在游戏里还靠 `RiteRecipe.Fallback` 和在 `PostSetupContent` 里最后注册两重保证。
4. 必测五条（T0）仍全对。

已知限制（T4-a 在矩阵里写的情形 23）：土·水阵核、晴天地表、**锈蚀雨和重山印两套祭品都带**：选到的是锈蚀雨祭品对应配方（祭品先于阵核，两套都齐全就进入阵核判，土·水两者都认），成残印。这是"两套都带时由阵核判"的既有规则，不是新问题。

## 3. 补齐的"需集成"

### T4-a

| 项 | 做法 |
|---|---|
| 主 hjson 中文 | `Ritual.Recipes.RustRain/GearLock` 的名字和成功语；`Research.Names.C_M3r_RustRain`、`C_M3r_GearLock`；中英 |
| 图录关键词 | `CodexIndex.AliasesZh`：毁灭者、锈蚀雨 → `arcana.destroyer`；机械骷髅王、齿轮卡锁 → `arcana.prime`（英文没有别名机制，没加） |
| 研究暗示 | `Notes.Brewing.Body` 加"铁遇水与土会锈。"；`Notes.Circles.Body` 加"齿轮卡住一颗，就停一只手。"（中英） |
| 学者传闻 | `ScholarNPC.Order` 加四个有签名的肉后 Boss：史莱姆皇后、毁灭者、机械骷髅王、世纪之花（`NextUnknown` 会跳过没有签名的，所以双子现在不出）。传闻沿用已有的"某某的签名里有 X"一句，对应魔素提示词表已经有 |
| 只剩本体的克制 | `CounterLinks.IsSingleBoss`，`SigilSystem.CastOnNearest` 对"只克制被瞄准部件"的组（机械骷髅王）不再把本体当候选：手臂全掉后放秘印不会白占全队名额 |
| 图录连线 | 留在 `CodexData.M3ArcanaRustRain/GearLock` 里（效果相同，不挪） |
| 通用领域的 `CoreOk` | T4-b 的 `DomainRite.CoreOk` 遍历同基座所有已登记配方的 `CoreOk`，不需要逐个调用；齿轮卡锁是封锁形，与领域形不在同一基座，本来不互相抢 |
| 缺口：布阵预览看不出缺电线 | 没改（要动共用预览界面）；预览只会说"地利不对，成残印" |

### T4-b

| 项 | 做法 |
|---|---|
| 主 hjson 中文 | `Ritual.Recipes.CrystalFork/DomainBasic` 的名字和成功语；`Research.Names.C_M3r_ArcanumCrystalFork`、`C_M3r_ArcanumDomain`；中英 |
| 学者传闻 | 同上（史莱姆皇后在 `Order` 里；它的固定魔素是乱，提示词"乱"已有） |
| 研究笔记暗示 | `Notes.Crystals.Body` 加"珍珠石上，晶体长得太满就会碎。"（中英） |
| `CounterKitSummons` 加 `SetDefaults` 钩 | **没做。** 它是冻结的 M2 已验收文件；T4-b 已在皇后这边自己拦住（`CrystalShatter` 里关掉召唤物）并实验核对过，所以没有功能缺口。如果之后别的秘仪也遇到"`NewNPC` 后又 `SetDefaults`"的召唤，再加 |
| 图录连线 | 留在各自 `CodexData.M3Arcana*` 里 |
| 矩阵合并冲突 | 已合并，见第 1 节 |
| 其余共用文件 | 无 |

## 4. 语言文件键集合比对（中英）

29 对文件：28 对一致（新增的 `Codex.M3ArcanaRustRain/GearLock/CrystalFork/DomainBasic` 各 7 对、`M3ArcanaRustRain/GearLock/CrystalFork/DomainBasic` 各 8/11/8/7 对都一致）；主 `Mods.ArcaneResonance.hjson` 中 953 / 英 1012，英文多的 59 个键与第一段起相同，全是 tML 自动写进英文主文件的键（城镇 NPC 心情、物品提示、配置选项提示等），中文没有多出的键。

## 5. 美术核对（m3r3 `Arcana/` 目录）

T4 批的 6 张秘印和减益图标全部已接入，与美术版逐字节相同（内容里的文件名与清单不同）：

| 清单 | Content |
|---|---|
| `DestroyerSigil.png`、`RustRainDebuff.png` | `Arcana/RustRain/RustRainSigil.png`、`RustRainDebuff.png` |
| `SkeletronPrimeSigil.png`、`GearLockDebuff.png` | `Arcana/GearLock/GearLockSigil.png`、`GearLockDebuff.png` |
| `QueenSlimeSigil.png`、`ShardChimeDebuff.png` | `Arcana/CrystalFork/QueenSlimeSigil.png`、`ShardChimeDebuff.png` |
| `DomainSigil.png`、`DomainDebuff.png` | `Arcana/DomainBasic/DomainSigil.png`、`DomainDebuff.png` |

加上第三段的 `WitheringSigil`、`WitheringDebuff`，秘仪图 **已接入 10 张**，m3r3 清单共 80 张 → **接入 68 张**。**还剩 12 张给 T5**：双镜棱光（`TwinsSigil`、`PrismBeamDebuff`、`TwinsPrismProj`）、伪日轮（`EclipseSigil`、`FalseSunDebuff`、`FalseSunProj`）、海雾帷（`PirateWard`、`SeaFogDebuff`）、守晶叠阵（`DefenseWard`、`CrystalGuardDebuff`）、调律长鸣（`TideWard`、`HarmonyDebuff`）。没有占位图。

## 6. 号段占用表

和 `t3-integrate-2.md` 第 7 节相同：T4-a、T4-b 没有占新网络号。T4-a 没有用秘仪消息；T4-b 用了共用的 `ArcanaMsg.Event`（212）的两个子类型：`CrystalFork` 的 `EventShatter`（水晶史莱姆被碎掉时的特效）和 `EventCount`（调试器清点）。`RiteKind` 新增有配方：81 锈蚀雨、82 齿轮卡锁、83 碎晶音叉、84 通用领域。85–89（T5）还没有。

## 7. 合并后的手测入口（调试器，单人，`DebugTools` 开）

| 组 | 调试器模式 | 走什么 |
|---|---|---|
| 毁灭者 | 锈蚀雨：全套 | 雨夜、土·水阵核、重岩基座、祭品、现成秘印 → 召毁灭者 → 放秘印：体节上标记、探测器少放 |
| 机械骷髅王 | 齿轮卡锁：全套 | 夜晚、律·土阵核、锁链桩（两桩间要有电线）、祭品 → 召机械骷髅王 → 瞄准一只手臂放秘印：那只手臂减速；手臂全掉后放秘印不再占名额 |
| 史莱姆皇后 | 碎晶：全套；碎晶：挡 100% 水晶史莱姆；碎晶：清点水晶史莱姆 | 乱·律阶 3、三角基座、神圣之地、祭品、明胶晶 → 召皇后 → 放秘印；挡 100% 开关和"清点"用来核对"`SetDefaults` 会不会重置 `active`"（T4-b 报告 5.2，最关键的一步，联机要两端各数一次） |
| 通用领域 | 领域：全套；领域：报告阵心会选哪条配方 | 阶 2 晶体、重岩基座、石块和苔铃；"报告"能直接看到选配方结果 |

## 8. 没核的

- 全部没有进游戏：四个秘仪的克制、学者传闻（`Order` 新增项会让皇后、毁灭者、机械骷髅王、世纪之花各出一句"某某的签名里有 X"）、`CastOnNearest` 对单件组跳过本体、联机都只编译过。
- `ScholarNPC` 的传闻在肉后会一直轮到"下一个未知签名的 Boss"，所以肉后的学者对话里传闻比例会变高（原来肉后之后没有可说的）。如果觉得多，调 `Main.rand.NextBool(3)` 即可。
- 手臂掉光后的世界里，机械骷髅王本体不再能被秘印克制——这是设计取舍：克制规则全在手臂上。
