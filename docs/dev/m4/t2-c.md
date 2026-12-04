# M4 T2-C 贤者之釜组报告

分支 `m4/t2-c`，从 main `f2773f6` 开，worktree `ArcaneResonance-wt\m4-t2c\ArcaneResonance`。提交前缀 `M4-T2C：`。没进游戏，没合并，没推送。

## 1. 原版机制核实

本组不碰原版机制，只用了：`Player.QuickSpawnItem`（背包满时落在脚边）、药剂 `DrinkLiquid` 用法、`TileObjectData.Style3x2`、远古操纵机（`TileID.LunarCraftingStation`）。这几条凭 tML 的通常行为，**没有反编译核实**。`QuickSpawnItem` 在专用服务器上替远程玩家生成物品，沿用 `CrucibleNet.Give` 的做法，没有新风险。

## 2. 改了哪些文件（全部在 plan 2.4 归 T2-C 的范围内）

| 文件 | 内容 |
|---|---|
| `Content/Alchemy/PhilosopherCauldron.cs`（新） | `PhilosopherCauldronTE`（5 种魔素、容量 100、`FindFusable`）、`PhilosopherCauldronTile`（3×2）、`PhilosopherCauldronItem`（远古操纵机合成） |
| `Content/Alchemy/Cauldron/CauldronNet.cs`（新） | 消息 218 `Request`、219 `Confirm`；客户端交互、悬停行、服务器处理 |
| `Content/Alchemy/Cauldron/CauldronRecipes.cs`（新） | `CauldronLadder`（点金序）、`CauldronRecipes`（天穹药剂、清明剂） |
| `Content/Alchemy/Cauldron/CauldronResearch.cs`（新） | 笔记「大业」、点金研究 id、两个配方的登记与解锁 |
| `Content/Alchemy/Cauldron/CauldronDebug.cs`（新） | 调试器两个动作 |
| `Content/Alchemy/Cauldron/gen_cauldron_placeholders.py`（新） | 占位图脚本（只写不存在的文件） |
| `Content/Alchemy/PhilosopherCauldronItem.png`、`…Tile.png`（新，占位） | 34×26、54×36 |
| `Content/Potions2/M4Potions.cs`（新） | 天穹药剂、天穹 buff、清明剂 |
| `Content/Potions2/CelestialDraught.png`、`ClarityDraught.png`（新，占位） | 20×26 |
| `Content/Codex/CodexData.M4C.cs`（改） | 4 页 + 别名 + 旧页引出 |
| `Localization/{zh-Hans,en-US}_Mods.ArcaneResonance.M4C.hjson`、`…Codex.M4C.hjson`（新） | 物品、方块、buff、釜的提示行；4 页图录 |

没动：冻结文件、集成者文件、`Crucible.cs`、`CrucibleNet.cs`、`MithrilCrucible.cs`、`ArcaneNet.cs`（用 T0 已有的 `CauldronFirst/Last` 常量）、主 hjson。编码：全部新文件 UTF-8 无 BOM、CRLF、裸 LF 为 0；`CodexData.M4C.cs` 原文件无 BOM，保持。

## 3. 做了什么

