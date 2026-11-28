# M1-6 新物品美术报告

日期：2026-11-29。按 `docs/art/pixel-guide.md` 和 `tools/art/` 重画了 `docs/dev/m1/m1-4-integrate.md`"新物品清单"里的 24 张占位图。只改了这些 png、`docs/art/`、`tools/art/`。没改 `.cs` 和 hjson。重山印新增的图不在本轮。

## 结果

- 24 张全部重画。尺寸、物块帧大小（16 px + 2 px 间隔）和帧布局都没变，代码不用改。
- 前后对比图：`docs/art/preview/before-after-2.png`。底部是由代码染色的两张图（GlyphBoltProj、HexCell）在 4 种颜色下的样子。
- 提交：`7a10c32`（M1-6：重画 R3 新增的 24 张占位图）。没有 push。
- `dotnet build`：已成功生成，0 个错误，0 个 CS 警告。这次打包也跑通了（游戏没开）。

## 改了哪些图

| 组 | 贴图 | 尺寸 px | 新画法 |
|---|---|---|---|
| A1 | `Content/Research/ArcaneCodex.png` | 28×30 | 紫色法术书，斜放成菱形，书页露在左下，封面是金色的眼 |
| A1 | `Content/Research/HexCell.png` | 40×46 | 尖顶六角格，只用灰阶（UI 会染色），左上亮边、右下暗边 |
| A2 | `Content/Glyphs/GlyphBook.png` | 28×30 | 蓝色法术书，封面是金色字形 |
| A2 | `Content/Glyphs/GlyphBoltProj.png` | 16×16 | 朝右的小晶片，白芯，只用灰阶（代码按魔素染色、发光） |
| A2 | `Content/Glyphs/GlyphChill.png` | 32×32 | 原版 Buff 格式的黑框，冰蓝渐变底，八臂霜花 |
| B | `Content/Alchemy/MossbellSeeds.png` | 20×20 | 两粒绿种子（和余烬花种子同形） |
| B | `Content/Alchemy/Mossbell.png` | 24×26 | 学原版 Moonglow：细茎无描边，弯钩上挂一只淡绿发光铃 |
| B | `Content/Alchemy/MossbellTile.png` | 54×18（3 阶） | 嫩芽 / 花苞 / 挂铃 |
| B | `Content/Alchemy/RainlilySeeds.png` | 20×20 | 两粒蓝种子 |
| B | `Content/Alchemy/Rainlily.png` | 24×26 | 蓝白三瓣百合，黄色花心，宽叶 |
| B | `Content/Alchemy/RainlilyTile.png` | 54×18（3 阶） | 嫩芽 / 蓝色花苞 / 开花 |
| B | `Content/Alchemy/ClayCrucibleItem.png` | 28×24 | 陶土锅，口沿受光，紫色药液 |
| B | `Content/Alchemy/ClayCrucibleTile.png` | 36×36（2×2 帧） | 同上，带两只短脚。上方留空，泡泡由代码画 |
| B | `Content/Alchemy/FireOrderDraught.png` | 20×26 | 软木塞、玻璃瓶颈、金箍，火橙色药液 |
| B | `Content/Alchemy/MossTonic.png` | 20×26 | 同一瓶形，绿色药液 |
| B | `Content/Alchemy/RainDraught.png` | 20×26 | 同一瓶形，蓝色药液 |
| C | `Content/Ritual/ChalkItem.png` | 20×20 | 斜放的白粉笔 |
| C | `Content/Ritual/ChalkTile.png` | 54×18（3 样式） | 地上的一道粉笔线，加三种符号（圈、三角、叉），不描边 |
| C | `Content/Ritual/RiteCandleItem.png` | 16×20 | 黄铜烛台上的白蜡烛 |
| C | `Content/Ritual/RiteCandleTile.png` | 18×18（1 帧） | 同上，矮一些 |
| C | `Content/Ritual/RainBasinItem.png` | 16×30 | 石柱托着一盆水，和镜面基座同一结构 |
| C | `Content/Ritual/RainBasinTile.png` | 18×36（1×2 帧） | 同上 |
| C | `Content/Ritual/RiteFlareProj.png` | 16×16 | 实心小火球，深色描边（后备贴图，主体由图元画） |
| C | `Content/World/DiscordWisp.png` | 24×24（1 帧） | 紫色火焰小灵，一只白眼，带短尾 |

检查：全部 2×2 网格无断裂，alpha 只有 0/255，每张 4–15 色。物品描边不用纯黑（只有 GlyphChill 的 Buff 外框按原版用纯黑）。

## "炫但不挡怪和敌弹"怎么落实

- 法术弹体 `GlyphBoltProj` 贴图只有 8×8 美术像素的实心晶片，不画光晕。光晕和拖尾由代码画，并受 `FxSafety` 限制。
- 敌弹 `RiteFlareProj` 是实心热色加深色描边，任何背景下都看得清。
- `DiscordWisp` 有一圈深紫描边，压在代码画的紫色光晕上也看得清轮廓。

## 参考和方法

- 照 `docs/art/pixel-guide.md` 走：先看原版，再写字符网格，然后渲染，和原版并排看，每轮修最严重的一处。
- 本轮新对比的原版图：Healing/Mana/Ironskin Potion、Candle、Water Candle、Book、Water Bolt、Cauldron、Clay Pot、Moonglow、Waterleaf、Blinkroot、Shiverthorn 及其种子、Chilled、Frostburn。这些图只放在本地，`tools/art/.gitignore` 把 `refs*/` 排除在外，不入库。
- 苔铃改了两轮：第一版加了深色描边，看起来很重。原版草药没有描边，所以改成细茎无描边的画法。
- `docs/art/pixel-guide.md` 新增第 13–17 条（草药、书、药剂、弹体和敌弹、敌怪）和本轮新加的色阶。

## 工具

- `tools/art/sprites2.py`：本轮 24 张图的网格和导出。`python tools/art/sprites2.py [名字]`。
- `tools/art/before_after.py 2`：生成本轮前后对比图。`tools/art/before2/` 是旧占位图的拷贝。
- `tools/art/fetch_refs.py 名字...`：下载指定的原版参考图。

## 未做与风险

- 没进游戏看。物块的拼接、光照，还有弹体被染色、旋转后的效果，都没有亲眼确认。
- HexCell 改成了实心面加斜面。如果 UI 原本只想要一个空心框，在面板上可能显得太亮，要在游戏里看一眼。
