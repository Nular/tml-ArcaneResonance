# 开发约定

[文档导航](../README.md) · [编译与验证](testing.md) · [工作树与打包](worktree-rules.md) · [过往实现](history.md)

从玩家的一次操作出发，沿输入、判定、扣费、结果和反馈查调用点。涉及多人或存档时，再追一次拒绝、重试和重进世界。阶段编号用来找旧资料，跨模块的改动按实际调用关系一起验证。

## 按问题找实现

| 要查的行为 | 先看 | 再看 |
| --- | --- | --- |
| 图录为什么推荐这一步，点下去去哪里 | [路线和优先级](../../Content/Codex/CodexData.Guide.cs) · [步骤与链接](../../Content/Codex/CodexEntry.cs) | [发现与记录](../../Content/Codex/CodexPlayer.cs) · [正文与下一步](../../Content/Codex/CodexPanel.cs) |
| 扫描、笔记和研究费用 | [研究数据](../../Content/Research/ResearchData.cs) · [缺口提示](../../Content/Research/ResearchAdvice.cs) | [研究桌结算](../../Content/Research/ResearchTable.cs) · [桌面布局](../../Content/Research/ResearchDeskLayout.cs) · [角色解锁](../../Common/Players/ArcanePlayer.cs) |
| 战锤蓄力、命中和余音 | [输入与挥击](../../Content/Hammers/VigilSwing.cs) · [层数与倍率](../../Content/Hammers/VigilRules.cs) | [形态](../../Content/Hammers/VigilArt.cs) · [地形](../../Content/Hammers/VigilGround.cs) · [护佑和同步](../../Content/Hammers/VigilPlayer.cs) |
| 拼装结果和实战不一致 | [拼装界面](../../Content/Glyphs/UI/GlyphAssemblyUI.cs) · [字形说明](../../Content/Glyphs/UI/GlyphUIText.cs) · [字形书](../../Content/Glyphs/GlyphBook.cs) | [读序](../../Common/Casting/GlyphPage.cs) · [施法](../../Content/Glyphs/SpellCaster.cs) · [数值](../../Common/Casting/SpellBalance.cs) |
| 试种、晶体和灵气 | [试种](../../Content/Alchemy/CrystalLens.cs) · [生长规则](../../Content/Alchemy/CrystalGrowth.cs) | [晶簇](../../Content/Alchemy/Crystals.cs) · [晶体数据](../../Common/Data/CrystalData.cs) · [灵气](../../Common/Aura/AuraSystem.cs) |
| 药锅、供品和阵心 | [炼金](../../Content/Alchemy/) · [法阵识别](../../Content/Ritual/RiteDiagram.cs) | [确认与账单](../../Content/Ritual/RitePlan.cs) · [交互](../../Content/Ritual/RitualNet.cs) · [结算](../../Content/Ritual/RiteCore.cs) |
| 正印能做成，却没触发克制 | [起阵提示](../../Content/Ritual/SigilAdvice.cs) · [签名与匹配](../../Content/Ritual/Signatures.cs) | [实际施放](../../Content/Ritual/SigilSystem.cs) · [目击记录](../../Content/Research/ResearchPlayer.cs) |
| 画面挡住操作或敌方攻击 | [共用界面](../../Content/UI/) · [特效库](../../Common/Fx/) | [客户端设置](../../Common/Configs/ArcaneClientConfig.cs) · [布局回归](../../tools/rite_matrix/UiRegression.cs) |

主入口是 [ArcaneResonance.cs](../../ArcaneResonance.cs)。[项目文件](../../ArcaneResonance.csproj)管理编译引用，[build.txt](../../build.txt)管理打包排除项。其他模组作者可直接看 [Mod.Call 接口](m5/modcall.md)。

## 数据和旧档

- **保留已有标识。** 魔素按稳定英文名保存，运行期编号随注册而定。给类或显示名改名时，检查存档里的字符串、物品标识、图录条目和中英文键。入口见 [AspectRegistry](../../Common/Aspects/AspectRegistry.cs) 和 [AspectList](../../Common/Aspects/AspectList.cs)。
- **按数据的主人存。** 个人解锁、研究线索和图录阅读进度分开保存。世界状态放对应的 `ModSystem`，物品或方块实体的数据跟随实例。随机线索还要区分世界，详见[兼容性记录](m6/a.md)。
- **先想清旧数据怎样读。** [ArcaneSave](../../Common/Save/ArcaneSave.cs) 给模块子标签写入 `ver`。增加可选字段时为缺失值选合理默认。提升版本时写出迁移逻辑，旧版本缺少迁移或迁移返回 `false` 会丢弃该模块数据。遇到更高版本会记录警告并尝试读取。
- **区分自然上限与存储上限。** `CrystalData.MaxGrowTier` 为 3，`MaxTier` 为 4。星核晶还带第三种基础魔素。书芯从 [BookCore](../../Common/Data/BookCore.cs) 读取。调整晶体时一起检查堆叠、存读和网络往返。
- **改字形前检查打包格式。** [GlyphId](../../Common/Casting/Glyph.cs) 的 `None` 为 63。[SpellChain.Packed](../../Common/Casting/SpellChain.cs) 把形和三个效果各占 6 位打包到 24 位。编号已用到 61，只剩 62，再往后要先扩打包格式。新增编号时核对书页存档、弹幕传值、旧书兼容和实际施放。

