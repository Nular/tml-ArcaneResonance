# M1-1 竖切报告

> 条目：M1 竖切（接口桩＋每模块 1 个最小件，镜光帷幕秘仪克眼）。依据：`docs/dev/m1/plan-review.md` 一、三、五、六节；`docs/design/chosen-design.md` 4、5.3、6.3、10 节。
> 分支 main，代码提交 `82bcfc4`（"M1-1：竖切（接口桩、调试器、扫描→笔记→夜焰花→晶体→镜光帷幕秘仪→克眼克制）"），本报告单独一个提交。
> tML 1.4.4.9。没进游戏，只有编译结果。贴图全是占位图（纯色几何，`tools/gen_placeholders.py` 生成）。

## 1. 改动文件

### 第 1 步：接口桩（Common/）

| 文件 | 内容 | 评审项 |
|---|---|---|
| `Common/Data/CrystalData.cs` | 带数据的晶体：魔素 1-2 个、品质 0-100、阶 1-3；存档按魔素名，网络 4 字节；`==` 全等才堆叠 | 1.2 |
| `Common/Research/ResearchIds.cs` | M1 全部解锁 ID 常量表（21 个，标了 [slice] 的 4 个本次用到）＋ `ResearchIds.M1` 数组 | 1.3、4.4 |
| `Common/Research/ResearchConditions.cs` | 配方条件 `Unlocked(id)`、`DebugTools` | 1.3 |
| `Common/Players/ArcanePlayer.cs` | `IsUnlocked(id)` / `Unlock(id)`；解锁表自动同步到服务器（`SyncPlayer` + `SendClientChanges`），服务器只收"报自己"的包 | 1.3、6.1 |
| `Common/Net/ArcaneNet.cs` | 改成**各模块自注册**：`Register<TEnum>(id, 接收方, 处理函数)`，任何 byte 枚举都行；撞号加载时抛异常并报两个名字；`IsAuthority` | 1.4 |
| `Common/Net/MessageTable.cs` | **删除**（不再有共享分发表） | 1.4 |
| `Common/Net/ArcaneMessageType.cs` | 核心段新增 `DebugAction = 3`、`PlayerResearch = 4` | |
| `Common/Save/ArcaneSave.cs` | 存档小工具：每模块一个子标签，键带前缀（`core.` / `a.` / `b.` / `c.`），子标签自带 `ver`，旧版走迁移，新版尽量读；兼容 M1-0 的旧布局 | 6.3 |
| `Common/Aura/AuraSystem.cs` | 存档改用 `ArcaneSave`（键 `core.aura`）；没有存档数据时在第一个世界 tick 补生成；消息自注册；客户端走远自动补要区域；新增 `GetDissonance` / `AddDissonance` | 6.3 |
| `Common/Aura/AuraSeeder.cs` | 按方块生成灵气格：地下 +80、地狱 +150、岩浆最多 +300；倾向取岩浆=火、水=水、蜂蜜/植物=生、实心=土、云=风里最多的 | 6.3 |
| `Common/Configs/ArcaneServerConfig.cs` | 新增 `DebugTools`（默认关，房主才能改） | 3.3 |
| `Common/Fx/FxSystem.cs` | 新增事件 `FxSystem.DrawWorldBehindNPCs`：没有弹幕的世界特效画在 NPC 后面 | 6.7 |
| `Content/Debug/ArcaneDebugger.cs` | 奥术调试器（见 3.1） | 3.3 |
| `ArcaneResonance.cs` | 只剩 `HandlePacket` 和卸载 | |

### 第 2 步：每模块 1 个最小件（Content/）

