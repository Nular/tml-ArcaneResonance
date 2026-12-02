# M3 S5：多孔镶嵌、开孔三仪式、M2 旧孔一次性迁移

分支 `m3/s5`，worktree `C:\Dev\projects\misc_prj\tml_prj\ArcaneResonance-wt\s5`，从 main（2eb15a6，已含 S1-S3）开出。
按 `docs/design/m3-systems.md` 第 4.1、4.2、4.6、4.7 节和第 7 节 S5 行实现。
`dotnet build --no-incremental`：0 error CS，0 warning CS。**没进游戏测，没测联机。**

## 范围

- **多孔镶嵌**（`Common/Data/InlayData.cs` 重写，v1→v2）：`InlayData` 从"1 颗晶体"变成"`Sockets`（0-3，已开孔数）+ 最多 3 个 `InlayPiece`"。`InlayPiece.Kind` 有 `Crystal`（新镶的晶体）、`LegacyCrystal`（v1 读进来的旧晶体，保留旧的 +0~8%，不升级成新规则）、`Rune`（符文片，预留，M3 还没有符文片物品，不会被实际用到）。旧存档（没有 `sockets` 字段）读进来自动变成 `Sockets=1`、槛 0 是 `LegacyCrystal`，和设计 4.6 节的"读旧档"表一致。`InlayGlobalItem`：新晶体的单孔加成从 `MaxBonus=0.08` 降到 `0.02`（设计 5.3.2："每孔+2%"），旧晶体继续用 `LegacyMaxBonus=0.08`；总加成是所有已填孔的加成相加。右键镶嵌：从"替换唯一一颗"改成"放进第一个空孔"；Shift+右键取出"孔位最靠后的那颗"（没有多孔选择 UI，这是最简单的交互，见"已知限制"）。悬停提示逐孔列出（孔 n/总数）。孔位图标（锁住/已开未填/已开已填）用了 `docs/art/m3/Socket/` 的两张新图加现有的 `InlaySocket.png`。
- **开孔三仪式**（`Content/Ritual/OpenSocketRite.cs`，新）：壹、贰、叁共用七曜台（S3 做的 `QiyaoAltarTile`），`RiteRecipe.WorkFilter` 按工件（放进阵心的武器）当前孔数区分：0 孔选壹、1 孔选贰、2 孔选叁，复用 `RiteDiagram.PickRecipe` 已有的"按工件筛选"那一步（S3 加的），不用再改 `RiteDiagram`/`RiteCore`/`RitualNet` 这些共享文件。`Produce` 统一调用 `InlayData.WithSocketOpened()`，阵核不消耗、仪式结束退还（和重装订同一读法，见 S3 报告里对设计 5.6.7/5.7.3 的取舍说明）。壹、贰两条配方的阶段门槛用 `ExtraBlock` 直接判断世界旗标（壹：任一前期 Boss 或肉后；贰：肉后），研究门槛用已存在的真实研究 id `B2ResearchIds.Inlay`（不是 S3 锡阶那种临时写法，因为这个 id 本来就真实存在）。**叁按任务要求只登记数据**：`downedAncientCultist` 在 M3 永远达不到，配方占位但打不开；它的"腐晶"阵核要求简化成只查"虚"（完整的"生+虚"复合魔素是 S4 的合成树范围，而且反正打不到，不影响正确性）。
- **M2 旧孔一次性迁移**（`Content/Inlay/InlayMigration.cs`，新）：`InlayPlayerMigration`（`ModPlayer`）在角色第一次 `OnEnterWorld` 时跑一次（没有 `inlayMig` 标记），已研究镶嵌的角色扫背包、装备、4 个银行、垂圾槛、光标，把 `sockets=0` 的可镶武器写成 `sockets=1`；没研究镶嵌的角色只写标记，不扫。`InlayWorldMigration`（`ModSystem`）在世界加载后第一次 `PostUpdateWorld` 跑一次（没有 `inlayWorldMig` 标记，且只在服务端/单人跑），扫 `Main.chest[]` 里所有箱子，不看研究状态（设计 4.6："不判断谁研究过，一律迁"）。两边都是幂等的（只处理 `sockets==0` 的物品），标记只是为了不重复扫描。**没有新建字段到 `ArcanePlayer.cs`**：`inlayMig` 放在独立的 `InlayPlayerMigration : ModPlayer` 里，不碰设计表里点名的 `ArcanePlayer.cs`（降低和其他任务的冲突面）。
- **图录**：重写了现有的"镶嵌"页（`alchemy.inlay`，M2 遗留页，按设计 6.3 节"重写"要求），新增"开孔·里普利十二门"页（`rite.open`），和 S3 的"重装订"页互相链接。中文照 `docs/design/copy-style.md` 的调性写。

