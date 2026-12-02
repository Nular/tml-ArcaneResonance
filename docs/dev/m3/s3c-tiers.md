# M3 S3c：其余 6 档重装订仪式（铁到精粹）与图录发现线索

分支 `m3/s3c`，worktree `C:\Dev\projects\misc_prj\tml_prj\ArcaneResonance-wt\s3c`，从 main（f167b08，已含 S3、S4）开出。
按 `docs/design/m3-systems.md` 第 5.7 节（5.7.2 总表、5.7.3 共同规则、5.7.4 逐档材料/场合/发现、5.7.6 收益）实现铁、铜、汞、银、金五档的重装订仪式，精粹只登记数据。
`dotnet build --no-incremental`：0 error CS，0 warning CS（打包阶段跑了 `RiteRecipes.Register`/`AspectRegistry`/`ResearchData.Validate`/`CodexRegistry.Finish` 等加载期校验，没有异常）。**没进游戏测，没测联机。**

## 范围与实现

- **铁、铜、汞、银、金五档仪式**（`Content/Ritual/RebindRiteTiers.cs`，新）：复用 S3 的七曜台、`RiteOutput.Craft`、`GlyphBook.TryRebind`、`PickRecipe` 的 `WorkFilter` 筛选（读过 `docs/dev/m3/s3-rebind.md`，没有改这几处共享管道）。阵核用 `CrystalData.Satisfies`（design 3.3）＋阶 ≥3 的检查，星曜魔素分别是熔（铁）、育（铜）、雾（汞）、霜（银）、光（金）。祭品、天时、地利、时长、阶段门槛按 5.7.4/5.7.2/5.7.3 表逐档抄录（汞阶"4 格内有水"按 9×9 格范围内液体总量 ≥20×255 换算；金阶"正午"按游戏时钟 24300～27300 的窗口）。`RiteKind` 只追加 `Rebind3..Rebind7`（65-69），不碰已有值。
- **精粹阶（8）没有登记仪式**：design 说它"只登记数据"，而它的魔素"以太"（光＋灵）在 `AspectRegistry` 里还没有 id（M4），`CoreOk` 无法对一个不存在的 id 调 `Satisfies`。勉强注册一个假配方风险比价值大，所以这一档只在图录/提示文案里留了名字和基础伤害数字（162，S1 已有），没有任何代码路径能把书升到精粹阶。
- **金阶能注册但打不到**：它自己的门槛就是 M4 条件（教徒＋日耀柱），design 原文称之为"按门槛不可用"——不用额外代码，门槛本身在 M3 里就不会为真。
- **按设计把该开的层打开了**（`Common/Aspects/AspectTree.cs`）：`IsLayerOpen` 原来（S4）硬编码只开层 1。本次按 design 3.2 的层表改成按世界进度判断：层 2＝任一前期 Boss（史莱姆王/克眼/世吞或克脑/骷髅王），层 3＝`Main.hardMode`；层 4（以太）仍然锁死，因为那个魔素还没有 id。这只影响研究"合成"页和图录合成树页能不能显示/合成 2-3 层的魔素点，**不直接决定阵核晶体能不能长出来**（见下一条）。
- **银阶的阵核（霜/晶构＋水）原本长不出来，补了一条世界规则**（`Content/Alchemy/Crystals.cs` 新增 `TryFrost`）：铁（熔）、铜（育＝水＋生双晶）、汞（雾＝水＋风双晶）三档阵核都能用现有的"主魔素读液体、次魔素读培养基"规则直接长出来（例如晶种种在水边的苔原/丛林地块上就是水＋生），不用改 `Crystals.cs`。但银阶要的"晶构＋水"双晶做不到：`晶构`（土＋律）本身只在"灵气浓＋土质地块"时自然出现，而它从来不会被写成一颗晶体的某个槛的原始值（现有代码只有熔晶是这样的特例）。按任务里"该不该把那一层解禁"的决定规则，补了一条和熔晶同款的世界规则：**雪地/冰面上、层 3 已开（即 `Main.hardMode`，银阶自己的门槛"击败世纪之花"本就在硬核模式之后，所以这条件总是满足）时，直接长出单魔素的"霜"晶**。design 3.3 说非合成来源"只在该复合所在层解禁后才产出，否则回落成它的第一个父母"，这里的回落处理简化为落回普通的土/水培养基规则（晶构自己也没有原始形态可回落，没有再往下多走一步）。
- **魔化汞液**（`Content/Alchemy/EnchantedMercury.cs`，新）：design 原文是"黄铜坩埚里用'雾'魔素量 3 点＋瓶装水做"，但雾从来进不了坩埚的"含量"——那需要秘银坩埚的"融合"（design 3.3），没有任何任务建过。改成一个普通合成配方（瓶装水×2＋银锭×2，在瓶架旁；银＝水银的常见代指），在报告里记为偏离设计原文的简化，等融合或雾的原料出现后再换回坩埚配方。
- **8 档书外观**（`Content/Glyphs/GlyphBookTier1..8.png`，复制自 `docs/art/m3/Binding/`；`GlyphBook.cs` 新增 `PreDrawInInventory`/`PreDrawInWorld`）：按 `tier` 选对应帧（之前没人用过这两个钩子，签名是用 ilspycmd 对着 tModLoader.dll 现查的）。选择让全部 8 档都换新图（包括铅阶），不保留旧的 `GlyphBook.png`，因为装订系统已经上线，旧图是"上线前的占位"（manifest 原话），没有理由继续用。
- **下一阶提示**（design 5.7.4 步骤 0）：书的提示行新增一条"下一阶：{名字}"（门槛达成）或"下一阶：？"（没达成），读 `Common/Casting/BindingStage.cs`（新）里按档位列的门槛表，和仪式的 `ExtraBlock` 读同一张表，不会两处写出不一致的判断。
- **图录发现线索**（design 5.7.4 步骤 2-3，至少做到"门槛达成出提示→配方页点亮"）：`rite.rebind` 页新增 `.Live()` 动态记录，按 7 档逐行显示；门槛没到的档显示"门槛未到，暂无可见配方"，门槛达成后显示该档的阵核魔素、祭品摘要、天时地利一整行。`glyph.binding` 页的"手法"追加一句，说明铁/铜/汞/银已有仪式、金要等 M4、精粹连仪式都没有。
- **调试器**（`Content/Debug/ArcaneDebugger.cs`，只追加）：新增 `RebindStagesAll` 模式，一次性把 `downedBoss3`、`Main.hardMode`、三个机械 Boss、`downedPlantBoss` 设成真，方便不打 Boss 就测铁/铜/汞/银四档（故意不碰教徒/日耀柱，金阶和精粹阶在 M3 里按设计要求保持打不到）。

