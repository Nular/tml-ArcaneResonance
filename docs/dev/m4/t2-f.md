# M4 T2-F 报告：装订（金阶、精粹阶）、以太晶、铸终

> 分支 `m4/t2-f`，基线 main `647f486`，worktree `ArcaneResonance-wt\m4-t2f\ArcaneResonance`，提交前缀 `M4-T2F：`。没合并、没推送、没进游戏。下面的“行为”结论来自读代码、编译、游戏外跑的选配方矩阵（`docs/dev/m4/t2-f-matrix.md`），不是实机。

## 1. 做了什么

| 项 | 内容 | 在哪 |
|---|---|---|
| 号冲突（评审 M6） | `Build` 加可选参数 `RiteKind? kind`；第 8 档显式传 `RiteKind.Rebind8`（95）；没传 kind 且档数 > 7 直接抛错（防止公式再算出 73＝融晶）；`RiteRecipes.Register` 对重复 Kind 本来就抛错 | `Content/Ritual/RebindRiteTiers.cs` |
| 第 8 档阵型（评审 M6） | 每侧七曜台 4 座、粉笔 20 枚，在 `switch` 里单列（其余档照旧 `_ => 3`、`_ => 18`） | 同上 |
| 精粹阶配方 | 阵核＝以太晶（阶 ≥ 3，`Satisfies(以太)`）；祭品＝铅、锡、铁、铜、银、金锭各 1 ＋ 魔化汞液 1 ＋ 夜明锭（`ItemID.LunarBar`）20；不限时辰；太空层（`StarCoreRite.InSpace`）；120 秒；研究笔记「精粹阶之礼」；阶段门读 `downedMoonlord` | 同上；`Common/Casting/BindingStage.cs` 第 7 项 |
| 金阶笔记 | 「金阶之礼」，id `A.M4b.Note.RebindGold`（常量在 `M3cResearchIds.NoteRebindGold`）；门槛＝教徒和日耀柱都倒；锚点火、律、风；金阶配方 `note: null` 改成这张笔记 | `Content/Research/M3cResearchIds.cs`、`Content/Ritual/Craft/BindingResearch.cs` |
| 精粹阶笔记 | 「精粹阶之礼」，id `A.M4b.Note.RebindQuint`；要先做完金阶笔记；门槛＝月亮领主已击败；锚点律、生、虚 | 同上 |
| 核实 `downedTowerSolar` | 反编译 tML 1.4.4.9 `NPC.cs`：字段在第 943 行；在 NPC 死亡处理里 `case 517`（日耀柱）置 true（第 85348 行）。`downedMoonlord` 在 `case 398` 由 `SetEventFlagCleared` 置位。**没核**：世界数据包是否把 `downedTowerSolar` 同步给客户端（凭记忆是同步的） | `BindingStage.cs` 注释 |
| 以太晶 | 融晶 C1 的 `TryFuse` 在第 4 层打开后本来就会把 光＋灵 融成以太（它只排除 光、灵 作产物）；本组加：产物是以太晶时，`Site` 还要太空层，不在太空层时 `Refusal` 红字写原因。月亮领主前第 4 层没开，光＋灵不起反应。新增 `CrystalCraft.IsAether` | `Content/Ritual/Craft/CraftRites.cs`、`CrystalCraft.cs` |
| 扫描夜明锭给以太 | `ResearchData.Items[ItemID.LunarBar] = (以太, 2)`（首次 2 点，之后照 `ScanGain` 减半）。用的是 `ResearchData.Items` 这张公开字典，没改 `ResearchData.cs` | `BindingResearch.OnModLoad` |
| 合成树以太节点 | `CodexSynthesisTreeView`：以太节点（早已画在 0.50, 0.95）加两段文字——层 4 没开时写“月亮不落，它就没有形状”，层 4 开了、笔记做完而未发现时写谜语。键在 M4F 组文件里，主 hjson 没有 `Aspects.Tree.Hint.Aether` | `Content/Codex/CodexSynthesisTreeView.cs` |
| 铸终 C8 ×4 | RiteKind 98–101；七曜台每边 2 座、粉笔 12 枚；阵核＝阶 ≥ 3、含该柱魔素（火、风、乱、律；复合魔素里有它也算；星核晶不行），仪式结束还给你；祭品＝该柱碎片 20 ＋ 光明之魂 10；太空层、**工件格必须空**；不限时辰；60 秒；门槛＝该柱已击破；产出 `UltimateItems.ItemTypeOf(GlyphId.Sunfall/Starshatter/NebulaFall/Starfall)` | `Content/Ritual/Craft/UltimateForge.cs` |
| 学者传闻 ×3 | `Rumor.Gold`（教徒倒、日耀柱没倒）、`Rumor.Pillar`（任一柱倒）、`Rumor.Quint`（月总倒）；走 T0 的 `ScholarRumors.Register`，用完整键 `Mods.ArcaneResonance.M4F.Rumor.*` | `BindingResearch.cs`、M4F hjson |
| 图录 5 页 | 见第 3 节 | `Content/Codex/CodexData.M4F.cs`、`Codex.M4F.hjson` |
| 旧注释 | 删掉 `CodexData.Rites.cs` 里“金阶是 M4，没有笔记”的说法，金阶那行 `(7, "Light", null)` 改成 `NoteRebindGold`（评审 S14） | `Content/Codex/CodexData.Rites.cs` |
| 调试器 | 两个动作：“装订：一路到精粹阶”“铸终：全套” | `Content/Ritual/Craft/BindingDebug.cs` |
| 选配方矩阵 | 新增 11 格（92–102）＋铸终两柱同认表＋铸终与融晶同带表＋7 项游戏外检查（含“登记表无同 Kind”） | `tools/rite_matrix/Program.cs`、`docs/dev/m4/t2-f-matrix.md` |

