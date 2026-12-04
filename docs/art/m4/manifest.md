M4 美术暂存清单（docs/art/m4/）

依据：docs/dev/m4/plan.md 第 4.1 节、docs/design/m4-systems.md、docs/art/pixel-guide.md。图都是暂存，没有放进 Content/，没有改任何 .cs / .hjson，也没有编译。
“将来 Content 路径”是推测（代码还没写），以写代码的会话为准；路径里的 <目录> 指各秘仪自己的目录。
规则同 pixel-guide.md：1 美术像素 = 2x2 贴图像素，alpha 只用 0/255，光从左上，描边用材质最暗色。例外：字形符文图（GlyphRunes_M4、FlowRunes）沿用 1 像素白色细线，不是 2x 美术；FxReference 是参考图。
生成脚本：tools/art/m4_build.py（调 m4_items.py、m4_items2.py、m4_sigils.py、m4_ui.py、m4_lib.py）；总对比图：docs/art/preview/m4-full.png。

| 文件 | 尺寸(px) | 帧布局 | 用途 | 将来 Content 路径 | 对应的组 |
|---|---|---|---|---|---|
| docs/art/m4/Accessories/OrderRing.png | 28x28 | 1 | 律环：金戒，顶上一颗冰蓝方晶 | Content/Accessories/OrderRing.png | T2-E 镶嵌与饰品 |
| docs/art/m4/Accessories/PoolHeartPendant.png | 26x30 | 1 | 池心坠：金链铜框，嵌一滴蓝色水珠宝石 | Content/Accessories/PoolHeartPendant.png | T2-E 镶嵌与饰品 |
| docs/art/m4/Accessories/StillnessAmulet.png | 26x34 | 1 | 静谧护符：银盘上的同心涟漪，淡紫中心，金色流苏 | Content/Accessories/StillnessAmulet.png | T2-E 镶嵌与饰品 |
| docs/art/m4/Arcana/DuskVeilSigil.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 秘印物品：暮帘：金杆上垂下的两幅帘，中间分开，暮紫粉底 | Content/Ritual/Arcana/<目录>/DuskVeilSigil.png | T4-b 暮帘 |
| docs/art/m4/Arcana/GenericAnchorSigil.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 秘印物品：通用锚定：一只船锚，深海蓝绿底 | Content/Ritual/Arcana/<目录>/GenericAnchorSigil.png | T5-c 通用锚定 |
| docs/art/m4/Arcana/GenericBlockSigil.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 秘印物品：通用封锁：一把铁锁，铁蓝底 | Content/Ritual/Arcana/<目录>/GenericBlockSigil.png | T5-b 通用封锁 |
| docs/art/m4/Arcana/GenericMirrorSigil.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 秘印物品：通用镜像：一面椭圆手镜，带斜光，银白底 | Content/Ritual/Arcana/<目录>/GenericMirrorSigil.png | T5-c 通用镜像 |
| docs/art/m4/Arcana/GenericSummonSigil.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 秘印物品：通用唤引：一口小钟，钟舌金色，紫灰底 | Content/Ritual/Arcana/<目录>/GenericSummonSigil.png | T5-c 通用唤引 |
| docs/art/m4/Arcana/HearthWard.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 镇印图标：炉心（霜月镇印）：冰蓝水晶里的一簇火 | Content/Ritual/Arcana/<目录>/HearthWard.png | T5-a 炉心（霜月） |
| docs/art/m4/Arcana/LihzahrdEdictSigil.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 秘印物品：古砖密令：蜥蜴砖墙，中间刻着太阳纹 | Content/Ritual/Arcana/<目录>/LihzahrdEdictSigil.png | T4-a 古砖密令 |
| docs/art/m4/Arcana/MagnetWard.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 镇印图标：磁乱结界（火星镇印）：一块马蹄形磁铁，铁白尖端，外星绿底 | Content/Ritual/Arcana/<目录>/MagnetWard.png | T5-a 磁乱结界 |
| docs/art/m4/Arcana/PillarNebulaSigil.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 秘印物品：四柱共振·星云：粉紫云团 + 星点，品红底 | Content/Ritual/Arcana/<目录>/PillarNebulaSigil.png | T1 四柱共振（日耀/星旋/星云/星尘三行在 T5-b 登记） |
| docs/art/m4/Arcana/PillarSolarSigil.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 秘印物品：四柱共振·日耀：太阳盘 + 八道光芒，红橙底 | Content/Ritual/Arcana/<目录>/PillarSolarSigil.png | T1 四柱共振（日耀/星旋/星云/星尘三行在 T5-b 登记） |
| docs/art/m4/Arcana/PillarStardustSigil.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 秘印物品：四柱共振·星尘：一颗十字星 + 散落星点，亮蓝底 | Content/Ritual/Arcana/<目录>/PillarStardustSigil.png | T1 四柱共振（日耀/星旋/星云/星尘三行在 T5-b 登记） |
| docs/art/m4/Arcana/PillarVortexSigil.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 秘印物品：四柱共振·星旋：青绿漩涡（逆时针螺线），深青底 | Content/Ritual/Arcana/<目录>/PillarVortexSigil.png | T1 四柱共振（日耀/星旋/星云/星尘三行在 T5-b 登记） |
| docs/art/m4/Arcana/SkySealSigil.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 秘印物品：天穹封印：四芒星 + 紫尘，深夜蓝底 | Content/Ritual/Arcana/<目录>/SkySealSigil.png | T1 天穹封印 |
| docs/art/m4/Arcana/StillWindSigil.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 秘印物品：静风咒：一只垂着不动的风向袋（没有风），淡青底 | Content/Ritual/Arcana/<目录>/StillWindSigil.png | T4-a 静风咒 |
| docs/art/m4/Arcana/TrueNameCarolSigil.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 秘印物品：真名点唱：一枚音符，顶上一点金火，暗靛底 | Content/Ritual/Arcana/<目录>/TrueNameCarolSigil.png | T4-b 真名点唱 |
| docs/art/m4/Arcana/WetWoodSigil.png | 30x30 | 1（30x30 圆章，金环=秘印，银环=镇印） | 秘印物品：湿木咒：水滴落在一截年轮木桩上，深青绿底 | Content/Ritual/Arcana/<目录>/WetWoodSigil.png | T5-a 湿木咒 |
| docs/art/m4/Cauldron/CelestialDraught.png | 20x26 | 1 | 天穹药剂（药剂区 +10%，月总秘仪祭品）：深紫药液，金色亮点 | Content/Potions2/CelestialDraught.png | T2-C 贤者之釜 |
| docs/art/m4/Cauldron/PhilosopherCauldronItem.png | 38x28 | 1 | 贤者之釜物品：深红釜身、金边金带，带上五颗小宝石（火水气土以太），釜中金液 | Content/Alchemy/PhilosopherCauldronItem.png | T2-C 贤者之釜 |
| docs/art/m4/Cauldron/PhilosopherCauldronTile.png | 54x144 | 3x2 方块 × 4 个动画帧（纵向叠放，每帧 54x36，AnimationFrameHeight=36） | 贤者之釜方块：液面亮点逐帧移动（金液翻滚）；光晕由代码画 | Content/Alchemy/PhilosopherCauldronTile.png | T2-C 贤者之釜 |
| docs/art/m4/Codex/PillarSpreadPage.png | 560x400 | 1（560x400，同 SynthesisTreePage.png） | 图录四柱合页底图：只有纸、双层边框，四角各一颗柱色菱形宝石（橙/青/粉/蓝）。没有文字、圆圈和连线，代码画 | Content/UI/PillarSpreadPage.png | T1 |
| docs/art/m4/Crystal/CrystalClusterTile_Aether.png | 18x18 | 1 帧 18x18（16 px + 2 px 间隔），已上色，代码不要再染色 | 以太晶配色帧：左半金白（光）、右半青白（灵） | Content/Alchemy/CrystalClusterTile_Aether.png | T2-F 以太晶 |
| docs/art/m4/Crystal/StarCoreCrystal.png | 32x38 | 1（灰阶，三张晶面各为一个染色区：左面 A、中面 B、右面 C） | 星核晶物品：双尖三面宝石 + 右上一点星芒。代码按三个魔素主色分别乘到三个面（对照 StarCoreCrystal_Zones.png） | Content/Alchemy/StarCoreCrystal.png | T1 |
| docs/art/m4/Crystal/StarCoreCrystal_Zones.png | 32x38 | 1，与上图同尺寸同位置 | 染色区对照图（红＝A 面，绿＝B 面，蓝＝C 面，白＝描边）：代码读它决定每个像素用哪个魔素色；不进游戏时可忽略 | Content/Alchemy/StarCoreCrystal_Zones.png | T1 |
| docs/art/m4/Debuffs/DuskVeilDebuff.png | 32x32 | 1（32x32，黑框 buff 图标） | 克制减益图标：暮帘：光之女皇的彩虹弹慢下来 | Content/Ritual/Arcana/<目录>/DuskVeilDebuff.png | T4-b 暮帘 |
| docs/art/m4/Debuffs/HearthDebuff.png | 32x32 | 1（32x32，黑框 buff 图标） | 克制减益图标：炉心：冰雪女王的冰弹变慢，范围内免冻结 | Content/Ritual/Arcana/<目录>/HearthDebuff.png | T5-a 炉心（霜月） |
| docs/art/m4/Debuffs/LihzahrdEdictDebuff.png | 32x32 | 1（32x32，黑框 buff 图标） | 克制减益图标：古砖密令：石巨人的激光与火球变少 | Content/Ritual/Arcana/<目录>/LihzahrdEdictDebuff.png | T4-a 古砖密令 |
| docs/art/m4/Debuffs/MagnetDebuff.png | 32x32 | 1（32x32，黑框 buff 图标） | 克制减益图标：磁乱结界：火星军官的护盾再生一半不出 | Content/Ritual/Arcana/<目录>/MagnetDebuff.png | T5-a 磁乱结界 |
| docs/art/m4/Debuffs/PillarDebuff.png | 32x32 | 1（32x32，黑框 buff 图标） | 克制减益图标：四柱共振（四根柱共用）：柱的护盾被削掉四分之一 | Content/Ritual/Arcana/<目录>/PillarDebuff.png | T1 四柱共振（日耀/星旋/星云/星尘三行在 T5-b 登记） |
| docs/art/m4/Debuffs/SkySealDebuff.png | 32x32 | 1（32x32，黑框 buff 图标） | 克制减益图标：天穹封印：月总射线转速变慢 | Content/Ritual/Arcana/<目录>/SkySealDebuff.png | T1 天穹封印 |
| docs/art/m4/Debuffs/StillWindDebuff.png | 32x32 | 1（32x32，黑框 buff 图标） | 克制减益图标：静风咒：猪龙鱼公爵的龙卷寿命减半 | Content/Ritual/Arcana/<目录>/StillWindDebuff.png | T4-a 静风咒 |
| docs/art/m4/Debuffs/TrueNameCarolDebuff.png | 32x32 | 1（32x32，黑框 buff 图标） | 克制减益图标：真名点唱：拜月教徒的真身被描上金边 | Content/Ritual/Arcana/<目录>/TrueNameCarolDebuff.png | T4-b 真名点唱 |
| docs/art/m4/Debuffs/WetWoodDebuff.png | 32x32 | 1（32x32，黑框 buff 图标） | 克制减益图标：湿木咒：哀木的火焰弹变少，伤害降低 | Content/Ritual/Arcana/<目录>/WetWoodDebuff.png | T5-a 湿木咒 |
| docs/art/m4/Embers/EmberNebula.png | 26x26 | 1 | 共振余烬·星云：粉紫云团，里面两点白星（最大堆叠 1，用完留下） | Content/Ritual/Arcana/PillarResonance/EmberNebula.png | T1 四柱共振 |
| docs/art/m4/Embers/EmberSolar.png | 26x26 | 1 | 共振余烬·日耀：火红橙的火苗形煤，白金芯（最大堆叠 1，用完留下） | Content/Ritual/Arcana/PillarResonance/EmberSolar.png | T1 四柱共振 |
| docs/art/m4/Embers/EmberStardust.png | 26x26 | 1 | 共振余烬·星尘：亮蓝的四芒星（最大堆叠 1，用完留下） | Content/Ritual/Arcana/PillarResonance/EmberStardust.png | T1 四柱共振 |
| docs/art/m4/Embers/EmberVortex.png | 26x26 | 1 | 共振余烬·星旋：青绿的螺旋圆环（最大堆叠 1，用完留下） | Content/Ritual/Arcana/PillarResonance/EmberVortex.png | T1 四柱共振 |
| docs/art/m4/Fx/FxReference.png | 600x300 | 1（参考图，不进游戏） | 特效配色与笔触参考：天穹光柱 / 暮帘 / 古砖符文 / 静风圈 / 湿雨帘 / 四终极 / 星蚀的 5 级色阶，加 1 px 线、2 px 短划、点三种笔触 | （不进 Content/；代码特效对照用） | 全部特效 |
| docs/art/m4/Glyphs/EclipsePillar.png | 24x96 | 1（24x96，纵向周期 16 px，可竖向平铺） | 禁忌字形特效·星蚀柱：暗紫核心、亮边、锯齿边缘；光晕由代码画 | Content/Glyphs/Fx/EclipsePillar.png | T2-B 字形 |
| docs/art/m4/Glyphs/GlyphRunes_M4.png | 176x16 | 11 帧横排，每帧 16x16，白色 1 px 线；帧序＝GlyphId 49 50 51 52 53 54 55 56 57 58 59（焚日 碎星 星云坠 星陨 吞池 逆时 虚步 群盲 噬灵 星蚀 名之缄） | 字形符文图追加 11 帧（并入 Content/Glyphs/GlyphRunes.png 的第 41–51 帧；沿用 1 px 细线，同 M3 的 GlyphRunes_M3.png） | Content/Glyphs/GlyphRunes.png（追加） | T2-B 字形 |
| docs/art/m4/Glyphs/UltMeteorProj.png | 32x36 | 1 | 终极字形特效·星陨（星尘，亮蓝）：陨星弹体（头在左下，尾朝右上），代码按下落方向旋转 | Content/Glyphs/Fx/UltMeteorProj.png | T2-B 字形 |
| docs/art/m4/Glyphs/UltNebulaProj.png | 40x40 | 1 | 终极字形特效·星云坠（星云，粉紫）：星云团，吸拢后炸开，云边与星点由代码画 | Content/Glyphs/Fx/UltNebulaProj.png | T2-B 字形 |
| docs/art/m4/Glyphs/UltStarProj.png | 18x18 | 1 | 终极字形特效·碎星（星旋，青绿）：星屑弹体，16 枚各自小追踪，代码旋转 | Content/Glyphs/Fx/UltStarProj.png | T2-B 字形 |
| docs/art/m4/Glyphs/UltSunProj.png | 30x30 | 1 | 终极字形特效·焚日（日耀，金橙）：小日弹体，落下光柱的光柱与光晕由代码画 | Content/Glyphs/Fx/UltSunProj.png | T2-B 字形 |
| docs/art/m4/Glyphs/VoidDotProj.png | 16x16 | 1 | 禁忌字形特效·虚步的虚点（暗核亮紫环，深色背景也看得清） | Content/Glyphs/Fx/VoidDotProj.png | T2-B 字形 |
| docs/art/m4/Insight/ClarityDraught.png | 20x26 | 1 | 清明剂（洞见 −25）：清透的淡青药剂 | Content/Potions2/ClarityDraught.png | T2-C 贤者之釜 |
| docs/art/m4/Insight/FlowRunes.png | 64x16 | 4 帧横排，每帧 16x16，白色 1 px 线（同 GlyphRunes.png，不是 2x 美术） | 本地幻觉：方块表面流过的符文，代码染色并 3 秒淡出 | Content/Research/Insight/FlowRunes.png | T2-A 洞见 |
| docs/art/m4/Insight/HallucinationFigureA.png | 20x44 | 1 | 本地幻觉：披斗篷的人影（图是不透明灰，代码按 ≤40% 白绘制，不挡判读） | Content/Research/Insight/HallucinationFigureA.png | T2-A 洞见 |
| docs/art/m4/Insight/HallucinationFigureB.png | 20x44 | 1 | 本地幻觉：细长驼背的人影 | Content/Research/Insight/HallucinationFigureB.png | T2-A 洞见 |
| docs/art/m4/Insight/InsightEye.png | 112x22 | 3 帧横排：闻 / 见 / 溢（每帧 36x22，间隔 2 px） | HUD 眼形图标，灵气条旁；三档颜色，悬停显示数值 | Content/Research/Insight/InsightEye.png | T2-A 洞见 |
| docs/art/m4/Nodes/LeyPliers.png | 40x28 | 1 | 移脉钳：交叉手柄，钳口镶青色晶尖 | Content/World/Nodes/LeyPliers.png | T2-D 节点与天穹 |
| docs/art/m4/Nodes/NodeOrb.png | 26x26 | 1（灰阶） | 节点晶球：灰色玻璃球，右下亮核、左上弧形高光；代码按节点魔素色乘色 | Content/World/Nodes/NodeOrb.png | T2-D 节点与天穹 |
| docs/art/m4/Pedestals/SkyDiscItem.png | 16x30 | 1 | 天穹盘（金盘上悬一颗星）物品 | Content/Ritual/Sky/SkyDiscItem.png | T2-D 天穹盘 |
| docs/art/m4/Pedestals/SkyDiscTile.png | 18x36 | 1x2 方块，单帧（16 px + 2 px 间隔） | 天穹盘（金盘上悬一颗星）方块 | Content/Ritual/Sky/SkyDiscTile.png | T2-D 天穹盘 |
| docs/art/m4/Pedestals/SummonBellItem.png | 16x30 | 1 | 唤引铃座（铜钟）物品 | Content/Ritual/Arcana/Shared/SummonBellItem.png | T1 唤引铃座 |
| docs/art/m4/Pedestals/SummonBellTile.png | 18x36 | 1x2 方块，单帧（16 px + 2 px 间隔） | 唤引铃座（铜钟）方块 | Content/Ritual/Arcana/Shared/SummonBellTile.png | T1 唤引铃座 |
| docs/art/m4/UI/Aspect_Aether.png | 40x44 | 1 帧 40x44 | 以太魔素图标（Aspects.png 第 18 帧，id 17，替换 T0 的占位帧）：淡紫白六边徽，环中带十字 | Content/UI/Aspects.png 第 17 帧（0 起） | T0/T2-F |

