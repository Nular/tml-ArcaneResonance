# M1-C 仪式线报告

> 条目：C 灵气 / 节点 / 法阵 / 祈雨 / 残印。依据：`docs/design/chosen-design.md` 3.3、4、8、10、11.1 节；`docs/dev/m1/plan-review.md`；`docs/dev/m1/m1-1-slice.md` 第 5 节；`docs/dev/conventions.md`。
> 分支 `m1/c`（worktree `C:\Dev\projects\misc_prj\tml_prj\ArcaneResonance-wt\c`，从 main `dc7074e` 开出），代码提交 `22b9759`，本报告单独一个提交。没合 main，没 push。
> tML 1.4.4.9。没进游戏，只有编译结果。新贴图全是占位图。

## 1. 改动文件

| 文件 | 新/改 | 内容 |
|---|---|---|
| `Common/Aura/AuraGrid.cs` | 改 | 新增第 4 层 `Base`（自然灵气，只在服务器，不进网络包），`BaseToCompressed` / `BaseFromCompressed` |
| `Common/Aura/AuraFlow.cs` | 新 | 扩散与恢复的一步运算（见 2.1） |
| `Common/Aura/AuraSeeder.cs` | 改 | 生成时 `Base = Aura` |
| `Common/Aura/AuraSystem.cs` | 改 | 存档 v2（加 `base`，v1 迁移为 Base=当前灵气）；每 5 秒跑一次 `AuraFlow`；增量包**每个玩家只发自己附近 64×40 格**；客户端每 10 秒整窗刷新一次；`SetAura` 同时改 Base（调试用，值会留住），`AddAura` 是会恢复的扰动；新 `AddBase`、`DissonanceEnabled`、`SpellFactor`、`IsReady`、`Seeded` 事件、`DrainedBelow=100`、`HighDissonance=300` |
| `Content/Ritual/RiteRecipes.cs` | 新 | 通用秘仪配方表 `RiteRecipe`：基座类型、每边个数、粉笔数、要不要阵核、祭品、天时、地利、时长、颜色、额外检查、产出。现有 2 份：镜光帷幕、祈雨 |
| `Content/Ritual/RiteDiagram.cs` | 重写 | 一次扫描全部部件（镜面基座、雨盆、粉笔、烛台）；按基座最多的类型选配方；对称规则推广到所有部件；烛台成对 −1 不稳定；本格不谐 ≥300 +1；新阻止原因（缺粉笔、天时地利不对、冷却、设置关闭、仅房主） |
| `Content/Ritual/RiteCore.cs` | 重写 | 阵心 TE：按配方跑；开始时抽灵气 −100、加不谐；**失衡事件**三种（见 2.3）；**仪式存档**：进行中存档，重进后祭品掉在阵心；启动者掉线也全额掉出；镜面基座类移到 `RiteParts.cs` |
| `Content/Ritual/RiteParts.cs` | 新 | 基座基类（闪红时右键补魔力）、镜面基座（从 RiteCore 移来，类名不变）、**雨盆基座**、**粉笔**、**稳定烛台** |
| `Content/Ritual/RiteFlareProj.cs` | 新 | 失衡"跳火"的敌方弹幕，画在 NPC 后面 |
| `Content/Ritual/RainRiteSystem.cs` | 新 | 祈雨：开雨 6-9 游戏小时，冷却 1 游戏日，存世界、随 WorldData 下发 |
| `Content/Ritual/RitualMsg.cs` | 改 | 新消息 `TendPedestal = 136`；`RiteResult` 包多 1 字节配方 |
| `Content/Ritual/RitualNet.cs` | 重写 | 右键阵心先在聊天栏出"法阵预览"一行；补魔力请求；按配方的提示文字 |
| `Content/Ritual/RiteFx.cs` | 重写 | 祈雨用另一种法阵（双环＋六芒星＋雨丝刻度、蓝色、雨滴下落）；失衡事件特效：基座红圈＋红光柱、紫色不谐波纹、跳火预警圈（越近越紧、最后闪）；事件开始时聊天栏提示＋音效 |
| `Content/Ritual/AuraHud.cs` | 新 | 灵气 HUD：手持粉笔 / 阵心 / 基座 / 烛台 / 调试器时，屏幕上方一行：灵气、不谐、倾向、40 格内最近节点 |
| `Content/World/AuraNodeSystem.cs` | 新 | 灵气节点：世界生成、旧档补生成、Boss 死处长新节点、存档、同步 |
| `Content/World/AuraNodeFx.cs` | 新 | 节点外观：竖立的小法阵＋符文＋光核＋环绕光点 |
| `Content/World/DiscordWisp.cs` | 新 | 不谐小怪（失衡事件和高不谐格自然刷出），打死本格不谐 −25 |
| 8 张 `.png` | 新 | 占位图：`ChalkItem`、`ChalkTile`（3 个样式）、`RiteCandleItem`、`RiteCandleTile`、`RainBasinItem`、`RainBasinTile`、`RiteFlareProj`、`Content/World/DiscordWisp` |