### 1.1 一个设计选择：铸终的地利要求“工件格是空的”

铸终没有工件。一开始我没限，矩阵出了一格顺序相关：带着融晶祭品和日耀碎片套、工件格放了水晶，两条都满足，谁先登记谁赢。现在铸终的 `Site` 里加了 `te.Work.IsAir`：工件放了东西就是融晶的阵，铸终不会抢。矩阵两种登记顺序都选融晶。代价：工件格里留着东西时，铸终预览显示“条件不对”，玩家要先取出来（图录页写了这一条）。

## 2. 验收对照

| 项 | 结果 |
|---|---|
| 编译 | `tools\build_locked.ps1`：0 警告 0 错误；每次编译后跑了 `dotnet build-server shutdown` |
| `tools\check_mods_folder.ps1` | 通过（“Mods 目录没有发现疑似误打包的 tmod”） |
| `codex_check.py` | 177 页、12 类、1233 zh 键＝1233 en 键，0 ERROR |
| M4F 两份组文件中英键集合 | `M4F` 22＝22，`Codex.M4F` 40＝40，没有空值（用 `hjson` 解析比对） |
| 选配方矩阵 | 全部表格 0 个 ✗；游戏外检查“全部通过” |
| “`RiteRecipes` 里没有两个配方同 `Kind`” | 游戏里：`RiteRecipes.Add` 重复即抛（原有）；`Build` 对第 8 档不传 kind 也抛。游戏外：矩阵检查“RiteKind 枚举没有两个名字同一个号”（71＝71）和“本表 58 条配方没有两个同 Kind”，并断言 `68+8−3==73==Fuse`、`Rebind8==95` |
| “铅阶书一路重装订到精粹阶，链、书芯、印位不变” | **代码层**：`Produce` 仍是 `TryRebind(newTier)`，它只改 `tier`（M3 既有，没动）；`TryRebind` 接受第 8 档（`BindingDamage` 有 8 项）。**没进游戏跑**；手测路径见第 4 节 |

## 3. 图录页

页 id 与计划的建议名不同，跟着本图录真实的分类走：

| 本组 id（分类） | 计划里的名字 | 谁引出（`See`） | 解锁条件 |
|---|---|---|---|
| `rite.rebind_gold`（rite） | `rebind.gold` | `rite.rebind`、`glyph.binding` | 笔记「金阶之礼」，或教徒与日耀柱已击败 |
| `rite.rebind_quint`（rite） | `rebind.quint` | `rite.rebind`、`rite.rebind_gold` | 笔记「精粹阶之礼」，或月总已击败 |
| `aspects.aether`（aspects） | `aspects.aether` | `aspects.tree`、`rite.rebind_quint`、`alchemy.aethercrystal` | 第 4 层已打开（月总已击败） |
| `alchemy.aethercrystal`（alchemy） | `craft.aethercrystal` | `alchemy.fuse`、`aspects.aether`、`rite.rebind_quint` | 同上 |
| `alchemy.ultforge`（alchemy） | `craft.ultimate` | `glyph.ultimate`、`alchemy.fuse`、`arcana.pillar` | 任一柱已击破 |

每页挂了物品和方块（`P` 键能跳），别名登记：金阶、精粹阶、第五元素、以太、以太晶、铸终（`CodexIndex.RegisterAlias`）。`rite.rebind` 页的“动态行”被 M4F 包了一层：第 8 档加一行（门槛未到／要笔记／配方），文本在 `Codex.M4F.hjson` 的 `UI.Rebind8.*`。

## 4. 手测路径（调试器）

1. **金阶与精粹阶**：调试器选“装订：一路到精粹阶（…）”。它把八档要的世界旗标全设上（含日耀柱、月总），发一本铅阶书、七曜台 ×10、阵核、粉笔 30、各档阵核晶体（律、熔、育、雾、霜、光、以太、灵）和 2–8 档的祭品。单人时两张新笔记自动解锁；锡到银的笔记用调试器已有的 `RebindStagesAll` 模式（铁到银；锡阶笔记要自己做）。
   - 把书的阶数一档档升（每档：七曜台每边按档位摆，阵核换成该档晶体，书放工件格）。升每一档前后看书的页、书芯、印位：不该变。金阶要白天正午前后、地表；精粹阶要太空层、阵核是以太晶（每侧 4 座七曜台、粉笔 20 枚）。
   - 精粹阶预览里把祭品拿掉一样，应红字提示；不在太空层应写“条件不对”。
