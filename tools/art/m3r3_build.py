"""Build the M3 round 3 art set into docs/art/m3r3/ (and previews into docs/art/preview/).

Run from the repo root:  python tools/art/m3r3_build.py sample | all
"""
import sys
import m3r3_lib as L
from m3r3_lib import ROOT, REFS, load, comparison
import m3r3_tuning as T
import m3r3_arcana as AR
import m3r3_world as W
import m3r3_herbs as H
import m3r3_misc as M

PREV = ROOT / "docs/art/preview"


def ref(n):
    return load(REFS / f"{n}.png")


def sample():
    item, tile = T.make_tower()
    grass = T.make_terrain("grass", T.grass_painter, 11, "GroveGrassTile.png", "林地草（泥土身 + 玉绿草边）")
    frame0 = tile.crop((0, 0, 36, 72))
    ex = ref("ExampleBlock")
    mock = L.terrain_mock(grass, ["....##....", "..######..", ".########.", "##########", "##########"])
    stone_mock = L.terrain_mock(ex, ["....##....", "..######..", ".########.", "##########", "##########"])
    comparison(PREV / "m3r3-sample.png",
               [("tower item", item), ("tower f0", frame0), ("tower f2", tile.crop((0, 144, 36, 216))), ("grove grass", mock)],
               [("Forest Pylon", ref("Forest_Pylon")), ("Crystal Ball", ref("Crystal_Ball")), ("ExampleBlock", stone_mock)],
               rows=((1, 0), (1, 1), (2, 0), (2, 2)))


