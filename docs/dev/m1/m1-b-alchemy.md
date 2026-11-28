# M1-B 炼金与培育报告

> 条目：M1 B 线（草药、晶体培育、陶锅、书芯）。依据：`docs/design/chosen-design.md` 3.2、5.3、7、9、10、11.1 节；`docs/dev/m1/plan-review.md` 1.2、3.2；`docs/dev/m1/m1-1-slice.md`；`docs/dev/conventions.md`。
> 分支 `m1/b`（worktree `C:\Dev\projects\misc_prj\tml_prj\ArcaneResonance-wt\b\ArcaneResonance`，从 main `dc7074e` 拉出）。代码提交 `f19c495`，本报告单独一个提交。没合 main，没 push。
> tML 1.4.4.9。没进游戏，只有编译结果。新图全是占位图。

## 1. 改动文件

| 文件 | 新/改 | 内容 |
|---|---|---|
| `Common/Data/BookCore.cs` | 新 | 书芯接口：`ICrystalCarrier`（带晶体的物品）、`BookCore`（耗蓝、本体区加成、主色、研究门槛） |
| `Content/Alchemy/HerbTileBase.cs` | 新 | 草药共用基类：3 阶、按灵气长、性状倍率、灵枯停长、悬停显示阶段和倍率；种子、草药物品基类 |
| `Content/Alchemy/Emberbloom.cs` | 改 | 夜焰花改用基类；性状"夜开"：夜里 ×2。类名不变（C 的祭品、调试器还在用） |
| `Content/Alchemy/Herbs.cs` | 新 | 苔铃、雨百合（地块、种子、草药） |
| `Content/Alchemy/Crystals.cs` | 改 | 晶体第二魔素：灵气 ≥ 400 = 律，否则取**脚下方块**的魔素；新增 `CrystalTE.SoilAspect` |
| `Content/Alchemy/ArcaneCrystal.cs` | 改 | 实现 `ICrystalCarrier`；`ArcaneCrystal.Make(data)`；研究过书芯后提示行显示书芯效果 |
| `Content/Alchemy/Crucible.cs` | 新 | 陶锅（2x2 + TE）、配方表、请求/校验/退还/广播（`CrucibleNet`） |
| `Content/Alchemy/Potions.cs` | 新 | 火·律药剂（祭品）、苔铃滋补剂、雨露药剂 |
| `Content/Alchemy/AlchemySystem.cs` | 新 | B 组消息枚举 `AlchemyMsg`（80-85）、草药和几种原版物品的魔素、B 组文本 `AlchemyText`（带英文兜底） |
| `Content/Alchemy/gen_alchemy_placeholders.py` | 新 | 生成 11 张新占位图；只写不存在的文件，不碰旧图（`*.py` 在 buildIgnore 里，不进 mod） |
| `Content/Alchemy/*.png`（11 张） | 新 | `MossbellSeeds` `Mossbell` `MossbellTile` `RainlilySeeds` `Rainlily` `RainlilyTile` `ClayCrucibleItem` `ClayCrucibleTile` `FireOrderDraught` `MossTonic` `RainDraught` |

旧 png 一张没动。共享文件一个没改。

## 2. 规则

### 2.1 草药（3 种）

生长：每次原版随机更新，前进 `(0.5 + 格灵气 / 800) × 性状倍率` 阶（小数部分按概率）。灵气 200 约 0.75，灵气 600 约 1.25。格灵气 < 50（灵枯）不长。

| 草药 | 魔素 | 性状 | 地块 | 种子配方（需研究） | 发光 |
|---|---|---|---|---|---|
| 夜焰花 `Emberbloom` | 火 2 律 1 | 夜开：夜里 ×2 | 草、神圣草、土、黏土、泥、丛林草、花盆 | 橡实＋火把 3 → 2 | 成熟发微光 |
| 苔铃 `Mossbell` | 土 2 生 1 | 喜阴：地表层以下 ×2 | 石、土、草、泥、丛林草、黏土、花盆 | 橡实＋蘑菇 → 2 | 受光 |
| 雨百合 `Rainlily` | 水 2 生 1 | 喜雨 ×2；满月夜再 ×1.5 | 草、神圣草、土、泥、丛林草、沙、花盆 | 橡实＋瓶装水 → 2 | 受光 |

