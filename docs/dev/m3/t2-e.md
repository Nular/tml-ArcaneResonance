# M3 第三轮 T2-E：晶体与注魔

> 条目 it_37afadc8。分支 `m3/t2-e`，基线 main `3f04f94`，前缀 `M3-T2E：`。不推送，没进游戏。
> 最后一次编译（`tools\build_locked.ps1`，开始 2026-12-04 20:24:34）：0 错误 0 警告，打了包，`tools\check_mods_folder.ps1` 通过。
> **这次编译把 `Mods\ArcaneResonance.tmod` 换成了本分支版本**（见 `docs/dev/worktree-rules.md`）：进游戏前先等集成者在 main 重新打包。

## 1. 做了什么

| 项 | 内容 | 文件 |
|---|---|---|
| 倾向优先 | `ReadMainAspect` 新顺序：① 熔晶 → （霜晶）→ ② 生·虚晶（T1 加的，位置没动）→ 乱·虚晶 → ③ 4 格内调律塔，没有塔取 4 格内节点 → ④ 液体 → ⑤ 格倾向（`TuningTowers.EffectiveTendency`，塔的覆盖层优先）→ ⑥ 土壤。第二魔素"灵气 ≥ 400 取律，否则取土壤"不变 | `Content/Alchemy/Crystals.cs` |
| 乱·虚晶 | 晶种脚下是不谐地方块（`Dissonance.IsDiscordTile`）→ 主魔素混（`AspectRegistry.Chaos`，游戏里叫"混"），第二魔素虚 | 同上 |
| 光 / 灵晶的上色帧 | 调律塔可以把主魔素设成光、灵，所以生长中的晶簇要认；`CrystalClusterTile_LightSpirit.png` 画在方块上，**不再染色**。物品图同样用这张（2 倍） | `Crystals.cs`、`ArcaneCrystal.cs`（`CrystalArt`） |
| 阶 4 的图与稀有度 | 物品用 `ArcaneCrystal_Tier4.png`（54×54，只按魔素色轻染 35%），稀有度浅紫 | `ArcaneCrystal.cs` |
| 特性的提示与图标 | 提示里加"特性：X"和书芯、镶嵌、阵核三行（书芯行要先有书芯研究）；物品格右下角画 `Content/UI/TraitMarks/T1..6` | `ArcaneCrystal.cs` |
| 阶 4 书芯 +12% | `BookCore.BodyBonus`：阶 4 的 `tierPart` ＝ 0.12 / 0.08 ＝ ×1.5（读 `CrystalTraits.BookCoreTier4Bonus`）；阶 3 仍 +8%，复杂晶与普通晶一样 | `Common/Data/BookCore.cs` |
| 特性·书芯列 | 纯函数：`ManaCut`/`ManaMultiplier`（共鸣 −15% 取代 −10%，汲池池旁 −5%）、`DissonanceMult`（固灵 ×0.6）、`FreeCastChance`（回环 6%）、`StageTimeMult`（明辉 ×0.9）、`ChargeSlow`（厚重 −10% / −20%）。**调用点在字形组的文件里，见第 7 节** | `BookCore.cs` |
| 特性·阵核列 | 纯函数：`CounterDurationMult`（共鸣 ×1.1）、`InstabilityAfter`（固灵 −1）、`FailRefundFraction`（回环 0.75）、`DrawsFromPoolFirst`（汲池）。明辉、厚重没有阵核效果。调用点见第 7 节 | `Content/Ritual/Craft/CoreTraits.cs` |
| 融晶 C1 | `RiteKind.Fuse`：阵核、工件各一颗阶 3 无特性晶体，按合成树对一对（火＋水＝混，土＋风＝虚 ……），成品单魔素阶 3，品质＝平均 −10 | `Craft/CraftRites.cs`、`CrystalCraft.cs` |
| 地利融晶 C2 | `GeoFuseLight`：火·律晶 ＋ 神圣锭，白天神圣之地，成光晶；`GeoFuseSpirit`：腐晶 ＋ 雾晶，地牢，成灵晶。世纪之花后 | 同上 |
| 淬晶 C3 | `Quench`：阶 3 晶体 ＋ 一瓶淬晶剂，成同魔素晶体 ＋ 特性；三机械后升阶 4 | 同上、`QuenchAgents.cs` |
| 铸符 C6 | `ForgeRune`：晶体 ＋ Boss 残片，成 T2-F 的符文片（按 `RuneNames` 找物品） | 同上 |
| 淬晶剂 ×6 | 新物品，炼金桌合成，图用特性标记 | `Craft/QuenchAgents.cs` |
| Boss 残片 ×6 | 史莱姆皇后、双子、毁灭者、机械骷髅王、世纪之花、石巨人；`GlobalNPC.ModifyNPCLoot` 掉落 | `Content/Alchemy/Fragments/BossShards.cs`、`Fragments/*.png` |
| 研究 | 笔记"注魔"（肉山后）开融晶与地利融晶；笔记"淬晶"（先"注魔"）开淬晶与铸符、淬晶剂配方。前缀 `B.M3x.` | `Craft/CraftResearch.cs` |
| 魔化汞液 | 去掉 S3c 的合成配方，改成 `EnchantedMercury.Brew`（雾 3 点＋锅里的水）。**坩埚中心配方表没有登记口，要集成者加一行** | `Content/Alchemy/EnchantedMercury.cs` |
| 图录 | 5 页：`alchemy.infuse`（总述）、`alchemy.fuse`、`alchemy.quench`、`alchemy.runecast`、`alchemy.crystal_rules`；旧页 `alchemy.crystal_use`、`alchemy.crystal`、`alchemy.crystal_aspects`、`alchemy.mithril` 各加一条 `See` | `Content/Codex/CodexData.M3E.cs`、`Localization/*Codex.M3E.hjson` |
| 文本 | 物品名、提示、阶段名 | `Localization/*_Mods.ArcaneResonance.M3E.hjson`（中英各 32 键，键集一致；图录 35 / 35 一致） |
| 调试器 | 5 个动作，见第 4 节 | `Craft/CraftDebug.cs` |
| 选配方矩阵 | `tools/rite_matrix` 加"七曜台"一组（见第 6 节） | `tools/rite_matrix/Program.cs` |

