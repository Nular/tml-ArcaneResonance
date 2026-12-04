# M5 T1-A 美术报告（分支 `m5/a`，基线 6b18577，前缀 `M5-A：`）

不进游戏、不编译、没改任何 `.cs`、`.hjson`。**1 倍观感未验**：所有图只在对比图里看过（天空底、夜晚底，1 倍和 2 倍），没有在游戏里看过。

## 1 做了什么

1. **审计**：`docs/dev/m5/art-audit.md`。M4 的 59 张都已接线（或已并入）；359 字节副本只有 `BindDebuff`、`AnchorDebuff`（及原件 `DomainDebuff`）。
2. **重画并替换进 `Content/`（同名同尺寸，7 张，plan 4.1 的 1–7）**：`BindDebuff`、`AnchorDebuff`、`LeyPliers`、`GenericMirrorSigil`、`PillarNebulaSigil`、`EmberNebula`、`UltNebulaProj`。
3. **追加 5 张，暂存在 `docs/art/m5/new/`，未接线**（plan 4.3 默认追加，不超过 6 张）：`CelestialDraughtBuff`、`SunfallGlyphItem`、`StarshatterGlyphItem`、`NebulaFallGlyphItem`、`StarfallGlyphItem`。要改 `.cs` 才用得上（第 4 节）。
4. **参考**：`docs/art/m5/refs.md`（每张一节：参考、比例表、配色、自检结论）。
5. **清单**：`docs/art/m5/manifest.md`。**对比图**：`docs/art/preview/m5-full.png`（新旧并排；2 倍与 1 倍；天空底与夜晚底；末尾附原版同类图，非本 mod 的图）。
6. **脚本**：新增 `tools/art/m5_art.py`（画图与 `--install`）、`tools/art/m5_view.py`（工作图与对比图）。没动旧 `.py`。

## 2 pixel-guide 第 6 节自检表（逐条）

自带 lint（`check()`）：7 张替换图和 5 张追加图都通过：alpha 只有 0/255，2×2 网格 0 断裂。纯黑只出现在 Buff 黑框（BindDebuff、AnchorDebuff、CelestialDraughtBuff）。

| 条目 | 结果 |
|---|---|
| 尺寸和代码一致 | 7 张替换图尺寸与旧图相同（32×32、32×32、40×28、30×30、30×30、26×26、40×40）；追加图 32×32 对应 `Item.width/height = 32` |
| 2×2 网格、alpha 0/255 | 通过 |
| 颜色数 ≤ 20 | 6–15 色 |
| 描边不是纯黑（Buff 外框除外） | 通过；Buff 里符号外圈用材质最暗色 |
| 光从左上，3–5 级明度，没有枕形 | 钳、镜、秘印、锚、锁、Buff 符号：通过。**例外**：`EmberNebula`、`PillarNebulaSigil`、`UltNebulaProj` 是按"离边缘深度"分层的云团（外暗内亮）。原因：星云坠弹体由代码旋转、不染色，没有固定光向；余烬与秘印的云团跟弹体同一画法。这是对规则 7 的有意例外 |
| 1 倍下认得出，只有一个焦点 | 对比图里看过：钳（钳尖青晶）、镜（镜面斜光）、锚、云团（亮核）认得出；锁带链 1 倍偏像网格（见第 3 节） |
| 没有孤立单点，斜线台阶规律 | 云团里的星点是有意的单点（星）；其余通过 |
| 天空、洞穴、夜晚三种底都读得清 | 只看了天空和夜晚两种，没有做洞穴底 |
| 代码染色的图只用灰阶 | 这 7 张都不染色（`UltNebulaProj` 是不染色白绘） |
| 和 2–3 张原版同类图并排不突兀 | 对比图末尾有原版 `Frozen`、`Wire_Cutter`、`Magic_Mirror`、`Nebula_Blaze`、`Nebula_Fragment`、`Heartreach`；颜色数与描边写法同级 |

## 3 最不满意的 2 张

1. `BindDebuff`：锁带链，1 倍下链带偏像网格，不够像"链子"。试过两版（横带、X 形交叉），X 形更乱，退回横带。
2. `GenericMirrorSigil`：1 倍下偏像一颗宝珠，手柄只有 1 像素宽，没有手镜的轮廓。改过一版（深蓝底，银框，2 条斜光），已比旧图的"一团白"好，但没做到理想。

