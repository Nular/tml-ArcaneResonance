"""M4 art: build every staged texture into docs/art/m4/<category>/, then manifest.md and docs/art/preview/m4-full.png.

Run from the repo root:  python tools/art/m4_build.py
Nothing is written to Content/. Does not build the mod. Sets live in m4_items.py, m4_items2.py, m4_sigils.py, m4_ui.py.
"""
from PIL import Image
import m4_lib as L
from m4_lib import record, up, ROOT
import m4_items as M1
import m4_items2 as M2
import m4_sigils as M3
import m4_ui as M4
from pxlib import tile_sheet, fit

OUT = L.OUT
G_T1, G_T2A, G_T2B, G_T2C, G_T2D, G_T2E, G_T2F = "T1", "T2-A 洞见", "T2-B 字形", "T2-C 贤者之釜", "T2-D 节点与天穹", "T2-E 镶嵌与饰品", "T2-F 以太晶"


def build():
    L.MANIFEST.clear()
    # ---- seals, wards, debuffs
    M3.make_seals(); M3.make_debuffs()

    # ---- embers 26x26
    for name, zh, fn, desc in M2.EMBERS:
        im = fit(fn(), 26, 26)
        record("Embers", f"{name}", im, "1", f"共振余烬·{zh}：{desc}（最大堆叠 1，用完留下）",
               f"Content/Ritual/Arcana/PillarResonance/{name}.png", "T1 四柱共振")

    # ---- pedestals (1x2 tile, same shape as the existing pedestals)
    for nm, top, zh, grp in (("SummonBell", M2.BELL_TOP, "唤引铃座（铜钟）", "T1 唤引铃座"), ("SkyDisc", M2.DISC_TOP, "天穹盘（金盘上悬一颗星）", "T2-D 天穹盘")):
        it, tl = M2.pedestal(top)
        record("Pedestals", f"{nm}Item", it, "1", f"{zh}物品", f"Content/Ritual/{'Arcana/Shared' if nm == 'SummonBell' else 'Sky'}/{nm}Item.png", grp)
        record("Pedestals", f"{nm}Tile", tl, "1x2 方块，单帧（16 px + 2 px 间隔）", f"{zh}方块", f"Content/Ritual/{'Arcana/Shared' if nm == 'SummonBell' else 'Sky'}/{nm}Tile.png", grp)

    # ---- insight
    record("Insight", "InsightEye", M4.insight_eye(), "3 帧横排：闻 / 见 / 溢（每帧 36x22，间隔 2 px）", "HUD 眼形图标，灵气条旁；三档颜色，悬停显示数值",
           "Content/Research/Insight/InsightEye.png", G_T2A)
    sa, sb = M4.silhouettes()
    record("Insight", "HallucinationFigureA", sa, "1", "本地幻觉：披斗篷的人影（图是不透明灰，代码按 ≤40% 白绘制，不挡判读）", "Content/Research/Insight/HallucinationFigureA.png", G_T2A)
    record("Insight", "HallucinationFigureB", sb, "1", "本地幻觉：细长驼背的人影", "Content/Research/Insight/HallucinationFigureB.png", G_T2A)
    record("Insight", "FlowRunes", M4.flow_runes(), "4 帧横排，每帧 16x16，白色 1 px 线（同 GlyphRunes.png，不是 2x 美术）", "本地幻觉：方块表面流过的符文，代码染色并 3 秒淡出",
           "Content/Research/Insight/FlowRunes.png", G_T2A)
    record("Insight", "ClarityDraught", M2.potion(M2.CLARITY), "1", "清明剂（洞见 −25）：清透的淡青药剂", "Content/Potions2/ClarityDraught.png", G_T2C)

    # ---- glyphs
    record("Glyphs", "GlyphRunes_M4", M4.rune_sheet(), "11 帧横排，每帧 16x16，白色 1 px 线；帧序＝GlyphId 49 50 51 52 53 54 55 56 57 58 59（焚日 碎星 星云坠 星陨 吞池 逆时 虚步 群盲 噬灵 星蚀 名之缄）",
           "字形符文图追加 11 帧（并入 Content/Glyphs/GlyphRunes.png 的第 41–51 帧；沿用 1 px 细线，同 M3 的 GlyphRunes_M3.png）", "Content/Glyphs/GlyphRunes.png（追加）", G_T2B)
    for fn, nm, zh, use in ((M4.ult_sun, "UltSunProj", "焚日（日耀，金橙）", "小日弹体，落下光柱的光柱与光晕由代码画"),
                            (M4.ult_star, "UltStarProj", "碎星（星旋，青绿）", "星屑弹体，16 枚各自小追踪，代码旋转"),
                            (M4.ult_nebula, "UltNebulaProj", "星云坠（星云，粉紫）", "星云团，吸拢后炸开，云边与星点由代码画"),
                            (M4.ult_meteor, "UltMeteorProj", "星陨（星尘，亮蓝）", "陨星弹体（头在左下，尾朝右上），代码按下落方向旋转")):
        record("Glyphs", nm, fn(), "1", f"终极字形特效·{zh}：{use}", f"Content/Glyphs/Fx/{nm}.png", G_T2B)
    record("Glyphs", "VoidDotProj", M4.void_dot(), "1", "禁忌字形特效·虚步的虚点（暗核亮紫环，深色背景也看得清）", "Content/Glyphs/Fx/VoidDotProj.png", G_T2B)
    record("Glyphs", "EclipsePillar", M4.eclipse_pillar(), "1（24x96，纵向周期 16 px，可竖向平铺）", "禁忌字形特效·星蚀柱：暗紫核心、亮边、锯齿边缘；光晕由代码画", "Content/Glyphs/Fx/EclipsePillar.png", G_T2B)

    # ---- star core, aether
    sc, zones = M1.star_core()
    record("Crystal", "StarCoreCrystal", sc, "1（灰阶，三张晶面各为一个染色区：左面 A、中面 B、右面 C）", "星核晶物品：双尖三面宝石 + 右上一点星芒。代码按三个魔素主色分别乘到三个面（对照 StarCoreCrystal_Zones.png）",
           "Content/Alchemy/StarCoreCrystal.png", G_T1)
    record("Crystal", "StarCoreCrystal_Zones", zones, "1，与上图同尺寸同位置", "染色区对照图（红＝A 面，绿＝B 面，蓝＝C 面，白＝描边）：代码读它决定每个像素用哪个魔素色；不进游戏时可忽略", "Content/Alchemy/StarCoreCrystal_Zones.png",
           G_T1, lint=False)
    record("Crystal", "CrystalClusterTile_Aether", M2.aether_frame(), "1 帧 18x18（16 px + 2 px 间隔），已上色，代码不要再染色", "以太晶配色帧：左半金白（光）、右半青白（灵）", "Content/Alchemy/CrystalClusterTile_Aether.png", G_T2F)
    record("UI", "Aspect_Aether", M4.aether_aspect(), "1 帧 40x44", "以太魔素图标（Aspects.png 第 18 帧，id 17，替换 T0 的占位帧）：淡紫白六边徽，环中带十字", "Content/UI/Aspects.png 第 17 帧（0 起）", "T0/T2-F")

    # ---- philosopher's cauldron
    record("Cauldron", "PhilosopherCauldronItem", M1.cauldron_item(), "1", "贤者之釜物品：深红釜身、金边金带，带上五颗小宝石（火水气土以太），釜中金液", "Content/Alchemy/PhilosopherCauldronItem.png", G_T2C)
    frames = [up(tile_sheet(M1.cauldron_tile_frame(i), 3, 2)) for i in range(4)]
    sheet = Image.new("RGBA", (54, 36 * 4), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.alpha_composite(f, (0, i * 36))
    record("Cauldron", "PhilosopherCauldronTile", sheet, "3x2 方块 × 4 个动画帧（纵向叠放，每帧 54x36，AnimationFrameHeight=36）", "贤者之釜方块：液面亮点逐帧移动（金液翻滚）；光晕由代码画", "Content/Alchemy/PhilosopherCauldronTile.png", G_T2C)
    record("Cauldron", "CelestialDraught", M2.potion(M2.CELESTIAL), "1", "天穹药剂（药剂区 +10%，月总秘仪祭品）：深紫药液，金色亮点", "Content/Potions2/CelestialDraught.png", G_T2C)

    # ---- nodes, accessories
    record("Nodes", "LeyPliers", M2.pliers(), "1", "移脉钳：交叉手柄，钳口镶青色晶尖", "Content/World/Nodes/LeyPliers.png", G_T2D)
    record("Nodes", "NodeOrb", M2.node_orb(), "1（灰阶）", "节点晶球：灰色玻璃球，右下亮核、左上弧形高光；代码按节点魔素色乘色", "Content/World/Nodes/NodeOrb.png", G_T2D)
    record("Accessories", "OrderRing", M2.ring(), "1", "律环：金戒，顶上一颗冰蓝方晶", "Content/Accessories/OrderRing.png", G_T2E)
    record("Accessories", "PoolHeartPendant", M2.pendant(), "1", "池心坠：金链铜框，嵌一滴蓝色水珠宝石", "Content/Accessories/PoolHeartPendant.png", G_T2E)
    record("Accessories", "StillnessAmulet", M2.amulet(), "1", "静谧护符：银盘上的同心涟漪，淡紫中心，金色流苏", "Content/Accessories/StillnessAmulet.png", G_T2E)

    # ---- codex page, fx reference
    record("Codex", "PillarSpreadPage", M4.pillar_page(), "1（560x400，同 SynthesisTreePage.png）", "图录四柱合页底图：只有纸、双层边框，四角各一颗柱色菱形宝石（橙/青/粉/蓝）。没有文字、圆圈和连线，代码画",
           "Content/UI/PillarSpreadPage.png", G_T1)
    record("Fx", "FxReference", M4.fx_reference(), "1（参考图，不进游戏）", "特效配色与笔触参考：天穹光柱 / 暮帘 / 古砖符文 / 静风圈 / 湿雨帘 / 四终极 / 星蚀的 5 级色阶，加 1 px 线、2 px 短划、点三种笔触",
           "（不进 Content/；代码特效对照用）", "全部特效", lint=False)


NOTES = """## 做法与自检

- 每类先画 1 张，和原版同类物品并排看（天空 / 夜晚两种底，2 倍和 1 倍），觉得丑就重画，再铺开。小样：星核晶（对水晶碎片、生命水晶、魔力水晶、本 mod 奥术晶）重画 3 轮：菱形 → 方块宝石 → 双尖三面宝石；贤者之釜（对原版炼药锅、炼金桌、秘银坩埚）重画 3 轮：太矮的碗 → 深红釜身 + 金边金带 + 凹下去的金液 + 五颗小宝石。秘印徽章对原版天界符与 M3 秘印，余烬对四种天界碎片，饰品对原版戒指类，药剂用 sprites5.potion() 的原版瓶形。
- pixel-guide 第 6 节自检表逐条过：尺寸与 plan 一致；2×2 网格无断裂；alpha 只有 0/255；描边是材质最暗色（克制减益图标的纯黑外框按原版 Buff 规则保留）；光从左上；每张颜色数 ≤ 20；1 倍下能分清每一张。
- 自带 lint（`check()`）：59 个文件里 57 个通过。两个没过的是 `Insight/FlowRunes.png` 和 `Glyphs/GlyphRunes_M4.png`，它们是白色 1 px 细线符文图，沿用 `GlyphRunes.png` 的规格（不是 2 倍美术，不在 2×2 网格上），属于有意例外。
- 用户已定的规矩都照做：图录底图只有纸和边框，没有文字、圆圈、连线（四角是柱色菱形宝石，不是圆圈）；四种共振余烬颜色和形状都分开（日耀＝橙色火滴，星旋＝青绿螺旋环，星云＝粉紫云团，星尘＝蓝色四芒星）；四种终极特效同样分开（焚日＝金橙日盘带光芒，碎星＝青绿十字星屑，星云坠＝粉紫云团，星陨＝蓝白彗星）；星核晶只用灰阶，代码染色。
- 按 plan 4.1 降级：天穹光柱、暮帘幕布、古砖密令符文、静风圈、湿雨帘这 5 张特效贴图不画，改给 1 张 `Fx/FxReference.png`（配色与笔触参考）；6 个预览 GIF 由 worker 录帧，美术不画。
- 未接进游戏：没有放进 Content/，没有改代码，没有编译，没有进游戏看。贴图在游戏里的观感（尤其是 1x 缩放下的方块缝、发光层叠加）没验证。

## 集成时要注意

- **星核晶**：`StarCoreCrystal.png` 是灰阶，三个面各一个染色区（左面 A、中面 B、右面 C）；`StarCoreCrystal_Zones.png` 是同位置的区对照图（红 A、绿 B、蓝 C、白＝描边），代码按它给每个像素选魔素色。右上角的小星芒也是灰阶，染白即可。
- **字形符文**：`GlyphRunes_M4.png` 是 11 帧（GlyphId 49–59），并入 `Content/Glyphs/GlyphRunes.png` 时放在第 41–51 帧（帧号 ＝ id − 8，即 x 从 656 起），整图变成 832×16。别漏了 M3 里空着的帧。
- **贤者之釜方块**：3×2、4 个动画帧纵向叠放，整图 54×144，`AnimationFrameHeight` ＝ 36；金液亮点逐帧移动，光晕由代码画。
- **以太魔素图标**：`UI/Aspect_Aether.png` 是 Aspects.png 的第 18 帧（40×44），替换 T0 的占位帧。
- **以太晶配色帧**：已上色，代码别再乘色。
- **幻觉人影**：图是不透明灰，实际透明度（≤ 40% 白）由代码控制。
- **节点晶球、星核晶**：灰阶，靠代码乘色；预览图里的蓝色、红色是模拟。

## 我自己最不满意的 3 张

1. `Nodes/LeyPliers.png`（移脉钳）：交叉钳形，1 倍下像两把交叉的工具，钳口和手柄的区别不够清楚。试过斜放的钳和左右对称的钳，都更差，退回了第一版。
2. `Arcana/GenericMirrorSigil.png`（通用镜像秘印）：银白底上一面手镜，镜面斜光不够明确，1 倍下像一团白。
3. 星云一族（`Arcana/PillarNebulaSigil.png`、`Embers/EmberNebula.png`、`Glyphs/UltNebulaProj.png`）：粉紫云团都偏圆润、结构少，不如另外三根柱的图案利落。

## 工时

美术会话从 2026-12-05 00:17 开始，到脚本出齐、对比图通过约 0.5–1 小时（含小样 3 轮返工、秘印与图标逐类对比、全部返工）。数据点供 M5 校准：59 个文件（约 57 张手写字符网格或程序化图）。
""".splitlines()


# ------------------------------------------------------------------------------------------------ manifest
def write_manifest(extra_notes):
    rows = sorted(L.MANIFEST, key=lambda r: (r["rel"].split("/")[0], r["rel"]))
    lines = ["M4 美术暂存清单（docs/art/m4/）", "",
             "依据：docs/dev/m4/plan.md 第 4.1 节、docs/design/m4-systems.md、docs/art/pixel-guide.md。图都是暂存，没有放进 Content/，没有改任何 .cs / .hjson，也没有编译。",
             "“将来 Content 路径”是推测（代码还没写），以写代码的会话为准；路径里的 <目录> 指各秘仪自己的目录。",
             "规则同 pixel-guide.md：1 美术像素 = 2x2 贴图像素，alpha 只用 0/255，光从左上，描边用材质最暗色。例外：字形符文图（GlyphRunes_M4、FlowRunes）沿用 1 像素白色细线，不是 2x 美术；FxReference 是参考图。",
             "生成脚本：tools/art/m4_build.py（调 m4_items.py、m4_items2.py、m4_sigils.py、m4_ui.py、m4_lib.py）；总对比图：docs/art/preview/m4-full.png。", "",
             "| 文件 | 尺寸(px) | 帧布局 | 用途 | 将来 Content 路径 | 对应的组 |", "|---|---|---|---|---|---|"]
    for r in rows:
        lines.append(f"| docs/art/m4/{r['rel']} | {r['size']} | {r['frames']} | {r['use']} | {r['future']} | {r['group']} |")
    lines += ["", f"合计 {len(rows)} 个文件（含 1 张染色区对照图和 1 张特效参考图）。", ""] + extra_notes
    text = "\r\n".join(lines) + "\r\n"
    (OUT / "manifest.md").write_bytes(text.encode("utf-8"))


# ------------------------------------------------------------------------------------------------ preview
def preview():
    def mine(cat):
        return [(r["rel"].split("/")[-1][:-4], L.load(OUT / r["rel"])) for r in L.MANIFEST if r["rel"].startswith(cat + "/")]

    C = ROOT / "Content"
    refs_sets = {
        "Arcana": [("Celestial", L.ref("Celestial_Sigil")), ("MirrorVeil", L.load(C / "Ritual/MirrorVeilSigil.png")), ("QSigil", L.load(C / "Ritual/Arcana/CrystalFork/QueenSlimeSigil.png")),
                   ("TrueSight", L.load(C / "Ritual/Arcana/TrueSight/TrueSightSigil.png")), ("TideWard", L.load(C / "Ritual/Arcana/TuneToll/TideWard.png"))],
        "Debuffs": [(n, L.ref(n)) for n in ("Confused", "Slow", "Weak", "Cursed", "Darkness")],
        "Embers": [(n, L.ref(n)) for n in ("Solar_Fragment", "Vortex_Fragment", "Nebula_Fragment", "Stardust_Fragment", "Fallen_Star")],
        "Pedestals": [("StoneI", L.load(C / "Ritual/StonePedestalItem.png")), ("StoneT", L.load(C / "Ritual/StonePedestalTile.png")), ("DuskI", L.load(C / "Ritual/Weather/DuskPedestalItem.png")), ("DuskT", L.load(C / "Ritual/Weather/DuskPedestalTile.png"))],
        "Insight": [("Mana_Potion", L.ref("Mana_Potion")), ("Healing", L.ref("Healing_Potion")), ("MechEye", L.ref("Mechanical_Eye")), ("Obs_Skull", L.ref("Obsidian_Skull"))],
        "Glyphs": [("Fallen_Star", L.ref("Fallen_Star")), ("Pixie", L.ref("Pixie")), ("Prism", L.ref("Last_Prism"))],
        "Crystal": [("Crystal_Shard", L.ref("Crystal_Shard")), ("Life_Crystal", L.ref("Life_Crystal")), ("Mana_Crystal", L.ref("Mana_Crystal")), ("ArcCrystal", L.load(C / "Alchemy/ArcaneCrystal.png")), ("Tier4", L.load(C / "Alchemy/ArcaneCrystal_Tier4.png"))],
        "UI": [("Light", Image.open(C / "UI/Aspects.png").convert("RGBA").crop((14 * 40, 0, 15 * 40, 44))), ("Spirit", Image.open(C / "UI/Aspects.png").convert("RGBA").crop((15 * 40, 0, 16 * 40, 44))),
               ("Frost", Image.open(C / "UI/Aspects.png").convert("RGBA").crop((16 * 40, 0, 17 * 40, 44)))],
        "Cauldron": [("Cauldron", L.ref("Cauldron")), ("Alchemy", L.ref("Alchemy_Table")), ("MithrilI", L.load(C / "Alchemy/MithrilCrucibleItem.png")), ("MithrilT", L.load(C / "Alchemy/MithrilCrucibleTile.png")), ("Mana_Pot", L.ref("Mana_Potion"))],
        "Nodes": [("Wire_Cutter", L.ref("Wire_Cutter")), ("Crystal_Ball", L.ref("Crystal_Ball")), ("Magic_Mirror", L.ref("Magic_Mirror"))],
        "Accessories": [("Band_Regen", L.ref("Band_of_Regeneration")), ("Charm_Myths", L.ref("Charm_of_Myths")), ("Celest_Stone", L.ref("Celestial_Stone")), ("Philo_Stone", L.ref("Philosopher's_Stone")), ("Mana_Flower", L.ref("Mana_Flower"))],
        "Codex": [("TreePage", Image.open(C / "UI/SynthesisTreePage.png").convert("RGBA"))],
    }
    sheets = []
    for cat, refs in refs_sets.items():
        ours = mine(cat)
        if not ours:
            continue
        if cat == "Glyphs":      # long 1px-stroke sheet: show it on its own below the textures
            ours = [(n, i) for n, i in ours if n != "GlyphRunes_M4"] + [("RunesM4", [i for n, i in mine(cat) if n == "GlyphRunes_M4"][0])]
        zoom = 1 if cat == "Codex" else 2
        out = OUT.parent / "preview" / f"_m4_{cat}.png"
        z = ((zoom, 0), (1, 2))
        L.comparison(out, ours, refs, rows=z, wrap=1500)
        sheets.append(Image.open(out).convert("RGBA")); out.unlink()
    H = sum(s.height + 4 for s in sheets)
    big = Image.new("RGBA", (1500, H), (0, 0, 0, 255))
    y = 0
    for s in sheets:
        big.alpha_composite(s, (0, y)); y += s.height + 4
    p = OUT.parent / "preview" / "m4-full.png"
    big.save(p)
    return p, big.size


if __name__ == "__main__":
    build()
    write_manifest(NOTES)
    print(preview())
    bad = [r["rel"] for r in L.MANIFEST if not r["ok"]]
    print("files", len(L.MANIFEST), "lint failures:", bad)
