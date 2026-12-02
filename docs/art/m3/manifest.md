M3 美术暂存清单（docs/art/m3/）

依据：docs/design/m3-systems.md 第 8 节“美术”行。
“将来 Content 路径”一列：“已接入：路径”＝已在 git diff 里确认复制进该路径且被代码加载（见本文件末尾“2026-12-03 接入核对”）；“推测：路径”＝还没有代码，路径是猜的，实现时以写代码的会话为准。

| 文件 | 尺寸(px) | 帧数 | 对应设计章节 | 将来 Content 路径 |
|---|---|---|---|---|
| docs/art/m3/Aspects/Aspect_Mist.png | 40x44 | 1 | 3.2.1 合成树配方表 | 已接入：Content/UI/Aspects.png（第 11 格，40x44/格，与其余 6 个新魔素一起追加） |
| docs/art/m3/Aspects/Aspect_Crystalline.png | 40x44 | 1 | 3.2.1 合成树配方表 | 已接入：Content/UI/Aspects.png（第 12 格） |
| docs/art/m3/Aspects/Aspect_Decay.png | 40x44 | 1 | 3.2.1 合成树配方表 | 已接入：Content/UI/Aspects.png（第 13 格） |
| docs/art/m3/Aspects/Aspect_Storm.png | 40x44 | 1 | 3.2.1 合成树配方表 | 已接入：Content/UI/Aspects.png（第 14 格） |
| docs/art/m3/Aspects/Aspect_Light.png | 40x44 | 1 | 3.2.1 合成树配方表 | 已接入：Content/UI/Aspects.png（第 15 格） |
| docs/art/m3/Aspects/Aspect_Spirit.png | 40x44 | 1 | 3.2.1 合成树配方表 | 已接入：Content/UI/Aspects.png（第 16 格） |
| docs/art/m3/Aspects/Aspect_Frost.png | 40x44 | 1 | 3.2.1 合成树配方表 | 已接入：Content/UI/Aspects.png（第 17 格；以太/第 18 格留给 M4，还没有图） |
| docs/art/m3/CodexTree/SynthesisTreePage.png | 560x400 | 1 | 3.2 合成树示意图 / 3.2.1 配方表 | 已接入：Content/UI/SynthesisTreePage.png（实际落在 UI 目录，不是本清单原先猜的 Content/Research/；由 CodexSynthesisTreeView.cs、AspectSynthesisPanel.cs 加载） |
| docs/art/m3/Binding/GlyphBook_T1_Lead.png | 28x30 | 1 | 5.7.1-5.7.2 装订 8 档 | 已接入：Content/Glyphs/GlyphBookTier1.png（8 档全部换新图，不再用旧的 Content/Glyphs/GlyphBook.png） |
| docs/art/m3/Binding/GlyphBook_T2_Tin.png | 28x30 | 1 | 5.7.1-5.7.2 装订 8 档 | 已接入：Content/Glyphs/GlyphBookTier2.png |
| docs/art/m3/Binding/GlyphBook_T3_Iron.png | 28x30 | 1 | 5.7.1-5.7.2 装订 8 档 | 已接入：Content/Glyphs/GlyphBookTier3.png |
| docs/art/m3/Binding/GlyphBook_T4_Copper.png | 28x30 | 1 | 5.7.1-5.7.2 装订 8 档 | 已接入：Content/Glyphs/GlyphBookTier4.png |
| docs/art/m3/Binding/GlyphBook_T5_Mercury.png | 28x30 | 1 | 5.7.1-5.7.2 装订 8 档 | 已接入：Content/Glyphs/GlyphBookTier5.png |
| docs/art/m3/Binding/GlyphBook_T6_Silver.png | 28x30 | 1 | 5.7.1-5.7.2 装订 8 档 | 已接入：Content/Glyphs/GlyphBookTier6.png |
| docs/art/m3/Binding/GlyphBook_T7_Gold.png | 28x30 | 1 | 5.7.1-5.7.2 装订 8 档 | 已接入：Content/Glyphs/GlyphBookTier7.png |
| docs/art/m3/Binding/GlyphBook_T8_Quintessence.png | 28x30 | 1 | 5.7.1-5.7.2 装订 8 档 | 已接入：Content/Glyphs/GlyphBookTier8.png（按 tier 由 GlyphBook.cs 的 PreDrawInInventory/PreDrawInWorld 选帧） |
| docs/art/m3/QiyaoAltar/QiyaoAltarTile.png | 18x36 | 1x2 瓦片 | 5.7.3 七曜阵共用基座 | 已接入：Content/Ritual/QiyaoAltarTile.png（1x2 多格物块，和开孔仪式共用） |
| docs/art/m3/QiyaoAltar/QiyaoAltarItem.png | 16x30 | 1 | 5.7.3 七曜阵共用基座 | 已接入：Content/Ritual/QiyaoAltarItem.png |
| docs/art/m3/MithrilCrucible/MithrilCrucibleItem.png | 28x24 | 1 | 3.3 坩埚三条合成渠道 | 未接入（推测）：Content/Alchemy/MithrilCrucibleItem.png（归 E2，秘银坩埚本身还没有任何任务做过） |
| docs/art/m3/MithrilCrucible/MithrilCrucibleTile.png | 36x36 | 2x2 瓦片 | 3.3 坩埚三条合成渠道 | 未接入（推测）：Content/Alchemy/MithrilCrucibleTile.png（归 E2，同上） |
| docs/art/m3/Mercury/EnchantedMercury.png | 20x26 | 1 | 5.7.4 汞阶祭品 | 已接入：Content/Alchemy/EnchantedMercury.png |
| docs/art/m3/Runes/R1_晶泪_QueenSlime.png | 20x16 | 1 | 4.4 符文片 R1-R6 | 未接入（推测）：Content/Inlay/Runes/R1.png（归 E4，符文片系统还没有任何任务做过） |
| docs/art/m3/Runes/R2_双瞳_Twins.png | 20x16 | 1 | 4.4 符文片 R1-R6 | 未接入（推测）：Content/Inlay/Runes/R2.png（归 E4，同上） |
| docs/art/m3/Runes/R3_锈蚀_Destroyer.png | 20x16 | 1 | 4.4 符文片 R1-R6 | 未接入（推测）：Content/Inlay/Runes/R3.png（归 E4，同上） |
| docs/art/m3/Runes/R4_卡榫_SkeletronPrime.png | 20x16 | 1 | 4.4 符文片 R1-R6 | 未接入（推测）：Content/Inlay/Runes/R4.png（归 E4，同上） |
| docs/art/m3/Runes/R5_荆刺_Plantera.png | 20x16 | 1 | 4.4 符文片 R1-R6 | 未接入（推测）：Content/Inlay/Runes/R5.png（归 E4，同上） |
| docs/art/m3/Runes/R6_古砖_Golem.png | 20x16 | 1 | 4.4 符文片 R1-R6 | 未接入（推测）：Content/Inlay/Runes/R6.png（归 E4，同上） |
| docs/art/m3/Tier4/ArcaneCrystal_Tier4.png | 54x54 | 1 | 4.3 复杂晶体阶 4 | 未接入（推测）：Content/Alchemy/ArcaneCrystal.png 的阶 4 帧（现有文件仍是 26x30 单帧，没有按阶切帧；本图的光晕是预览效果，正式实现建议拆成灰阶本体 + 独立 _Glow 叠加层，不要整张都用灰阶） |
| docs/art/m3/Tier4/CrystalClusterTile_Tier4Frame.png | 16x16 | 1 帧 (8x8 art) | 4.3 复杂晶体阶 4 | 未接入（推测）：Content/Alchemy/CrystalClusterTile.png 追加的第 4 帧（现有文件仍是 54x18（3 帧），没有加这一帧） |
| docs/art/m3/Traits/T1_共鸣_Resonance.png | 14x16 | 1 | 5.6.7 淬晶特性表 | 未接入（推测）：Content/UI/TraitMarks/T1.png（归 E2/UI，特性标记系统还没有任何任务做过） |
| docs/art/m3/Traits/T2_固灵_Fixation.png | 14x16 | 1 | 5.6.7 淬晶特性表 | 未接入（推测）：Content/UI/TraitMarks/T2.png（归 E2/UI，同上） |
| docs/art/m3/Traits/T3_汲池_PoolDraw.png | 14x16 | 1 | 5.6.7 淬晶特性表 | 未接入（推测）：Content/UI/TraitMarks/T3.png（归 E2/UI，同上） |
| docs/art/m3/Traits/T4_回环_Loop.png | 14x16 | 1 | 5.6.7 淬晶特性表 | 未接入（推测）：Content/UI/TraitMarks/T4.png（归 E2/UI，同上） |
| docs/art/m3/Traits/T5_明辉_Radiance.png | 14x16 | 1 | 5.6.7 淬晶特性表 | 未接入（推测）：Content/UI/TraitMarks/T5.png（归 E2/UI，同上） |
| docs/art/m3/Traits/T6_厚重_Heft.png | 14x16 | 1 | 5.6.7 淬晶特性表 | 未接入（推测）：Content/UI/TraitMarks/T6.png（归 E2/UI，同上） |
| docs/art/m3/Socket/InlaySocket_Locked.png | 10x10 | 1 | 4.2 孔位 0-3 | 已接入：Content/Inlay/InlaySocket_Locked.png（未开的孔，灰暗无光） |
| docs/art/m3/Socket/InlaySocket_Empty.png | 10x10 | 1 | 4.2 孔位 0-3 | 已接入：Content/Inlay/InlaySocket_Empty.png（已开但空的孔，空心圆环） |