没动：`MirrorGlare.cs`、`MirrorVeilSigil.cs`、`MirrorVeilProj.cs`、`SigilSystem.cs`、已有 png、所有共享文件。

## 2. 规则

### 2.1 灵气扩散与不谐（可恢复）

| 项 | 规则 |
|---|---|
| 自然灵气 | 每格一个 `Base`：生成时的值＋节点加成。存档里有，网络不发 |
| 扩散 | 每 5 秒一步。灵气偏离 Base 的部分向上下左右各流 5%，再衰减 2.5%（至少 1）。抽干的格会被邻格补回，超出的会散开，最后都回到 Base |
| 不谐 | 每 5 秒向四邻各流 2.5%，衰减 2%（至少 2） |
| 速度 | 仪式抽的 −100 约 3 分钟基本回满；失败的 +150 不谐约 5 分钟散完 |
| 稳定后 | 不变的格不进增量包，世界平静时不发包 |
| 不谐来源 | 开始秘仪 +20＋20×不稳定度；秘仪失败 +150 |
| 不谐去处 | 自然衰减；打死不谐小怪 −25 |
| 不谐效果 | ≥300：开秘仪不稳定 +1；附近刷不谐小怪（300 时 5%，1000 时 30% 的刷怪权重）；`SpellFactor` 法术 −10%（给 A 组用） |
| 灵枯 | <100：`SpellFactor` −10%；≥400 起加成，1000 时 +12%。按设置"灵气影响法术"缩放（关=无，弱=一半） |
| 关掉 | 设置"不谐地"选"关"：不再产生不谐、不刷小怪，已有的会散掉（临时借用，见 3.1） |
| 联机 | 服务器算。增量包每个玩家只收自己周围 64×40 格里变了的格；客户端每 10 秒或走远 16 格时重要一次整窗 |
| `SetAura` | 现在会同时设 Base，所以调试器"灵气设为 600"会一直留在 600（晶体测试不受扩散影响） |

### 2.2 灵气节点（弱节点，无灵脉）

| 项 | 规则 |
|---|---|
| 数量 | 小 / 中 / 大世界 30 / 45 / 60 个，按世界种子 |
| 位置 | 上层地表到地狱上方之间的空气里（3×3 无实心块、无液体），彼此 ≥90 格 |
| 魔素 | 所在格的倾向；没有就随机一种基础魔素 |
| 效果 | 所在格 Base +150～300，周围 8 格 +一半；所在格倾向改成节点魔素 |
| 旧档 | 设置"旧存档补生成"开着时，没有节点数据的世界第一 tick 补生成 |
| Boss | Boss 死处长一个强度 250 的新节点（60 格内已有节点就不长；上限 120），全服聊天提示 |
| 显示 | 1400 像素内画竖立小法阵、符文、光核和环绕光点；会发光的魔素（火等）照亮周围 |

### 2.3 秘仪框架

**法阵部件**（阵心左右各 12 格、上下 3 行内扫描）：

| 部件 | 作用 |
|---|---|
| 镜面基座 | 镜光帷幕的基座，每边 ≥2 |
| 雨盆基座 | 祈雨的基座，每边 ≥1 |
| 粉笔 | 画法阵图。两份配方都要 ≥4 个 |
| 稳定烛台 | 镜像成对时每对 −1 不稳定 |

- 选配方：哪种基座多就是哪份（一样多时是镜光帷幕）。
- 对称：以阵心为轴，左边第 d 格对右边第 d 格、同一行、同一种部件。每个没有对上的部件 +1 不稳定。
- 右键阵心先出预览：配方、基座左右数、粉笔、烛台、不稳定、天时、地利。