没有新网络号：**206–207 一个都没用**，全部走已有的工件槽消息（`RiteWorkInsert/Take`）和 `TileEntitySharing`。

## 2. 反编译依据（tModLoader 1.4.4.9，`ilspycmd` 8.2，`DOTNET_ROLL_FORWARD=Major`）

| 查的 | 结论 | 怎么用 |
|---|---|---|
| `ItemDropDatabase.RegisterBoss_*` | 史莱姆皇后 657、机械骷髅王 127、世纪之花 262、石巨人 245 各把掉落注册在这一个类型上；**毁灭者只注册在头 134**（体节 135、136 没有规则）；双子用**一条规则同时注册在 125 和 126**，前面套 `Conditions.MissingTwin` | 残片的规则照这个注册：毁灭者只挂 134，双子挂 125/126 并套 `MissingTwin`，别的挂本体。不会重复掉落 |
| `Conditions.MissingTwin.CanDrop` | `!NPC.AnyNPCs(另一只双子的类型)` | 只有最后倒下的那只掉 |
| `DropPerPlayerOnThePlayer` → `CommonCode.DropItemForEachInteractingPlayerOnThePlayer` | 服务器上：对每个 `active` 且 `npc.playerInteraction[i]` 的玩家，在该玩家位置各生成一个（`Item.NewItem`，广播）；单人 / 客户端走 `_DropItemFromNPC`，掉 1 个 | 残片用它：多人时每个参与的玩家各得一片，同 Boss 袋；它不在 `NotExpert` 分支里，所有难度都掉 |
| `ItemDropRule.BossBag`（上表同一个函数里） | 专家 / 大师模式的"非袋"掉落被 `LeadingConditionRule(NotExpert)` 包着，袋才是专家掉落 | 所以残片**不能**放进 `NotExpert` 分支（专家模式会没有） |
| `WorldGen.SavedOreTiers.Mythril` | 108＝秘银，222＝山铜，−1＝未记录（`WorldGen` 初始化为 −1）；`NetMessage`（世界数据）写出、`MessageBuffer` 读入，所以客户端同值 | 祭品"秘银锭（或山铜锭）"：`== TileID.Orichalcum` 才取山铜，−1 按秘银 |