[战锤存档](../../Content/Hammers/VigilHammer.cs)的 `data` 已从 v1 升至 v2。`marks` 前三字节依次是正面效果、背面效果和握柄，随后是正背形态、正背强化。旧锤缺少的四格填 `GlyphId.None`，填零会误装投射。未知字形按原值保存。修改格位时一起核对物品存读、联机收发、[刻字请求和回执](../../Content/Hammers/VigilNet.cs)及[旧锤迁移回归](../../tools/rite_matrix/VigilFormsRegression.cs)。

## 联机与结算

1. 在 [ArcaneNet](../../Common/Net/ArcaneNet.cs) 查分段常量和收包方向，再搜索模块内的枚举与 `ArcaneNet.Register`。用字节枚举注册，保留已发布的编号。旧计划中标过空闲的号段可能已经占用。
2. 先分清状态归属。客户端保存个人进度，[ArcanePlayer](../../Common/Players/ArcanePlayer.cs) 将研究解锁镜像给服务器。方块、灵气、仪式和首领状态由服务器复核并执行。按发送者校验权限、距离、范围、目标和当前状态，单人路径尽量复用同一套判定。
3. 对会扣材料的操作，分别验证预览、支付、拒绝和结束。阵心在确认时重新核对报价，联机拒绝时凭[本地票据](../../Common/Net/ClientRefunds.cs)退款。报价一致只说明双方算出的条件和费用相同。检查重复消息、并发操作、取消及存读后是否重复扣退。
4. 命中回调跑在攻击者的客户端。那里要消耗敌人身上的状态，走 [GlyphImpact.Spend](../../Content/Glyphs/GlyphImpact.cs)，并把减益加进 `AllowSpending`。直接 `DelBuff` 只改本地，服务器下一次同步减益会把它补回来。服务器和 NPC AI 里仍用 `DelBuff`。
5. 给首领做克制时，用真实 `NPC.SetDefaults` 检查目标免疫。四柱和毁灭者不接受普通减益。当前 tML 的 `NPC.AddBuff` 在专服先广播旧列表再写入状态，[MarkCounter](../../Content/Ritual/SigilSystem.cs)先静默写入，成功再广播。新增克制也沿用它，部件和范围效果都要检查。见[首包回归](../../tools/rite_matrix/ComboNetRegression.cs)。
6. 变更消息格式时核对写入和读取顺序，并用同版本客户端与服务器复测。图录要分别记录推断、目击和本人触发，不能从一次尝试倒推出成功。参见[仪式与多人验收场景](m6/a.md)。

## 新增内容

| 内容 | 登记方式与对照 |
| --- | --- |
| 魔素与物品 | 在 `OnModLoad` 注册复合魔素，`PostSetupContent` 冻结魔素表。给物品赋值参考 [AspectSystem.SetItemAspects](../../Common/Aspects/AspectSystem.cs)。扫描所得和投入药锅的量分别核对。 |
| 研究 | 先查 [ResearchIds](../../Common/Research/ResearchIds.cs) 的现有标识和前缀。扩展登记仍叫 `RegisterM2`，后续多批内容共用。同步检查笔记解锁、合成条件、图录入口与调试解锁。 |
| 仪式 | 对照[配方表](../../Content/Ritual/RiteRecipes.cs)和[伪日轮实例](../../Content/Ritual/Arcana/FalseSun/FalseSunRite.cs)，核对研究、基座、阵核、天时、地点、供品和完成回调。与旧配方共用基座时补空背包、只带一套和混带的选择用例。 |
| 图录 | 在 [CodexData](../../Content/Codex/CodexData.cs) 对应分部登记条目，检查解锁、悬停跳转和关联页。先注册的物品映射会影响查物品时到哪一页。只有图标用途时使用 `IconItem`。 |

## 文案、界面与特效

- 按[文案说明](../design/copy-style.md)先写简中，再同步英文。玩家可见文字要讲人话：数字要准，句子用常用词把事情说完。物品和系统文本从[中文主文件](../../Localization/zh-Hans/Mods.ArcaneResonance.hjson)和[英文主文件](../../Localization/en-US/Mods.ArcaneResonance.hjson)查起。图录有[中文](../../Localization/zh-Hans_Mods.ArcaneResonance.Codex.hjson)和[英文](../../Localization/en-US_Mods.ArcaneResonance.Codex.hjson)独立文件，分组页按 [CodexText](../../Content/Codex/CodexText.cs) 的 `TextPrefix` 解析。核对参数占位符、换行、改键和未绑键。
- 贴图通常跟同名类放在一起，按[像素美术规范](../art/pixel-guide.md)检查。绘制和粒子留在客户端，专服跳过。粒子数和拖尾长度按高档给出，交给 [FxQuality](../../Common/Fx/FxQuality.cs) 缩放。用 [FxSafety](../../Common/Fx/FxSafety.cs) 控制亮度，保留敌人和危险弹幕的可读性。
- 地面法阵和领域注意绘制层。没有弹幕承载的世界特效可参考 [RiteFx](../../Content/Ritual/RiteFx.cs)。法阵线宽和符文随 `scale` 一起缩放，按实际像素选参考半径。

## 提交前

新建 `.cs`、`.hjson` 和 `.md` 使用 UTF-8 无 BOM，工作区换行用 CRLF。先看 `git status --short`，再逐块核对本地化差异。tML 可能同时改写很多文件，保留其他人的工作。PowerShell 变量名忽略大小写，函数名避免和已有别名重名。

按[验证指南](testing.md)选择回归，核对 `git diff --cached --check` 和 `git diff --cached --stat`。交接只保留后续仍有用的事实，见[当前工作](current.md)。

旧报告提到的 M1、M2 分工和编号表可用 `git show 1c18953:docs/dev/conventions.md` 查阅。当前注册情况以源码为准。
