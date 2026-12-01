# M2-5 R3 集成：7 组合并

main 起点 `b6b674a`（含镇渊钉美术）。7 个分支全部合进 main，各组"需集成"落实完，`dotnet build --no-incremental` 0 错误 0 警告，没有 push。

## 1. 合并顺序和冲突

plan.md 没定顺序，按 c2 → c1 → b1 → b2 → a1 → a2 → a3。每合一个先编译，0 错误再合下一个。

| 分支 | 分支提交 | 合并提交 | 文本冲突 | 编译 |
|---|---|---|---|---|
| m2/c2 | `8aca3b4` | `66058e7` | 无 | 0 错误 |
| m2/c1 | `2fe51a5` | `96f53d6` | 无 | 0 错误 |
| m2/b1 | `f92c11e` | `276d133` | 无 | 0 错误 |
| m2/b2 | `cedc919` | `3d6c666` | 无 | 0 错误 |
| m2/a1 | `742c581` | `7afca04` | 无 | 0 错误 |
| m2/a2 | `88445c3` | `946eb9f` | 无 | 0 错误 |
| m2/a3 | `27ed747` | `31c4218` | 无 | **2 个错误**，见下 |

a3 合并后的 2 个错误是 A2 和 A3 的接口没对上（两组并行，互相看不到）：

- `CircleCaster.cs`：`SpellCode.Pack()` 不存在（A2 拆成了 `PackChain()` → ai[0]、`PackMeta()` → ai[2]）。
- `GlyphLayout.cs`：`GlyphBook.PresetOf()` 不存在（A2 的书改成存 4 条整链）。

在 `06c7af4` 里接通，做法见 2.1。

## 2. 落实的"需集成"

### 2.1 A2 × A3：字形链、拼装界面、阵（A3 报告第 3 节 #1-#5）

| 项 | 怎么做的 |
|---|---|
| 阵的字形 ID | A2 预留的单个 `GlyphId.Circle = 25` 换成三个：`CircleTrap = 25`、`CircleAmp = 26`、`CircleZone = 27`（`None` 仍是 31，5 位打包够用）。三条 `GlyphDef` 写进 `GlyphTable`（研究 ID 用 A3 的 `A.M2u.CircleTrap/Amp/Zone`，耗蓝、魔素照 A3）。A2 的 `A.M2u.Circle` 删掉，没人登记过它 |
| `GlyphTable.Count` | 保持 25：它只给本体区数"已研究字形"，阵不算进去（不改平衡） |
| 施放阵 | `CircleGlyphs.OnModLoad` 设 `SpellCasterHooks.CastCircle = CircleCaster.Cast`。A2 的 `SpellCaster` 两处 `== GlyphId.Circle` 改成 `CircleGlyphs.IsCircle(...)`。阵放在 A2 传进来的光标点（32 格夹值），A3 再夹到 20 格 |
| 阵的 ai[] | `GlyphSpellProj` 要 ai[0] / ai[2] 放 `SpellCode`，原来 A3 的 ai[2]"陷阱何时炸"没地方了。改成 ai[1]：等待时存出生 tick，炸了存 `-(炸的时刻)`。负数天然算"最老"，替换最老阵的逻辑不用改 |
| 阵上的符文 | 原来直接用 M1 的 8 帧符文图，8 号以后的字形画错。改用 `GlyphRunes.Draw`；链 4 个字形全画 |
| 符文图帧数 | `GlyphRunes.png` 只有 18 帧（8-25）。三个阵都先用第 18 帧（A2 留给阵的那帧），见 shortcut 和第 5 节 |
| 书和拼装界面谁存链 | **书是唯一的存档**（A2 的 `chains[]`，存档 v2）。`GlyphLayout` 不再是 GlobalItem、不再单独存档，改成书的视图：读 `GlyphBook.ChainOf`，写 `GlyphBook.SetChain`。这样书的提示行、背包右键换预设、拼装界面看到的永远一样。A3 建议的"书读布局"要改书的 4 个方法，反过来只改 A3 一个文件 |
| 拼装界面空行 | 书的每个槽都要有一条能放的链，所以空行不写进书（和红行一样保留旧链），状态行写"槽 n 是空的：书里留着上一条链" |
| 4 字形链 | `ChainRules.ToChain` 把 4 格都传进 `SpellChain` |
| 规则 | `ChainRules.Check` 末尾调 `SpellChain.IsValid`（唯一规则来源：分裂和连锁不同链、追踪 / 延时的形态限制），不合格显示新的 `Problem.Rule` |
| 耗蓝和弹幕数 | `ChainRules.Mana` → `SpellCaster.ManaCost`；`ChainRules.MaxProjectiles` → `SpellBalance.MaxProjectiles`（含分裂 / 连锁子弹幕） |
| 槽数和链长 | `GlyphLayout.Slots()` / `ChainLength()` 改读 `SpellBalance.SlotsNow()` / `ChainLengthNow()`，和书同一个规则 |
| 书的提示行 | 加一行"在研究桌旁按 K 拼装字形链"（键位读当前绑定） |
| 联机 | 拼装保存后 A3 已发 `MessageID.SyncEquipment`，书的 `NetSend` 带整链，不用另加 |