## 改动文件

- `Common/Data/InlayData.cs`：`InlayPieceKind`/`InlayPiece`/`InlayData` 全部重写为多孔模型，存档 v1→v2 迁移，网络读写，新增 `TryGetRaw`（给开孔仪式的 `WorkFilter` 用，和 `TryGet` 的区别是 0 孔也算"有数据"）
- `Content/Inlay/InlayGlobalItem.cs`：多孔的插入/取出/提示/绘制，`Bonus`/`LegacyBonus`/`TotalBonus`
- `Content/Inlay/InlayMigration.cs`（新）：玩家和世界两个一次性迁移
- `Content/Inlay/InlaySocket_Empty.png`、`InlaySocket_Locked.png`（新，复制自 `docs/art/m3/Socket/`）
- `Content/Ritual/OpenSocketRite.cs`（新）：开孔·壹/贰/叁三条配方
- `Content/Ritual/RiteRecipes.cs`：`RiteKind.Open1/Open2/Open3 = 65/66/67`（追加，不影响已有值）
- `Content/Codex/CodexData.Craft.cs`、`CodexData.Rites.cs`：`alchemy.inlay` 链接更新，新增 `rite.open` 页
- `Content/Mana/B2System.cs`：`B2Text` 的英文兜底文本（多孔提示）
- `Localization/zh-Hans|en-US/Mods.ArcaneResonance.hjson`：`Inlay.*`（多孔提示文本）、`Ritual.Recipes.Open1/Open2/Open3.*`
- `Localization/zh-Hans|en-US_Mods.ArcaneResonance.Codex.hjson`：`Entries.alchemy.inlay`（重写）、`Entries.rite.open`（新），两份文件键集合核对一致（649 个）

编码：全部 UTF-8 无 BOM、CRLF、裸 LF 为 0（与 HEAD 一致，已用 `UTF8Encoding($false)` 规范化并复核）。

## 和 S4 并行：没碰的东西

没有改 `Common/Aspects/**`、`Content/Research/HexBoard.cs`、研究桌合成页、图录合成树页、`Signatures.cs` 的匹配逻辑（`Has`/`CountMatches`，S3 加的 `RiteForm.Qiyao` 枚举值不算在内，那是仪式形态标记不是签名匹配）。`ArcaneDebugger.cs` 本次完全没有改动。`Common/Players/ArcanePlayer.cs` 也没有改动（见上，迁移标记放在独立类里）。hjson 的改动都是在既有 `{...}` 块里追加新键或重写既有键的**文本内容**（`alchemy.inlay` 那一页整段重写是任务要求"重写"，不是结构性挪动），没有删除或移动任何键的位置。`RiteKind` 新值 `65/66/67` 是显式数值追加，不影响已有值。

## 已知限制 / 未做完（按任务要求写清）