合计 59 个文件（含 1 张染色区对照图和 1 张特效参考图）。

## 做法与自检

- 每类先画 1 张，和原版同类物品并排看（天空 / 夜晚两种底，2 倍和 1 倍），觉得丑就重画，再铺开。小样：星核晶（对水晶碎片、生命水晶、魔力水晶、本 mod 奥术晶）重画 3 轮：菱形 → 方块宝石 → 双尖三面宝石；贤者之釜（对原版炼药锅、炼金桌、秘银坩埚）重画 3 轮：太矮的碗 → 深红釜身 + 金边金带 + 凹下去的金液 + 五颗小宝石。秘印徽章对原版天界符与 M3 秘印，余烬对四种天界碎片，饰品对原版戒指类，药剂用 sprites5.potion() 的原版瓶形。
- pixel-guide 第 6 节自检表逐条过：尺寸与 plan 一致；2×2 网格无断裂；alpha 只有 0/255；描边是材质最暗色（克制减益图标的纯黑外框按原版 Buff 规则保留）；光从左上；每张颜色数 ≤ 20；1 倍下能分清每一张。
- 自带 lint（`check()`）：59 个文件里 57 个通过。两个没过的是 `Insight/FlowRunes.png` 和 `Glyphs/GlyphRunes_M4.png`，它们是白色 1 px 细线符文图，沿用 `GlyphRunes.png` 的规格（不是 2 倍美术，不在 2×2 网格上），属于有意例外。
- 用户已定的规矩都照做：图录底图只有纸和边框，没有文字、圆圈、连线（四角是柱色菱形宝石，不是圆圈）；四种共振余烬颜色和形状都分开（日耀＝橙色火滴，星旋＝青绿螺旋环，星云＝粉紫云团，星尘＝蓝色四芒星）；四种终极特效同样分开（焚日＝金橙日盘带光芒，碎星＝青绿十字星屑，星云坠＝粉紫云团，星陨＝蓝白彗星）；星核晶只用灰阶，代码染色。
- 按 plan 4.1 降级：天穹光柱、暮帘幕布、古砖密令符文、静风圈、湿雨帘这 5 张特效贴图不画，改给 1 张 `Fx/FxReference.png`（配色与笔触参考）；6 个预览 GIF 由 worker 录帧，美术不画。
- 未接进游戏：没有放进 Content/，没有改代码，没有编译，没有进游戏看。贴图在游戏里的观感（尤其是 1x 缩放下的方块缝、发光层叠加）没验证。

