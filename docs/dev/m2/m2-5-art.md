# M2-5 美术：七组新占位图

日期：2026-12-02。按 `docs/art/pixel-guide.md` 重画了 `docs/dev/m2/m2-5-integrate.md` 第 5 节总清单的 72 张图。只改了这些 png、`tools/art/`、`docs/art/preview/` 和本报告。没改代码。

## 结果

- 提交：`8fab4a0`（M2-5 美术：重画七组 72 张占位图）。没有 push。
- 前后对比图：`docs/art/preview/before-after-m2-2.png`（72 对；学者和女巫只摆出站、走、坐、投掷 4 帧）。
- `dotnet build`：已成功生成，0 个警告，0 个错误。
- 全部图过了 lint：alpha 只有 0/255，2×2 网格无断裂。只有 `GlyphRunes.png` 例外，见下。

## 画了哪些

| 组 | 图 | 画法 |
|---|---|---|
| A1 | `Research/TrueNameBook.png` | 红皮法术书，封面金色名印 |
| A1 | `Research/NoteFragment.png` | 撕下的羊皮纸，墨线，红色封蜡 |
| A1 | `Research/ResearchDeskItem.png` / `ResearchDeskTile.png` | 深木书桌，竖排书、摊开的纸、抽屉；右上格是一盏冷光晶灯（对应代码里右上格发光） |
| A1 | `Npcs/ScholarNPC.png` / `_Head.png` | 灰发白须、黄铜眼镜、紫蓝长袍金缝线，朝左 |
| A2 | `Glyphs/GlyphRunes.png` | 20 帧白色符文（足、愈、扰、浸、汲、拉、光、蚀、根、风、碎、净、域、分、寻、缓、链、陷阱阵、增幅环、增益区） |
| A2 | `Glyphs/GlyphHexBuff.png` | Buff 黑框，紫色底，白色六角印 |
| A3 | `Glyphs/UI/GlyphSlot.png` | 灰阶凹槽框：外深、左上亮、右下暗、中间深槽 |
| A3 | `Glyphs/UI/GlyphLink.png` | 灰阶三道横线，横向拉伸不变形 |
| A3 | `Glyphs/Circle{Trap,Amp,Zone}Mark.png` | 灰阶阵心：圆加三角 / 竖环加箭头 / 六角加十字，右下有暗影 |
| B1 | `Alchemy/BrassCrucibleItem.png` / `Tile.png` | 和陶锅同形，换成黄铜色 |
| B1 | `Alchemy/Garden/` 5 种草药 ×（种子、草药、3 阶植株） | 风铃：弯茎挂淡蓝铃；雪绒：白色绒球；沙棘：棕色带刺枝、橙花苞；藤心：卷藤顶一颗红心；烟露：灰紫烟团。照原版草药：细茎、不描边 |
| B1 | `Alchemy/{Embermoss,Frostfern,Bloodmoss}Item.png` / `Tile.png` | 余烬苔：火色苔丛带火尖；霜蕨：蓝白蕨叶；血苔：暗红苔丛。3 阶由小到大 |
| B1 | `Alchemy/HeartyBroth.png`、`BloodWater.png` | 和以前的药剂同瓶形：暖棕汤色 / 血红 |
| B1 | `Alchemy/EmptySoulJar.png` | 宽口玻璃罐，软木塞，空的 |
| B1 | `Alchemy/SoulSeal{Undead,Shatter,Blood,Common}.png` | 圆形魂印：绿灰骷髅 / 蓝色裂纹 / 红色血滴 / 紫色十字星 |
| B2 | `Inlay/InlaySocket.png` | 灰阶小菱形，带深边（代码上色） |
| B2 | `Mana/ManaPoolTile.png` / `Item.png` | 石砌水池，蓝色魔力液面，金符纹，上方飘几颗光点 |
| B2 | `Mana/ManaBloomTile.png` / `Seeds.png` | 蓝色星形花，3 阶 |
| B2 | `Potions2/{BrightEye,Order,Heartguard}Draught.png` | 同瓶形：青色 / 金色 / 粉红 |
| B2 | `Potions2/HeartguardBuff.png` | Buff 黑框，粉底，盾里一颗心 |
| B2 | `Npcs/WitchNpc.png` / `_Head.png` | 弯尖帽带橙箍、红发、黑紫长袍绿腰带，朝左 |
| C1 | `World/Discord{Stone,Dirt,Sand,Snow}Tile.png` + `_Glow.png` | 见下"不谐方块" |
| C1 | `Ritual/Purify/PurifyPedestalTile.png` / `Item.png` | 石柱，黄铜托上一团白金色火 |
| C2 | `World/DiviningRod.png` | 木质 Y 形占卜叉，叉口嵌青色灵晶 |
| C2 | `World/LeySightCharm.png` | 黄铜护符挂链，中间一只青色眼 |
| C2 | `World/LeyStakeItem.png` / `LeyStakeTile.png` | 木桩刻青色符纹，顶上浮一颗青色灵晶 |
| C2 | `Ritual/Weather/{Wind,Dusk}Pedestal{Item,Tile}.png` | 石柱。唤风：青色晶体带风线；晨昏：半橙半紫的日月盘 |

