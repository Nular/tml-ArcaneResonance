# M2-4 R1：镇渊钉竖切

> 条目：it_449d28ad。依据：`docs/dev/m2/plan.md` 第 3 节；`docs/design/chosen-design.md` 5.3（血肉之墙 —— 镇渊钉）、4.7、4.9。
> 没进游戏，只有编译结果。没 push。

## 1. 每步做了什么

| 步 | 内容 | 文件 |
|---|---|---|
| 1 | 固定笔记"锚"（`A.Note.Anchor`，网络号 8，追加在末尾）。花费火 4、土 4、律 4，锚点火 / 律 / 土。解锁锚定法阵图、镇渊钉秘仪。前置：打过克苏鲁之眼，或世界吞噬怪 / 克苏鲁之脑（`downedBoss1 \|\| downedBoss2`） | `Content/Research/ResearchData.cs`、`ResearchText.cs` |
| 2a | 地狱节点保底：世界生成时在地狱层（`maxTilesY-200` 往下到 `maxTilesY-40`）放至少 2 个火节点，左右各一个，强度 200-300。M1 生成的旧世界每次载入检查一次，缺了就补（受"旧存档补生成"开关控制） | `Content/World/AuraNodeSystem.cs` |
| 2b | 熔律晶：放在 M1"4 格内有岩浆＝火"之前判断。地狱层、脚下是狱石或灰烬 → 主魔素＝熔；8 格内有节点且格灵气 ≥ 600 → 第二魔素＝律（地表仍是 400）。不满足就只有熔 | `Content/Alchemy/Crystals.cs` |
| 3 | 镇渊铁桩（1×3，锚定形基座，狱石锭 2＋铁锭 5，铁砧，需研究锚定法阵图）。配方"镇渊钉"：阵核必须含熔，否则只出残印；每边 ≥ 1 根铁桩、粉笔 ≥ 4；祭品狱石锭 10、骨头 30、火·律药剂 1；满月夜；地狱；构建 45 秒；产出镇印。全部在本目录登记 | `Content/Ritual/Anchor/AbyssNailRite.cs` |
| 4 | 镇印＋镇渊带：成功后在阵心左右各 150 格、上下各 25 格生成镇渊带。任意 Boss（肉山的眼睛不算）中心进带时触发一次，持续 25 秒：带内敌人移动 −15%，带内玩家移动 +10%（镇印短时效果，不进 7.4 上限），之后镇印消失。镇印系统用 R0a 的 `WardSystem` | `AbyssNailRite.cs`、`Content/Ritual/Anchor/AbyssBand.cs`、`WardFx.cs` |
| 5 | 肉山签名火·土·律，锚定形，25 秒，固定不随机。触发时走 `SigilSystem.TryApplyCounter(..., CounterSource.Ward)`。熔·律阵核对上 3 个魔素，所以时长 ×1.3；专家 ×0.8、大师 ×0.65、全队次数、不叠、适应照 R0a 规则 | `Content/Ritual/Anchor/WallAnchor.cs`、`AbyssNailRite.cs` |
| 6 | 调试器新模式"镇渊钉全套材料"（第 16 个）。"召唤测试 Boss"轮到肉山时，在地狱里会在玩家背后 75 格召唤（朝玩家面向的方向走） | `Content/Debug/ArcaneDebugger.cs` |
| 7 | 文本用 `GetLocalization(key, () => "English")` 注册英文默认值，中文见第 4 节；占位图见第 6 节 | 各文件 |

### 1.1 肉山克制的依据（反编译 tML 1.4.4.9 `NPC.AI`，aiStyle 27）

- 嘴（`NPCID.WallofFlesh`）每帧都写 `velocity.X = ±speed`。
- `speed` 起步 1.5。血量低于 75% / 50% / 25% / 10% 时各加一档。专家模式加更多档，然后 ×1.35＋0.35。
- 这段 AI 在每一端都跑，只依赖同步过来的血量。
- 眼睛（aiStyle 28）跟着嘴走，所以只处理嘴。