| 配方 | 阵核 | 祭品 | 天时 / 地利 | 时长 | 不满足天时地利 | 产出 |
|---|---|---|---|---|---|---|
| 镜光帷幕 | 要 | 玻璃 20、夜焰花 3 | 夜晚 / 地表 | 30 秒 | 照样做，出**残印**（只有通用效果，灰色光柱，提示行"残印"） | 镜光帷幕秘印，阵核用掉 |
| 祈雨 | 不要（放了也不消耗） | 瓶装水 5、幌菊 2 | 没在下雨 / 地表 | 20 秒 | 不能开始 | 开始下雨；冷却 1 游戏日；设置"允许改造世界""天象仪式"任一关就不能做；"大仪式仅限房主"开时只有房主能做 |

**失衡事件**：每 15 秒、当前没有事件时，按 min(90%, 不稳定×20%) 抽一次。

| 事件 | 怎么处理 | 没处理 |
|---|---|---|
| 基座闪红 | 10 秒内右键那个基座，花 20 魔力 | +1 档失衡 |
| 冒小怪 | 阵两边冒 2 只不谐小怪，12 秒内打掉 | +1 档（小怪留着） |
| 跳火 | 阵上一处出红色预警圈，1.5 秒后跳火（20 伤害） | 跳火时圈里有玩家就 +1 档 |

- 3 档失衡：失败，返还一半祭品，阵核保留，本格不谐 +150。不毁方块。
- 启动者离阵心 30 格外：进度和事件计时都暂停。
- 处理成功有金色小爆散和提示"法阵稳住了"。

**仪式存档**：进行中的秘仪不续跑。存档时记下已付的祭品，重进后第一 tick 全部掉在阵心旁；阵核还在阵心里。启动者掉线也是全额掉在阵心旁。

## 3. 需集成

### 3.1 配置：专用的不谐开关（`Common/Configs/ArcaneServerConfig.cs`）

在 `World` 段加：

```csharp
/// <summary>Dissonance (不谐) layer: rites and failures pollute, wisps spawn where it is high. Off = none is added, what is left fades.</summary>
[DefaultValue(true)]
public bool Dissonance { get; set; } = true;
```

然后把 `Common/Aura/AuraSystem.cs` 里这一行：

```csharp
public static bool DissonanceEnabled => ArcaneServerConfig.Instance.DiscordLand != DiscordLandMode.Off;
```

改成：

```csharp
public static bool DissonanceEnabled => ArcaneServerConfig.Instance.Dissonance;
```

```hjson
// en-US  Configs.ArcaneServerConfig
Dissonance: {
	Label: Dissonance
	Tooltip: Rites and failed rites leave dissonance that slowly fades. Where it is high, discord wisps appear and spells weaken. Off: no dissonance at all.
}
// zh-Hans
Dissonance: {
	Label: 不谐
	Tooltip: 仪式和失败的仪式会留下不谐，会慢慢散去。不谐高的地方会冒不谐小怪、法术变弱。关：完全没有不谐。
}
```

### 3.2 调试器（`Content/Debug/ArcaneDebugger.cs`）

`Mode.Kit` 里加（测粉笔、烛台、祈雨）：

```csharp
player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 20);
player.QuickSpawnItem(src, ModContent.ItemType<RiteCandleItem>(), 2);
player.QuickSpawnItem(src, ModContent.ItemType<RainBasinItem>(), 2);
player.QuickSpawnItem(src, ItemID.BottledWater, 5);
player.QuickSpawnItem(src, ItemID.Waterleaf, 2);
```

建议再加一个模式"当前格不谐 +400"（测不谐小怪和 HUD 变色）：枚举加 `Dissonance400`（`ModeCount` 改 9），`DebugNet.Apply` 里：

```csharp
case ArcaneDebugger.Mode.Dissonance400: {
	Point c = AuraGrid.CellOfWorld(player.Center);
	AuraSystem.AddDissonance(c.X, c.Y, 400);
	break;
}
```

```hjson
// en-US Items.ArcaneDebugger.Modes
Dissonance400: Dissonance +400 in this cell
// zh-Hans
Dissonance400: 当前格不谐 +400
```

### 3.3 研究（A 组）