研究 ID：`B.Herb.Emberbloom`、`B.Herb.Mossbell`、`B.Herb.Rainlily`（`ResearchIds` 里早就有）。成熟掉 1-2 草药＋1-2 种子，没成熟掉 1 种子。

### 2.2 晶体（3 种目标晶）

| 魔素 | 来源 |
|---|---|
| 主魔素 A | 4 格内液体：岩浆 = 火、水 = 水、蜂蜜 = 生；没有就取格的倾向；再没有就取脚下方块；再没有 = 土 |
| 副魔素 B | 格灵气 ≥ 400 = 律；否则 = 脚下方块的魔素（和 A 一样就没有） |

脚下方块：泥/丛林草/蘑菇草/生命木 = 生；沙/沙岩/硬沙/云 = 风；雪/冰 = 水；灰烬/狱石/黑曜石/陨石 = 火；大理石/玻璃 = 律；黑檀石/猩红石/黑檀沙/猩红沙 = 虚；珍珠石/珍珠沙 = 混；石/花岗岩/土/草/黏土/泥沙及其他"石类" = 土。

| 目标晶 | 怎么长 | 用途 |
|---|---|---|
| 火·律 | 岩浆 4 格内，格灵气 ≥ 400 | 镜光帷幕阵核 |
| 水·土 | 水 4 格内，放在石或土上，格灵气 < 400 | 重山印阵核 |
| 火·土 | 岩浆 4 格内，放在石上，格灵气 < 400 | 书芯、以后的熔系 |

其他组合也能长。速度、品质、阶数不变（同竖切：每秒 +灵气/10，每阶 6000）。显示名按魔素编号排：土·水晶显示为"水·土"。

### 2.3 陶锅

| 操作（右键陶锅） | 结果 |
|---|---|
| 手持水桶 | 装水（还你空桶） |
| 手持有魔素的物品 | 扔进 1 个，物品的魔素进锅 |
| 手持玻璃瓶 | 锅里够某个配方就出 1 瓶药，扣掉配方的魔素 |
| Shift + 右键 | 倒空 |
| 其他 | 聊天栏显示锅里有什么 |

- 最多 2 种魔素、合计 20 点。扔进第 3 种魔素：**炸锅**，水和内容全丢（灰烟）。超过 20 点：拒收并退还。
- 悬停显示内容；有水时冒泡，颜色是锅里魔素的混色。
- 陶锅：黏土块 20＋火把 2，熔炉，需研究 `B.Crucible.Clay`。

| 药剂 | 配方 | 效果 | 一锅例子 |
|---|---|---|---|
| 火·律药剂 `FireOrderDraught` | 火 6＋律 4 | 镜光帷幕祭品（不能喝），掉在地上微微发光 | 夜焰花 3＋火把 1 = 火 7 律 4 |
| 苔铃滋补剂 `MossTonic` | 土 4＋生 4 | 原版"铁皮"4 分钟 | 苔铃 2＋蘑菇 2 = 土 6 生 4 |
| 雨露药剂 `RainDraught` | 水 4＋生 4 | 回 70 生命，有药水病 | 雨百合 2＋凝胶 2 = 水 6 生 4 |

另外给锅加了这些原版物品的魔素（A 的扫描表没设过才加）：太阳花、火焰花、幌菊、闪耀根、蘑菇、晶状体、紫晶、泥块。

联机：客户端扣自己背包，发请求；服务器查距离（20 格）、锅存在、类型合法、配方真能做，再改 TE、广播 TE 和特效；拒绝就退还物品并给那个玩家发一行提示（只发白名单里的文本键）。

### 2.4 书芯接口（给 A）

```csharp
using ArcaneResonance.Common.Data;

if (BookCore.CanUse(player) && BookCore.TryGet(item, out CrystalData core)) {   // 研究过 B.Crystal.BookCore、是 2 阶以上晶体
	float mana  = BookCore.ManaMultiplier(core, glyphAspect);   // 同魔素字形 0.9，否则 1
	float body  = BookCore.BodyBonus(core);                    // 0 ~ 0.08（本体区 ×1.25 的一部分，A 负责整体截断）
	Color color = BookCore.MainColor(core);
	// 字形书存数据：core.Save() / CrystalData.Load(tag)；网络：core.Write(w) / CrystalData.Read(r)
}
```