| 模块 | 文件 | 最小件 |
|---|---|---|
| A 研究 | `Content/Research/ObservationPrism.cs` | 观测棱镜：对准 15 格内**放好的火把**使用，第一次给 火 4、律 4 |
| A 研究 | `Content/Research/ResearchData.cs` | 扫描表（1 种）、笔记表（1 张"镜"：花 火 3 律 3，解锁夜焰花、晶种、镜像法阵图、镜光帷幕） |
| A 研究 | `Content/Research/ResearchTable.cs`、`ResearchUI.cs` | 研究桌（3x2）＋最简面板：笔记文字、花费（够绿不够红）、"研究"按钮 |
| B 炼金 | `Content/Alchemy/Emberbloom.cs` | 夜焰花：种子（橡实＋火把 ×3，需研究）、3 阶生长（服务器 `RandomUpdate`）、成熟发微光、掉 1-2 朵花＋种子 |
| B 炼金 | `Content/Alchemy/Crystals.cs`、`ArcaneCrystal.cs` | 晶种（玻璃 ×5＋铁锭，熔炉，需研究）→ 晶簇 TE 按所在灵气格长成 → 奥术晶体（带 `CrystalData`，按颜色染色） |
| C 仪式 | `Content/Ritual/RiteCore.cs` | 阵心（2x2，TE）、镜面基座（1x2）；构建进度、失衡、成功 / 失败只在服务器跑 |
| C 仪式 | `Content/Ritual/RiteDiagram.cs` | 镜光帷幕的法阵扫描、对称检查、天时地利、祭品 |
| C 仪式 | `Content/Ritual/RitualMsg.cs`、`RitualNet.cs` | C 组消息枚举（128-135）和请求 / 校验 / 退还 |
| C 仪式 | `Content/Ritual/RiteFx.cs` | 进行中秘仪的大法阵、基座光线、升起的光柱、失衡红闪、成功光柱 |
| 秘印 | `Content/Ritual/Signatures.cs` | 形（6 种）、`SigilData`、Boss 签名表（只有克眼：律·火，镜像形，15 秒） |
| 秘印 | `Content/Ritual/MirrorVeilSigil.cs`、`MirrorVeilProj.cs` | 镜光帷幕秘印＋12 秒旋转镜幕 |
| 秘印 | `Content/Ritual/SigilSystem.cs` | 服务器判定：每场每人 1 枚、全队上限、克制不叠、适应、难度缩放 |
| 克制 | `Content/Ritual/MirrorGlare.cs` | 镜光眩目 debuff ＋ 克眼 AI 钩子 |
| 共用 | `Localization/*/Mods.ArcaneResonance.hjson` | 以上全部中英文本 |
| 共用 | `docs/dev/conventions.md` | 目录表、存档写法、消息自注册样板、解锁/晶体用法、世界特效钩子 |
| 共用 | `tools/gen_placeholders.py` 和 16 张 `.png` | 占位图 |

## 2. 接口用法

```csharp
// 研究解锁（A 写，B/C 读）
bool ok = player.Arcane().IsUnlocked(ResearchIds.HerbEmberbloom);
player.Arcane().Unlock(ResearchIds.GlyphBolt);          // 只在本地玩家调用；自动同步服务器
CreateRecipe().AddCondition(ResearchConditions.Unlocked(ResearchIds.CrystalSeed));

// 晶体数据（B 写，A/C 读）
var data = new CrystalData(AspectRegistry.Fire, AspectRegistry.Order, quality: 80, tier: 3); // 魔素顺序无所谓
var item = new Item(ModContent.ItemType<ArcaneCrystal>());
((ArcaneCrystal)item.ModItem).SetData(data);
int hits = data.CountMatches(new[] { AspectRegistry.Order, AspectRegistry.Fire }); // 2

// 存档
ArcaneSave.Write(tag, "b.garden", 1, t => t["plots"] = plots);
ArcaneSave.Read(tag, "b.garden", 1, t => plots = ..., migrate: (t, from) => true);

// 消息（自己组的枚举、自己的 ModSystem.OnModLoad）
public enum AlchemyMsg : byte { CrucibleBrew = 80 }
ArcaneNet.Register(AlchemyMsg.CrucibleBrew, NetReceiver.Server, HandleBrew);
ModPacket p = ArcaneNet.Start(AlchemyMsg.CrucibleBrew); p.Write(...); p.Send();

// 灵气
Point cell = AuraGrid.CellOfTile(i, j);
int aura = AuraSystem.GetAura(cell.X, cell.Y);
AuraSystem.AddDissonance(cell.X, cell.Y, 150);          // 只在服务器 / 单机生效

// 世界特效（客户端）
FxSystem.DrawWorldBehindNPCs += MyDraw;                  // Load 里 if (!Main.dedServ)
```