没反编译、只按编译通过用的：`Main.wallDungeon[]`（地牢墙判断）、`TileID.Sets.Hallow[]`（神圣之地方块）。

## 3. 谁算数、谁同步

| 系统 | 谁算数 | 谁同步 |
|---|---|---|
| 晶体生长与读魔素（含新顺序、乱·虚晶） | 服务器 / 单人（`CrystalTE.Update`，原来就是） | `TileEntitySharing` + `SendTileSquare`，没改。调律塔列表在每一端都由塔的 TE 重建，所以读塔的结果两端一致（只服务器真的读） |
| 五个注魔仪式 | 服务器 / 单人（`RiteCoreTE` 的 `Begin/Update/Finish`）：开始前 `Evaluate` 校验配方、阵核、工件、地利；`Produce` 只在服务器调用，客户端不能造成品 | 工件槽走已有的 `RiteWorkInsert/Take`（客户端先付、被拒再按自己的账本退）；阵核、工件、进度走 `RiteCoreTE.NetSend`；成品走原版 `Item.NewItem` 的同步 |
| 研究笔记 | 玩家自己的客户端（研究在 `ArcanePlayer`），服务器在 `Evaluate` 里读该玩家的解锁 | 已有的研究同步 |
| Boss 残片掉落 | 服务器（掉落规则在服务器跑） | 原版 `Item.NewItem` 同步；每个参与的玩家一个 |
| 淬晶剂的"开放"判断 | 两端各按自己的世界旗标读 `ArcaneZones.Stage()`（世界旗标是同步的） | — |
| 特性效果（书芯、阵核、镶嵌） | 本组只给纯函数；字形在施法的客户端算，秘仪在服务器算 | 调用点由集成者接，见第 7 节 |
| 提示、图标、光 / 灵 / 阶 4 画面 | 客户端 | 无 |

## 4. 手测路径（调试器，单人档，`DebugTools` 开）

调试器模式列表末尾多了 5 个动作。**研究要自己做**（单人时"注魔全套"会顺手把两张笔记标成已解锁）。

**A. 验收：丛林交界处种一颗，长出生·虚晶**
1. 走到地下丛林和腐化（或猩红）的交界，站在丛林草（或泥）上，旁边 6 格内有腐化 / 猩红方块。
2. 调试器选"晶体：在脚下种一颗晶种（走自然规则）"，提示里会写你在地下还是地表（地表不行：规则要求 `Position.Y > worldSurface`）。
3. 选"晶体：催熟附近的晶种一阶"，等 1 秒；再选一次，再等 1 秒。晶体长到阶 3。
4. 鼠标放上去，悬停文字应是 `生·虚 T3 Q…`（世界的世纪之花签名抽到混时第二魔素是混，T1 已写）。
- 没有现成交界时：选"晶体：搭试验台"（在地下用）。它在脚下做两块垫：右边丛林草＋4 格外一块黑檀石，左边一块不谐地方块，各种一颗晶种。催熟两次：右边应是 **生·虚**，左边应是 **混·虚**（乱·虚晶）。
5. 倾向优先：在立着调律塔（塔上放了晶体）或节点 4 格内、旁边有水池处种一颗，应取塔晶 / 节点的魔素，不再是水。

**B. 注魔全套**
1. 选"注魔：全套"：发世纪之花之后的进度、七曜台 ×6、阵心、粉笔 ×30、秘银与山铜锭、魔化汞液 ×6、神圣锭、魂、魂印、11 颗晶体（火 水 土 风 单魔素，火·律，生·虚，水·风，土·律，混，律，生）、6 瓶淬晶剂、6 片残片。
2. 选"注魔：脚下灵气设为 800"（融晶要 ≥ 500）。
3. 摆阵：阵心放地上，两边各 2 座七曜台（对称），粉笔 ≥ 10 枚（对称摆）。
4. **融晶**：手拿"火"晶右键阵心（成阵核），再拿"水"晶右键阵心（成工件）；右键阵心看预览，再右键开始。45 秒后掉出一颗 **混** 晶，阶 3，品质 70（(80+80)/2−10）。同法土＋风得虚，水＋土得生。
5. **淬晶**：阵核放一颗晶体，工件放"淬晶剂·共鸣"；祭品是秘银锭 5。成品多一个特性，提示里有"特性：共鸣"和三行；三机械后（全套已设）成品是阶 4（图是新的）。
6. **铸符**：阵核放"混"晶，工件放"双子魔眼残片"，祭品秘银锭 3＋魔化汞液 1，成"双瞳"符文片。换残片要换对应魔素的晶体（页里有表），错了开不了阵。
7. **地利融晶·光**：阵核"火·律"晶，工件放 1 块神圣锭，白天、神圣之地里布阵；成光晶（暖白金色，不是灰染色）。**灵**：阵核"生·虚"晶，工件"水·风"晶，在地牢里布阵；成灵晶。
8. **残片**：用调试器召唤史莱姆皇后（或别的 Boss）打死，掉一片对应的残片。双子要两只都死才掉。

