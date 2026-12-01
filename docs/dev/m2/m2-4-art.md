# M2-4 美术：镇渊钉竖切

日期：2026-12-01。按 `docs/art/pixel-guide.md` 重画了 `docs/dev/m2/m2-4-slice.md` 第 6 节的 3 张占位图。只改了这些 png、`tools/art/`、`docs/art/preview/` 和本报告。没改代码。

## 结果

- 提交：`32d359e`（M2-4 美术：重画镇渊钉竖切 3 张占位图）。没有 push。
- 前后对比图：`docs/art/preview/before-after-m2-1.png`。
- `dotnet build`：已成功生成，0 个警告，0 个错误。

## 画了哪些

| 贴图 | 尺寸 px | 新画法 |
|---|---|---|
| `Content/Ritual/Anchor/AnchorPileItem.png` | 16×48 | 锻铁桩：宽圆头、三道铁箍、中段一条熔红符纹，下端钉进石座 |
| `Content/Ritual/Anchor/AnchorPileTile.png` | 18×54（1×3 帧，16 px + 2 px 间隔） | 同上，切成三格竖排 |
| `Content/Ritual/Anchor/AbyssNailDebuff.png` | 32×32 | 原版 Buff 黑框，暗肉红渐变底，一枚铁钉往下钉进熔岩裂缝 |

检查：2×2 网格无断裂，alpha 只有 0/255，13–14 色。描边用铁的最暗色 `#1a1a24`，只有 Buff 外框按原版用纯黑。

## 过程

- 新加了锻铁色阶 `! & * ^ ~`（`#1a1a24 #3c3e4e #686c80 #a2a8bc #dde2ee`），在 `tools/art/sprites4.py` 的 `P4` 里。
- 中段符纹用熔红色，因为它是钉住地狱的东西，按"该发光的才发光"画。
- Buff 第一版底色是粉红，比铁钉还抢眼。改成暗肉红后，铁钉成了最亮的焦点。
- 并排对比过：`StonePedestalTile`、原版 `Lamp_Post`、`Hellstone_Bar`、`Confused`、`On_Fire!`。

## 工具

- `tools/art/sprites4.py`：这 3 张图的网格和导出。
- `python tools/art/before_after.py m2-1`：出本轮对比图。`tools/art/before4/` 是旧占位图拷贝。

## 要进游戏看的地方

- 铁桩三格叠起来，格间的接缝是否连得上。
- 铁桩在地狱的暗光下，铁色会不会太暗、和背景糊在一起。
- 符纹没有发光层，在暗处只是受光的红色。如果要它自己亮，需要代码加 `_Glow` 或 `Lighting.AddLight`。
- Buff 图标在 Boss 血条旁边，1x 下能不能认出是一枚钉。