### 2.2 其他组

| 项 | 来源 | 做法 | 提交 |
|---|---|---|---|
| hjson 中英文本 | 7 组报告 + R1 镇渊钉 | 见 2.3 | `d0933f0` |
| 研究入口 | A1 #2、A2 4.3、A3 #6、B1、B2 #1、C1、C2 #1 | 新文件 `Content/Research/M2Unlocks.cs`，挂在 A1 的 5 张 2 级笔记上：字形深层 → A2 的 17 个字形；阵学二层 → A3 的 3 个阵；炼成二层 → 黄铜坩埚、空魂瓶、镶嵌、产能花与魔力池、三种药剂；净化 → 净化法阵；灵脉 → C2 的 5 个 | `fb52fcf` |
| 调试器"给 M2 全套物品" | A1 #3、B1、B2 #2、C1、C2 #3 | 全部照各组清单给（粉笔 C1 和 C2 合成 20）。B1 建议的模式也加了："空魂瓶 +5 魂"（`SoulJarFill`，种类按所在群系；亡灵魂要杀真亡灵） | `fb52fcf` |
| 乘区去重 | B2 #3、C1 | 核对过，不用改：字形书伤害 = `GetWeaponDamage(书)` × `SpellCaster.DamageZone`（等于 `ArcaneZones.Final(true)`）；B2 的 `InlayPlayer.ModifyWeaponDamage` 跳过本 mod 物品；`SpellFactor` 只在 C1 的 `DiscordEnvPlayer` 里进 `AddEnv`，没有别处再乘 | — |
| 天象冷却提示 | C2 #2 | `RitualNet.ShowBlock` 的冷却分支改读 `CooldownOf(配方)`：天象头配方读 `WeatherRites.LastVariant`（同一种基座才用）；雨祭的 `ExtraBlock` 也改成 `CooldownOf(RiteKind.Rain)`；删掉 `RainRiteSystem` 里"同一 tick 借用 Cooldown"的凑法 | `fb52fcf` |
| 灵气 HUD | C1 | 手持净化基座、唤风基座、晨昏基座、镇渊铁桩、灵桩时也显示 | `fb52fcf` |
| 仪式加不谐 | C1 | 仪式成功 / 残缺完成时 `Dissonance.Pollute(阵心, Rite, 40)`，净化法阵除外。开始时 +20＋20×不稳定度、失败 +150 照旧 | `fb52fcf` |
| 设置说明 | C1 | 不谐地去掉"(M2)"；"标准"写明 M2 同温和、M3 才跨格扩散（中英都改） | `d0933f0` |
| 约定表 | A2、C1、C2、A1 #7 | `conventions.md` 6.5 补 M2 号段、存档键、字形 ID；`plan.md`、`m2-2-r0a.md` 的真名"按世界种子"改成"按 `worldID`" | `0335b4d` |

### 2.3 hjson

- 两个文件各加 304 个键：7 组报告列的全部键，加上代码里注册了英文默认值、hjson 里还没有的键（脚本对过：`GetLocalization(key, () => "...")`、各组的默认值字典）。镇渊钉（R1）的键也一起补了。
- 报告里写"tML 自动补"的物品 / 方块 / Buff / 弹幕名，英文按物品意思写了（例如 `Divining Fork`、`Twilight Pedestal`、`Abyss Pile`），中文照报告。
- 新键以"点号全名"追加在文件末尾。tML 下次进游戏会按英文文件的结构把它们收进嵌套里，只改格式，不改值。
- 校验：两个文件都能用 tML 自带的 Hjson 3.0.0 解析；英文 674 键、中文 661 键，差的 13 个是 M1 就有的空 `Tooltip`（中文里是 tML 写的注释行），没有中文独有的键。
- 没写进去、等 tML 进游戏自动补的：女巫和学者的 `TownNPCMood.*`、群系草药种子 / 草药的 `Tooltip`（代码没给英文，tML 会写空串）。进游戏后中文文件会多出这些注释行，翻一下就行。