## 改动文件

- `Common/Aspects/AspectTree.cs`：`IsLayerOpen` 改成按世界进度判断（层 2/3）
- `Content/Alchemy/Crystals.cs`：新增 `TryFrost`（霜晶的世界规则）
- `Content/Alchemy/EnchantedMercury.cs`：新，魔化汞液物品与合成配方
- `Content/Alchemy/EnchantedMercury.png`：新，复制自 `docs/art/m3/Mercury/`
- `Common/Casting/BindingStage.cs`：新，7 档的门槛表（仪式和提示共用）
- `Content/Ritual/RiteRecipes.cs`：追加 `RiteKind.Rebind3..Rebind7`
- `Content/Ritual/RebindRiteTiers.cs`：新，5 档配方注册
- `Content/Glyphs/GlyphBook.cs`：新增按 tier 选图的两个绘制钩子，新增"下一阶"提示行，新增 `Unload`
- `Content/Glyphs/GlyphBookTier1..8.png`：新，复制自 `docs/art/m3/Binding/`
- `Content/Glyphs/GlyphText.cs`：追加 `NextTierLine`/`NextTierUnknown`
- `Content/Codex/CodexData.Rites.cs`：`rite.rebind` 追加 `.Live()` 动态线索
- `Content/Debug/ArcaneDebugger.cs`：只追加 `RebindStagesAll` 模式
- `Localization/zh-Hans/Mods.ArcaneResonance.hjson`：`Ritual.Recipes` 追加 `Rebind3..Rebind7`；`Glyphs.Book` 追加 `NextTierLine`/`NextTierUnknown`；`Items.ArcaneDebugger.Modes` 追加 `RebindStagesAll`；文件末尾追加 `EnchantedMercury` 物品文案
- `Localization/zh-Hans_Mods.ArcaneResonance.Codex.hjson`：`Entries.glyph.binding` 的"手法"追加一段；`Entries.rite.rebind` 没改静态文本（线索是 `.Live()` 动态拼的，不在 hjson 里）

编码：全部 UTF-8 无 BOM、CRLF、裸 LF 为 0（新文件和改动过的既有文件都核对过，用 `UTF8Encoding($false)` 规范化）。

## 和 S5（开孔、镶嵌多孔）并行：没碰的东西

没有改 `Content/Inlay/**` 任何文件。`RiteRecipes.cs`、`ArcaneDebugger.cs`、两份 Codex 数据文件、两份 hjson 的改动都只追加（新枚举值、新模式、新条目、新键），没有改或挪动任何既有行。`RiteKind` 新值是 65-69，S5 的开孔仪式按设计是 3 个新值，只要不撞 65-69 就不会冲突；谁先合回 main 由先到的一方决定，后合的解冲突。

## 已知限制 / 偏离设计的地方（按任务要求写清）