另：`UltNebulaProj` 的轮廓尝试了 5 次（风车、圆组合、旧轮廓重上色），超过每张 3 轮的上限，最后一版沿用旧图的四瓣轮廓并重新分层。

## 4 需集成（要改 `.cs`，A 组不改）

1. **天穹药剂 Buff 图标**：把 `docs/art/m5/new/CelestialDraughtBuff.png` 复制到 `Content/Potions2/CelestialDraughtBuff.png`；`Content/Potions2/M4Potions.cs:56` 的 `Texture` 改成 `"ArcaneResonance/Content/Potions2/CelestialDraughtBuff"`，并删掉 55 行的 shortcut 注释。
2. **终极字形物品图**：四张复制到 `Content/Glyphs/<类名>.png`（`SunfallGlyphItem`、`StarshatterGlyphItem`、`NebulaFallGlyphItem`、`StarfallGlyphItem`，32×32）。`Content/Glyphs/UltimateItems.cs` 里：删掉 22–23 行的 `Texture` 重写（让它走类名同名图）；`PreDrawInInventory/InWorld` 现在经 `DrawRune`（63 行 `return false`）只画符文和光晕，要显示石板就让它改成先画光晕、返回 `true`（石板由引擎画），或在石板上叠小一号的符文。具体由集成者定。
3. `Content/UI/PillarSpreadPage.png`：A 没动，B 组复制。

## 5 手测怎么看（我没法进游戏）

| 图 | 在哪看 | 看什么 | 最早可测进度 | ★ |
|---|---|---|---|---|
| `BindDebuff`、`AnchorDebuff` | 封锁、锚定两个秘仪生效时，怪身上的 Buff 图标 | 1 倍下认得出是锁、是锚；与旁边原版 Buff 同样大小不突兀 | 以集成者手测清单为准（未核）；秘仪解锁后即可 | ★ |
| `GenericMirrorSigil`、`PillarNebulaSigil` | 背包里的秘印物品 | 镜：蓝色镜面与银框分得开；星云：与日耀、星旋、星尘三枚分得开 | 通用镜像：秘仪解锁后；四柱：月前（柱事件之后）| ★ |
| `EmberNebula` | 四柱共振余烬栏 | 与另三枚余烬分得开 | 打倒星云柱之后 | |
| `LeyPliers` | 背包里的移脉钳 | 一眼是"钳"，钳尖有青光 | M4 节点系统开放后 | ★ |
| `UltNebulaProj` | 星云坠终极放出时 | 旋转时形状不闪；放大时像素不发糊；与另三个终极弹体分得开 | 月前之后，终极字形解锁后 | ★ |
| 暂存的 5 张 | 接线后 | 同上 | 接线后 | |

## 6 shortcut 清单

1. 钳、镜、锁、锚、Buff、物品的底板用 `m4_lib` 现成的 `medallion()`、`debuff()`；终极字形物品的石板框用循环生成，符号手画。
2. 云团（`EmberNebula`、`PillarNebulaSigil`、`UltNebulaProj`、`NebulaFallGlyphItem`）的轮廓手写，分层用 `cloud()` 按边缘深度自动着色，再手放漩涡线、核和星点。上限：旋转或圆章里没问题；换成有固定光向的位置要重画。
3. 没做洞穴底的对比。
4. 钳子的参考是原版 `Wire_Cutter` 和文字资料，没有找到可取尺寸的真实钳子照片。
5. 参考图在 `tools/art/refs/`（本机，`.gitignore` 已排除，不入库，不再分发）。

## 7 建议（没做）

- `DomainDebuff`（灰色同心圈）如果用户觉得太素，可以重画成"领域"主题。
- `GenericMirrorSigil` 若 1 倍下仍像宝珠，可把镜面改成椭圆竖放、手柄加到 2 像素宽，换成 M5 的第二轮。

## 8 复现

```
python tools/art/m5_art.py --install      # 画 12 张，并把 7 张替换图复制进 Content/
python tools/art/m5_view.py full          # docs/art/preview/m5-full.png
python tools/art/m5_view.py work 名字 --ref 原版名   # docs/art/m5/_work.png 工作图
```

量原版图的片段：用 `tools/art/analyze_refs.py` 的方法（`grid2`、`outline`），再数不透明像素的包围盒与颜色数（见 `refs.md` 第一张表）。