`ResearchIds.RiteRain`（祈雨）现在只有调试器"解锁全部"能解锁。A 组需要一张笔记解锁它（雨盆基座的配方和祈雨都靠它）。

### 3.4 `docs/dev/conventions.md`

- 第 1 节目录表加一行：`Content/World/` 归 C 组（节点、不谐小怪、以后的不谐地）。
- 已用：消息 136（`RitualMsg.TendPedestal`）；存档键 `c.nodes`、`c.weather`；阵心 TE 存档 v2；灵气 `core.aura` v2。
- `AuraSystem.SetAura` 现在会改自然灵气，正常玩法改灵气用 `AddAura`。

### 3.5 本地化（两个 hjson）

代码里自定义文本都带英文默认值，所以合并前不会显示键名；下面是要填进 hjson 的中英两份。

```hjson
// ===== en-US =====
Ritual: {
	Node.BossNode: Where the boss fell, the aura gathers into a new node.
	Hud: {
		Line: Aura {0}{1}  |  Dissonance {2}  |  Tendency {3}  |  {4}
		Drained: " (drained)"
		Dense: " (dense)"
		NoNode: no node nearby
		Node: "node: {0}, {1} tiles"
	}
	Recipes: {
		MirrorVeil.Name: Mirror Veil
		Rain: {
			Name: Rain Calling
			Success: The rite is done. Clouds gather: rain is coming.
		}
	}
	Rite: {
		Ok: yes
		No: NO
		Preview: "{0}: {1} L{2} R{3} (>= {4} each) | chalk {5}/{6} | candles {7} | instability {8} | time {9} | site {10}"
		UnstableParts: "Unstable diagram (instability {0}): imbalance events may break the rite."
		NeedPedestalsOf: "{0}: left {1}, right {2}; at least {3} on each side, mirrored around the core."
		TendNoMana: Not enough mana to steady the pedestal ({0}).
		ImbalanceLevel: Imbalance! ({0}/{1})
		Steadied: The circle steadies.
		Event: {
			Pedestal: A pedestal flashes red! Right-click it within 10 s ({0} mana).
			Mobs: Discord wisps break out of the circle! Kill them within 12 s.
			Flare: A corner of the circle is about to flare! Step out of the red ring.
		}
		Block: {
			NoOfferingsList: "Offerings needed in your inventory: {0}."
			NoChalkCount: Draw the diagram first: {0} of {1} chalk marks (mirrored).
			NoChalk: Not enough chalk marks.
			WrongConditions: Wrong time or place for this rite.
			Cooldown: The sky is still settling. Try again in about {0} min.
			Disabled: Weather rites are turned off in the server settings.
			HostOnly: Only the host may start this rite.
		}
	}
}
Items: {
	ChalkItem: {
		DisplayName: Chalk
		Tooltip:
			'''
			Draws a rite diagram on the floor
			Each mark needs a mirrored partner across the rite core
			'''
	}
	RiteCandleItem: {
		DisplayName: Steadying Candle
		Tooltip: A mirrored pair of candles makes a rite more stable
	}
	RainBasinItem: {
		DisplayName: Rain Basin
		Tooltip: Pedestal of the rain-calling rite; place them in mirrored pairs
	}
}
Tiles: {
	RiteCandleTile.MapEntry: Steadying Candle
	RainBasinTile.MapEntry: Rain Basin
}
NPCs.DiscordWisp.DisplayName: Discord Wisp
Projectiles.RiteFlareProj.DisplayName: Rite Flare

// ===== zh-Hans =====
Ritual: {
	Node.BossNode: Boss 倒下的地方，灵气汇聚成了一个新节点。
	Hud: {
		Line: 灵气 {0}{1}  |  不谐 {2}  |  倾向 {3}  |  {4}
		Drained: "（灵枯）"
		Dense: "（浓）"
		NoNode: 附近没有节点
		Node: "节点：{0}，{1} 格"
	}
	Recipes: {
		MirrorVeil.Name: 镜光帷幕
		Rain: {
			Name: 祈雨
			Success: 仪式完成。云聚起来了：要下雨了。
		}
	}
	Rite: {
		Ok: 有
		No: 缺
		Preview: "{0}：{1} 左 {2} 右 {3}（每边 ≥ {4}） | 粉笔 {5}/{6} | 烛台 {7} | 不稳定 {8} | 天时 {9} | 地利 {10}"
		UnstableParts: 法阵不稳（不稳定度 {0}）：可能出失衡事件，处理不好仪式会失败。
		NeedPedestalsOf: "{0}：左 {1}、右 {2}；每边至少 {3} 个，以阵心为轴左右镜像。"
		TendNoMana: 魔力不够，稳不住基座（要 {0}）。
		ImbalanceLevel: 失衡！（{0}/{1}）
		Steadied: 法阵稳住了。
		Event: {
			Pedestal: 一个基座闪红了！10 秒内右键它（{0} 魔力）。
			Mobs: 不谐小怪从法阵里冒出来了！12 秒内打掉。
			Flare: 法阵一角要跳火了！离开红圈。
		}
		Block: {
			NoOfferingsList: 背包里要有祭品：{0}。
			NoChalkCount: 先用粉笔画好法阵：{0}/{1} 个粉笔印（要镜像）。
			NoChalk: 粉笔印不够。
			WrongConditions: 这个仪式时间或地点不对。
			Cooldown: 天象还没平息。约 {0} 分钟后再试。
			Disabled: 服务器设置关掉了天象仪式。
			HostOnly: 只有房主能开始这个仪式。
		}
	}
}
Items: {
	ChalkItem: {
		DisplayName: 粉笔
		Tooltip:
			'''
			在地上画秘仪法阵图
			每个粉笔印都要在阵心另一侧有镜像
			'''
	}
	RiteCandleItem: {
		DisplayName: 稳定烛台
		Tooltip: 左右镜像成对摆放，让仪式更稳
	}
	RainBasinItem: {
		DisplayName: 雨盆基座
		Tooltip: 祈雨仪式的基座，左右成对镜像摆放
	}
}
Tiles: {
	RiteCandleTile.MapEntry: 稳定烛台
	RainBasinTile.MapEntry: 雨盆基座
}
NPCs.DiscordWisp.DisplayName: 不谐小怪
Projectiles.RiteFlareProj.DisplayName: 跳火
```

