# M1-3 像素美术报告

日期：2026-11-29。范围：只改现有 `.png`、`docs/art/`、`tools/art/`。没有改 `.cs` 和 hjson。没有进游戏测试。

## 结果

- 重画了 Content 下全部 16 张贴图和 `icon.png`。尺寸、物块帧大小和布局都和原来一样，代码不用改。
- 规范文档：`docs/art/pixel-guide.md`（参考来源、原版实测、规则、调色板、步骤、自检表）。
- 前后对比图：`docs/art/preview/before-after.png`（含晶体在 4 种要素色下的染色预览）。
- 提交：`1c75ea6`（M1-3：泰拉风格像素图重画）。

## 参考来源

| 来源 | 用法 |
|---|---|
| patch-gg/pixelfx `docs/AUTHORING.md`、`docs/CATALOG.md`（`docs/readme/` 只有 gif） | 线条和光、单一焦点、1x 可读、白热核心/有色中段/深色阴影、先看参考再画、每轮修一处 |
| 原版贴图 23 张（terraria.wiki.gg 原尺寸 PNG，只在本地，`tools/art/.gitignore` 排除不入库） | 实测颜色数、2×2 网格、描边色，见 `pixel-guide.md` 第 2 节 |
| 对比用的原版同类：Last Prism、Crystal Ball、Crystal Shard、Magic Mirror、Amethyst/Diamond Staff、Daybloom、Fireblossom 及种子、Work Bench、Alchemy Table、Bewitching Table、Life/Mana Crystal、Confused/On Fire! Buff | 每张新图都和其中 2–3 张并排看过 |

## 用到的 skill

- `terraria-pixel-art`（本机，主要依据）：2x 美术像素、物块 16+2 px、alpha 0/255、描边、光向、色阶。
- `pixelfx`：读了它的 AUTHORING 文档。它的效果库是做特效动画的，这次是静态物品图，没有调用它的代码。
- skills.sh `omer-metin/skills-for-antigravity/pixel-art-sprites`：读过，只有通用原则。

## 改了哪些图

| 贴图 | 尺寸 px | 新画法 |
|---|---|---|
| `Content/Research/ObservationPrism.png` | 32×32 | 样本。玻璃棱镜，左面受光、白棱、右面暗面带光谱点，黄铜托架和握柄 |
| `Content/Research/ResearchTableItem.png` | 32×24 | 木桌，蜡烛，摊开的书 |
| `Content/Research/ResearchTableTile.png` | 54×36（3×2 帧） | 木桌，蜡烛，书，小棱镜 |
| `Content/Alchemy/ArcaneCrystal.png` | 26×30 | 灰阶晶簇（代码 `Item.color` 染色） |
| `Content/Alchemy/CrystalClusterTile.png` | 54×18（3 档） | 灰阶晶簇 3 个大小（代码染色） |
| `Content/Alchemy/CrystalSeed.png` | 20×20 | 石块上长出紫色晶尖 |
| `Content/Alchemy/Emberbloom.png` | 24×26 | 火舌形花瓣，热色花心，带叶茎 |
| `Content/Alchemy/EmberbloomSeeds.png` | 20×20 | 两粒暗红种子带火星 |
| `Content/Alchemy/EmberbloomTile.png` | 54×18（3 个生长阶段） | 嫩芽 / 花苞 / 开花 |
| `Content/Ritual/RiteCoreItem.png` | 32×32 | 石祭坛，金色符纹，悬浮金珠 |
| `Content/Ritual/RiteCoreTile.png` | 36×36（2×2 帧） | 同上 |
| `Content/Ritual/MirrorPedestalItem.png` | 16×30 | 细石柱，黄铜爪托着镜晶 |
| `Content/Ritual/MirrorPedestalTile.png` | 18×36（1×2 帧） | 同上 |
| `Content/Ritual/MirrorVeilSigil.png` | 30×30 | 金圈护符，火环，中心镜面菱形 |
| `Content/Ritual/MirrorGlareDebuff.png` | 32×32 | 原版 Buff 格式黑框，金底，红眼和眩光星 |
| `Content/Debug/ArcaneDebugger.png` | 32×32 | 斜握钢杖，爪托青色宝石，黄铜柄头 |
| `icon.png` | 80×80 | 深紫底，金色法阵圈和六芒星，中间是观测棱镜 |

检查：全部 2×2 网格无断裂，alpha 只有 0/255，颜色 5–22 色，物品描边没有纯黑（只有 Buff 外框按原版用纯黑）。

## 工具（`tools/art/`）

- `sprites.py`：所有贴图的字符网格和导出。`python tools/art/sprites.py [名字]`。尺寸不对会拒绝保存。
- `pxlib.py`：调色板、2x 放大、物块表切帧、lint。
- `fetch_refs.py`、`analyze_refs.py`：下载并实测原版参考图。
- `compare.py`：和原版并排，三种背景加 1x。
- `before_after.py`：出前后对比图。`before/` 是旧占位图的拷贝。

## 构建

- `dotnet build`：C# 编译 0 个 CS 错误、0 个 CS 警告。
- 打包这一步被 `TML003: Please close tModLoader or disable the mod in-game` 挡住，因为 tModLoader 正在运行。所以资源打包没有实际跑过。关掉游戏后再跑一次 `dotnet build` 即可确认。
- 新 PNG 和旧图一样是 8 位 RGBA、非隔行、尺寸不变。

## 未做与风险

- 没有进游戏看。物块在游戏里的接缝和光照效果没有亲眼确认。
- `tools/gen_placeholders.py` 还在（不归本组改）。再运行它会把新图覆盖回占位图。建议以后删掉或改成只打印说明。
