M3 第三轮美术暂存清单（docs/art/m3r3/）

依据：docs/dev/m3/round3-plan.md 第 4.1 节。图都是暂存，没有放进 Content/，没有改任何 .cs / .hjson，也没有编译。
“将来 Content 路径”是推测（代码还没写），以写代码的会话为准；路径里的 <目录> 指各秘仪自己的目录。
规则同 docs/art/pixel-guide.md：1 美术像素 = 2x2 贴图像素，alpha 只用 0/255，光从左上，描边用材质最暗色。例外：GlyphRunes_M3.png 沿用 GlyphRunes.png 的 1 像素细线（UI 符号，不是 2x 美术）。

| 文件 | 尺寸(px) | 帧布局 | 来源 | 用途 | 将来 Content 路径 |
|---|---|---|---|---|---|
| docs/art/m3r3/Tuning/TuningTowerItem.png | 32x48 | 1 | T2-A 调律塔 | 物品，立在节点 8 格内 | Content/World/Tuning/TuningTowerItem.png |
| docs/art/m3r3/Tuning/TuningTowerTile.png | 36x288 | 2x4 方块 × 4 个脉动帧（纵向叠放，每帧 36x72，AnimationFrameHeight=72） | T2-A 调律塔 | 方块（晶球脉动：暗 → 亮 → 暗），晶球光晕和塔间光线由代码画 | Content/World/Tuning/TuningTowerTile.png |
| docs/art/m3r3/Tuning/TuningBeam.png | 32x10 | 1（横向无缝，周期 32 px） | T2-A 塔间光线 | 灰阶条带，代码按魔素色染色并沿光线拉伸/平铺，流动感靠代码平移 UV | Content/World/Tuning/TuningBeam.png |
| docs/art/m3r3/Tuning/DeepPoolUpgradeItem.png | 32x16 | 1 | T2-A 深池升级件 | 工作台合成的黄铜水圈，放进调谐池升级为深池 | Content/Mana/DeepPoolUpgrade.png |
| docs/art/m3r3/Tuning/DeepPoolTile.png | 54x36 | 3x2 方块，单帧（水位由代码画在水面上） | T2-A 深池 | 深池方块（同浅池 3x2，边更高、水更深、黄铜箍两道） | Content/Mana/DeepPoolTile.png |
| docs/art/m3r3/Grove/GroveStoneTile.png | 288x270 | 标准 1.4 地形表 16x15 帧（16 px 帧 + 2 px 间隔），布局取自 ExampleMod 的 ExampleBlock | T2-B 奥术林地 | 林地石（冷紫灰石 + 玉绿苔斑） | Content/World/Grove/GroveStoneTile.png |
| docs/art/m3r3/Grove/GroveLeafTile.png | 288x270 | 标准 1.4 地形表 16x15 帧（16 px 帧 + 2 px 间隔），布局取自 ExampleMod 的 ExampleBlock | T2-B 奥术林地 | 林地叶块（叠叶，亮尖在左上） | Content/World/Grove/GroveLeafTile.png |
| docs/art/m3r3/Grove/GroveGrassTile.png | 288x270 | 标准 1.4 地形表 16x15 帧（16 px 帧 + 2 px 间隔），布局取自 ExampleMod 的 ExampleBlock | T2-B 奥术林地 | 林地草（泥土身 + 玉绿草边） | Content/World/Grove/GroveGrassTile.png |
| docs/art/m3r3/Grove/GroveWall.png | 468x180 | 标准墙表 13x5 格（每格 32x32 美术帧 + 4 px 间隔），布局取自 ExampleMod 的 ExampleWall | T2-B 奥术林地 | 林地墙（暗玉绿，藤纹） | Content/World/Grove/GroveWall.png |
| docs/art/m3r3/Grove/GroveAltarItem.png | 28x30 | 1 | T2-B 林地祭坛 | 物品（石台上一棵小树苗） | Content/World/Grove/GroveAltarItem.png |
| docs/art/m3r3/Grove/GroveAltarTile.png | 36x36 | 2x2 方块，单帧 | T2-B 林地祭坛 | 方块（叶光和阵光由代码画） | Content/World/Grove/GroveAltarTile.png |
| docs/art/m3r3/Grove/GroveHare.png | 32x136 | 4 帧纵向（待机、耳动、起跳、落地），帧 32x32，帧间隔 2 px，整图 32x136 | T2-B 林地生物（小动物） | 林地灵兔：苔绿色耳尖、琥珀色皮毛（不攻击人） | Content/World/Grove/GroveHare.png |
| docs/art/m3r3/Grove/GroveWisp.png | 24x120 | 4 帧纵向（飘动），帧 24x28，帧间隔 2 px，整图 24x120 | T2-B 林地生物（灵光） | 林地灵光：不攻击人的小光团，绕着祭坛飘 | Content/World/Grove/GroveWisp.png |
| docs/art/m3r3/Discord/DiscordGhost.png | 30x152 | 4 帧纵向（飘、摆尾），帧 30x36，帧间隔 2 px | T2-C 不谐怪 1 | 失谐游魂：飘行，空洞的眼和张开的嘴 | Content/World/DiscordTide/DiscordGhost.png |
| docs/art/m3r3/Discord/DiscordGolem.png | 38x208 | 4 帧纵向（走）,帧 38x50，帧间隔 2 px | T2-C 不谐怪 2 | 碎音傀儡：石身，紫光裂纹，走 | Content/World/DiscordTide/DiscordGolem.png |
| docs/art/m3r3/Discord/DiscordBat.png | 48x136 | 4 帧纵向（振翅）,帧 48x32，帧间隔 2 px | T2-C 不谐怪 3 | 走音蝠：紫翼，酸黄的眼 | Content/World/DiscordTide/DiscordBat.png |
| docs/art/m3r3/Discord/DiscordShard.png | 32x126 | 3 帧纵向（核心明灭）,帧 32x40，帧间隔 2 px | T2-C 不谐怪 4 | 噪晶：悬浮的紫色晶，核心带酸绿光 | Content/World/DiscordTide/DiscordShard.png |
| docs/art/m3r3/Discord/OffKeyOne.png | 56x288 | 4 帧纵向（浮动），帧 56x70，帧间隔 2 px | T2-C 小 Boss 走调者 | 走调者：兜帽长袍，头顶断开的音叉，酸绿的眼 | Content/World/DiscordTide/OffKeyOne.png |
| docs/art/m3r3/Discord/OffKeyOne_Head.png | 28x28 | 1 | T2-C 小 Boss 走调者 | 头像（地图 Boss 图标，28x28，原版 Boss 头像约此大小） | Content/World/DiscordTide/OffKeyOne_Head_Boss.png |
| docs/art/m3r3/Discord/DiscordRift.png | 40x264 | 4 帧纵向（撕缝涌动），帧 40x64，帧间隔 2 px | T2-C 裂隙 | 裂隙：竖向的紫白光缝，酸绿边 | Content/World/DiscordTide/DiscordRift.png |
| docs/art/m3r3/Discord/OffKeyShard.png | 20x20 | 1 | T2-C 走调碎片 | 走调碎片：紫色金属碎片，裂纹带酸绿光 | Content/World/DiscordTide/OffKeyShard.png |
| docs/art/m3r3/Discord/DiscordTideIcon.png | 30x30 | 1 | T2-C 进度条图标 | 事件进度条图标（30x30 圆章） | Content/World/DiscordTide/DiscordTideIcon.png |
| docs/art/m3r3/Herbs/RotmossSeeds.png | 20x20 | 1 | T2-D 草药 | 蚀心苔种子（同现有种子的双粒形，换色） | Content/Alchemy/Garden/RotmossSeeds.png |
| docs/art/m3r3/Herbs/Rotmoss.png | 24x26 | 1 | T2-D 草药 | 蚀心苔草药物品：亲本·暗处苔：灰绿苔丛，中心蚀出暗红的心形孔 | Content/Alchemy/Garden/Rotmoss.png |
| docs/art/m3r3/Herbs/RotmossTile.png | 54x18 | 3 阶段横排（幼苗 / 长成 / 开花），每帧 16x16，间隔 2 px | T2-D 草药 | 蚀心苔草药方块（frameX 0 / 18 / 36） | Content/Alchemy/Garden/RotmossTile.png |
| docs/art/m3r3/Herbs/HaloorchidSeeds.png | 20x20 | 1 | T2-D 草药 | 圣辉兰种子（同现有种子的双粒形，换色） | Content/Alchemy/Garden/HaloorchidSeeds.png |
| docs/art/m3r3/Herbs/Haloorchid.png | 24x26 | 1 | T2-D 草药 | 圣辉兰草药物品：亲本·神圣草：白金色垂瓣兰 | Content/Alchemy/Garden/Haloorchid.png |
| docs/art/m3r3/Herbs/HaloorchidTile.png | 54x18 | 3 阶段横排（幼苗 / 长成 / 开花），每帧 16x16，间隔 2 px | T2-D 草药 | 圣辉兰草药方块（frameX 0 / 18 / 36） | Content/Alchemy/Garden/HaloorchidTile.png |
| docs/art/m3r3/Herbs/RedveinSeeds.png | 20x20 | 1 | T2-D 草药 | 赤脉藤种子（同现有种子的双粒形，换色） | Content/Alchemy/Garden/RedveinSeeds.png |
| docs/art/m3r3/Herbs/Redvein.png | 24x26 | 1 | T2-D 草药 | 赤脉藤草药物品：亲本·猩红草：带刺的暗红藤，顶着一粒血红花苞 | Content/Alchemy/Garden/Redvein.png |
| docs/art/m3r3/Herbs/RedveinTile.png | 54x18 | 3 阶段横排（幼苗 / 长成 / 开花），每帧 16x16，间隔 2 px | T2-D 草药 | 赤脉藤草药方块（frameX 0 / 18 / 36） | Content/Alchemy/Garden/RedveinTile.png |
| docs/art/m3r3/Herbs/WitherbloomSeeds.png | 20x20 | 1 | T2-D 草药 | 枯荣花种子（同现有种子的双粒形，换色） | Content/Alchemy/Garden/WitherbloomSeeds.png |
| docs/art/m3r3/Herbs/Witherbloom.png | 24x26 | 1 | T2-D 草药 | 枯荣花草药物品：杂交·枯荣：左半枯褐、右半鲜红黄，茎也一边枯一边绿 | Content/Alchemy/Garden/Witherbloom.png |
| docs/art/m3r3/Herbs/WitherbloomTile.png | 54x18 | 3 阶段横排（幼苗 / 长成 / 开花），每帧 16x16，间隔 2 px | T2-D 草药 | 枯荣花草药方块（frameX 0 / 18 / 36） | Content/Alchemy/Garden/WitherbloomTile.png |
| docs/art/m3r3/Herbs/DawnstarSeeds.png | 20x20 | 1 | T2-D 草药 | 晨星花种子（同现有种子的双粒形，换色） | Content/Alchemy/Garden/DawnstarSeeds.png |
| docs/art/m3r3/Herbs/Dawnstar.png | 24x26 | 1 | T2-D 草药 | 晨星花草药物品：杂交·光系：晨光色的五角星花，花心一点露水蓝 | Content/Alchemy/Garden/Dawnstar.png |
| docs/art/m3r3/Herbs/DawnstarTile.png | 54x18 | 3 阶段横排（幼苗 / 长成 / 开花），每帧 16x16，间隔 2 px | T2-D 草药 | 晨星花草药方块（frameX 0 / 18 / 36） | Content/Alchemy/Garden/DawnstarTile.png |
| docs/art/m3r3/Herbs/RustTonic.png | 20x26 | 1 | T2-D 药剂 | 锈药（毁灭者秘仪祭品） | Content/Potions2/RustTonic.png |
| docs/art/m3r3/Herbs/MistDraught.png | 20x26 | 1 | T2-D 药剂 | 雾气药剂（海盗秘仪祭品） | Content/Potions2/MistDraught.png |
| docs/art/m3r3/Herbs/GuardDraught.png | 20x26 | 1 | T2-D 药剂 | 护卫药剂（旧日军团秘仪祭品） | Content/Potions2/GuardDraught.png |
| docs/art/m3r3/Herbs/BoneDraught.png | 20x26 | 1 | T2-D 药剂 | 骸骨药剂（世纪花秘仪祭品） | Content/Potions2/BoneDraught.png |
| docs/art/m3r3/Herbs/ArcaneElixir.png | 20x26 | 1 | T2-D 药剂 | 秘药（药剂区 +8%） | Content/Potions2/ArcaneElixir.png |
| docs/art/m3r3/Crystal/QueenSlimeShard.png | 28x28 | 1 | T2-E Boss 残片 | 史莱姆皇后残片：不规则碎片，掉落物 | Content/Alchemy/Fragments/QueenSlimeShard.png |
| docs/art/m3r3/Crystal/TwinsShard.png | 28x28 | 1 | T2-E Boss 残片 | 双子魔眼残片：不规则碎片，掉落物 | Content/Alchemy/Fragments/TwinsShard.png |
| docs/art/m3r3/Crystal/DestroyerShard.png | 28x28 | 1 | T2-E Boss 残片 | 毁灭者残片：不规则碎片，掉落物 | Content/Alchemy/Fragments/DestroyerShard.png |
| docs/art/m3r3/Crystal/PrimeShard.png | 28x28 | 1 | T2-E Boss 残片 | 机械骷髅王残片：不规则碎片，掉落物 | Content/Alchemy/Fragments/PrimeShard.png |
| docs/art/m3r3/Crystal/PlanteraShard.png | 28x28 | 1 | T2-E Boss 残片 | 世纪花残片：不规则碎片，掉落物 | Content/Alchemy/Fragments/PlanteraShard.png |
| docs/art/m3r3/Crystal/GolemShard.png | 28x28 | 1 | T2-E Boss 残片 | 石巨人残片：不规则碎片，掉落物 | Content/Alchemy/Fragments/GolemShard.png |
| docs/art/m3r3/Crystal/CrystalClusterTile_LightSpirit.png | 36x18 | 2 帧横排：光晶（暖白金）、灵晶（青白），每帧 16x16，间隔 2 px，已上色，代码不要再染色 | T2-E 晶簇配色帧 | 光晶与灵晶不能用灰阶 × 魔素色，染出来发闷，所以单独给上色的帧 | Content/Alchemy/CrystalClusterTile_LightSpirit.png |
| docs/art/m3r3/Inlay/MarkDebuff.png | 32x32 | 1 | T2-F 镶嵌效果 | 镶嵌·标记：被标记的目标受伤增加 | Content/Inlay/Effects/MarkDebuff.png |
| docs/art/m3r3/Inlay/MoltenPoolDebuff.png | 32x32 | 1 | T2-F 镶嵌效果 | 镶嵌·熔池：站在熔池里持续灼伤 | Content/Inlay/Effects/MoltenPoolDebuff.png |
| docs/art/m3r3/Inlay/ThunderLureDebuff.png | 32x32 | 1 | T2-F 镶嵌效果 | 镶嵌·雷引：被雷引的目标招来落雷 | Content/Inlay/Effects/ThunderLureDebuff.png |
| docs/art/m3r3/Inlay/SoulFireDebuff.png | 32x32 | 1 | T2-F 镶嵌效果 | 镶嵌·魂火：魂火灼烧 | Content/Inlay/Effects/SoulFireDebuff.png |
| docs/art/m3r3/Inlay/MoltenPoolGround.png | 64x16 | 1 | T2-F 熔池 | 熔池地面贴图（扁椭圆，暗壳 + 亮心，贴在地面；热浪和火星由代码画） | Content/Inlay/Effects/MoltenPoolGround.png |
| docs/art/m3r3/Glyphs/GlyphRunes_M3.png | 224x16 | 14 帧横排，每帧 16x16，白色单像素线（和 GlyphRunes.png 一致）；顺序：28ray、29orbit、30summon、31phase、39frost、40mist、41thorn、42decay、43thunder、44bind、45echo、46overload、47convert、48pact（数字 = Glyph id，接入时放到 GlyphRunes.png 里该 id 对应的格） | T2-G 符文图 | 字形图标：28-31 射线/环绕/召唤/相位；39-44 霜凝/雾隐/晶刺/腐朽/雷殛/灵缚；45-48 印位 回响/超载/转魔/契约（带四角括号） | Content/Glyphs/GlyphRunes.png（追加到对应 id 的格；图集宽度要扩到包含 id 48） |
| docs/art/m3r3/Glyphs/GlyphRayStrip.png | 32x14 | 1（横向无缝，周期 32 px） | T2-G 射线 | 射线条带：灰阶，代码按魔素色染色并沿射线平铺 | Content/Glyphs/GlyphRayStrip.png |
| docs/art/m3r3/Glyphs/GlyphOrbitRune.png | 16x16 | 1 | T2-G 环绕 | 环绕符文：灰阶小球，代码染色并让它绕玩家转 | Content/Glyphs/GlyphOrbitRune.png |
| docs/art/m3r3/Glyphs/GlyphFamiliar.png | 28x136 | 4 帧纵向（飘），帧 28x32，帧间隔 2 px，整图 28x136 | T2-G 使灵 | 使灵：青白色小幽灵，跟在玩家身边 | Content/Glyphs/GlyphFamiliar.png |
| docs/art/m3r3/Arcana/PlanteraSigil.png | 30x30 | 1 | 秘仪·秘印物品 | 枯荣轮转·世纪之花 | Content/Ritual/Arcana/<目录>/PlanteraSigil.png |
| docs/art/m3r3/Arcana/DestroyerSigil.png | 30x30 | 1 | 秘仪·秘印物品 | 锈蚀雨·毁灭者 | Content/Ritual/Arcana/<目录>/DestroyerSigil.png |
| docs/art/m3r3/Arcana/SkeletronPrimeSigil.png | 30x30 | 1 | 秘仪·秘印物品 | 齿轮卡锁·机械骷髅王 | Content/Ritual/Arcana/<目录>/SkeletronPrimeSigil.png |
| docs/art/m3r3/Arcana/QueenSlimeSigil.png | 30x30 | 1 | 秘仪·秘印物品 | 碎晶音叉·史莱姆皇后 | Content/Ritual/Arcana/<目录>/QueenSlimeSigil.png |
| docs/art/m3r3/Arcana/DomainSigil.png | 30x30 | 1 | 秘仪·秘印物品 | 领域（通用，无签名） | Content/Ritual/Arcana/<目录>/DomainSigil.png |
| docs/art/m3r3/Arcana/TwinsSigil.png | 30x30 | 1 | 秘仪·秘印物品 | 双镜棱光·双子魔眼 | Content/Ritual/Arcana/<目录>/TwinsSigil.png |
| docs/art/m3r3/Arcana/EclipseSigil.png | 30x30 | 1 | 秘仪·秘印物品 | 伪日轮·日食 | Content/Ritual/Arcana/<目录>/EclipseSigil.png |
| docs/art/m3r3/Arcana/PirateWard.png | 30x30 | 1 | 秘仪·镇印图标 | 海雾帷·海盗入侵（银环 = 镇印，金环 = 秘印） | Content/Ritual/Arcana/<目录>/PirateWard.png |
| docs/art/m3r3/Arcana/DefenseWard.png | 30x30 | 1 | 秘仪·镇印图标 | 守晶叠阵·旧日军团（银环 = 镇印，金环 = 秘印） | Content/Ritual/Arcana/<目录>/DefenseWard.png |
| docs/art/m3r3/Arcana/TideWard.png | 30x30 | 1 | 秘仪·镇印图标 | 调律长鸣·不谐潮（银环 = 镇印，金环 = 秘印） | Content/Ritual/Arcana/<目录>/TideWard.png |
| docs/art/m3r3/Arcana/WitherBloomDebuff.png | 32x32 | 1 | 秘仪·克制减益图标 | 枯荣轮转·世纪之花：钩索减速 | Content/Ritual/Arcana/<目录>/WitherBloomDebuff.png |
| docs/art/m3r3/Arcana/RustRainDebuff.png | 32x32 | 1 | 秘仪·克制减益图标 | 锈蚀雨·毁灭者：体节标记 | Content/Ritual/Arcana/<目录>/RustRainDebuff.png |
| docs/art/m3r3/Arcana/GearLockDebuff.png | 32x32 | 1 | 秘仪·克制减益图标 | 齿轮卡锁·机械骷髅王：手臂减速 | Content/Ritual/Arcana/<目录>/GearLockDebuff.png |
| docs/art/m3r3/Arcana/ShardChimeDebuff.png | 32x32 | 1 | 秘仪·克制减益图标 | 碎晶音叉·史莱姆皇后：召唤减半 | Content/Ritual/Arcana/<目录>/ShardChimeDebuff.png |
| docs/art/m3r3/Arcana/DomainDebuff.png | 32x32 | 1 | 秘仪·克制减益图标 | 领域（通用）：受创增加 | Content/Ritual/Arcana/<目录>/DomainDebuff.png |
| docs/art/m3r3/Arcana/PrismBeamDebuff.png | 32x32 | 1 | 秘仪·克制减益图标 | 双镜棱光·双子魔眼：激光折回 | Content/Ritual/Arcana/<目录>/PrismBeamDebuff.png |
| docs/art/m3r3/Arcana/FalseSunDebuff.png | 32x32 | 1 | 秘仪·克制减益图标 | 伪日轮·日食：蛾魔产蛋减半 | Content/Ritual/Arcana/<目录>/FalseSunDebuff.png |
| docs/art/m3r3/Arcana/SeaFogDebuff.png | 32x32 | 1 | 秘仪·克制减益图标 | 海雾帷·海盗入侵：炮弹偏移 | Content/Ritual/Arcana/<目录>/SeaFogDebuff.png |
| docs/art/m3r3/Arcana/CrystalGuardDebuff.png | 32x32 | 1 | 秘仪·克制减益图标 | 守晶叠阵·旧日军团：水晶受伤减半 | Content/Ritual/Arcana/<目录>/CrystalGuardDebuff.png |
| docs/art/m3r3/Arcana/HarmonyDebuff.png | 32x32 | 1 | 秘仪·克制减益图标 | 调律长鸣·不谐潮：裂隙刷怪放缓 | Content/Ritual/Arcana/<目录>/HarmonyDebuff.png |
| docs/art/m3r3/Arcana/TwinsPrismProj.png | 20x22 | 1 | 秘仪·双子魔眼 | 棱镜弹幕（朝上，由代码旋转；折回的激光由代码画） | Content/Ritual/Arcana/Twins/TwinsPrismProj.png |
| docs/art/m3r3/Arcana/FalseSunProj.png | 42x42 | 1 | 秘仪·日食 | 伪日轮弹幕（金盘 + 暗盘偏下遮蔽；光晕和旋转由代码画） | Content/Ritual/Arcana/Eclipse/FalseSunProj.png |

合计 80 个文件。

多帧约定：
- NPC 帧图：帧纵向叠放，每帧下面留 2 px 间隔，整图高 = 帧数 × (帧高 + 2)。代码里 `Main.npcFrameCount[Type]` 取帧数。
- 方块：16 px 帧 + 2 px 间隔（`tile_sheet`）。多格家具先整张画再切。调律塔 4 个脉动帧纵向叠放，每帧 36x72。
- 地形表（草、石、叶）和墙表：几何完全取自 tModLoader ExampleMod 的 ExampleBlock / ExampleWall（288x270 和 468x180），没有改帧位置。
- 双子棱镜、符文球、射线条带、塔光线条带：灰阶图，代码染色；其余是成品配色。
- 脚本：tools/art/m3r3_*.py（`python tools/art/m3r3_build.py all` 可重新生成全部；脚本只写 docs/art/m3r3，不碰 Content/）。