2. **以太晶**：用“注魔：全套”发的材料，另外用“装订”那个动作发的光晶＋灵晶，到太空层、脚下灵气 800（“注魔：脚下灵气设为 800”），光晶放阵心、灵晶放工件格，秘银或山铜锭 ×5 ＋ 魔化汞液 ×1。月亮领主前（调试器把旗标取消）应不起反应；在地面应红字“以太晶只在太空层成形”。
3. **铸终**：调试器选“铸终：全套”。太空层，七曜台每边 2 座、粉笔 12 枚，阵心放含对应魔素的晶体（光晶含火，其余三颗发了），**工件格留空**，带哪种碎片就是哪一条；60 秒后得到一枚终极字形物品，右键学会；阵核还在。
4. **扫描**：把夜明锭放地上，用观测棱镜扫：首次 2 点以太。

## 5. 需集成（集成者做）

| # | 事 | 说明 |
|---|---|---|
| 1 | 并入两份 M4F hjson（已是独立文件） | 本组文本全在 `Localization/*_Mods.ArcaneResonance.M4F.hjson` 和 `…Codex.M4F.hjson`；主 hjson 没改。研究笔记、配方名、传闻的主键默认值读本组键（照 T2-D 的做法）。进游戏加载一次后若 tML 改写了 hjson，单独提交 |
| 2 | 以太晶的图 | `docs/art/m4/Crystal/CrystalClusterTile_Aether.png` 在暂存里；以太晶物品现在只是照魔素色（以太 236,238,255）着色。有色帧的逻辑在 `ArcaneCrystal.cs` 的 `CrystalArt.TryColoredFrame`（光、灵），不在本组文件表里，T2-F 没动 |
| 3 | `CodexData.Rites.cs` 我动了两处 | 旧注释改写、`RebindTierInfo` 的第 7 行 `null` → `NoteRebindGold`（计划让本组做，评审 S14）。集成者合并时如果这个文件有别的改动，只会有这两处冲突 |
| 4 | 学者传闻 | 三条已登记。`ScholarRumors.Count` 的 T0 验收（M3 的 8 条）不受影响，矩阵里的检查仍是 8 条（只调 `ScholarRumorSystem`） |
| 5 | 网络号 224（星核与铸终） | **没用**：铸终、精粹阶都是服务器跑的仪式，不需要新消息。224 仍空 |
| 6 | 以太之镶的页文 | `aspects.aether` 页写了“镶进武器第三孔的以太之镶”。如果 T2-E 没交 U11，改这一句 |
| 7 | 书的“下一阶”提示 | 书提示读 `BindingStage.Gate`；第 7 项从 `false` 变成读 `downedMoonlord`，所以月总之后书会显示“下一阶：精粹阶”。没进游戏看过文字 |
| 8 | 调试器 | 两个动作用 `ArcaneDebugger.RegisterAction` 登记，没动 `ArcaneDebugger.cs` |
| 9 | 合并次序 | 计划：T2-F 先于 T2-E。本组没碰 `Content/Inlay/**`、`InlayData.cs`、`Content/Accessories/**` |

## 6. shortcut 与没核的

| 位置 | 限制 | 何时升级 |
|---|---|---|
| `UltimateForge` | 不拦“玩家已经学会这个字形”：再造一枚，右键时 T2-B 的物品会提示已会并化灰。要拦需要在服务器读玩家研究（本机客户端数据） | 手测里有人做重了再改 |
| 金阶的地利 | 仍是 M3 的“地表（Y < worldSurface）”；设计写“头顶无遮挡”，没做 | M5 或手测里有人在洞口做 |
| 以太晶的天时地利 | 灵气 500、太空层都是“条件不对”类（`ResidualAllowed=false`），没有残品 | — |
| `downedTowerSolar` 的联机同步 | 没反编译 `NetMessage` 核对 | 联机手测金阶时看 |
| 扫描夜明锭 | 只加了 `ResearchData.Items` 一项，没核观测棱镜能否对“地上的物品栏外物品”取到它（棱镜扫掉落物走 `ScanTargets`） | 手测 |
| 铸终的星核晶 | 星核晶被 `CoreFits` 拒绝，预览看到的是“阵核不合”，没有专门的红字 | — |
| 没做 | `tools/codex_check.py` 不检查 `UI.*` 键（它只看 `Entries.*`），`UI.Rebind8.*` 的中英键由我另行比对 | — |

## 7. 没查或有风险

- 没进游戏，没跑任何实机：以太晶融合、精粹阶升档、铸终产物、传闻出现、合成树以太节点的文字、`rite.rebind` 页的第 8 档行、5 页的悬停卡与 `P` 跳转，都只在编译和矩阵层面验证。
- 构建覆盖了公共 `Mods\ArcaneResonance.tmod`（锁脚本的行为，2026-12-05 02:12 前后），集成者要在 main 上重新打包再进游戏。
- `tools/rite_matrix` 的以太晶和阶段门运行检查读了 `Terraria.NPC` 的静态字段，在游戏外跑通（结果在 matrix 末尾），不是游戏内。