- **釜**：`CrucibleTE` 子类，水、投料、倒空、陶锅/黄铜/秘银旧方全走原来的 `CrucibleNet`，不用改它。3×2 方块，没有动画帧（shortcut）。合成：秘银坩埚 1、四种天界碎片各 5、神圣锭 10，远古操纵机，条件笔记「大业」。
- **融合**：空手右键，一次一对，规则抄秘银坩埚（2＋2→3，融完种类不超过 5）。层 4 开了（月总）之后，光＋灵自然能融出以太，不需要另写。"连锁"按秘银坩埚的做法理解为"一次一对、可连续点"，没有自动循环。
- **点金**：手持 ≥10 块锭右键，要有水、律 ≥5。10 块换 9 块下一档（铅→锡→铁→铜→银→金），律减 5，所在格不谐 +20。钨锭算银档；金、铂金锭在顶；输出永远是序里那种锭。
- **熬药**：手持瓶子右键。天穹药剂＝律 2、以太 2（没有以太用光 2）、灵 1；清明剂＝律 3、水 2、光 1（设计没给清明剂配方，这是我定的【估算】）。每瓶不谐 +5。两种药没有工作台配方，只能在釜里熬。
- **天穹药剂**：buff 往 `ArcaneZones.AddPotion` 加 `min(0.10, PotionCapNow())`，8 分钟。
- **清明剂**：喝下调 `InsightApi.Add(player, -25, InsightSource.Decay)`（只在本机玩家）。"60 秒不再涨"是 T2-A 的 `InsightPlayer` 在 Decay 降值后做的（已读 `m4/t2-a` 分支确认有 `ClarityPauseTicks`），本组不重复做。
- **研究**：笔记「大业」`B.M4p.Cauldron`，条件拜月教邪教徒已击败；锚点用基础魔素 火、虚、律（笔记锚点只能是基础魔素，`ValidateNote` 强制；设计写的"光、灵、律"是复合，按 M3 二元笔记的先例换成它们的基础魔素）。棋盘手算 7 格可解。解锁：点金 `B.M4p.Transmute`、`M4Ids.RecipeCelestial`。清明剂配方 `M4Ids.RecipeClarity` 由禁·一 `M4Ids.NoteVeil` 解锁，在 `PostSetupContent` 里登记（`RegisterUnlock` 遇到没登记的笔记会抛，而 T2-B 的登记顺序不定；本分支没有 T2-B，该笔记不存在时跳过）。

## 4. 联机一句话

釜的 TE（魔素、水）服务器权威，经 `TileEntitySharing` 同步；融合、点金、熬药走 218 请求，服务器重查距离、水、魔素后扣魔素、发物品、用 219 广播特效；点金与熬药的瓶、锭由客户端先扣并记 `ClientRefunds` 票据，服务器拒绝时退还；研究只在客户端查（服务器读不到个人研究）。

## 5. 新页清单

| 页 id | 分类 | 由哪页 `See` 引出 | 状态 |
|---|---|---|---|
| `alchemy.cauldron` 贤者之釜 | 炼成 | `alchemy.mithril`（本组 `M4C()` 里加） | 笔记「大业」或背包有釜 |
| `alchemy.goldmaking` 点金 | 炼成 | `alchemy.cauldron`、`alchemy.transmute`（本组加） | 点金研究或背包有釜 |
| `alchemy.clarity` 清明剂 | 炼成 | `alchemy.cauldron`、`alchemy.potions`（本组加） | 清明剂配方或背包有药 |
| `potions.celestial` 天穹药剂 | 炼成（图录没有"药剂"分类） | `alchemy.cauldron`、`alchemy.potions`（本组加） | 天穹配方或背包有药 |

与 plan 4.2 的差别：点金页 id 改叫 `alchemy.goldmaking`（`alchemy.transmute` 已被黄铜坩埚的嬗变页占用）；`potions.celestial` 放在 `alchemy` 分类。

## 6. shortcut 清单

1. 方块没有动画帧，只有静态图加基类的冒泡粒子；美术另画。
2. 融合不能选哪一对，按魔素表顺序取第一对（同秘银坩埚）。火与水同在时先成混；页边已写。
3. 点金、熬药的研究只在客户端查；服务器无法验证个人研究。
4. 客户端先扣、服务器拒绝再退，沿用 `ClientRefunds` 的既有模型：改装客户端可以不付就发请求，但服务器拒绝时它拿不到比自己本来有的更多（同 `CrucibleNet`）。
5. 钨锭算银档；其他 mod 的锭不在序里。
6. 天穹 buff 借用护心 buff 的图标；没有专属图标。
7. 釜的容量 100、清明剂配方、点金耗律 5 点（"5 点律"解释为消耗，不是只做门槛）都是我定的【估算】。
8. 未接 `CrucibleRecipes.All`（固定数组、不是本组文件）：釜自己的两个配方放在 `CauldronRecipes`。釜里仍能熬旧方（走基类）。