## 集成时要注意

- **星核晶**：`StarCoreCrystal.png` 是灰阶，三个面各一个染色区（左面 A、中面 B、右面 C）；`StarCoreCrystal_Zones.png` 是同位置的区对照图（红 A、绿 B、蓝 C、白＝描边），代码按它给每个像素选魔素色。右上角的小星芒也是灰阶，染白即可。
- **字形符文**：`GlyphRunes_M4.png` 是 11 帧（GlyphId 49–59），并入 `Content/Glyphs/GlyphRunes.png` 时放在第 41–51 帧（帧号 ＝ id − 8，即 x 从 656 起），整图变成 832×16。别漏了 M3 里空着的帧。
- **贤者之釜方块**：3×2、4 个动画帧纵向叠放，整图 54×144，`AnimationFrameHeight` ＝ 36；金液亮点逐帧移动，光晕由代码画。
- **以太魔素图标**：`UI/Aspect_Aether.png` 是 Aspects.png 的第 18 帧（40×44），替换 T0 的占位帧。
- **以太晶配色帧**：已上色，代码别再乘色。
- **幻觉人影**：图是不透明灰，实际透明度（≤ 40% 白）由代码控制。
- **节点晶球、星核晶**：灰阶，靠代码乘色；预览图里的蓝色、红色是模拟。

## 我自己最不满意的 3 张

1. `Nodes/LeyPliers.png`（移脉钳）：交叉钳形，1 倍下像两把交叉的工具，钳口和手柄的区别不够清楚。试过斜放的钳和左右对称的钳，都更差，退回了第一版。
2. `Arcana/GenericMirrorSigil.png`（通用镜像秘印）：银白底上一面手镜，镜面斜光不够明确，1 倍下像一团白。
3. 星云一族（`Arcana/PillarNebulaSigil.png`、`Embers/EmberNebula.png`、`Glyphs/UltNebulaProj.png`）：粉紫云团都偏圆润、结构少，不如另外三根柱的图案利落。

## 工时

美术会话从 2026-12-05 00:17 开始，到脚本出齐、对比图通过约 0.5–1 小时（含小样 3 轮返工、秘印与图标逐类对比、全部返工）。数据点供 M5 校准：59 个文件（约 57 张手写字符网格或程序化图）。