单机和联机走同一段服务器代码：客户端函数在单机里直接调用服务器函数（样板：`RitualNet.Send`、`SigilSystem.RequestCast`）。

### 2.1 晶体长成规则（竖切版）

| 项 | 规则 |
|---|---|
| 速度 | 每秒 +（所在格灵气 / 10），每阶 6000；灵气 600 约 100 秒一阶，1 阶 → 3 阶约 200 秒；灵气 < 50 停长 |
| 魔素 A | 4 格内有岩浆 = 火，水 = 水，蜂蜜 = 生；都没有就取格的倾向；再没有 = 土 |
| 魔素 B | 格灵气 ≥ 400 时加"律"（"浓灵气沉成秩序"） |
| 品质 | 每次升阶时格灵气的平均 / 10 |
| 掉落 | 1 阶（幼苗）掉回晶种；2、3 阶掉带数据的晶体 |

所以"岩浆边、灵气 ≥ 400"正好长出设计要的**火·律晶**。这条"灵气 ≥ 400 → 律"是我为竖切定的简化规则，B 组可以换。

### 2.2 镜光帷幕秘仪（竖切版）

| 部件 | 设计（5.3） | 竖切 |
|---|---|---|
| 阵核 | 律·火复合晶 | 任何晶体都能开仪式；秘印带上阵核的魔素，**只有火·律**能克制克眼 |
| 祭品 | 玻璃 ×20、宝石 ×3、火·律药剂 | **玻璃 ×20、夜焰花 ×3**（没有坩埚，简化） |
| 法阵 | 地表左右对称两排镜面基座 | 阵心左右 12 格内、上下 3 行内，每边至少 2 个基座；基座 x 以阵心为轴镜像（左列 L-d ↔ 右列 L+1+d，同一行） |
| 天时 / 地利 | 夜晚 / 地表 | 同；不满足照样能做，但出**残印**（只有通用效果） |
| 维持 | 30-120 秒 | 30 秒；启动者离阵心 30 格外就暂停 |
| 失衡 | 每 15 秒事件 | 每 15 秒按"没有镜像的基座数 × 20%"掷骰加 1 档；3 档失败：返还一半祭品、阵核保留、本格不谐 +150 |
| 禁止 | 附近 50 格有 Boss 或事件 | 同 |

### 2.3 秘印与克制（服务器判定）

| 规则 | 做法 |
|---|---|
| 每场 Boss 战每人 1 枚 | 服务器记录；广播给客户端，客户端在 `CanUseItem` 先拦 |
| 全队克制次数 | ≤ 1 + 玩家数 / 2，最多 3 |
| 克制不叠 | Boss 身上已有这个 debuff 就不施加 |
| 适应 | debuff 结束后本场同一克制失效，其他克制时长 −50% |
| 难度 | 专家 ×0.8，大师 ×0.65；3 个魔素对上 ×1.3 |
| 匹配 | 形对上（镜像）且魔素对上 ≥ 2 个；残印永不克制 |
| 显示 | 克眼头顶飘字"镜光——你的冲锋看不清了！"＋金色爆散 |

**克眼实测（对照反编译的 1.4.4.9 `NPC.AI` aiStyle 4）**：二阶段 `ai[0]==3`；`ai[1]==1`（普通）或 `ai[1]==3`（专家连冲）时下一帧一次性设冲锋速度并转到 `ai[1]==2/4`，之后靠惯性飞。