- **18 个镶嵌效果（G1-G8、U1-U10）和符文片完全没做**：`InlayEffects`（效果表＋触发）是设计文档点名的另一个独立文件，不在本任务的四项范围内；现在每个孔只贡献数值加成（装备区 %），没有任何战斗触发效果。`InlayPieceKind.Rune` 这个分支已经在数据结构里留好位置，但因为没有符文片物品，实际永远不会被创建。
- **没有多孔选择 UI**：取出晶体时只能"取最后一个"，放入时只能"放第一个空的"，玩家没法指定"我要取/放第 2 个孔"。这是本仓库目前没有任何类似多槛拾取 UI 可参考情况下的最简单实现；要做"点哪个孔"的交互需要一块新 UI，超出本任务范围。
- **没有研究笔记门槛**（和 S3 同样的理由）：开孔·壹/贰的"阶段门槛"直接判断世界旗标（`ExtraBlock`），不是通过研究笔记逐步揭示；但"是否研究过镶嵌"本身用的是真实已有的研究 id `B2ResearchIds.Inlay`，这点和锡阶不同（锡阶完全没有对应的研究 id）。
- **"钴或钯锭""任一魔法草药"简化成了单一材料**：开孔·壹的"任一魔法草药"固定成了低阶的 `EmberbloomHerb`；开孔·贰的"钴或钯锭"固定成了 `CobaltBar`。`Offerings` 字段不支持"任选一种"，而按世界矿石种类动态选择钴/钯的 API 没有可靠来源核实，权衡后选了更简单、确定正确的做法，而不是猜一个未核实的 API。
- **开孔·叁没有真正的"腐晶"判定**：阵核只检查含"虚"，没有检查设计要的"生+虚"复合（腐）。因为那个复合魔素是 S4 的合成树范围，而且这条配方在 M3 里永远触发不到（`downedAncientCultist` 判断之后紧跟月总才有的材料），所以这个简化不影响任何实际结果。
- **没有压力/联机测试**：多孔的存档迁移（v1→v2）、两个一次性迁移、`InlayData` 的网络读写只核对了代码逻辑和编译，没有实际存读档或双人验证。

## 手测步骤（照第 7 节 S5 行，补充第 4.7 节的手测）

**多孔镶嵌**
1. 用调试器 `KitM2` 拿到 `WandofSparking`（原版魔法武器，可镶）。悬停武器应提示"还没有开孔"（没研究镶嵌）或"开孔仪式能凿出一个孔"（已研究，见下面开孔仪式手测）。
2. 做完一次开孔·壹（见下）后，悬停武器应显示"孔 1/1：空"；鼠标拿 2 阶以上晶体右键武器，应嵌入孔 1，提示变成"孔 1/1：... 阶 ... 品质 ..."。
3. Shift+右键取出，晶体应回到光标，提示变回"空"。

**开孔仪式（壹）**
1. 打败任一前期 Boss（史莱姆王/克眼/世吞或克脑/骷髅王之一），研究"镶嵌"（`B2ResearchIds.Inlay`，用 `UnlockAllM2` 调试模式或正常研究流程）。
2. 合成七曜台（和 S3 一样，10 石块 + 2 金锭），阵心左右各摆 1 个，6 个粉笔印，到地下（洞穴层及以下）。
3. 右键阵心放入一把 `sockets=0` 的可镶武器（工件），再放入阶 ≥2 的任意晶体（阵核）。
4. 看预览应显示"开孔·壹"，工件、阵核、地利都是"有"。备好 5 铁锭 + 10 凝胶 + 3 魔法草药（Emberbloom），开始，等 30 秒。
5. 成功：武器从阵心旁掉出来，`sockets` 变成 1；阵核晶体退回玩家背包。

**开孔仪式（贰）**
1. 进入 Hardmode，用上面已经开过 1 孔的武器做工件，阵核要阶 3 含"虚"。
2. 阵心左右各摆 2 个七曜台，10 个粉笔印，地下且本格灵气 ≥300（靠近节点或灵脉，或用调试器 `Aura600` 把格子灵气设高）。
3. 夜晚开始；预览应显示"开孔·贰"；祭品 8 钴锭 + 4 光之魂 + 4 暗之魂；60 秒后武器 `sockets` 变成 2。

**S5 一次性迁移**
1. 用一个 S5 之前（main 2eb15a6 之前某个存档）的旧角色/世界：角色已研究镶嵌，背包、猪猪存钱罐、一个世界箱子里各放一件可镶的魔法武器（`sockets` 未设置，等价于 0）。
2. 用 S5 代码进入这个世界：这些武器悬停应显示"孔 1/1：空"（已迁移）。
3. 退出再进入：不应该再变化（`inlayMig`/`inlayWorldMig` 已经写了）。
4. 之后新拿到的磁法武器（怪物掉落、商店购买）应该是 0 孔（没有迁移痕迹）。
5. 用一个没研究过镶嵌的角色进同一个世界：角色自己背包里的武器不应该被迁移（世界箱子里的，因为"不判断谁研究过"，仍然会是 1 孔）。

以上 8 步本次均未在游戏里执行（这是代码交付，不是手测环节），留给下一步真正进游戏验证。
