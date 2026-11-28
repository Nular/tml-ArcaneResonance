# M1-7 重山印美术报告

日期：2026-11-29。按 `docs/art/pixel-guide.md` 重画了 `docs/dev/m1/m1-5-rite2.md` 第 6 节"新占位图"里的 4 张图。只改了这些 png、`docs/art/`、`tools/art/`。没改 `.cs` 和 hjson。

## 结果

- 4 张全部重画。尺寸和帧布局都没变，代码不用改。
- 前后对比图：`docs/art/preview/before-after-3.png`。
- 提交：`e1e06c2`（M1-7：重画重山印新增的 4 张占位图）。没有 push。
- `dotnet build`：已成功生成，0 个错误，打包也跑通了。

## 改了哪些图

| 贴图 | 尺寸 px | 新画法 |
|---|---|---|
| `Content/Ritual/MountainSealSigil.png` | 30×30 | 和镜光帷幕秘印同一款金圈护符。里面是深土色底，一座带雪顶的石山，山下一道水 |
| `Content/Ritual/MountainPressDebuff.png` | 32×32 | 原版 Buff 格式的黑框，土色渐变底，一块巨石往下压，下面一个金色向下箭头 |
| `Content/Ritual/StonePedestalItem.png` | 16×30 | 粗矮的石柱，顶上托着一块刻金符的土色岩块 |
| `Content/Ritual/StonePedestalTile.png` | 18×36（1×2 帧） | 同上，和镜面基座、雨盆基座同一结构 |

检查：全部 2×2 网格无断裂，alpha 只有 0/255，每张 10–15 色。物品描边不用纯黑（只有 Buff 外框按原版用纯黑）。

## 过程

- 新加了土色色阶 `[ ] { }`（`#3a2410 #6e4a26 #a07440 #cfa86a`），定义在 `tools/art/sprites3.py` 的 `P3` 里。
- Buff 图第一版用了两道细线箭头加描边，放大看像一张网。改成一个两像素粗的实心箭头后，1x 下也认得出。
- 和 `MirrorVeilSigil`、`MirrorPedestalTile`、原版 `Confused`、`Chilled` 并排看过。

## 工具

- `tools/art/sprites3.py`：这 4 张图的网格和导出。`python tools/art/sprites3.py [名字]`。
- `tools/art/before_after.py 3`：生成本轮前后对比图。`tools/art/before3/` 是旧占位图的拷贝。没有代码染色的图时，脚本会跳过染色预览那一段。

## 未做与风险

- 没进游戏看，物块在游戏里的拼接和光照没有亲眼确认。
- 占位图版的 Buff 图里有一只被山压住的史莱姆。新图只画了巨石和箭头，史莱姆王这层意思没画出来。