合计 37 张。

未覆盖/合并说明
- UI 背景、通用面板、分类图标（Page.png、BookCover.png、CategoryIcons.png 等）按用户要求不做，归 UI 分支会话。
- 孔位 UI 的“已开且已填”状态复用现有 Content/Inlay/InlaySocket.png，没有重画。
- 装订 T1（铅阶）是给未来分档材质槽准备的新贴图；现有 Content/Glyphs/GlyphBook.png 是装订系统上线前的旧贴图，两者如何取舍由实现者定。
- 阶 4 晶体的 CrystalClusterTile 第 4 帧只给了单帧参考图，不是现有 54x18 四连张（那张在 Content/ 下，没有改）。

对比拼板：docs/art/preview/m3-full.png（原大/放大 4 倍，旁边放现有同类图对比）。

本轮返修（第二次反馈）
- 晶构：改为手绘三根竖立六棱柱（中间高两边矮，尖顶，每根左亮右暗两个切面），白色/浅色晶体，棕色底不变。
- 腐：缩小头骨，眼窝改三角形收尖，加鼻孔和一排牙，骨色改灰白偏紫，不再用引擎自动的近白符号色。
- 图录合成树页底图：去掉乱码文字和重叠/交叉的圆与连线，改成只画纸面和装饰边框，不画任何圆、线、文字。
- 8 档装订书：铅/锡/铁/铜/汞/银六档改成各自独立的色相（不再是同一灰阶调深浅），铁加锈斑、汞加水滴、银加蓝光环；金/精粹沿用原配色。
- 阶 4 晶体：改成两根晶体簇（更多面）+ 更高的主尖 + 紫白光晕，和阶 1-3 的尺寸差明显拉开；光晕是预览效果，正式实现建议拆成独立 _Glow 层。
- 对比图：docs/art/preview/m3-full-v2.png（仅这 5 类，旧=commit dead9c5、新=本轮，并排）。
- 晶构 v3（第三次）：三根六棱晶柱簇，中间高、两侧矮并向外斜，六棱锥尖顶，每根亮/中/暗三面加一个高光像素，浅青白晶体，描边用晶体最暗色；脚本 tools/art/m3_crystal_v3.py，对比图 docs/art/preview/m3-crystal-v3.png（v1/v2/v3 和霜、腐、雾，1x 和 4x）。

## 2026-12-03 接入核对（M3 评审修复）

对照 `docs/dev/m3/m3-review.md` 建议#2，逐个检查上表 37 张图对应的 Content/ 路径是否真的存在且被代码引用：
`Get-ChildItem Content/...` 确认文件存在，`grep` 确认有 `.cs` 在用（`ResearchPanel.cs` 的注释直接写了 "Aspects.png grew from 10 to 17 frames"）。
结果：装订 8 档、魔化汞液、孔位 2 张、七曜台 2 张、魔素图标 7 张、合成树底图共 21 张已接入（上表已逐行标"已接入"并写实际路径；合成树底图实际落在 `Content/UI/`，不是原先猜测的 `Content/Research/`）。
秘银坩埚 2 张、符文片 6 张、特性标记 6 张共 14 张仍未接入（对应系统本身还没有任何任务写过代码），阶 4 晶体 2 张也未接入（`ArcaneCrystal.png` 仍是 26x30 单帧，`CrystalClusterTile.png` 仍是 54x18 三帧，没有按阶切出第 4 帧），这 16 张维持原来的"推测"状态。