做法：`PostAI` 里记下 debuff 第一帧时的 `|velocity.X|`，之后只把 `|velocity.X|` 往下压到这个值，从不往上抬。`ai[]` 和 `localAI[]` 只读不写。每一端用同样的血量算出同样的速度，所以不用额外发包。

### 1.2 偏离 plan.md 文件表的地方

plan.md 第 3 节规定每步只改表里的文件。下面 4 处改了表外的文件，每处只改一两行，原因如下：

| 文件 | 改了什么 | 为什么 |
|---|---|---|
| `Content/Research/ResearchUI.cs`、`ResearchTable.cs`、`Codex.cs` | "前置是否满足"改调 `ResearchNote.RequirementsMet` / `MissingText`（各 1-2 行） | 笔记原本只能写"先研究哪张笔记"，"锚"要的是"打过某个 Boss"。不改这三处，研究桌界面、服务器校验、图录都不知道这个条件，笔记要么永远开着，要么永远锁着 |
| `Content/Ritual/RiteCore.cs` | 阵心配方的研究条件加上锚定法阵图（1 行） | 只研究了"锚"、没研究"镜"或"山"的玩家做不出阵心，竖切走不通 |
| `Content/Ritual/RitualNet.cs` | 秘仪成功提示对 M2 配方取 `Recipes.{Key}.Success`（1 行） | 不改的话，镇渊钉成功会显示"镜光帷幕秘印出现了" |

### 1.3 设计没写死、我定的

| 项 | 定了什么 |
|---|---|
| 满月 | 要夜晚且 `moonPhase == 0` |
| 镇渊带高度 | 上下各 25 格（肉山画面高度至少 10 格，地狱通道一般在这个范围内） |
| 铁桩数量 | 每边 1 根（plan 手测写法） |
| 铁桩配方 | 狱石锭 2＋铁锭 5 |
| 签名随机 | 不给随机池，签名固定。它是门，手测要写死 |
| 带内减速 | 只扣这一帧的位移（`position -= velocity × 0.15`），不改速度，不会每帧越乘越慢 |
| 构建法阵 | `RiteFx.cs` 不在本轮文件表里，所以构建时地上仍是默认的镜像法阵；`WardFx` 在它上面叠画一个"铁框＋钉子"的锚定图形，钉子随进度往下钉 |

## 2. 改动文件

| 文件 | 新 / 改 |
|---|---|
| `Content/Ritual/Anchor/AbyssNailRite.cs` | 新：铁桩方块和物品、配方 / 基座 / 签名 / 镇印登记、镇印触发 |
| `Content/Ritual/Anchor/WallAnchor.cs` | 新：`AbyssNailDebuff`、肉山速度锁定、身上的锁链画面 |
| `Content/Ritual/Anchor/AbyssBand.cs` | 新：带内敌人减速、玩家加速 |
| `Content/Ritual/Anchor/WardFx.cs` | 新：镇渊带、锚定小法阵、触发光柱、构建叠加图形 |
| `Content/Ritual/Anchor/*.png` | 新：3 张占位图 |
| `tools/gen_m2_4_placeholders.py` | 新：占位图脚本，只写不存在的文件 |
| `Content/Research/ResearchData.cs` | 改：`ResearchNote` 加 `WorldGate`、`RequirementsMet`、`MissingText`；"锚"笔记 |
| `Content/Research/ResearchText.cs` | 改："锚"的名字、正文、前置说明 |
| `Content/Research/ResearchUI.cs`、`ResearchTable.cs`、`Codex.cs` | 改：前置检查（见 1.2） |
| `Content/World/AuraNodeSystem.cs` | 改：地狱节点保底 |
| `Content/Alchemy/Crystals.cs` | 改：熔律晶规则 |
| `Content/Ritual/RiteCore.cs`、`RitualNet.cs` | 改：见 1.2 |
| `Content/Debug/ArcaneDebugger.cs` | 改：全套材料模式、肉山反侧召唤 |

编码：15 个文本文件都是 UTF-8 无 BOM，和 HEAD 一致（HEAD 也都无 BOM；新文件无 BOM）。CRLF，裸 LF 0。

## 3. 特效（不挡怪和弹幕）