- **魔化汞液改成了普通合成配方**，不是设计原文的"黄铜坩埚雾 3 点＋瓶装水"：雾进不了坩埚含量，详见上面"范围与实现"。等秘银坩埚的"融合"或某个带雾魔素的原料出现，应该换回设计原文的配方。
- **银阶的霜晶世界规则是本次新加的，design 3.3 的"回落成第一个父母"没有严格实现**：晶构（霜的第一个父母）本身也没有原始晶体形态，回落只简化到了"普通土/水培养基"这一步，没有再往下读到土本身。层 3 没开时（理论上不会发生，因为银阶自己的门槛已经晚于硬模式），霜晶直接长不出来，退化成一颗普通水晶体。
- **金阶、精粹阶完全没有在游戏里验证过**（也验证不了，门槛是 M4 内容）：只核对了代码路径——金阶的 `ExtraBlock` 会一直返回 `StageLocked`，精粹阶没有任何注册入口。
- **汞阶"4 格内有水"的换算是估算**：design 原文只说"至少 20 格液体"，没给具体采样范围，这里用阵心周围 9×9 格、液体量按 255/格折算，没有对照任何已有的类似判定代码核实。
- **金阶"正午"的窗口是估算**：design 只写"正午"，没给容差，这里取 `Main.time` 24300-27300（白天总长 54000，正中是 27000），约 50 秒的窗口，数值没有核实过原版正午的确切 tick。
- **没有装订按阶的"研究笔记"发现流程**：和 S3 一样，design 5.7.4 的笔记解锁链没做（六边形棋盘还在被 S4 改造），继续用世界旗标直接当门槛；图录的`.Live()`动态线索是对这一步的部分弥补（至少做到"门槛达成出提示"）。
- **没做压力/联机测试**：五档配方只核对了代码逻辑、编译和打包期加载校验，没有实际进游戏摆阵测试，也没有双人验证。

## 手测步骤（照第 7 节 S3c 那行，含"调试器怎么跳门槛"）

**调试器怎么跳门槛**：用 `ArcaneDebugger`（服务器设置先打开"调试工具"），右键切到 `RebindStagesAll` 模式，左键使用一次：会把 `downedBoss3`、`Main.hardMode`、三个机械 Boss 和世纪之花的旗标一起设成真，铁/铜/汞/银四档的阶段门槛立刻满足，不用真的去打这几个 Boss。这个模式故意不碰教徒和日耀柱，所以金阶、精粹阶测不到——这是设计要求的"按门槛不可用"，不是漏做。

1. 用 `RebindStagesAll` 跳过门槛；用 `BookTier` 模式把一本书先设到铜阶（tier 4），确认书的外观换成了 `GlyphBookTier4.png` 的样子（世界图标和背包图标都要换）。
2. 用 `Crystal` 模式或手动培育：在熔岩旁、石头上长一颗晶体（阶 3），悬停看魔素应为"火·土"或直接是"熔"；拿它当阵核，摆一个七曜台＋铁锭 15＋骨头 40＋魂印 1，夜晚、地下，应能看到预览显示"重装订·铁阶"。
3. 在雪地（SnowBlock 或 IceBlock）上种一颗晶种，等它长到阶 2 以上：悬停应显示单魔素"霜"（design 3.3 的非合成来源）。拿它当阵核配银阶的仪式（银锭 25＋叶绿锭 15＋玻璃 20，满月夜，地表丛林），预览应显示"重装订·银阶"。
4. 在水边（丛林草或泥土）长一颗晶体，确认能长出"水·生"双晶（design 说的"双晶"路径）；拿它配铜阶仪式（黎明或黄昏，地表林地）。
5. 在水边放一个七曜台配汞阶：先合成魔化汞液（瓶装水 2＋银锭 2，在瓶架旁），和三种机械之魂一起当祭品；阵核要水＋风双晶（在水边、沙地或云状方块附近培育）或"雾"单魔素晶体（design 3.3 的雾晶来源，雾已在 S4 里注册但本任务没给它新的世界规则，只能靠水+风双晶达到）。
6. 悬停任意一本未满阶的书，确认提示行出现"下一阶：？"（门槛没到）或"下一阶：{名字}"（门槛已到，比如用了 `RebindStagesAll` 之后应该看到"下一阶：铁阶"）。
7. 打开图录，进"重装订·七曜之序"页：`RebindStagesAll` 之前，铁/铜/汞/银四行应显示"门槛未到，暂无可见配方"；用过 `RebindStagesAll` 之后，这四行应换成各自的阵核/祭品/天时地利摘要；金阶那一行应始终是"门槛未到"（因为调试模式没碰它）。
8. 完整走一遍铁阶仪式（摆好七曜台、工件放书、阵核放熔晶、祭品齐、夜晚地下、60 秒）：成功后书应升到铁阶，外观换图，阵核退回背包，不消耗；悬停确认基础 DPS 变成 37。
9. 故意在白天做铁阶仪式（天时不对）：应该直接不能开始，不会做出"残本"。

以上 9 步本次均未在游戏里执行（这是代码交付，不是手测环节），留给下一步真正进游戏验证。