## 尺寸和帧排法有变的

| 图 | 原来 | 现在 | 需集成 |
|---|---|---|---|
| `Glyphs/GlyphRunes.png` | 288×16，18 帧 | 320×16，20 帧（清单要求） | 把 `GlyphRunes.SheetFrames` 从 18 改成 20。不改的话第 18、19 帧（增幅环、增益区）不会被用到，三种阵都显示第 17 帧（陷阱阵），不会出错 |
| `World/Discord*Tile.png` | 288×270，每格都是杂点 | 尺寸不变，改成原版 1.4 地形帧排法（16×15 格，16 px + 2 px） | 不需要。代码用原版地形帧（`Main.tileSolid` + 合并），这套排法就是引擎要的 |

其它 70 张尺寸、帧排法都没变。

## 不谐方块怎么做的

- 帧排法照 tModLoader ExampleMod 的 `ExampleBlock.png`（标准 288×270 地形表）。脚本读它每个像素的类别：外面、露出的边、和土合并的边、里面。只保留几何，颜色和纹理都是自己画的。这张模板只下载到本地 `tools/art/refs/`，不入库。
- 斜坡和半砖由引擎从整块帧切出来，不需要单独的帧。
- 本体：受光，是原版石、土、沙、雪往紫色偏的版本。露出的边用最暗色，紧贴边的一圈左上亮、右下暗。里面是几块左上带高光、右下带暗线的石块，加少量杂点。沙最细，雪最软。
- 和土合并的那条边画成普通土色，和原版草地、土的接法一样。
- `_Glow`：每格一条 3–5 格长的白色细纹，离边至少 1 格，所以拼起来不会在接缝处断开发亮。纹路所在位置的本体压暗一级，像一道沟。代码用 `VeinColor` 上色并慢慢闪。
- 没用到的格子留透明。

## 符文为什么是 1 px 线

`GlyphRunes.png` 和 M1 的 `FxTextures.Runes` 一起画，后者是代码生成的 1 px 白线。为了两套放在一起一样粗，这张也用 1 px 白线，不按 2×2 美术像素。它由代码染色、发光，属于特效贴图，不是物品图。

## 和原版对比

并排看过：Moonglow、Shiverthorn、Daybloom（草药），Healing Potion、Mana Potion（药剂），Alchemy Table、Work Bench（书桌），Cauldron（坩埚），Confused、On Fire!（Buff），ExampleBlock（地形帧），ExamplePerson（NPC 帧位）。

## 要进游戏看的地方

1. 不谐方块铺开一片：边、拐角、斜坡、半砖有没有缺口或错位；和原版石、土、沙、雪的接缝顺不顺。
2. 不谐方块的纹路在暗处闪的亮度，会不会太花。
3. 学者和女巫：走路时脚和身体的起伏对不对；坐下（第 18 帧）和投掷（第 21–24 帧）的姿势。这两帧是照 Guide 的帧号猜的，可能要微调。
4. NPC 头像在小地图和房屋菜单里认不认得出。
5. 书桌右上格的晶灯和代码的发光位置对不对得上。
6. 魔力池、产能花、灵桩是 `tileLighted`，图里的亮色在暗处够不够亮。
7. 字形 UI：凹槽框、链接线被染色、拉伸后的样子。
8. 镶嵌孔（10×10）在物品图标上会不会太小。

## 工具

- `tools/art/sprites5.py`：物品、草药、药剂、魂印、UI、符文等。
- `tools/art/terrain5.py`：不谐方块和纹路。
- `tools/art/npc5.py`：学者和女巫。
- `python tools/art/before_after.py m2-2`：出本轮对比图。`tools/art/before5/` 是旧占位图拷贝。