### 2.4 定下来的事

| 问题 | 决定 |
|---|---|
| `FireOrderDraught` 等 M1 药剂进不进药剂区 | **不进**。药剂区是伤害倍率；火·律药剂不能喝（只当祭品），苔铃补剂加防御、雨露药剂回血，都不加伤害。现在只有 B2 的护心药剂进药剂区 |
| C1 的不谐生物登记（A2 `IsDiscord`） | **不用做**。C1 只有 `DiscordWisp` 一种不谐生物，`GlyphSpellProj.IsDiscord` 现在的判断就是对的。M3 加不谐潮的怪时再做登记 |
| 镇渊钉祭品换成亡灵魂印（B1 建议） | **没换**，留给 R4（plan.md 原本就排在 R4）。火·律药剂仍是祭品 |
| 17 个新字形一张笔记全给 | 先这样（shortcut，见第 7 节） |

## 3. 编译和打包

- 最后一次 `dotnet build --no-incremental`：0 个警告，0 个错误。
- 打包时游戏没开（查过没有 tModLoader / Terraria 进程）。`Mods\ArcaneResonance.tmod` 已被 main 的版本覆盖（838891 字节），B2 编译时盖进去的分支版不在了。
- `Mods\enabled.json`：只有 `ArcaneResonance` 一条本 mod 条目，没有 a1 / b2 之类的；Mods 里也没有别的 ArcaneResonance 变体 .tmod。
- 7 个 worktree 已 `git worktree remove`，分支 `m2/a1` … `m2/c2` 保留。`ArcaneResonance-wt\a2\` 下还有 A2 组自己放的 `gen_a2_placeholders.py` 和 `out\`（分支版 .tmod 备份、编译日志），在 worktree 外面，不是本轮产物，没删。

## 4. 提交

| sha | 内容 |
|---|---|
| `66058e7` … `31c4218` | 7 个合并提交（见第 1 节） |
| `06c7af4` | A2 链接上 A3 拼装界面和阵（修 a3 合并后的 2 个编译错误） |
| `fb52fcf` | 研究解锁、调试器 M2 全套、天象冷却、灵气 HUD、仪式完成加不谐、书的拼装提示 |
| `d0933f0` | 中英 hjson |
| `0335b4d` | 约定表、真名按 worldID |
| 本报告 | 单独一个提交（sha 见 work_report） |

## 5. 给美术的新占位图总清单

都是程序生成的占位，路径在 `Content/` 下。各组报告有更细的描述。

| 组 | 文件 | 尺寸 | 备注 |
|---|---|---|---|
| A1 | `Research/TrueNameBook.png` | 28×30 | 真名之书 |
| A1 | `Research/NoteFragment.png` | 24×24 | 笔记残页 |
| A1 | `Research/ResearchDeskItem.png` | 32×24 | 研究书斋（物品） |
| A1 | `Research/ResearchDeskTile.png` | 54×36 | 3×2，16 px 帧＋2 px 间隔；右上格发光 |
| A1 | `Npcs/ScholarNPC.png` | 40×1400 | 学者，25 帧竖排，向导布局 |
| A1 | `Npcs/ScholarNPC_Head.png` | 26×26 | 学者头像 |
| A2 | `Glyphs/GlyphRunes.png` | 288×16 → **要改成 320×16** | 帧号 = 字形 id − 8。现有 18 帧；集成后阵分成 3 个（25-27），要 20 帧：第 17-19 帧是陷阱阵、增幅环、增益区。白线条透明底，代码染色。改完把 `GlyphRunes.SheetFrames` 改成 20 |
| A2 | `Glyphs/GlyphHexBuff.png` | 32×32 | 5 个新 Buff 共用图标 |
| A3 | `Glyphs/UI/GlyphSlot.png` | 24×24 | 拼装槽格框，灰度 |
| A3 | `Glyphs/UI/GlyphLink.png` | 12×6 | 链连接线，横向拉伸 |
| A3 | `Glyphs/Circle{Trap,Amp,Zone}Mark.png` | 32×32 ×3 | 三种阵的中心标记，灰度 |
| B1 | `Alchemy/BrassCrucibleItem.png` / `BrassCrucibleTile.png` | 28×24 / 36×36 | 黄铜坩埚 |
| B1 | `Alchemy/Garden/{Windbell,Snowpuff,Sandthorn,Vineheart,Smokedew}Seeds.png` | 20×20 ×5 | 种子 |
| B1 | `Alchemy/Garden/{同上}.png` | 24×26 ×5 | 草药 |
| B1 | `Alchemy/Garden/{同上}Tile.png` | 54×18 ×5 | 3 阶植株 |
| B1 | `Alchemy/{Embermoss,Frostfern,Bloodmoss}Tile.png` / `Item.png` | 54×18 / 24×26 ×3 | 余韵苔类 |
| B1 | `Alchemy/HeartyBroth.png`、`BloodWater.png`、`EmptySoulJar.png` | 20×26 | 药剂、空魂瓶 |
| B1 | `Alchemy/SoulSeal{Undead,Shatter,Blood,Common}.png` | 22×22 ×4 | 魂印 |
| B2 | `Inlay/InlaySocket.png` | 10×10 | 白菱形，代码上色 |
| B2 | `Mana/ManaPoolTile.png` / `ManaPoolItem.png` | 54×36 / 32×22 | 魔力池 |
| B2 | `Mana/ManaBloomTile.png` / `ManaBloomSeeds.png` | 54×18 / 20×20 | 产能花 |
| B2 | `Potions2/{BrightEye,Order,Heartguard}Draught.png` | 20×26 ×3 | 药剂 |
| B2 | `Potions2/HeartguardBuff.png` | 32×32 | Buff 图标 |
| B2 | `Npcs/WitchNpc.png` / `WitchNpc_Head.png` | 40×1400 / 26×26 | 女巫 |
| C1 | `World/Discord{Stone,Dirt,Sand,Snow}Tile.png` | 288×270 ×4 | **要补边缘帧**：现在整张是 3 色杂点，没有原版地形的边缘 / 拐角 / 斜坡帧，和别的方块接缝处是硬边。按原版对应方块（石、土、沙、雪）的帧布局画 |
| C1 | `World/Discord*Tile_Glow.png` | 288×270 ×4 | 每帧一条白色纹路，跟着上面的帧一起改 |
| C1 | `Ritual/Purify/PurifyPedestalTile.png` / `Item.png` | 18×36 / 16×30 | 净化基座 |
| C2 | `World/DiviningRod.png` | 28×28 | 占卜叉 |
| C2 | `World/LeySightCharm.png` | 24×24 | 灵视护符 |
| C2 | `World/LeyStakeItem.png` / `LeyStakeTile.png` | 16×30 / 18×36 | 灵桩 |
| C2 | `Ritual/Weather/{Wind,Dusk}Pedestal{Item,Tile}.png` | 16×30 / 18×36 | 唤风、晨昏基座 |

合计：A1 6、A2 2、A3 5、B1 30、B2 11、C1 10、C2 8，共 72 张。

## 6. 手测清单（★ 先测）

**调试器捷径**（需要服务器设置"调试工具"；右键切模式，左键执行）：

- "解锁全部 M1 研究"＋"解锁全部 M2 研究"：所有研究。
- "给 M2 全套物品"：7 组的测试物品一次给全（见 2.2）。
- "空魂瓶 +5 魂"、"把当前格灵气设为 600"（产能花、晶体加速）、"当前格不谐 +400"（不谐地）、"切换满月 / 新月"、"召唤下一个测试 Boss"（开第 4 槽要打一个 Boss）、"在头顶放一个灵气节点"、"切换白天 / 夜晚"、"切换下雨"。

**集成新接的部分**

| | 步 | 看什么 |
|---|---|---|
| ★ | 1 | 新档：读一张笔记残页拿到"字形深层"等 2 级笔记，在研究书斋（灵气 ≥ 400）完成"字形深层" | 解锁 17 个新字形；"阵学二层"解锁 3 个阵；"炼成二层"解锁黄铜坩埚、空魂瓶、镶嵌、魔力池、三种药剂；"净化"解锁净化法阵；"灵脉"解锁 C2 的 5 个 |
| ★ | 2 | 研究桌旁按 K，拖一条"投射·分裂·连锁"；再拖"自身·追踪" | 两行都变红，显示"不允许：分裂和连锁不能同链……"；书里原来的链没变 |
| ★ | 3 | 拼"投射·点燃·推开·追踪"（打过一个 Boss 后），保存，关界面，看书的提示行 | 提示行第 1 槽是同一条 4 字形链；施法时 4 个字形都生效（追踪会拐弯） |
| ★ | 4 | 背包里右键书换预设，再按 K | 界面里那一行跟着变（书和界面是同一份数据） |
| ★ | 5 | 拼"陷阱阵·点燃"，左键放 | 光标处出现陷阱阵，怪走进去炸一次着火；阵上方画的是"陷阱阵、点燃"两个符文（陷阱阵暂用 A2 留的那帧） |
| ★ | 6 | 连放 4 个阵；其中一个陷阱刚炸完时再放 | 最多 3 个，最老的先消失；刚炸的陷阱算最老 |
| ★ | 7 | 拼"增幅环"，用火花魔杖隔环射怪；再拼"增益区"站进去 | 穿环伤害高约 6-10%；区内回血、减伤（A3 报告 #8 #9） |
|  | 8 | 一行字形全拿空再点保存 | 状态行"槽 n 是空的：书里留着上一条链"；书里那槽没变 |
| ★ | 9 | 唤风基座做风之仪式，完成后马上再做一次；再换晨昏基座做一次 | 第二次提示"再等约 N 分钟"，分钟数是风之仪式自己的；晨昏不受风的冷却影响 |
|  | 10 | 刚做完祈雨，再做祈雨 | 冷却分钟数是祈雨的 |
| ★ | 11 | 手持净化基座 / 唤风基座 / 晨昏基座 / 镇渊铁桩 / 灵桩 | 屏幕上方出现灵气行 |
|  | 12 | 做完一次非净化仪式（例如祈雨），手持粉笔看灵气行 | 不谐比开始前多（开始 +20 起，完成再 +40）；做净化法阵完成时不加 |
| ★ | 13 | 设置里看"不谐地" | 名字没有"(M2)"；说明写"标准：M2 里和温和相同" |
| ★ | 14 | 切中文、英文各看一遍：新物品名、提示、女巫 / 学者对话、拼装界面、研究笔记、天象仪式名 | 没有显示成键名（`Mods.ArcaneResonance...`）的文字 |
|  | 15 | 联机两人：A 拼装后 B 看 A 手里书的提示；A 放阵 B 能看见 | 链一样；阵同步 |

**各组自己的手测**照各组报告做，★ 项先测：

- A1 `m2-a1.md` 第 9 节：随机笔记与书斋、残页与学者、真名之书、线索竞态、联机。
- A2 `m2-a2.md` 第 7 节：★1 老存档迁移、★2 脚下、★3 分裂 12 弹幕上限、★4 连锁、★6 延时、★9 治疗上限、★12 浸润 / 冰冻造桥联机、★22 本体区上限。
- A3 `m2-a3.md` 第 8 节：★1 开界面、★2 拖拽保存、★3 坏行不写书、★5 第 4 槽、★7-★9 三种阵。
- B1 `m2-b1.md` 第 7 节：黄铜坩埚、杂交与性状、群系亲本、余韵植物、空魂瓶、联机。
- B2 `m2-b2.md` 第 6 节：★1 ★2 镶嵌、★4 本 mod 物品不能镶、★5 ★6 魔力池、★10 女巫。
- C1 `m2-c1.md` 第 6 节：不谐地、净化法阵、环境区、联机。
- C2 `m2-c2.md` 第 9 节：灵脉、占卜叉、灵视、灵桩、天象仪式、联机。

## 7. shortcut 和风险

- `GlyphRunes.SheetFrames = 18`：三个阵共用第 18 帧，等 20 帧的图来了改常量。
- 研究解锁一张笔记给一整组（字形深层给 17 个）。进度调平衡时再拆笔记或加 Boss 门槛。
- 天象冷却提示：联机客户端如果没自己检查过这个阵，`LastVariant` 可能是别的阵的，会退回头配方的冷却分钟数。显示不对时让服务器在拒绝回包里带上变体。
- 仪式完成加 40 不谐是估算值，没手测。
- 新 hjson 键追加在文件末尾（点号全名），tML 下次加载会改写格式；这次的 diff 和下次 tML 改写的 diff 是两回事。
- 没有自动化游戏内测试；以上都只编译通过，没进游戏看。