def chk(name, ims, z=4, cols=8, bg=(60, 60, 70)):
    """Scratch contact sheet for self-review (not delivered): docs/art/m3r3/_chk_<name>.png"""
    from PIL import Image
    cw = max(i.width for i in ims) * z + 8
    chh = max(i.height for i in ims) * z + 8
    rows = (len(ims) + cols - 1) // cols
    s = Image.new("RGBA", (cw * min(cols, len(ims)), chh * rows), bg + (255,))
    for k, i in enumerate(ims):
        b = i.resize((i.width * z, i.height * z), Image.NEAREST)
        s.alpha_composite(b, ((k % cols) * cw + 4, (k // cols) * chh + 4))
    s.save(L.OUT / f"_chk_{name}.png")


def arcana():
    a = list(AR.make_seals().values()) + list(AR.make_wards().values())
    d = list(AR.make_debuffs().values())
    p = list(AR.make_projs())
    chk("arcana_a", a, 4, 5)
    chk("arcana_d", d + p, 4, 5)


def world():
    T.make_tower()
    W.make_beam()
    item, tile = W.make_deep_pool()
    gs = T.make_terrain("stone", T.stone_painter, 21, "GroveStoneTile.png", "林地石（冷紫灰石 + 玉绿苔斑）")
    gl = T.make_terrain("leaf", T.leaf_painter, 31, "GroveLeafTile.png", "林地叶块（叠叶，亮尖在左上）")
    gg = T.make_terrain("grass", T.grass_painter, 11, "GroveGrassTile.png", "林地草（泥土身 + 玉绿草边）")
    wall = T.make_wall()
    ai, at = W.make_altar()
    hare = W.make_hare()
    wisp = W.make_wisp()
    shape = ["....##....", "..######..", ".########.", "##########", "##########"]
    chk("grove", [L.terrain_mock(s, shape) for s in (gg, gs, gl)] + [item, tile, ai, at] + hare + wisp, 3, 8)
    chk("wall", [wall], 2, 1)
    g = W.make_ghost(); gm = W.make_golem(); b = W.make_bat(); sh = W.make_noise_crystal()
    boss, head = W.make_boss(); rift = W.make_rift(); frag, icon = W.make_fragment_and_icon()
    chk("discord", g + gm + b + sh + boss + rift + [head, frag, icon], 3, 10)


def herbs():
    p = H.make_plants()
    pot = H.make_potions()
    chk("herbs", p + pot, 4, 9)


def misc():
    fr = M.make_fragments(); cl = M.make_cluster(); inl = M.make_inlay(); pool = M.make_pool_ground()
    sheet, ray, orbit, fam = M.make_glyphs()
    chk("misc", fr + [cl] + inl + [pool, ray, orbit] + fam, 4, 9)
    chk("glyphs", [sheet], 6, 1)


def sheet_stack(parts, out):
    from PIL import Image
    w = max(p.width for p in parts)
    h = sum(p.height for p in parts) + 6 * (len(parts) - 1)
    s = Image.new("RGBA", (w, h), (0, 0, 0, 255)); y = 0
    for p in parts:
        s.paste(p, (0, y)); y += p.height + 6
    s.save(out)
    print("wrote", out, s.size)


def by(prefix):
    return [(m["rel"].split("/")[-1][:-4], load(L.OUT / m["rel"])) for m in L.MANIFEST if m["rel"].startswith(prefix)]


def first_frame(im, fh, stride):
    return im.crop((0, 0, im.width, fh))


def full_preview():
    from PIL import Image
    tmp = L.OUT / "_g"
    tmp.mkdir(exist_ok=True)
    groups = []

    def grp(name, ours, refs, rows=((1, 0), (2, 0), (1, 2))):
        p = tmp / f"{len(groups)}.png"
        comparison(p, ours, refs, rows=rows, wrap=1500)
        groups.append(load(p))
    R = lambda n: (n, ref(n))
    RC = lambda path, n: (n, load(ROOT / path))
    deb = [(n, im) for n, im in by("Arcana/") if n.endswith("Debuff")]
    grp("counter debuffs", deb + [(n, im) for n, im in by("Inlay/") if n.endswith("Debuff")],
        [R("Slow"), R("Poisoned"), R("Venom"), R("Cursed"), R("Weak"), R("Broken_Armor"), R("Ichor"), R("Darkness"),
         RC("Content/Ritual/Arcana/Requiem/RequiemDebuff.png", "Requiem(M2)"), RC("Content/Ritual/Arcana/Hearth/HearthfireDebuff.png", "Hearth(M2)")],
        rows=((1, 0), (1, 1), (2, 0), (3, 0)))
    grp("seals", [(n, im) for n, im in by("Arcana/") if n.endswith(("Sigil", "Ward"))],
        [RC("Content/Ritual/MirrorVeilSigil.png", "MirrorVeil(M2)"), RC("Content/Ritual/MountainSealSigil.png", "MountainSeal(M2)"),
         RC("Content/Ritual/Arcana/Requiem/RequiemSigil.png", "Requiem(M2)"), RC("Content/Ritual/Arcana/Hearth/HearthSigil.png", "Hearth(M2)")])
    grp("projectiles", [(n, im) for n, im in by("Arcana/") if n.endswith("Proj")] + [(n, im) for n, im in by("Glyphs/") if "Orbit" in n or "Ray" in n],
        [RC("Content/Glyphs/GlyphBoltProj.png", "GlyphBolt(M2)"), RC("Content/Ritual/RiteFlareProj.png", "RiteFlare(M2)"), R("Crystal_Shard")])
    herbs_ = [(n, im) for n, im in by("Herbs/") if not n.endswith(("Tile", "Seeds")) and n not in ("RustTonic", "MistDraught", "GuardDraught", "BoneDraught", "ArcaneElixir")]
    seeds_ = [(n, im) for n, im in by("Herbs/") if n.endswith("Seeds")]
    pots_ = [(n, im) for n, im in by("Herbs/") if n in ("RustTonic", "MistDraught", "GuardDraught", "BoneDraught", "ArcaneElixir")]
    grp("herbs", herbs_ + seeds_ + pots_ + [(n, im) for n, im in by("Herbs/") if n.endswith("Tile")],
        [R("Daybloom"), R("Moonglow"), R("Fireblossom"), R("Waterleaf"), R("Daybloom_Seeds"), R("Moonglow_Seeds"), R("Healing_Potion"), R("Mana_Potion"), R("Ironskin_Potion")])
    grp("fragments", [(n, im) for n, im in by("Crystal/")] + [(n, im) for n, im in by("Discord/") if n == "OffKeyShard"],
        [R("Soul_of_Might"), R("Soul_of_Fright"), R("Soul_of_Sight"), R("Cog"), R("Gel"), R("Pink_Gel")])
    twr = [(n, im) for n, im in by("Tuning/") if n in ("TuningTowerItem", "DeepPoolUpgradeItem")]
    tt = load(L.OUT / "Tuning/TuningTowerTile.png"); dp = load(L.OUT / "Tuning/DeepPoolTile.png")
    ga = load(L.OUT / "Grove/GroveAltarTile.png")
    grp("furniture", twr + [("TowerTile f0", tt.crop((0, 0, 36, 72))), ("TowerTile f2", tt.crop((0, 144, 36, 216))), ("DeepPoolTile", dp), ("GroveAltarTile", ga),
                            ("GroveAltarItem", load(L.OUT / "Grove/GroveAltarItem.png"))],
        [R("Forest_Pylon"), R("Crystal_Ball"), R("Mana_Crystal"), R("Philosopher's_Stone") if (REFS / "Philosopher's_Stone.png").exists() else R("Crystal_Ball"),
         RC("Content/Mana/ManaPoolTile.png", "ManaPool(M2)"), RC("Content/Ritual/QiyaoAltarTile.png", "QiyaoAltar(M3)")])
    shape = ["....##....", "..######..", ".########.", "##########", "##########"]
    mocks = [(n, L.terrain_mock(load(L.OUT / f"Grove/{n}.png"), shape)) for n in ("GroveGrassTile", "GroveStoneTile", "GroveLeafTile")]
    ex = ref("ExampleBlock")
    wall = load(L.OUT / "Grove/GroveWall.png")
    full = wall.crop((6 * 36, 3 * 36, 6 * 36 + 32, 3 * 36 + 32))
    grp("terrain", mocks + [("GroveWall", full)], [("ExampleBlock", L.terrain_mock(ex, shape)), ("ExampleWall", ref("ExampleWall").crop((6 * 36, 3 * 36, 6 * 36 + 32, 3 * 36 + 32)))],
        rows=((1, 0), (1, 1), (2, 0)))
    npcs = []
    for rel, fh in (("Grove/GroveHare", 32), ("Grove/GroveWisp", 28), ("Discord/DiscordGhost", None), ("Discord/DiscordGolem", None),
                    ("Discord/DiscordBat", None), ("Discord/DiscordShard", None), ("Discord/OffKeyOne", None), ("Discord/DiscordRift", None), ("Glyphs/GlyphFamiliar", 32)):
        im = load(L.OUT / f"{rel}.png")
        n = {"Grove/GroveHare": 4, "Grove/GroveWisp": 4, "Discord/DiscordShard": 3}.get(rel, 4)
        h = im.height // n
        npcs.append((rel.split("/")[-1], im.crop((0, 0, im.width, h - 2))))
    npcs.append(("OffKeyOne_Head", load(L.OUT / "Discord/OffKeyOne_Head.png")))
    grp("npcs", npcs, [R("Pixie"), R("Gel"), RC("Content/World/DiscordWisp.png", "DiscordWisp(M2)")], rows=((1, 0), (1, 1), (2, 0)))
    grp("glyph runes", [("GlyphRunes_M3", load(L.OUT / "Glyphs/GlyphRunes_M3.png"))], [RC("Content/Glyphs/GlyphRunes.png", "GlyphRunes(M2)")], rows=((1, 2), (2, 2)))
    sheet_stack(groups, PREV / "m3r3-full.png")
    import shutil
    shutil.rmtree(tmp, ignore_errors=True)


def write_manifest():
    n = len(L.MANIFEST)
    lines = ["M3 第三轮美术暂存清单（docs/art/m3r3/）", "",
             "依据：docs/dev/m3/round3-plan.md 第 4.1 节。图都是暂存，没有放进 Content/，没有改任何 .cs / .hjson，也没有编译。",
             "“将来 Content 路径”是推测（代码还没写），以写代码的会话为准；路径里的 <目录> 指各秘仪自己的目录。",
             "规则同 docs/art/pixel-guide.md：1 美术像素 = 2x2 贴图像素，alpha 只用 0/255，光从左上，描边用材质最暗色。"
             "例外：GlyphRunes_M3.png 沿用 GlyphRunes.png 的 1 像素细线（UI 符号，不是 2x 美术）。", "",
             "| 文件 | 尺寸(px) | 帧布局 | 来源 | 用途 | 将来 Content 路径 |", "|---|---|---|---|---|---|"]
    for m in L.MANIFEST:
        lines.append(f"| docs/art/m3r3/{m['rel']} | {m['size']} | {m['frames']} | {m['src']} | {m['use']} | {m['future']} |")
    lines += ["", f"合计 {n} 个文件。", "",
              "多帧约定：", "- NPC 帧图：帧纵向叠放，每帧下面留 2 px 间隔，整图高 = 帧数 × (帧高 + 2)。代码里 `Main.npcFrameCount[Type]` 取帧数。",
              "- 方块：16 px 帧 + 2 px 间隔（`tile_sheet`）。多格家具先整张画再切。调律塔 4 个脉动帧纵向叠放，每帧 36x72。",
              "- 地形表（草、石、叶）和墙表：几何完全取自 tModLoader ExampleMod 的 ExampleBlock / ExampleWall（288x270 和 468x180），没有改帧位置。",
              "- 双子棱镜、符文球、射线条带、塔光线条带：灰阶图，代码染色；其余是成品配色。",
              "- 脚本：tools/art/m3r3_*.py（`python tools/art/m3r3_build.py all` 可重新生成全部；脚本只写 docs/art/m3r3，不碰 Content/）。"]
    p = L.OUT / "manifest.md"
    p.write_bytes(("\r\n".join(lines) + "\r\n").encode("utf-8"))
    print("wrote", p, n)


if __name__ == "__main__":
    which = sys.argv[1:] or ["sample"]
    if "sample" in which:
        sample()
    if "all" in which:
        which = ["world", "arcana", "herbs", "misc", "final"]
    if "world" in which:
        world()
    if "herbs" in which:
        herbs()
    if "misc" in which:
        misc()
    if "arcana" in which:
        arcana()
    if "final" in which:
        write_manifest()
        full_preview()