本体加成：2 阶给一半，3 阶给满；品质 0 → 50%、品质 100 → 100%。例：3 阶品质 80 = +7.2%。A 不用引用 `Content.Alchemy`，只看 `ICrystalCarrier`。

## 3. 需集成

### 3.1 本地化（两个 hjson，合进已有段）

en-US：

```hjson
Items: {
	MossbellSeeds: {
		DisplayName: Mossbell Seeds
		Tooltip: Plant on stone, dirt or a clay pot. Grows twice as fast underground
	}
	MossbellHerb: {
		DisplayName: Mossbell
		Tooltip: A damp little bell of moss
	}
	RainlilySeeds: {
		DisplayName: Rainlily Seeds
		Tooltip: Plant on grass, sand or a clay pot. Loves rain and the full moon
	}
	RainlilyHerb: {
		DisplayName: Rainlily
		Tooltip: Petals that always hold a drop of rain
	}
	ClayCrucibleItem: {
		DisplayName: Clay Crucible
		Tooltip:
			'''
			Right-click with a water bucket to fill, with herbs to add, with a bottle to brew
			Holds two aspects at most; a third boils the pot over
			Shift + right-click to pour it out
			'''
	}
	FireOrderDraught: {
		DisplayName: Fire-Order Draught
		Tooltip: A rite offering. Too hot to drink
	}
	MossTonic: {
		DisplayName: Mossbell Tonic
		Tooltip: Your skin hardens like stone
	}
	RainDraught: {
		DisplayName: Rain Draught
		Tooltip: Restores 70 life
	}
	CrystalSeed.Tooltip:
		'''
		Place on a solid block; grows with the local aura
		Lava nearby gives Fire, water gives Water; the block below adds its own aspect
		Aura 400 or more adds Order instead
		'''
}

Tiles: {
	MossbellTile.MapEntry: Mossbell
	RainlilyTile.MapEntry: Rainlily
	ClayCrucibleTile.MapEntry: Clay Crucible
}

Alchemy: {
	Herb: {
		Growing: Stage {0}/{1}, growth x{2}
		Mature: Ready to pick
	}
	Crystal.BookCoreLine: "As a book core: {0} glyphs cost 10% less mana, body +{1}%"
	Crucible: {
		Empty: Empty pot
		WaterOnly: Water
		Contents: "Water: {0}"
		NeedWater: Fill the pot with a water bucket first.
		Full: The pot is full ({0} aspect points at most).
		NoAspects: That holds no aspects the pot can draw out.
		NoRecipe: "Nothing in the pot makes a brew yet. Recipes: {0}"
		Spoiled: A third aspect! The brew boils over and is lost.
		Brewed: "Brewed: {0}"
		HasWater: The pot already has water.
		TooFar: Too far from the pot.
	}
}
```

zh-Hans：

```hjson
Items: {
	MossbellSeeds: {
		DisplayName: 苔铃种子
		Tooltip: 种在石头、土或黏土盆里。在地下长得快一倍
	}
	MossbellHerb: {
		DisplayName: 苔铃
		Tooltip: 一只潮湿的小苔藓铃铛
	}
	RainlilySeeds: {
		DisplayName: 雨百合种子
		Tooltip: 种在草、沙或黏土盆里。喜欢下雨和满月
	}
	RainlilyHerb: {
		DisplayName: 雨百合
		Tooltip: 花瓣里总留着一滴雨
	}
	ClayCrucibleItem: {
		DisplayName: 陶锅
		Tooltip:
			'''
			手持水桶右键装水，手持草药右键投料，手持玻璃瓶右键出药
			最多装两种魔素，第三种会炸锅
			Shift + 右键倒空
			'''
	}
	FireOrderDraught: {
		DisplayName: 火·律药剂
		Tooltip: 秘仪祭品。太烫了，不能喝
	}
	MossTonic: {
		DisplayName: 苔铃滋补剂
		Tooltip: 皮肤变得像石头一样硬
	}
	RainDraught: {
		DisplayName: 雨露药剂
		Tooltip: 恢复 70 生命
	}
	CrystalSeed.Tooltip:
		'''
		放在实心方块上，随当地灵气生长
		靠近岩浆带火，靠近水带水；脚下的方块会加上它的魔素
		灵气 400 以上改带律
		'''
}

Tiles: {
	MossbellTile.MapEntry: 苔铃
	RainlilyTile.MapEntry: 雨百合
	ClayCrucibleTile.MapEntry: 陶锅
}

Alchemy: {
	Herb: {
		Growing: 第 {0}/{1} 阶，生长 ×{2}
		Mature: 可以采了
	}
	Crystal.BookCoreLine: 作书芯：{0}系字形耗蓝 −10%，本体 +{1}%
	Crucible: {
		Empty: 空锅
		WaterOnly: 清水
		Contents: 清水：{0}
		NeedWater: 先用水桶给锅装水。
		Full: 锅满了（最多 {0} 点魔素）。
		NoAspects: 这东西里没有锅能熬出的魔素。
		NoRecipe: 锅里的东西还配不成药。配方：{0}
		Spoiled: 第三种魔素！锅炸了，里面的都没了。
		Brewed: 熬成了：{0}
		HasWater: 锅里已经有水了。
		TooFar: 离锅太远了。
	}
}
```