- **冲锋速度 −30%：做到了。** 在 `ai[1]` 从 1→2 或 3→4 的那一帧把速度 ×0.7，只乘一次。
- **冲锋间多停 0.4 秒：做到了，没改 `ai[]`。** 冲锋待发时 `PreAI` 返回 false 24 帧（克眼减速漂着），原版 AI 只是晚 24 帧执行。

镜幕本体（通用效果）：身前 120° 弧形、半径 4 格、跟着鼠标转，12 秒。碰到的非 Boss 敌弹被吞掉（服务器 Kill，客户端只播光效）；碰到的敌人受伤＋着火；对 Boss 的伤害累计上限 6% 最大血量。画在 NPC 后面，所以怪物和所有弹幕都压在它上面；亮度过 `FxSafety.Intensity`（85% / 敌人在里面 60% / 队友减半），玻璃底只有 10%。

## 3. 给用户的手测步骤

### 3.1 调试器捷径

设置 → 模组配置 → "奥术共鸣 - 世界与平衡" → 最下面"调试工具"打开。然后 1 个土块徒手合成**奥术调试器**。右键换模式，左键执行：

| 模式 | 作用 |
|---|---|
| 每种魔素点 +20 | 跳过扫描 |
| 解锁全部 M1 研究 | 跳过研究桌 |
| 给一颗火·律晶体 | 跳过培育 |
| 把当前格灵气设为 600 | 测晶体生长 |
| 切换白天 / 夜晚 | 测天时、召克眼 |
| 切换下雨 | （本次没用到，留给祈雨） |
| 给一枚镜光帷幕秘印 | 直接打克眼 |
| 给竖切全套物品 | 棱镜、研究桌、种子 5、夜焰花 3、晶种 3、阵心、基座 4、玻璃 20、可疑眼球 |

### 3.2 从新档走一遍

1. 新建角色和小世界，进游戏。
2. 放一个火把。合成观测棱镜（玻璃 5＋铁/铅锭 2，工作台）。
3. 手持棱镜，鼠标指着火把，左键：聊天栏"扫描：火+4 律+4"，有一道光点线。★ 再扫一次提示"已经认识了"。
4. 合成研究桌（木材 15＋火把 3，工作台），放下，右键打开面板。
5. 面板花费显示绿色，点"研究"：聊天栏"研究完成"，人身上金色爆散。
6. 合成栏出现：夜焰花种子、晶种、阵心、镜面基座。
7. 种夜焰花：橡实＋火把 3 合成种子，种在草地上。长两阶要等很久（每阶平均约 9 分钟），成熟后开橙花、发微光，挖下得花。调试器"全套物品"可直接给 3 朵。
8. 去地下找岩浆边，在岩浆 4 格内的石块上放晶种。站在旁边用调试器"灵气 600"。鼠标悬停晶簇看"火·律 T1 xx%"。★ 约 200 秒后变成 3 阶，挖下得火·律晶体。
9. 回地表。放阵心；左右各放 2 个镜面基座，左右镜像（例：阵心左边第 3、5 格，右边对应第 3、5 格，同一高度）。
10. 手持火·律晶体右键阵心：晶体放进去，悬停显示"火·律"。
11. Shift + 右键阵心：晶体回到手里。再手持右键放回去。（可选：白天开始会提示"只能铸出残印"，得到的残印打克眼没有克制。）
12. 用调试器切到夜晚，背包放好玻璃 20、夜焰花 3，右键阵心：仪式开始。★ 地上出现扁平大法阵慢慢成形，基座到阵心有光线，中间光柱长高；人别走出 30 格。
13. 30 秒后：冲天光柱，聊天栏"秘仪完成"，得到镜光帷幕秘印（提示行"阵核：火·律"）。
14. 用可疑眼球召唤克眼，等它进二阶段（张嘴）。
15. 使用秘印：身前出现金色弧形镜幕跟着鼠标转。★ 克眼头顶飘字"镜光——你的冲锋看不清了！"。★ 二阶段冲锋明显变慢，每两次冲锋之间多停一下（约 0.4 秒）。
16. ★ 再用一枚秘印（调试器给）：提示"这场 Boss 战你已经放过一枚秘印了"，用不出来。
17. ★ 镜幕后面的敌弹（可以夜里在地表让恶魔眼/哥布林来）看得清，镜幕不挡怪物；碰到镜幕的敌弹消失并闪一下金光。
18. ★ 打完克眼（或让它跑掉），再用秘印：能用，说明"每场"已重置。
19. 改设置"特效档位"低 / 极致，再开一次仪式：粒子多少和圆的平滑度要变。
20. ★ **存档退出重进**：背包里的火·律晶体悬停提示还是"火·律、3 阶、品质 xx"，阵心里的晶体还在，地上的晶簇阶数还在。
21. ★ **自己开服再进**：主菜单"多人 → 开服"，进服后重走 8-15（用调试器捷径即可，调试工具设置在服务器上要打开）。要看：晶体放进阵心别人也能看到悬停；仪式进度和法阵大家都能看到；克制只施加一次，飘字所有人都看到。