**C. 魔化汞液**：调试器给的 6 瓶用于融晶、铸符。要自己做：秘银坩埚里融合水与风出雾，雾 3 点＋水，开瓶得魔化汞液——**要集成者先在 `CrucibleRecipes.All` 末尾加那一行（第 7 节 1）**，否则目前没有来路。

## 5. shortcut 清单

1. **注魔没有残品**。设计 5.6.7 写融晶、淬晶、铸符的天时地利是"可选的残品条件"。这里 `ResidualAllowed=false`，灵气 ≥ 500、神圣之地、地牢、"这一对晶体能反应"都是硬条件，不满足时提示"条件不合"。原因：`WorkFilter` 看不到阵核、`CoreOk` 看不到工件，"一对晶体不反应"只能写在 `Site(te)` 里，而不反应的一对不能开阵；残品路径要改共用的 `RiteDiagram`。要改成残品时，先给 `RiteRecipe` 加一个看得到阵核和工件的 `PairOk`。
2. **祭品固定**。一条配方只有一份祭品表：融晶设计要"对应魔素药剂各 1"，这里固定为（秘银或山铜锭 5、魔化汞液 1）；铸符的"对应魔素药剂"同（锭 3、魔化汞液 1）。
3. **催化剂变成工件**。淬晶六种特性要六份祭品表，一条配方做不到，所以催化剂做成 6 种新物品"淬晶剂"（炼金桌合成，材料照设计的催化剂列），放进工件槽；它的种类定特性。设计表里的"工件：—"在这里被占用。图暂用特性标记（14×16），要给瓶子画图时换。
4. **地利融晶·光的工件** 设计是"—"，这里用 1 块神圣锭（神圣锭 8 中的一块放在台上，7 块当祭品）：避免空工件槽让它抢走别的仪式的"没放工件"提示。
5. **月相**：设计 C3 写"特性要求的月相"，设计数字里没有每个特性的月相，所以没做。
6. **铸符的阵核魔素**是我定的（设计只举例"晶泪＝混合魔素"）：晶泪含晶构、双瞳含混、锈蚀含腐、卡榫含律、荆刺含生、古砖含土；阶 ≥ 3。
7. **第一对有配方的魔素**：融晶对两颗晶体各自的（至多两个）魔素依次试，第一对有配方、层已开放、且产物不是光或灵的决定成品。生·虚晶＋水·风晶会按"生＋水"得育（2 层开放后）。
8. **阶 4 的贴图只给了物品**：生长中的晶簇只到阶 3（调试器种下的阶 4 晶体也显示阶 3 帧），`RiteCoreFx` 的浮空显示仍画基础图（那是集成者的文件）。
9. 光 / 灵上色帧的物品图按 2 倍画在 16×16 上（32×32），格子里会略大于别的晶体。
10. 工件槽拒收"特性未开放"的淬晶剂，没有单独的提示行（只是放不进去；淬晶剂自己的提示写了要等到什么阶段）。
11. 调试器"催熟"只把进度推到临界，等 1 个游戏秒由 `Update` 自己升阶；灵气格不足 100 时会补 300。
12. 地牢判断：阵心周围 ±6×±4 格内有地牢墙；神圣之地：41×25 格内至少 30 块神圣方块。两者都是估算，没在游戏里量过。

## 6. 选配方矩阵（`tools/rite_matrix`，七曜台一组）

