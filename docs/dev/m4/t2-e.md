# M4 T2-E 报告：镶嵌与饰品

分支 `m4/t2-e`，从 main `647f486` 开，worktree `ArcaneResonance-wt\m4-t2e\ArcaneResonance`。前缀 `M4-T2E：`。没合并、没推送、没进游戏。

## 1. 动手前核实的事

| 项 | 结论 | 依据 |
|---|---|---|
| 太空层判定 | 界线是 `tileY <= Main.worldSurface * 0.35`。**开孔·叁原来用 `te.Position.Y < Main.worldSurface / 5`（0.20）**，比天空层高得多，页面写"太空层"玩家却到不了。已改成 `StarCoreRite.InSpace(te.Position.Y)`（`OpenSocketRite.cs` 一行，这个文件不在任何组名下） | T1 报告 `t1-slice.md:41`：`Terraria.Player` 反编译 `:15402`；`StarCoreRite.cs:119` |
| `ModPlayer.PreKill` | 签名 `bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genGore, ref PlayerDeathReason damageSource)`，我的 `override` 编译通过（0 错误 0 警告）。返回 false 且先把 `statLife` 设成 1，玩家不死。玩家受伤、死亡本来就在本人客户端算，不用我们发包 | 本分支编译；tML 文档语义"返回 false 阻止死亡" |
| 开孔·叁的阵核 | 代码只判"3 阶且含虚"，设计写"腐晶（生＋虚）"。图录页和 `rite.open` 页都按代码写"含虚"，**没改代码** | `OpenSocketRite.cs` `BuildOpen3` |
| 以太晶当镶嵌件 | `InlayEffects.ForAspect` 按名字（"Aether"）找，T0 已登记 id 17，所以以太晶放进孔里自动得到 U11，不用改 `InlayData.cs`（镶嵌数据存的是件，不存效果号） | `InlayEffects.cs`、`AspectRegistry.cs:119` |

## 2. 做了什么

| 内容 | 文件 |
|---|---|
| **U11 以太**：`InlayEffect.Aether = 24`（放在最后，旧号不动），`Count` 24→25，B 类、阶段索引 7（月后）；提示行阶段名 H4、H5 读 M4E 文本；`MaxClassAStrength` 改 `public const`（只为调试核对用） | `Content/Inlay/InlayEffects.cs` |
| 以太效果本体：`AetherWardPlayer.PreKill`：握着的武器有以太、冷却到了，就留 1 点生命、`SetImmuneTimeForAllTypes(60)`、记 120 秒（乘回环特性的 ×0.9）、同步 `PlayerLifeMana`、冒特效；提示行写剩余秒数 | `Content/Inlay/AetherWard.cs`、`InlayGlobalItem.cs` |
| **开孔·叁发现**：学者传闻 3 句（`ScholarRumors.Register`）；两孔法杖在教徒后提示行出现谜语；图录 3 页 | `Content/Inlay/InlayDiscovery.cs`、`InlayGlobalItem.cs`、`CodexData.M4E.cs` |
| **3 件饰品**：律环、池心坠、静谧护符，配方、提示行、图（从 `docs/art/m4/Accessories/` 复制） | `Content/Accessories/**` |
| 饰品逐刻效果：`AccessoryPlayer` | `Content/Accessories/AccessoryPlayer.cs` |
| 调试器 3 个动作：镶嵌与饰品全套、核对 H4 装备区份额、减伤合计上限压力测试 | `Content/Inlay/InlayDebug.cs` |
| 文本：`M4E.hjson`、`Codex.M4E.hjson`（中英各一份，键一致；`codex_check.py` 175 页，zh/en 键各 1214，比 main 多 3 页 21 键） | `Localization/*M4E.hjson` |

没做：`Common/Data/InlayData.cs`（不需要改）；网络号 223（饰品全在本机，不占号）；以太的新图标（`Aspects.png` 第 18 帧是 T0 的占位，美术会话换）。

### 图录页（真实 id，计划里的 `inlay.gate2`、`inlay.overview` 不存在）

| 页 | 分类 | 由哪页 `See` 引出 | 解锁 |
|---|---|---|---|
| `inlay.gate3` 第三道门 | alchemy（图录没有 inlay 分类，M3F 的镶嵌页也放这里） | `rite.open`、`inlay.effects`（本组的 `M4E()` 里加） | 研究"镶嵌" 且 教徒已击败 |
| `inlay.aether` 以太之镶 | alchemy | `inlay.gate3`、`inlay.effects` | 研究"镶嵌" 且 月总已击败 |
| `gear.accessories` 器饰 | alchemy | `inlay.effects` | 世纪之花已击败，或带着三件之一 |

### 数值