## 4. 编译结果（原文末几行）

```
  Building: ArcaneResonance
  Edit and continue path: C:\Users\yuanu\Documents\My Games\Terraria\tModLoader\ModSources\ArcaneResonance\bin\Debug\net8.0\ArcaneResonance.pdb
  Loading pre-compiled ArcaneResonance.dll from ArcaneResonance.dll
  Packaging: ArcaneResonance

已成功生成。
    0 个警告
    0 个错误

已用时间 00:00:01.46
```

游戏没开，打包成功。两个 hjson 用 tML 自带的 Hjson 3.0.0 解析通过。49 个文本文件都是 UTF-8 无 BOM、CRLF、裸 LF 为 0。

## 5. 没做或简化的事

- 没进游戏、没联机测。克眼 AI 钩子、TE 同步、UI 只有编译保证。
- 研究桌没有六角连线小游戏，付魔素点就算研究完（M1 A1 做）；没有 TE 锁（个人研究用不到）。
- 扫描只有火把一种；同一种第二次不给点（设计是递减）。没有读条 1 秒。
- 夜焰花没有性状、月相、杂交；生长靠原版随机更新，较慢（每阶平均约 9 分钟）。
- 晶体"律"的来源是我定的简化规则（灵气 ≥ 400），设计里没写死。
- 祭品简化成玻璃 ×20＋夜焰花 ×3（没有坩埚和火·律药剂、宝石）。祭品从背包扣，不放在基座上。
- 没有粉笔；法阵只认镜面基座。失衡只是掷骰，没有"基座闪红 / 冒小怪 / 跳火"事件。
- 进行中的秘仪不存档：存档时正在构建的仪式重进后回到待机（阵核保留，祭品丢失）。
- 镜幕"反射敌弹"简化为"吞掉"：原版不同步弹幕的阵营翻转。以后由服务器生成友方复制弹再做反射。
- Boss 签名固定为默认（律·火），配置"Boss 签名随机"还没接上；只有克眼有签名。
- 秘印携带上限 3 枚没做。图录记录"对谁生效"没做。
- 克制只做了减速和多停，都在 4.9 节"减速"手段里；没改克眼的 `ai[]`。
- M1-0 的旧世界灵气是平的 200（那时没有补生成），读档后不会重新生成；新世界和没有本 mod 数据的世界会按方块生成。
- 敌弹描边、屏幕扭曲、震屏仍未实现（M1-0 遗留）。
- `docs/dev/m1/m1-0-foundation.md` 里写的 `MessageTable` 已删除，以本报告和 `conventions.md` 6.2 为准。
- `docs/dev/m1/plan-review.md` 不是本条目的文件，没动也没提交。