每行是"带着这条仪式自己的工件和祭品、天时地利都按它自己的"，列是阵核。**全部 8 行 × 10 列都选中打算做的那条**（行名＝格内结果，阵核不对时由 `Evaluate` 报"条件不合"，不是被别的仪式抢走）。工件先窄，所以重装订、开孔、注魔五条互不抢。

| 情形 | 选中 |
|---|---|
| 腐晶阵核＋雾晶工件，带融晶与地利融晶·灵两套祭品，在地牢 | GeoFuseSpirit |
| 同上，在灵气 500 的普通地 | Fuse（地牢的条件不满足，Fuse 满足） |

## 7. 需集成（共用文件）

**1. 魔化汞液进坩埚配方表**（`Content/Alchemy/Crucible.cs`，`CrucibleRecipes.All` 的**最后**一项，下标走网络只能追加）：
```csharp
EnchantedMercury.Brew,   // 雾 3（水 0）：秘银坩埚里雾 3 点，开瓶得魔化汞液（M3 T2-E）
```
不加，魔化汞液就没有来路（S3c 的合成配方已删）。坩埚提示"能做什么"里的描述会写"雾 3 + 水 0"，要好看可改 `CrucibleRecipe.Describe` 跳过 0 需求。

**2. 主 hjson 的文字**（`Localization/*/Mods.ArcaneResonance.hjson`，研究和仪式名读 `Research.*`、`Ritual.Recipes.*`，不在我的 M3E 文件前缀下；代码里已给英文默认值）：

| 键（`Mods.ArcaneResonance.` 之下） | 中文 | 英文默认 |
|---|---|---|
| `Research.Notes.Infuse.Name` | 注魔 | Infusion |
| `Research.Notes.Infuse.Body` | 两颗晶体在七曜台上相遇，各自的来历被再问一遍。有的一对应声，有的一对永不应声。 | Two crystals meet on the seven-star altar and what they are made of is asked again. Some pairs answer, and some never will. |
| `Research.Notes.Infuse.Gate` | 进入困难模式 | enter hardmode |
| `Research.Notes.Quench.Name` | 淬晶 | Quenching |
| `Research.Notes.Quench.Body` | 晶体在催化剂的火里走一遭，便记得那团火。把 Boss 的残片按上去，它就唱 Boss 的那一句。 | A crystal held in the fire of a catalyst remembers the fire. Press a boss's shard against it and it will sing the boss's line. |
| `Research.Notes.Quench.Gate` | 进入困难模式 | enter hardmode |
| `Research.Names.B_M3x_Note_Infuse` | 笔记：注魔 | Note: Infusion |
| `Research.Names.B_M3x_Note_Quench` | 笔记：淬晶 | Note: Quenching |
| `Research.Names.B_M3x_Fuse` | 融晶 | Crystal fusing |
| `Research.Names.B_M3x_Quench` | 淬晶与特性 | Quenching and traits |
| `Research.Names.B_M3x_Forge` | 铸符 | Rune casting |
| `Ritual.Recipes.Fuse.Name` / `.Success` | 融晶 / 两颗晶体并成了一颗。 | Crystal Fusing / The two crystals have become one. |
| `Ritual.Recipes.GeoFuseLight.Name` / `.Success` | 地利融晶·光 / 晶体饮了日光，把它留住了。 | Fusing of Light / The crystal drinks the daylight and keeps it. |
| `Ritual.Recipes.GeoFuseSpirit.Name` / `.Success` | 地利融晶·灵 / 晶体从地牢的冷里取来一个声音。 | Fusing of Spirit / The crystal has taken a voice from the dungeon's cold. |
| `Ritual.Recipes.Quench.Name` / `.Success` | 淬晶 / 晶体过了火，记住了火。 | Quenching / The crystal has been through the fire and remembers it. |
| `Ritual.Recipes.ForgeRune.Name` / `.Success` | 铸符 / 残片成了符。 | Rune Casting / The shard has taken the shape of its rune. |

tML 进游戏会把这些默认值写进 en-US 主文件，合并后打一次包再看差异（照 `8bf48a8`）。

**3. 特性的书芯列（字形组的文件，`Content/Glyphs/**`）**——函数都在 `BookCore`，调用点：