### 3.2 镜光帷幕祭品换成设计版（C 的 `Content/Ritual/RiteDiagram.cs`）

```csharp
		public static (int type, int stack)[] Offerings => new[] {
			(ItemID.Glass, 20),
			(ItemID.Amethyst, 3),                                   // 设计"晶状碎片或宝石 ×3"，先固定紫晶
			(ModContent.ItemType<FireOrderDraught>(), 1),
		};
```

同时改类注释里"glass x20 and Emberbloom x3"那句，和两个 hjson 的 `Ritual.Rite.Block.NoOfferings`：

```hjson
NoOfferings: "You need the offerings in your inventory: glass 20, amethyst 3, a Fire-Order Draught."   // en-US
NoOfferings: 背包里要有祭品：玻璃 20、紫晶 3、火·律药剂 1。                                          // zh-Hans
```

### 3.3 研究笔记（A 的 `Content/Research/ResearchData.cs`）

祭品要药剂，镜笔记的解锁表就要加陶锅，否则正常流程卡住：

```csharp
new[] { ResearchIds.HerbEmberbloom, ResearchIds.CrystalSeed, ResearchIds.CrucibleClay, ResearchIds.DiagramMirror, ResearchIds.ArcanumMirrorVeil });
```

`B.Herb.Mossbell`、`B.Herb.Rainlily`、`B.Crystal.BookCore` 由 A 的笔记表决定挂在哪张笔记（建议：苔铃 → 山笔记；雨百合 → 山笔记或祈雨；书芯 → 第一张字形笔记）。调试器"解锁全部"已覆盖它们。

### 3.4 调试器全套物品（`Content/Debug/ArcaneDebugger.cs` 的 `Mode.Kit`）

```csharp
					player.QuickSpawnItem(src, ModContent.ItemType<MossbellSeeds>(), 5);
					player.QuickSpawnItem(src, ModContent.ItemType<RainlilySeeds>(), 5);
					player.QuickSpawnItem(src, ModContent.ItemType<ClayCrucibleItem>());
					player.QuickSpawnItem(src, ItemID.WaterBucket);
					player.QuickSpawnItem(src, ItemID.Bottle, 5);
					player.QuickSpawnItem(src, ItemID.Torch, 5);
					player.QuickSpawnItem(src, ItemID.Amethyst, 3);
```

### 3.5 其他

- `docs/dev/conventions.md` 第 6.4 节可补一句："A 读书芯用 `BookCore.TryGet(item, out core)`，不要引用 `ArcaneCrystal`。"
- B 组消息号 80-85 已占用（`AlchemyMsg`）。

## 4. 编译结果

在 worktree 里 `dotnet build --no-incremental`：C# 编译通过，`warning CS` / `error CS` 共 0 条，生成 `bin\Debug\net8.0\ArcaneResonance.dll`。打包一步报 `TML003: Please close tModLoader or disable the mod in-game to build mods directly`（游戏开着），按约定只看编译结果。

```
  ArcaneResonance -> C:\Dev\projects\misc_prj\tml_prj\ArcaneResonance-wt\b\ArcaneResonance\bin\Debug\net8.0\ArcaneResonance.dll
tModLoader : Mod Build error TML003: Please close tModLoader or disable the mod in-game to build mods directly.
```

10 个新建/改动的 `.cs` / `.py` 和本报告：UTF-8 无 BOM、CRLF、裸 LF 为 0。

## 5. 分支与提交

