# M2-7 美术：秘仪新图

日期：2026-12-02。按 `docs/art/pixel-guide.md` 重画了 `docs/dev/m2/m2-6-integrate.md` 第 7 节的 21 张秘仪占位图（`Content/Ritual/Arcana/`）。只改了这些 png、`tools/art/`、`docs/art/preview/` 和本报告。没改代码。

## 结果

- 图的提交：`f096e9e`（M2-7：重画秘仪 21 张占位图）。没有 push。
- 前后对比图：`docs/art/preview/before-after-m2-3.png`。
- `dotnet build`：已成功生成，0 个警告，0 个错误。
- 21 张的尺寸和帧排法都没变。全部过了 lint：alpha 只有 0/255，2×2 网格无断裂，物品描边不用纯黑（只有 Buff 外框按原版用纯黑）。

## 先做的样本

`VeinChain/VeinChainSigil.png` 先画，和 `MountainSealSigil`、`MirrorVeilSigil`、原版 Shiny Stone、Life Crystal 并排看。金圈和前两个秘印是一家。第一版里面的链子用细浅线，看着像乱笔画。改成两节带深边的铁环后，1x 下也认得出。其余 20 张按这个样本的做法画。

## 画了哪些

| 秘仪 | 图 | 画法 |
|---|---|---|
| 脉锁链 | `VeinChain/VeinChainSigil.png` | 金圈秘印，紫底，两节铁环 |
| 脉锁链 | `VeinChain/VeinLockDebuff.png` | Buff 黑框，紫底，一把铁锁 |
| 脉锁链 | `VeinChain/VeinChainLink.png`（8×12） | 一节竖链环，浅灰白，左上亮、右下暗（代码再受光、叠紫光） |
| 脉锁链 | `VeinChain/ChainStakeItem.png` / `Tile.png` | 石柱顶上一个铁环 |
| 安魂钟 | `Requiem/RequiemSigil.png` | 金圈秘印，蓝底，青铜小钟 |
| 安魂钟 | `Requiem/RequiemDebuff.png` | 蓝底，青铜钟，两侧声波点 |
| 安魂钟 | `Requiem/RequiemBellProj.png`（32×36） | 青铜大钟，顶部中间挂环，底下钟舌；受光，不发光 |
| 炉心篝火 | `Hearth/HearthSigil.png` | 金圈秘印，红底，木柴上的火 |
| 炉心篝火 | `Hearth/HearthfireDebuff.png` | 橙底，一团火，白热芯 |
| 通用爆发 | `Burst/BurstSigil.png` | 金圈秘印，棕底，蓝色三角晶 |
| 通用爆发 | `Burst/BurstPedestalItem.png` / `Tile.png` | 石柱，黄铜托上一块三角晶 |
| 真视之眼 | `TrueSight/TrueSightSigil.png` | 金圈秘印，紫底金眼 |
| 真视之眼 | `TrueSight/TrueSightDebuff.png` | 紫底，大眼，上方三道金光 |
| 安眠香云 | `SleepCloud/SleepCloudSigil.png` | 金圈秘印，绿底白烟 |
| 安眠香云 | `SleepCloud/SleepCloudDebuff.png` | 蜂蜜黄底，一朵白云加两个 Z |
| 朱月潮汐 | `CrimsonTide/CrimsonTideDebuff.png` | 暗红底，血色新月，下面一排波纹 |
| 断途石圈 | `BrokenPath/BrokenPathDebuff.png` | 金底，金环里一块立石，压着红叉 |
| 断途石圈 | `BrokenPath/BrokenPathStoneItem.png` / `Tile.png` | 灰石立柱，上面刻金色律纹 |

## 要进游戏看的地方

1. 安魂钟弹幕：挂点在顶部中间，摆动时钟会不会和代码画的特效错位；钟在暗处是受光的，会不会太暗。
2. 链环：代码叠紫光后，成串连起来接得顺不顺，节和节之间有没有缝。
3. 3 个基座和立石放在地上，看底座是否贴地，和镜面基座、重岩基座放一排是否协调。
4. 7 个 Debuff 图标在 Boss 血条旁边，1x 下能不能分清。安眠香云的 Z 很小，可能要放大。
5. 6 个秘印在物品栏里能不能一眼分出是哪个秘仪。

## 工具

- `tools/art/sprites6.py`：这 21 张图。秘印用 `sigil()`（金圈 + 两色底 + 7×7 图案），Debuff 用 `debuff()`。
- `python tools/art/before_after.py m2-3`：出本轮对比图。`tools/art/before6/` 是旧占位图拷贝。