| 特性 | 位置 | 改成 |
|---|---|---|
| 共鸣、汲池 | `SpellCaster.cs` 的 `CoreCut`（现状 `cut = SpellBalance.CoreManaCut`，约第 86 行）与旧单链 `ManaCost`（约第 39 行） | `cut = BookCore.ManaCut(core, true, ManaPoolSystem.Serving(player) != null)`；汲池在没有同魔素字形时也要加（池旁 −5%），所以 `CoreCut` 要在"没有同魔素字形"时也算一次 `BookCore.ManaCut(core, false, nearPool)`。仍交给 `ClampManaCut`（35%） |
| 固灵 | `SpellCaster.cs` 约第 285 行 `Dissonance.Pollute(..., SpellBalance.Pollution(unscaledMana))` | 乘 `BookCore.DissonanceMult(core)` |
| 回环 | `SpellCaster.CastGroup`，扣魔前 | `stage == 3 && Main.rand.NextFloat() < BookCore.FreeCastChance(core)` 时 `mana = 0`（客户端自己掷，施法本来就在客户端） |
| 明辉 | `GlyphChargeProj.cs` 里读 `SpellBalance.StageTicks[...]` 的各处（约第 61、126、128、219–224、258 行） | 乘 `BookCore.StageTimeMult(book.Core)`；每段伤害按倒数放大，DPS 中性 |
| 厚重 | 蓄力时的减速 | **代码里没有蓄力减速**（在 `Content/Glyphs`、`Common/Casting` 里搜过，只有冰冻、缠根的敌人减速），设计的"−20%→−10%"没有载体；先不接，要等蓄力减速写出来，用 `BookCore.ChargeSlow(core)` |

**4. 特性的阵核列**（`Content/Ritual/**`、`SigilSystem` 是集成者的文件；函数在 `CoreTraits`）：

| 特性 | 位置 | 改成 |
|---|---|---|
| 固灵 | `RiteDiagram.Evaluate` 里算完 `check.Instability` 之后 | `check.Instability = CoreTraits.InstabilityAfter(check.Instability, te.Core)` |
| 回环 | `RiteCore.cs` `Finish` 的 `RiteResult.Failed`：`RiteDiagram.Refund(p, recipe, 0.5f)` 与 `DropOfferings(recipe, 0.5f)` | 0.5f 换成 `CoreTraits.FailRefundFraction(Core)` |
| 共鸣 | `SigilSystem.cs` 约第 292 行与 330 行的 `duration` | 乘 `CoreTraits.CounterDurationMult(sigil.Core)` |
| 汲池 | `RitualNet.ClientTend` 付 20 魔的地方 | 先从身边的池抽：池的存量在服务器，要服务器代付，涉及 T2-A 的池消息，不是一行；建议先不接，写进 M4 |

**5. 图录一条**：`CodexData.M3F.cs`（T2-F 的）里加 `CodexRegistry.Get("inlay.runes")?.See("alchemy.runecast");`，符文片页才指到铸符页。

**6. T2-F 的临时符文片配方**：`Content/Inlay/Runes/RuneResearch.cs` 的 6 条"秘银砧"配方（T3 报告标明是临时来路）现在有了铸符，应当删，或改成要残片；同时改 `CodexData.M3F` 与 M3F hjson 的"来路"一行。

**7. 缺图清单**：淬晶剂 6 个（现用特性标记）、阶 4 的晶簇帧（`docs/art/m3/Tier4/CrystalClusterTile_Tier4Frame.png` 没接，生长到不了阶 4）。

## 8. 没做、没测

- 没进游戏：没有实测任何仪式、掉落、图录、本地化加载。编译与"纯函数"在控制台里核过（融晶对、符文阵核、书芯 / 阵核列数值、阶 4 书芯 +12%、晶体联机往返），选配方矩阵实测。
- 没测联机：残片的每人一片、工件槽的先付后退、两端读塔，都按已有路径写，没有两端实测。
- 没测 `WorldGen.SavedOreTiers.Mythril == -1` 的老档（按秘银）。
- 特性的镶嵌列（T2-F）与第 7 节 3、4 的调用点没接，所以现在淬出的特性在提示里能看到、在游戏里还没有书芯 / 阵核效果（镶嵌列看 T2-F 报告）。
- 融晶的成品没有预览（右键阵心的预览里不写成品魔素）；建议集成者在 `ShowPreview` 里加一行。
