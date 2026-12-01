**结论：有 2 条必改（HUD 层被永久关掉；坩埚/阵心光标物品路径大概率被原版抢先扔出），其余功能没有发现会崩溃、刷物品、存档坏的问题。** 另有 12 条建议，其中第 1 条（爆发秘印页的旧规则）是内容错误，改文本即可。

- HEAD：`25a12d6`（评审范围 `3fe8213..25a12d6`），工作区干净，评审没改任何文件。
- 编译：`dotnet build --no-incremental` → 0 个警告，0 个错误；打包写入 `Mods\ArcaneResonance.tmod`（内容就是 main，1093059 字节）。没进游戏，没测联机。
- 证据来源：用 `ilspycmd` 反编译 tModLoader 的 `Terraria.Player`、`Terraria.Main`、`PlayerInput`（命令行带 `DOTNET_ROLL_FORWARD=Major`），行号见各条。

## 必改

### 必改 1：`ArcaneUi` 把原版缓存的界面层永久关掉，开一次面板后 HUD 再也回不来

- 位置：`Common/ArcaneUi.cs:73-91`（`HideHud`，赋值在 81、85、88 行）。
- 现象：任一本 mod 大面板（研究桌、拼装、真名之书、图录）打开过一次，之后整个游戏会话里，"信息配件栏"（时钟、深度计、DPS 表等读数）、"调试信息"、"网络/显卡诊断"层都不再绘制，直到重启游戏。关面板不恢复。
- 原因：`HideHud` 直接写 `layer.Active = false`。原版层对象只创建一次（`Main.SetupDrawInterfaceLayers`，`_needToSetupDrawInterfaceLayers` 只在首次为真，反编译 `Terraria.Main` 约 58250-58253 行），`DrawInterface` 每帧拿的是这份缓存的拷贝列表（约 58467 行），层对象是同一批。全仓库和原版里没有任何地方把 `Active` 改回 `true`。本 mod 自己的层和别的 mod 每帧新建的层不受影响，所以只有原版四个层中招（别的 mod 若缓存层对象也一样）。
- 修法：
  1. 加一个 `static readonly List<GameInterfaceLayer> hidden`。
  2. 守卫层的委托里先把 `hidden` 里的层全部 `Active = true` 再清空；然后若 `AnyOpen`，只对"当前 `Active == true` 的层"置 `false` 并记入 `hidden`。这样没面板时每帧自动恢复，且不会误开别人主动关掉的层。
  3. `Unload()` 里也恢复一次。
- 验证：开研究桌 → 关 → 看右上/左上的信息配件读数是否回来。

### 必改 2：光标上拿着物品时对坩埚/阵心右键，原版会先把光标物品扔出去，F1 的 `HeldItems.Real` 走不到

- 位置：`Common/HeldItems.cs`、`Content/Alchemy/CrucibleNet.cs:80`、`Content/Ritual/RitualNet.cs`（`ClientInteract` 第一行）；修在 `Content/Alchemy/Crucible.cs:233`（`MouseOver`）和 `Content/Ritual/RiteCore.cs:490`（`MouseOver`）。
- 现象（按反编译推断，未进游戏）：背包开着、光标拿着一堆火焰花，对坩埚右键。同一个 `Player.Update` 里，`dropItemCheck()`（反编译 23984 行）在 `LookForTileInteractions()`（26240 行）之前执行。`dropItemCheck` 的条件是 `Main.mouseRight && !mouseInterface && Main.mouseRightRelease && mouseItem 非空 && noThrow <= 0`（5927 行），满足就 `DropSelectedItem` 把光标物品扔到地上，并把 `Main.mouseItem` 和 `inventory[58]` 清空（5949-6000 行）。等轮到坩埚的 `RightClick` 时手里已经是空的，什么也不会扣，物品掉在脚边。F1 报告里"点起背包里一堆物品对锅右键扣 1 个"的步骤（f4 复测清单第 10、11、30 步）大概率测不过。
- 原版自己的方块（箱子、告示牌等）都在交互里设 `noThrow = 2`（`Player` 里约 60 处）；`ModTile.RightClick` 路径没有这个设置，所以本 mod 的方块需要自己设。
- 修法：两个 `MouseOver` 里加 `if (!Main.mouseItem.IsAir) player.noThrow = 2;`。`dropItemCheck` 每 tick 先 `noThrow--` 再判断（5847-5849 行），上一 tick 设的 2 到下一 tick 还是 1，判断被挡住。`HeldItems.Real` 留着，那时才会真正用到 `Main.mouseItem`。
- 注意：两台客户端联机的"只扣一次"（复测第 30 步）要等这条修了才有意义。

> 评审结论里这条是推断，不是实测。如果手测时发现光标物品没被扔出（比如 `itemAnimation != 0` 的帧），说明走的是别的路径，此时 `HeldItems.Real` 已经正确，这条可以降为建议。

## 重点检查项的结果