| 项 | 值 |
|---|---|
| 分支 | `m1/b` |
| worktree | `C:\Dev\projects\misc_prj\tml_prj\ArcaneResonance-wt\b\ArcaneResonance` |
| 基 | main `dc7074e` |
| 代码提交 | `f19c495` M1-B：草药三种、晶体按方块定第二魔素、陶锅与三种药剂、书芯接口 |
| 报告提交 | 本文件，`f19c495` 之后的下一个提交 |

## 6. 手测步骤

前提：集成合并了本分支和 3.1 的文本（没合文本也能测，只是物品名显示键名、提示是英文）。设置里打开"调试工具"，用奥术调试器"解锁全部 M1 研究"。

1. 合成栏有：苔铃种子（橡实＋蘑菇）、雨百合种子（橡实＋瓶装水）、陶锅（黏土 20＋火把 2，熔炉）。
2. 地表草地种 3 种草，鼠标悬停：显示"第 1/3 阶，生长 ×0.75"左右。★ 夜里看夜焰花、下雨时看雨百合，倍率翻倍。★ 苔铃种到地下石头上，倍率翻倍。
3. 调试器"灵气 600"后再悬停，倍率变大（约 ×1.25 起）。等成熟：挖下得草药和种子。
4. 放陶锅。空手右键：聊天栏"空锅"。手持水桶右键：冒水花，背包多一个空桶；悬停显示"清水"。
5. 手持夜焰花右键 3 次、火把右键 1 次：悬停显示"清水：火 7 律 4"，锅里冒橙色泡。
6. 手持玻璃瓶右键：得到火·律药剂，悬停变"清水：火 1"。★ 扔在地上微微发光。
7. ★ 炸锅：再扔一个苔铃（土·生，锅里已有火）：灰烟、提示"锅炸了"，悬停变"空锅"。
8. 重新装水，苔铃 2＋蘑菇 2 → 瓶子 → 苔铃滋补剂，喝下有"铁皮"。雨百合 2＋凝胶 2 → 雨露药剂，喝下回 70 血、有药水病。
9. 锅里只有一种魔素时拿瓶子右键：提示"还配不成药"，并列出三个配方；瓶子不扣。
10. 扔超过 20 点：提示"锅满了"，东西退回。Shift + 右键：倒空。
11. 晶体：晶种放在水边石块上 → 水·土。岩浆边＋调试器"灵气 600" → 火·律（和竖切一样）。岩浆边石块、格灵气 < 400 → 火·土；注意岩浆多的格自带灵气可能已 ≥ 400，那就会长成火·律，换个岩浆少的小水洼边试。★ 悬停看魔素。默认灵气 200 时一阶约 5 分钟，嫌慢就先"灵气 600"（但那样第二魔素是律）。
12. ★ 书芯：任意 2 阶以上晶体，研究过书芯后看提示行"作书芯：火·律系字形耗蓝 −10%，本体 +x%"。没研究就没有这一行。
13. ★ 存档退出重进：锅里的水和魔素还在，草药阶段还在。
14. ★ 自己开服再进：两个人看同一个锅，一人投料，另一人悬停能看到内容变；炸锅和出药的特效两人都看到；离锅 20 格外投料被拒、东西退回。
15. （集成改了 3.2 以后）镜光帷幕要玻璃 20、紫晶 3、火·律药剂 1；夜焰花不再是祭品。

## 7. 没做或简化的事

- 杂交、性状遗传、带数据的种子（M2，11.1 写在 M2）。每种草的性状是固定的。
- 魔法花盆、余韵植物、产能花、使魔（M2 及以后）。草药种在原版花盆、种植盆里。
- 陶锅不要热源；没有"同阶嬗变 3 进 1 出"（留给黄铜坩埚，M2）。炸锅不加不谐（灵气格只读）。
- 晶体还不读"附近施过的法术"（字形还没有）；"培养基"就是脚下方块，没有专门的培养基方块。
- 药剂没有本 mod 的伤害增益，所以不碰第 7 节药剂区；滋补剂用的是原版"铁皮"（防御，不是减伤）。
- 晶体不能当陶锅原料。
- 联机下客户端先扣物品再请求；服务器拒绝时退还（同 C 组阵心的写法）。服务器看不到背包，作弊客户端可以白嫖请求，这和原版物品同步的信任度一样。
- 没进游戏、没联机测，TE 同步、悬停、特效只有编译保证。
