# M5 A 组：占位图审计（`m5/a`，基线 6b18577）

方法：对 `docs/art/m4/manifest.md` 的 59 个文件，按文件名在 `Content/` 里找同名文件，逐个比 SHA-256；再按字节数找 359 字节副本；再核代码是否真读。只读，不改代码。

## 1 M4 暂存图与 `Content/` 的对应（59 个）

| 结果 | 个数 | 文件 |
|---|---|---|
| 同名且内容相同（已接线） | 54 | 其余全部（饰品、秘印、药剂、釜、以太晶、减益、余烬、字形特效、洞见、节点、底座） |
| `PillarDebuff.png` | 1 | `Content/` 里叫 `PillarResonanceDebuff.png`，内容相同（SHA 前 10 位 F394246B5C），是 M4 集成时改的名，已接线 |
| `GlyphRunes_M4.png` | 1 | 已并入 `Content/Glyphs/GlyphRunes.png`（832×16）第 41–51 帧（x 从 656 起），11 帧逐帧比对完全相同。不再列 |
| `Aspect_Aether.png` | 1 | 已并入 `Content/UI/Aspects.png` 第 17 帧（x=680），逐像素相同 |
| `PillarSpreadPage.png` | 1 | `Content/UI/` 里尚无，归 B 组复制，A 不碰 |
| `FxReference.png` | 1 | 参考图，不进游戏 |

结论：M4 的 59 张里没有"图有但没接"的占位。

## 2 359 字节副本

| 文件 | 现状 | 处理 |
|---|---|---|
| `Content/Ritual/Arcana/BasicBind/BindDebuff.png` | 与下面两张相同（SHA 64D8FEAE50），灰色同心圈通用图标 | **已重画**（清单 1） |
| `Content/Ritual/Arcana/BasicAnchor/AnchorDebuff.png` | 同上 | **已重画**（清单 2） |
| `Content/Ritual/Arcana/DomainBasic/DomainDebuff.png` | 同上，是它们抄的"通用领域图标"原件 | 没动：它是领域自己的图标，不在清单里；若用户觉得灰色同心圈太素，列入建议 |
| `Content/Alchemy/Rainlily.png` | 也是 359 字节，但内容不同（SHA 9CD2722A5E），是巧合 | 没动 |

重画后 `Content/` 里 PNG 内容全部唯一（按 SHA 分组，没有重复组）。

## 3 代码是否真读（核对）

| 项 | 结果 |
|---|---|
| `InsightEye.png` | 被读：`InsightHud.cs:94` 加载（18、24 行注释） |
| `HallucinationFigureA/B.png`、`FlowRunes.png` | 被读：`InsightHallucinations.cs:321、323、326` |
| `UltSunProj / UltStarProj / UltNebulaProj / UltMeteorProj` | 被读：`UltimateProjs.cs` 经 `GlyphFxArt`（星云在约 403 行，不染色，旋转） |

## 4 追加图候选（plan 4.3）

| 候选 | 核对 | 处理 |
|---|---|---|
| 天穹药剂 Buff 图标 | `M4Potions.cs:55–56` 的 `Texture` 借用 `HeartguardBuff` | **画了** `CelestialDraughtBuff.png`，暂存（要改 1 行 `.cs`） |
| 终极字形物品图（4 张） | `UltimateItems.cs:23` 的 `Texture` 借用 `GlyphOrbitRune`，`PreDrawInInventory/InWorld`（51、54 行）经 `DrawRune` 返回 `false`（63 行），物品自己没有图 | **画了** 4 张，暂存（要改 `.cs`） |
| `GlyphRunes.png` 第 41–51 帧 | 见第 1 节，已并入且逐帧相同 | 不动 |
| 学者、女巫坐下与攻击帧 | `ScholarNPC.png`、`WitchNpc.png` 都是 40×1400 = 25 帧 ×56，每帧都有像素（1304–1588 个不透明像素），没有空帧 | 不追加。帧画得好不好没有在游戏里看过（未验） |
| 贤者之釜方块动画 | plan 定为"不做" | 不做 |

追加共 5 张，没超过 6 张的上限。