改已有键：

| 键 | 新的中文 / 英文 |
|---|---|
| `Items.RiteCoreItem.Tooltip` | 秘仪的中心 / 手持晶体右键放入阵核；右键查看法阵并开始仪式；Shift + 右键取回晶体 —— The heart of a rite / Right-click with a crystal to set the core; right-click to check the diagram and start; Shift + right-click to take the crystal back |
| `Ritual.Rite.Block.NoOfferings`、`Ritual.Rite.Unstable`、`Ritual.Rite.NeedPedestals` | 不再使用，可删（被 `NoOfferingsList`、`UnstableParts`、`NeedPedestalsOf` 取代） |

## 4. 编译结果

在 worktree 里 `dotnet build`（原文末几行）：

```
  Loading pre-compiled c.dll from ArcaneResonance.dll
  Packaging: c

已成功生成。
    0 个警告
    0 个错误

已用时间 00:00:01.44
```

注意：worktree 末级目录叫 `c`，tML 按目录名打包，生成了 `Mods\c.tmod`，并把 `"c"` 加进了 `Mods\enabled.json`。我已删掉 `c.tmod`，并只从 `enabled.json` 去掉了 `"c"` 这一项。`enabled.json` 里还有一项 `"a1"`、`Mods` 里有 `a1.tmod`，不是本条目产生的，没动。以后各组的 worktree 末级目录最好叫 `ArcaneResonance`（plan-review 2.3）。

所有新建和改过的 `.cs` / `.md`：UTF-8 无 BOM、CRLF、裸 LF 为 0。

## 5. 手测步骤

前提：合进 main 并做完第 3 节集成后，在主目录编译。设置 → 模组配置 → "奥术共鸣 - 世界与平衡" 打开"调试工具"，徒手合成奥术调试器。先用调试器"解锁全部 M1 研究"和"给竖切全套物品"。粉笔：石块 1＋凝胶 1 在工作台合 10 个；烛台：火把 1＋石块 2；雨盆：石块 5＋瓶装水 1（要研究祈雨）。

**灵气与节点**