1. **坩埚、阵心扣物品**：`CrucibleNet`/`RitualNet` 的付费、记票、服务器拒绝时退还流程没有变。客户端付一次，服务器只验证；拒绝时 `ClientRefunds.SendRefund` 只发票号，客户端按自己的账本退（`ClientRefunds.Settle`），服务器不生成物品；单机直接调同一套函数。`Pay` 直接改 `Main.mouseItem` 时 `TurnToAir` 后 `selectedItem` 仍是 58，不会出错。嬗变退还 3 个、水桶退水桶，数量对。没发现多扣或刷物品。见必改 2：这条路径能不能走到是另一回事。
2. **去掉秘印每场一次**：全仓库搜过 `usedThisFight`、`LocalUsedThisFight`、`AlreadyUsed`，没有残留引用；`SigilFightState` 的读写两端对称（`bool` + `byte`）。克制仍受三道限制：全队上限 `TeamCounterCap`（`min(3, 1 + 人数/2)`，按每场战斗只增不减）、`HasBuff`/适应判断不叠加、携带上限 3。克制和加成都不会被无限叠加；伤害加成的阶段上限表（`ArcaneZones.StageCap`）与秘印无关，没有绕过。留意建议 2：秘印基础效果的 6% 上限是"每个弹幕各算"。
3. **书斋继承研究桌**：全仓库唯一的"附近有研究桌"判定是 `GlyphAssemblySystem.NearTable`，已认书斋（`ResearchDeskTile`）。研究桌右键、锁、助研、网络消息都走共用的 `ResearchTableEntity`，原来就认两种方块。没有别处遗漏。
4. **HUD 让位/面板互斥**：面板互斥逻辑正确（`UpdateUI` 保留最新打开的，关其余；`CodexUISystem.Open` 也会先关研究桌和拼装；两处规则一致，不会互相反复开关）。每个面板都有关闭方式（图录有 X 按钮和热键切换）。唯一的问题是必改 1。
5. **图录**
   - 存档：`a.codex` 版本 1，走 `ArcaneSave`；旧存档没有该键就从空开始，`OnEnterWorld` 的第一轮静默开页，不弹提示。更高版本按可读部分读取并记日志。图录数据只在本地玩家，不同步，联机没有新消息号。没发现问题。
   - P 键：`ProcessTriggers` 只在世界里跑；聊天、告示牌、搜索框输入时 `PlayerInput.WritingText` 为真，原版会清空按键列表（`PlayerInput` 1527-1530 行），图录搜索框每帧置 `WritingText`（`CodexPanel.cs` 搜索框 `DrawSelf`），打"p"不会误触。
   - 106 页：`CodexRegistry` 注册 106 个唯一 id（我另数了一遍，没有重复，重复会在加载时抛异常）。`python tools/codex_check.py` 通过，且我另外检查了脚本不查的项：8 个 hjson 解析均无重复键；Codex 文件中英各 625 键且占位符一致；代码里引用的 21 个 `UI.*` 键和动态的 `Entries.*`、`Categories.*` 都存在；没有中文混进英文、英文混进中文。
   - 锁页提示：对照每页 `Locked(...)` 规则和 `M2Unlocks`/`ResearchData` 的解锁关系，抽查二十多页提示（笔记、字形、坩埚、秘仪、仪式、世界），全部准确。
   - 抽查数字（对照代码）：`arcana.overview`（6%、150 格、上限 min(3,1+人数/2)、携带 3、专家 0.8、大师 0.65、三魔素 1.3）、`arcana.slime`/`arcana.eye`（签名、20/15 秒、祭品、基座数、粉笔数、昼夜/下雨、30 秒）、`arcana.eow`（15/12/9.75 秒、−20%、+8%、6 个、22 格、15%）、`arcana.wall`（150×25 格、25 秒、−15%/+10%）、`arcana.burst`、`alchemy.crucible`、`alchemy.recipes`（5 条配方、火把和草药魔素算例、铁皮 4 分钟、回 70、温暖 8 分钟）、`alchemy.brass`（30 点、20 魔力、12 格、不谐 +5/+10/+30、合成表）、`alchemy.transmute`、`alchemy.mana_pool`（1000、12 朵、10 格、6 格、每 2 秒、0.25-2）、`alchemy.inlay`、`aspects.zones`（四区上限、六档阶段上限、非魔法 ×1.2）、`glyph.limits`（12、60）、`glyph.assembly`（8 格、50 格、12 格）、`research.desk`、`npc.witch`、`rite.rain`。共 20 多页，除建议 1、建议 6、建议 7 外都对得上。
6. **性能**：没有会卡的全表扫描，见建议 8。`CodexPlayer.Refresh` 每 20 tick 扫背包和 106 条规则，规则都是字典/集合查询，便宜。
7. **编码**：本轮改动的 .cs、.hjson、.md、.py 全部 UTF-8 无 BOM，CRLF，裸 LF 为 0，没有 U+FFFD。

## 建议