| 项 | 值 | 去哪 |
|---|---|---|
| 律环 | 装备区 +4%，**只在握着字形书或魔法武器时计**（装备区对非魔法武器也生效，不限定会让律环给近战 +4%） | `ArcaneZones.AddGear` |
| 池心坠·吞池 | 份额 20%→25% | `PoolSwallowPlayer.BonusShare += 0.05f`，再由 T2-B 的代码进 `LimitAccumulator.AddManaCut`，35% 总封顶 |
| 池心坠·回魔 | 见第 4 节 | `ArcaneLimits.ClampManaRegen` |
| 静谧护符 | 衰减 ×2、幻觉频率 ×0.5、溢档生命 3%→1.5%：**常量和 `Worn(player)` 在 `StillnessAmulet`，读点要集成者接（第 6 节）** | — |
| 以太 | 1 点生命、1 秒无敌、120 秒/件 | `AetherWardPlayer` |

## 3. H4 装备区核对（m4-systems 11.2：18.5% ≤ 20%）

调试器"核对：H4 装备区份额"从真实常量打出这几行。

| 算法 | 数 | 结果 |
|---|---|---|
| 设计表（强度 1）：3 孔数值 6＋U8 3＋U9 3＋U1 2.5＋律环 4 | 18.5% | ≤ 20%，通过 |
| 真正进 `AddGear` 的：3 × `InlayGlobalItem.MaxBonus` 0.02＋律环 0.04 | 10% | 远低于 20% |
| 三个 A 类效果顶到 `MaxClassAStrength` 1.25（三孔全是 4 阶晶体）：6＋4＋8.5×1.25 | **20.6%** | **超 0.6 个点**，见下 |

第三行说明：A 类效果（夜凛、圣辉、熔心）是触发式的额外伤害，**不进 `ArcaneZones`**，所以代码里没有任何东西会让它们超过装备区 20%；这是预算账，不是封顶。想让账也过：把 `MaxClassAStrength` 从 1.25 降到 1.17（8.5×1.17＋10＝19.95）。我没动，因为它是 M3 调好的数，且 20.6 只在三孔全 4 阶晶体加特性时出现。**待集成者或指挥定。**

## 4. 池心坠的回魔被上限吃掉（设计的矛盾，要定）

m4-systems 11.2 写"池心坠 +2/秒，受回魔上限，H4 6、H5 8"。但池旁本来的回魔就是上限（`PoolRegenNow()`：H4 6、H5 8，`ManaPoolTE.RegenPerSecond` 就读它）。所以：

- 池 6 格内（池服务范围）：基础已到上限，坠子加的 2 点被 `ClampManaRegen` 截成 0。
- 池 6 到 8 格：坠子给 2 点（上限够）。

我按设计字面实现了（`AccessoryPlayer.PendantRegen`），图录和提示行也这样写，所以实际效果是"把回魔距离从 6 格伸到 8 格，且只有 2 点"。**推荐**：想让坠子在池边也有用，就让集成者把 `ManaPoolTE.RegenPerSecond` 的上限在戴坠子时多放 2 点（改 `Content/Mana/ManaPool.cs` 和 `ArcaneLimits`，不是本组的文件）。不改也行，属数值取舍，不是 bug。

另：坠子这 2 点魔力不由池支付（池只付基础速率），不用发包，上限每人 2/秒。写在 shortcut 里。

## 5. 减伤合计被 15% 截住（验收）

三件饰品都不加减伤（设计里它们没有减伤项）。镶嵌坚壁走 `LimitAccumulator.AddDamageReduction`，字形法阵也走它，所以截的是同一个数。验证用调试器：

1. 单人，开"M4 进度：拜月教徒"和"镶嵌与饰品全套"。
2. 握一把镶了坚壁（地晶）的法杖。运行"核对：减伤合计上限（开/关）"。
3. 动作会每刻另加 10%（当药剂、饰品的替身），回复里写当前合计；应等于 `ArcaneLimits.MaxDamageReduction()`（H4 15%）。再运行一次关掉。

没实测，只靠代码路径：`AddDamageReduction` 内部按"总和夹到上限，只往原版字段写新增的那一份"。

## 6. 需集成（要别人的文件改，我没碰）