| 部分 | 画面 | 层 / 亮度 |
|---|---|---|
| 镇渊带（等待） | 地面一条长铁链纹，每 30 格一个扁平锚定小法阵（外环、刻度、方形、倒三角、符文），慢转，暗 | NPC 后；亮度 ×0.3 |
| 镇渊带（生效） | 链节滑动，法阵转快，带的上下边出现虚线，法阵边冒螺旋火星，沿带照亮 | NPC 后；亮度 ×0.85，再乘 `FxSafety.Intensity` |
| 触发 | 屏幕内每个小法阵升起一根光柱，冒火星，低沉一声 | NPC 后 |
| 构建 | 阵心上叠画铁框和倒三角，一道光像钉子一样随进度钉进地里 | NPC 后 |
| 肉山被钉住 | 墙上 3 条竖锁链（菱形光点）＋背面一个大符文，跟着墙画，不生成世界粒子 | 画在本体前，亮度 ≤ 30% |

- 粒子数走 `FxQuality.Particles`，圆周分段走 `FxQuality.Segments`，"低"档会少很多。
- 只画屏幕内的那一段，整条带 300 格不会全画。

## 4. 新文本键（集成时填进 hjson）

| 键 | English（已作默认值） | 中文 |
|---|---|---|
| `Research.Notes.Anchor.Name` | Anchor | 锚 |
| `Research.Notes.Anchor.Body` | The wall wants to keep moving. Nail it down in the depths, under a full moon, between iron piles. | 墙只想一直往前走。满月之夜，在深渊里、两根铁桩之间，把它钉住。 |
| `Research.Notes.Anchor.Gate` | defeat the Eye of Cthulhu, the Eater of Worlds or the Brain of Cthulhu | 打败克苏鲁之眼、世界吞噬怪或克苏鲁之脑 |
| `Ritual.Recipes.AbyssNail.Name` | Abyss Nail | 镇渊钉 |
| `Ritual.Recipes.AbyssNail.Success` | The nail is driven. The abyss band waits for the wall. | 钉子已经钉下。镇渊带在等那堵墙。 |
| `Ritual.AbyssNail.Triggered` | The abyss band locks! | 镇渊带锁住了！ |
| `Ritual.AbyssNail.CounterLine` | Nailed to the abyss - your rage stops growing! | 钉在深渊——你的怒火不再上涨！ |
| `Items.ArcaneDebugger.Modes.AbyssKit` | Give the Abyss Nail rite kit | 给镇渊钉秘仪全套材料 |
| `Items.AnchorPileItem.DisplayName` / `Tooltip` | （tML 自动） | 镇渊铁桩 / 锚定形秘仪（镇渊钉）的基座，左右成对镜像摆放 |
| `Tiles.AnchorPileTile.MapEntry` | （tML 自动） | 镇渊铁桩 |
| `Buffs.AbyssNailDebuff.DisplayName` / `Description` | （tML 自动） | 镇渊钉 / 越打越快的势头被钉住了 |

R0a 已经填过中英文的：`Research.Names.A_Note_Anchor`、`C_Diagram_Anchor`、`C_Arcanum_AbyssNail`。

## 5. 编译结果

`dotnet build --no-incremental`（提交 `3617eb4` 的内容）：

```
已成功生成。
    0 个警告
    0 个错误
```

## 6. 新占位图（给美术）

| 文件 | 尺寸 | 是什么 | 备注 |
|---|---|---|---|
| `Content/Ritual/Anchor/AnchorPileItem.png` | 16×48 | 镇渊铁桩（物品） | |
| `Content/Ritual/Anchor/AnchorPileTile.png` | 18×54 | 镇渊铁桩（1×3 方块） | 三帧竖排，16×16，间隔 2 px |
| `Content/Ritual/Anchor/AbyssNailDebuff.png` | 32×32 | 镇渊钉（Buff 图标） | |

plan.md 第 7 节 R1 行还列了"镇渊钉镇印图标（图录用）""镇渊带 Buff 图标""笔记'锚'图标"。现在的代码没用到它们（图录和研究桌没有图标位，镇渊带没有 Buff），所以没出占位图，等用到时再加。