1. **内容错误：`arcana.burst` 页还写着旧规则。** `Localization/zh-Hans_Mods.ArcaneResonance.Codex.hjson:747` "Boss 战里放它也会用掉你这场的 1 枚机会。"，英文 `en-US_...Codex.hjson:747` "In a boss fight it still uses your one sigil."。F1 已去掉每场一次，两句都应删。F4 的搜词没搜到"机会"。
2. **秘印基础效果的 6% 伤害上限是每个弹幕各算。** `Content/Ritual/Arcana/VeinChain/ArcanaBossCap.cs:22-23` 的字典是实例字段，每个秘印弹幕新建一份。去掉每场一次后，同一个 Boss 战里放 N 枚秘印，基础效果总伤害最多 N×6% 最大生命（每人最多带 3 枚，所以有上限，但已经不是"总共 6%"）。图录 `arcana.overview` 写的是"对 Boss 的总伤害最多是它最大生命的 6%"，按单枚读没错。如果想让整场战斗共用一份预算，把字典改成以 Boss 为键的静态表，Boss 死亡或战斗结束时清空。需要你决定要不要这样做。
3. **P 键压在图录面板上时可能跳页而不是关闭。** `Content/Codex/CodexSystem.cs:145` 靠 `player.mouseInterface` 判断鼠标在界面上；面板在 `UpdateUI` 里才置 `mouseInterface = true`，`ProcessTriggers` 读到的可能是旧值。鼠标压在面板上、面板底下恰好有本 mod 的 NPC 或方块时，P 会跳到那一页。改用 `player.lastMouseInterface`。没验证过顺序。
4. **水桶退还会多出一个空桶。** `Content/Alchemy/CrucibleNet.cs:93-94`：先 `Pay` 水桶并立刻给空桶，再发请求；服务器拒绝时按账本退回水桶，空桶不收回。净增 1 个空桶。联机时两人同时倒水才会触发，价值很低，原来就有，F1 没动。
5. **守卫层前面的别的 mod 层关不掉。** `ArcaneUi.cs:66` 用 `Insert(0, ...)`；排在本 mod 之后的 mod 若也插到 0 号，它的层在守卫之前画，不会被关。可接受，遇到再处理。
6. **图录中文用词和原版不一致。** `zh-Hans_...Codex.hjson:452`（`alchemy.transmute`）写"魔金↔猩红金属"，原版叫"魔矿↔猩红矿"（代码里是 `DemoniteOre`/`CrimtaneOre`，锭同理）。英文页 `en-US_...Codex.hjson:452` 的 Demonite/Crimtane 没问题。
7. **`arcana.eow` 页写"世吞的体节不限"**（`zh-Hans_...Codex.hjson:685`），代码是 `MaxEowLinks = 80`（`VeinChainSigil.cs:69`），不是不限。把"不限"改成"最多 80 节"。
8. **图录窗口每帧做一些不必要的工作。** `CodexPanel.cs:226` 每帧 `string.Join(",", folded.OrderBy(...))` 和 `UnreadCount`（线性扫 `open`）；`CodexPanel.cs:337` 每帧 `BuildBlocks`（LINQ、几十次本地化查询、记录页还要排序扫描全部笔记），只为算签名判断要不要重建。分配量不大，现在能跑。要优化：给 `CodexPlayer` 加一个版本号，记录页每 10-20 tick 才重算，折叠状态用位集合算签名。`CodexSystem.cs:218` 的 `GetAssignedKeys().FirstOrDefault()` 每次画提示都分配，可缓存。
9. **窗口大小只在打开时算一次。** `CodexPanel.Relayout()` 只在 `OnOpen` 调用，窗口开着时改分辨率或界面缩放，面板位置会偏。在 `Update` 里比较 `Main.screenWidth`、`Main.screenHeight`、`Main.UIScale` 变了就重排。
10. **`SigilItemBase.ModifyTooltips` 的"旧限制行"过滤已没用了**（`SigilItemBase.cs:111`），F4 已经把四条提示的最后一行从主 hjson 删掉；每次画提示还会分配一个本地化文本。可以删掉，同时删 `F1.Sigil.LegacyLimitLine` 两个键。
11. **主 hjson 里中文比英文少 52 个键**（`Localization/zh-Hans/Mods.ArcaneResonance.hjson` 对 `en-US`）：绝大多数是 tML 自动补的空 `Tooltip`、`TownNPCMood.*`、`Census.SpawnCondition`，中文用户会回退到英文默认。F4 报告已说明；有空补中文即可。
12. **大 hjson 里 `Research.Codex.*` 的旧键**（`Title/Next/TabScans/...`）还在，F4 已说明删不掉（`ResearchText.cs` 有默认值）。想清掉要先删代码里的默认值。

## 没做 / 没查

- 没进游戏，没测联机；必改 2 是读反编译代码推断的。
- 106 页里没有逐页对完所有数字，抽查了 20 多页；各 Boss 克制的具体效果（跳高 −40%、冲刺 −30% 等）对了 `MirrorGlare.cs` 的 0.7 和 0.4 秒，重山压顶的 40% 和 1 秒没逐行对。
- 图录 UI 的布局、滚动、搜索输入、悬停取物只读了代码，没看画面。
- F3 NPC 图只核对了尺寸（`ScholarNPC.png`、`WitchNpc.png` 为 40×1400，与改前一致，头像 26×26），没评审画面。
- 其他 mod 的缓存层是否也被 `HideHud` 误关，没有装别的 mod 验证。