| # | 谁的文件 | 改什么 |
|---|---|---|
| 1 | `Content/Research/Insight/InsightPlayer.cs`（`TickClock`，`float perHour = Player.sleeping.isSleeping ? 5f : 1f;`） | 乘 `StillnessAmulet.Worn(Player) ? StillnessAmulet.DecayMult : 1f` |
| 2 | `Content/Research/Insight/InsightHallucinations.cs:76`（`Roll`） | 返回值乘 `StillnessAmulet.Worn(Main.LocalPlayer) ? StillnessAmulet.HallucinationIntervalMult : 1f`（间隔 ×2＝频率 ×0.5） |
| 3 | `Content/Glyphs/ForbiddenPlayer.cs:57`（`SpellBalance.OverflowLifeCost`） | 戴护符时用 `StillnessAmulet.OverflowLifeCost`（0.015） |
| 4 | T2-F 的图录页 `aspects.aether` | `See("inlay.aether")`；T2-F 的 `craft.aethercrystal` 页可 `See("inlay.aether")` |
| 5 | 主 hjson `Codex.hjson` 的 `Entries.rite.open.What` | 里面已经把第三道门的祭品、地点全写出来了，等于剧透。建议把"第三道门（叁）"那一行换成一句"第三道门，见谜语"，详情留在 `inlay.gate3` 页 |
| 6 | `Content/Ritual/OpenSocketRite.cs` | 我已改 `Site` 一行；`BuildOpen3` 上方注释还写"M3 打不到所以不可用"，可顺手删（我没改，免得扩大范围） |
| 7 | 上面第 4 节的回魔取舍 | 指挥定 |
| 8 | 上面第 3 节的 `MaxClassAStrength` | 指挥定 |
| 9 | 打包 | 本分支的编译把公共 `Mods\ArcaneResonance.tmod` 覆盖成了本分支版本（编译锁共用一个打包目标），集成者合并后在 main 上重新打包再进游戏 |

## 7. 手测路径（调试器"镶嵌与饰品全套（M4 T2-E）"，单人）

1. 运行动作：世界到月后，背包出现 2 孔法杖、3 孔法杖、2 颗以太晶、三件饰品、魔力池、开孔·叁祭品。
2. 看 2 孔法杖的提示行：有谜语一句。
3. 打开图录，搜"第三道门"：`inlay.gate3` 页能开；`rite.open` 页末能点过去。
4. 找学者说话若干次：能听到三句传闻（没带 3 孔法杖时才有第三道门那句，权重 2）。
5. 给 3 孔法杖镶一颗以太晶（手持右键）：提示行显示"以太"效果，没睡着。握着它，被打到致命（把生命调低，或站到岩浆里）：留 1 点生命、1 秒无敌；提示行出现剩余秒数；120 秒内再致命会死。
6. 戴律环，握字形书施法或握魔法武器：装备区 +4%（用"核对"动作看常量；实伤用木人比）。
7. 戴池心坠，魔力池放好、池里有魔力：距池 6 到 8 格站着，魔力每秒多回 2 点；池边 6 格内无额外回魔；字形书装吞池印，价格再少 5 个点（总 ≤ 35%）。
8. 戴静谧护符：提示行有"此刻洞见"。衰减、幻觉、溢档三项要等集成后才有（第 6 节 1-3）。
9. 开孔·叁实际做一次：七曜台每边 3 座、粉笔 14 枚，阵核 3 阶含虚的晶体，放 2 孔法杖，飞到天空最高处（Y 格 ≤ 地表深度 ×0.35）。

## 8. 联机（一句话）

| 系统 | 谁算数、谁同步 |
|---|---|
| U11 以太 | 本人客户端在 `PreKill` 判定，只救自己；生命值用原版 `PlayerLifeMana` 发 |
| 律环 | 本人客户端加装备区，效果在本人的伤害计算里；不发包 |
| 池心坠 | 吞池份额走 T2-B 的 `PoolPay`；回魔 2 点由本人客户端加魔力，池不付这一份 |
| 静谧护符 | 洞见本来就只在本人客户端；不发包 |
| 开孔·叁发现 | 学者传闻和谜语是本地文本；仪式本身服务器权威（没改） |

## 9. shortcut

| 位置 | 限制 | 何时升级 |
|---|---|---|
| `AetherWardPlayer` | 冷却按武器类型（同类两把共用）、按游戏刻，退出重进清零 | 出现第二把同类武器或下线刷新的做法时，按物品实例记并存档 |
| `AccessoryPlayer.PendantRegen` | 坠子的 2 点不由池付 | 池存量吃紧的玩法出现时，照 `PayRegen` 补 |
| `OrderRing` 配方 | "任一戒指"是三个原版戒指（再生手环、星力手环、金戒指） | 要认别的 mod 的戒指时加进配方组 |
| 以太 | 孔里以太的强度不随阶和品质变 | 想区分时给冷却加品质系数 |

## 10. 没查、没测

- 没进游戏：以太救命、池心坠回魔、提示行谜语、图录三页的实际显示、饰品配方都只靠编译和代码读过。
- 选配方矩阵（`tools/rite_matrix`）没重跑：这次只改了开孔·叁的 `Site`，矩阵里没有这格太空层的案例，不确定它是否把 `Site` 当输入。
- `SetImmuneTimeForAllTypes` 编译通过，但 1 秒无敌在联机下是否被服务器的受击逻辑抵消没验。
- 新饰品图是 `docs/art/m4/Accessories/` 的暂存图原样复制，没有再画。