## 7. 待集成（交 T3）

1. **研究文本（主 hjson `Research` 段，中英）**：本组只能在代码里注册英文默认值。需要写进主 hjson 的键与中文：
   - `Research.Notes.Cauldron.Name`：大业
   - `Research.Notes.Cauldron.Body`：光与灵，由律托住，放进同一口锅。书上对铅许的愿，这口锅想试一试。
   - `Research.Notes.Cauldron.Gate`：拜月教邪教徒已被击败
   - `Research.Names.B_M4p_Cauldron`：笔记：大业
   - `Research.Names.B_M4p_Transmute`：点金
   - `Research.Names.B_M4p_Recipe_Celestial`：天穹药剂
   - `Research.Names.B_M4p_Recipe_Clarity`：清明剂
   英文默认值在 `CauldronResearch.SetStaticDefaults`。
2. **旧页引出**：`arcana.skyseal`（T1 页，注册在 `M4C()` 之后）加 `.See("potions.celestial")`；T2-A 的 `research.whisper` 加 `.See("alchemy.clarity")`。
3. **天穹封印祭品**：T1 的天穹封印现用光明之魂 ×10 占位，T3 换成 `ModContent.ItemType<CelestialDraught>()`（`Content/Potions2/M4Potions.cs`）。
4. **合并顺序**：T2-C 先进。合并 T2-B 后，`PostSetupContent` 会自动给 `NoteVeil` 加清明剂解锁；T3 用调试器确认禁·一完成后清明剂配方亮起。
5. **缺图**：釜的物品图（34×26）、方块图（54×36，3×2）、两瓶药（20×26）、天穹 buff 图标（32×32），现为占位。
6. 本分支编译会把 `Mods\ArcaneResonance.tmod` 覆盖成分支版本；集成者在 main 重新打包前不要进游戏。

## 8. 手测路径（调试器，需开 DebugTools）

1. 调试器"贤者之釜：全套"：设肉后、教徒已败，发釜、水桶、瓶 5、五种锭各 30、金锭 10；单机时自动解锁笔记、点金、两配方。
2. 放下釜，右键水桶加水；调试器"灌满最近一口釜"（律 30、水 10、光 6、灵 4）。
3. 点金：手持 10 块铅锭右键 → 得 9 块锡锭，律 −5，聊天栏"点金"。**背包塞满再点一次**：9 块锡锭应落在脚边，不丢；10 块铅锭已扣。手持金锭、9 块铅锭、律不足时：不动或给提示。
4. 熬药：手持瓶子右键 → 天穹药剂（律 2、光 2、灵 1）；再熬清明剂（律 3、水 2、光 1）。喝天穹药剂：药剂区 +10%；喝清明剂：洞见 −25（需 T2-A 合并后才看得到）。
5. 融合：空手右键，悬停行先写会融哪一对。月总已败后，光＋灵 → 以太。
6. 悬停在釜上换手持物，240 Hz 下悬停行不闪（走基类 `HoverLine.Remember`）。

## 9. 验收对照与未实测

| 项 | 状态 |
|---|---|
| 编译 0 错误 0 警告（`tools\build_locked.ps1`） | 通过 |
| `tools\check_mods_folder.ps1` | 通过，Mods 里没有多出的 .tmod |
| 点金 10 铅锭 → 9 锡锭 | 代码路径：`CauldronLadder.TryNext(LeadBar)=TinBar`，服务器 `Give(next, 9)`；**没进游戏实测** |
| 背包满时不吞锭 | 靠 `QuickSpawnItem`（满则落地）；服务器拒绝走 `ClientRefunds` 退还；**没进游戏实测** |
| 未实测 | 全部游戏内行为、联机、240 Hz、hjson 能否被 tML 正确读入、笔记棋盘手算可解但没在研究桌上点过、3×2 方块放置与 TE 位置、药剂喝下效果 |
| 未做 | `tools/codex_check.py` 没跑；中英键集合没脚本比对（手写两份，结构一致） |

编译后已 `dotnet build-server shutdown`。