1. 新建小世界进游戏。手持粉笔，屏幕上方出现一行：灵气、不谐、倾向、最近节点。
2. ★ 在地下或地表四处走：能看到节点（竖立的小法阵＋光核＋环绕光点）。走到节点旁，HUD 显示"节点：X，N 格"，灵气比别处高。
3. 用调试器"灵气设为 600"：HUD 立刻 600，过几分钟还是 600。
4. ★ 打完克眼（或任何 Boss）：聊天栏"Boss 倒下的地方，灵气汇聚成了一个新节点"，那里出现节点。

**镜光帷幕（粉笔、烛台、失衡事件）**

5. 地表夜晚：放阵心，左右各 2 个镜面基座镜像放好。手持火·律晶体右键阵心放入阵核。
6. 不放粉笔，背包放好玻璃 20、夜焰花 3，右键阵心：先出一行预览，然后提示"先用粉笔画好法阵：0/4"。
7. 在阵心左右地面各画 2 个粉笔印（左右镜像），再右键：预览里粉笔 4/4、不稳定 0，仪式开始。HUD 灵气降 100、不谐升 20。
8. ★ 想看失衡事件：再来一次，故意在一侧多画 2～3 个不对称的粉笔印（不稳定 2～3）。仪式中会出：
   - ★ 基座闪红：红圈＋红光柱、聊天栏提示。10 秒内走过去右键它，扣 20 魔力，提示"法阵稳住了"。不管它就"失衡！（1/3）"。
   - ★ 冒小怪：阵两边出 2 只紫色小怪，12 秒内打掉。
   - ★ 跳火：阵上出红色预警圈，越缩越紧，1.5 秒后跳火。站在圈里会掉血并失衡 +1。
   - ★ 所有事件特效都在怪和敌弹后面，怪和敌弹看得清。
9. 3 档失衡：失败，返还一半祭品，阵核还在；HUD 不谐 +150。站着等几分钟，不谐慢慢回落。
10. 在阵心左右镜像各放 1 个稳定烛台：预览里不稳定 −1。
11. 白天做：预览"天时 缺"，仍能开始，得到残印（灰色光柱，悬停"残印：没有克制效果"）。

**祈雨**

12. 地表、没下雨：放阵心，左右各 1 个雨盆基座镜像，地上镜像画 4 个粉笔印。背包放瓶装水 5、幌菊 2，右键阵心开始。
13. ★ 蓝色法阵（双环＋六芒星）慢慢成形，有雨滴落进阵里。20 秒后蓝色光柱，聊天栏"要下雨了"，开始下雨。
14. ★ 马上再做一次：提示"天象还没平息，约 N 分钟后再试"。
15. 下雨时做：提示"时间或地点不对"。设置关掉"天象仪式"再做：提示"服务器设置关掉了天象仪式"。

**存档与设置**

16. ★ 仪式进行到一半时存档退出，重进：仪式停了，祭品掉在阵心旁，阵核还在。
17. ★ 设置"不谐地"选"关"（集成后改成"不谐"关）：再开秘仪，HUD 不谐不再上升，不再刷不谐小怪。
18. ★ 用 M1-1 时的旧存档进：灵气照常，节点会补生成。
19. ★ 自己开服再进：两个人都能看到法阵、事件特效和节点；另一个人也能右键闪红的基座稳住它；HUD 数字跟着变（远处的格最多 10 秒内更新）。
20. 特效档位改"低"：法阵和节点的粒子变少。

## 6. 没做或简化的事

- 没进游戏、没联机测。TE 同步、事件、HUD、节点只有编译保证。
- 不谐的设置开关借用"不谐地 = 关"，专用开关见 3.1。
- 不谐地（方块转化）、不谐潮、灵脉、占卜叉、调律塔：M2 以后，没做。
- 节点没有灵脉，也还不是"地利"条件；节点生成在第一个世界 tick 做，没走 `ModifyWorldGenTasks`（新世界效果一样）。
- 祭品仍从背包扣，不放在基座上。
- 跳火只在"爆的那一刻圈里有人"时加失衡，用的是服务器看到的玩家位置。
- 进行中的仪式不续跑，只返还祭品。
- 法阵"形"只由基座类型决定（镜面＝镜像、雨盆＝唤引），没有按粉笔图形判形。
- 祈雨的研究笔记要 A 组做（3.3）。
- 重山印秘仪不在本条目。
- 没测大世界里 `AuraFlow` 每 5 秒一步的耗时（大世界约 2 万格，两遍整数运算）。