## 7. 提交

| sha | 内容 |
|---|---|
| `3617eb4` | M2-4：镇渊钉竖切 |
| 本报告 | `3617eb4` 之后的下一个提交 |

## 8. 手测步骤

前提：关游戏重开。服务器设置打开"调试工具"。合成奥术调试器（泥土块 1），右键切模式，左键用。建议用专家以下难度的新世界。

### 调试器捷径（10 分钟内走完）

1. "解锁全部 M2 研究"。★ 合成栏出现阵心（没研究"镜"/"山"也有）和镇渊铁桩（狱石锭 2＋铁锭 5，铁砧）。
2. "镇渊钉全套材料"：拿到熔·律晶体、镇渊铁桩 2、阵心、粉笔 10、晶种 2、狱石锭 10、骨头 30、火·律药剂 1、向导巫毒娃娃。
3. 下到地狱，找一段平的通道。

### 构建

4. 阵心放在地上，左右各 1 根镇渊铁桩镜像摆好，左右镜像各画 2 个粉笔印。手持熔·律晶体右键阵心放入阵核。
5. 白天右键阵心：★ 预览"天时 缺"，提示只能铸出残印。先别开始。
6. "切换白天 / 夜晚"到夜里，"切换满月 / 新月"到满月（月相 0），再右键：★ 预览天时、地利都是"有"，扣掉祭品，开始构建。
7. ★ 构建时阵心上方除了法阵，还有一个铁框和倒三角，一道光像钉子一样一点点钉进地里。45 秒后提示"钉子已经钉下……"，阵核被用掉。不产出物品。
8. ★ 阵心左右的地面上出现一条长铁链纹和一串小锚法阵，暗暗的，慢慢转。走远再回来、存档重进，带都还在。

### 触发与克制

9. 站在带里，面朝带的另一头，用调试器"召唤测试 Boss"按到肉山（第 8 次），或者把向导巫毒娃娃扔进岩浆。用调试器召唤时，肉山出现在你背后约 75 格。
10. ★ 肉山中心进带时：聊天栏"镇渊带锁住了！"，屏幕内每个小法阵升起光柱；肉山头顶飘字"钉在深渊——你的怒火不再上涨！"；墙上出现 3 条竖锁链和一个大符文。
11. ★ 25 秒内（专家 ×0.8，大师 ×0.65，熔·律对上 3 个魔素再 ×1.3）：继续打肉山，血越少它也不再变快，速度停在触发那一刻。带内的小怪明显变慢，你在带里跑得快一点。
12. ★ 时间到后锁链消失，肉山重新按血量加速；镇渊带消失，不会再触发第二次。
13. ★ 墙、嘴、眼睛、激光和小怪都画在法阵和锁链纹上面，看得清。特效档位调到"低"，火星明显变少。

### 门不能绕过

14. ★ 重做一次，把阵核换成 M1 的火·律晶体（调试器"给一颗火·律晶体"）：仍能构建，但只出残印镇渊带（灰色）。肉山进带时有通用的减速 / 加速，但没有飘字，也不锁速度。

### 研究和培育（不走捷径时）

15. 新角色，没打过 Boss：研究桌里"锚"是灰的，提示"要先研究：打败克苏鲁之眼、世界吞噬怪或克苏鲁之脑"。打完克眼后能研究。
16. ★ 新世界进地狱：能找到至少 2 个灵气节点（左右各一个）。M1 的旧存档载入后，地狱里也会补上 2 个。
17. ★ 熔律晶：在节点 8 格内的狱石或灰烬上放晶种，调试器"灵气设为 600"，长成后悬停显示"熔·律"。离节点远或灵气不到 600 只有"熔"。普通地表照旧是 M1 的规则。

### 联机

18. ★ 开服务器，第二个客户端在镇渊带建好之后进服：能看到镇渊带。
19. 两人一起打肉山：触发、锁链、减速两边一致，肉山没有位置抖动或错位。

---

没查的：没进游戏、没联机测。肉山速度规则只按反编译代码推断。镇渊带的高度 50 格是估的，地狱通道特别高或特别矮时可能要调。
