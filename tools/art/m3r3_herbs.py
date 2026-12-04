"""M3 R3 T2-D herbs and potions: 5 plants x (seeds, herb item, 3-stage tile) = 15, plus 5 potions.
Herbs follow the vanilla herb rule: thin two-tone stem, no dark outline, the flower carries the colour."""
from PIL import Image
import m3r3_lib as L
from m3r3_lib import P3, A, record, up, strip, hx
import sprites2 as s2
from sprites import EMBER_SEEDS, BLOOM_STAGES

SEED_KEYS = "FfeEj"

PLANTS = {}  # name -> (cn, seed keys, herb rows, stage1, stage2, note)

PLANTS["Rotmoss"] = ("蚀心苔", "GkLxR", [
    "............",
    "............",
    "............",
    "....xL.xL...",
    "..xLLkLLkLx.",
    ".xLkMRMkLLkx",
    "xLkkRMRkkLLx",
    "kLLkkMkkLLkk",
    ".kkLLkLLLkk.",
    "..kkkkkkkk..",
    "............",
    "............",
    "............",
], ["........", "........", "........", "..x.L...", ".xLxkL..", "xLkLkLx.", "kkLkLkk.", "..kkkk.."],
    ["........", "........", "..x.L.x.", ".xLMRMLx", "xLkRMRkL", "kLLkMkLk", "kkLkkLkk", ".kkkkkk."],
    "亲本·暗处苔：灰绿苔丛，中心蚀出暗红的心形孔")
PLANTS["Haloorchid"] = ("圣辉兰", "Ddmhw", [
    "...yzzy.yy..",
    "..yzwwzywzy.",
    "..zwwhwzzwz.",
    "...zwYwwzz..",
    "....zwwz....",
    ".....kL.....",
    ".....kL..L..",
    "..xL.kL.Lx..",
    ".xLLk.kLLx..",
    "..kkk.kkk...",
    ".....k......",
    ".....k......",
    ".....k......",
], ["........", "........", "...zw...", "....k...", "..xLk...", ".xLkLx..", "..kkL...", "...kL..."],
    ["..yzzy..", ".ywwhzy.", "..zwYwz.", "...zwz..", "....k...", "..xLkLx.", ".xLkLkx.", "..kkLk.."],
    "亲本·神圣草：白金色垂瓣兰")
PLANTS["Redvein"] = ("赤脉藤", "FMfRr", [
    "....rr......",
    "...rRRr.....",
    "...RMMR.....",
    "....RR......",
    "....fF..f...",
    "...ffF.fff..",
    "..f.fF..f.f.",
    ".ff.fF....ff",
    ".f..FF.f..f.",
    "....FF.ff...",
    "...ffF..f...",
    "....fF......",
    "....FF......",
], ["........", "........", "...rR...", "...RM...", "....f...", "..ffFf..", ".f.fF.f.", "...fF..."],
    ["...rr...", "..rRRr..", "..RMMR..", "...RR...", "..fFfF..", ".f.fF.f.", "ff.fF.ff", "...fF..."],
    "亲本·猩红草：带刺的暗红藤，顶着一粒血红花苞")
PLANTS["Witherbloom"] = ("枯荣花", "KNtrj", [
    "...nt..rr...",
    "..ntNnrYYr..",
    ".ntNNnYYYYr.",
    "..ntNnrYYr..",
    "...nNnrrr...",
    ".....nL.....",
    ".....nL.....",
    "..tn.nL.Lx..",
    ".ttn.nL.xLL.",
    "..nn.nL..LL.",
    ".....nL.....",
    ".....nL.....",
    ".....nL.....",
], ["........", "........", "...tn...", "....k...", "..tnkL..", ".tn.kLx.", "..nnkL..", "....kL.."],
    ["..nt.rr.", ".ntNnrYr", "..nNnrYr", "...nkrr.", "...nkL..", "..tnkLx.", ".tn.kL..", "..nnkL.."],
    "杂交·枯荣：左半枯褐、右半鲜红黄，茎也一边枯一边绿")
