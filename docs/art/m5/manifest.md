# M5 A 组美术清单（`docs/art/m5/`）

生成：`python tools/art/m5_art.py [名字…] [--install]`（字符网格手画，按深度或手写分层；`--install` 把替换图复制到 `Content/` 同名路径）。对比图：`python tools/art/m5_view.py full` 出 `docs/art/preview/m5-full.png`。新图在 `docs/art/m5/new/`，旧图在 `docs/art/m5/old/`。
规则同 `docs/art/pixel-guide.md`：1 美术像素 = 2×2 贴图像素，alpha 只有 0/255，描边用材质最暗色（Buff 外框纯黑除外）。

## 已替换进 `Content/`（同名同尺寸，7 张）

| 文件 | 尺寸 | 颜色数 | 说明 |
|---|---|---|---|
| `Content/Ritual/Arcana/BasicBind/BindDebuff.png` | 32×32 | 14 | 封锁：铁蓝底，一把被链带横缠的锁 |
| `Content/Ritual/Arcana/BasicAnchor/AnchorDebuff.png` | 32×32 | 10 | 锚定：深海青绿底，锚 |
| `Content/World/Nodes/LeyPliers.png` | 40×28 | 13 | 移脉钳：长木柄、钢枢轴、钳口青晶尖 |
| `Content/Ritual/Arcana/BasicMirror/GenericMirrorSigil.png` | 30×30 | 15 | 通用镜像秘印：银框蓝镜面，2 条斜光，深蓝底 |
| `Content/Ritual/Arcana/PillarResonance/PillarNebulaSigil.png` | 30×30 | 11 | 四柱共振·星云秘印：暗紫底，亮核云团，3 点星 |
| `Content/Ritual/Arcana/PillarResonance/EmberNebula.png` | 26×26 | 6 | 共振余烬·星云：紫云团，亮核，4 点星 |
| `Content/Glyphs/Fx/UltNebulaProj.png` | 40×40 | 7 | 星云坠弹体：四瓣云团，白热核，漩涡暗线，星点 |

## 暂存（未接线，要改 `.cs` 才用得上，见 `docs/dev/m5/a.md` 第 4 节）

| 文件 | 尺寸 | 颜色数 | 将来 Content 路径 | 说明 |
|---|---|---|---|---|
| `docs/art/m5/new/CelestialDraughtBuff.png` | 32×32 | 10 | `Content/Potions2/CelestialDraughtBuff.png` | 天穹药剂 Buff：夜靛底，弯月加星 |
| `docs/art/m5/new/SunfallGlyphItem.png` | 32×32 | 9 | `Content/Glyphs/SunfallGlyphItem.png` | 焚日字形物品：石板，日盘 |
| `docs/art/m5/new/StarshatterGlyphItem.png` | 32×32 | 9 | `Content/Glyphs/StarshatterGlyphItem.png` | 碎星字形物品：石板，青绿十字星 |
| `docs/art/m5/new/NebulaFallGlyphItem.png` | 32×32 | 10 | `Content/Glyphs/NebulaFallGlyphItem.png` | 星云坠字形物品：石板，紫云团 |
| `docs/art/m5/new/StarfallGlyphItem.png` | 32×32 | 9 | `Content/Glyphs/StarfallGlyphItem.png` | 星陨字形物品：石板，蓝白彗星 |

## 其他文件

- `refs.md`：每张图的参考、量比例、配色、自检结论。
- 同目录的 `old/`：改之前的 7 张原图，供对比图用。
- 没动：`Content/UI/PillarSpreadPage.png`（B 组）、`GlyphRunes.png`、`Aspects.png`（M4 的暂存图已并入，见 `docs/dev/m5/art-audit.md`）。