PLANTS["Dawnstar"] = ("晨星花", "OBgyw", [
    ".....w......",
    "....wyw.....",
    "yw..ywy..wy.",
    ".yywyYywyy..",
    "..wyYlYyw...",
    "...yYYYy....",
    "..yyY.Yyy...",
    ".yy..kL..yy.",
    ".....kL.....",
    "..xL.kL.Lx..",
    ".xLk.kL.kLx.",
    ".....kL.....",
    ".....kL.....",
], ["........", "........", "...yw...", "...yy...", "....k...", "..xLkL..", ".xLkLkx.", "..kkLk.."],
    [".y.wy.y.", "..ywyy..", ".yyYlyy.", "..yYYy..", "....k...", "..xLkL..", ".xLkLkx.", "..kkLk.."],
    "杂交·光系：晨光色的五角星花，花心一点露水蓝")


def make_plants():
    out = []
    for name, (cn, keys, herb, s1, s2_, note) in PLANTS.items():
        pal = dict(P3)
        seeds = L.recolor(EMBER_SEEDS, dict(zip(SEED_KEYS, keys)))
        seed_im = up(A(seeds, name + "_seeds", pal))
        herb_im = up(A(herb, name, pal))
        tile = up(strip([A(BLOOM_STAGES[0], "st0", pal), A(s1, "st1", pal), A(s2_, "st2", pal)]))
        record(f"Herbs/{name}Seeds.png", seed_im, 1, "T2-D 草药", f"{cn}种子（同现有种子的双粒形，换色）", f"Content/Alchemy/Garden/{name}Seeds.png")
        record(f"Herbs/{name}.png", herb_im, 1, "T2-D 草药", f"{cn}草药物品：{note}", f"Content/Alchemy/Garden/{name}.png")
        record(f"Herbs/{name}Tile.png", tile, "3 阶段横排（幼苗 / 长成 / 开花），每帧 16x16，间隔 2 px", "T2-D 草药",
               f"{cn}草药方块（frameX 0 / 18 / 36）", f"Content/Alchemy/Garden/{name}Tile.png")
        out += [seed_im, herb_im, tile]
    return out


# ------------------------------------------------------------------ potions
def px2(im, x, y, key):
    for dx in (0, 1):
        for dy in (0, 1):
            im.putpixel((x * 2 + dx, y * 2 + dy), P3[key])


POTIONS = {
    "RustTonic": ("锈药（毁灭者秘仪祭品）", ("3a1408", "7a3010", "b05a1c", "d98a3c", "f8d08a"),
                  [(3, 9, "か"), (6, 8, "き"), (5, 10, "か"), (4, 7, "こ")]),
    "MistDraught": ("雾气药剂（海盗秘仪祭品）", ("2a3e48", "56788a", "8cb0be", "c4e0e8", "f8ffff"),
                    [(3, 7, "そ"), (4, 7, "そ"), (6, 8, "そ"), (5, 10, "そ"), (6, 10, "そ"), (3, 9, "せ")]),
    "GuardDraught": ("护卫药剂（旧日军团秘仪祭品）", ("181c2c", "34425e", "5c70a0", "98b0dc", "e0f0ff"),
                     [(4, 7, "y"), (5, 7, "y"), (3, 8, "g"), (4, 8, "y"), (5, 8, "y"), (6, 8, "g"), (4, 9, "g"), (5, 9, "g"), (4, 10, "b")]),
    "BoneDraught": ("骸骨药剂（世纪花秘仪祭品）", ("4a4036", "8a7c68", "c8bca4", "ece4d0", "ffffff"),
                    [(3, 8, "と"), (4, 8, "と"), (6, 8, "と"), (5, 10, "と"), (4, 10, "ち"), (6, 10, "ち")]),
    "ArcaneElixir": ("秘药（药剂区 +8%）", ("2a1240", "5a2a8c", "8a4ad0", "c08af0", "f0dcff"),
                     [(3, 7, "y"), (6, 10, "y"), (5, 8, "g"), (7, 8, "w"), (4, 10, "w")]),
}


def make_potions():
    out = []
    for name, (label, ramp, marks) in POTIONS.items():
        im = s2.potion(ramp)
        for x, y, k in marks:
            if im.getpixel((x * 2, y * 2))[3]:
                px2(im, x, y, k)
        record(f"Herbs/{name}.png", im, 1, "T2-D 药剂", label, f"Content/Potions2/{name}.png")
        out.append(im)
    return out
