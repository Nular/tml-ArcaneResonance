"""M4 art, set 'sigils': 14 seal items, 2 ward icons, 9 counter debuff icons. Writes docs/art/m4/Arcana + Debuffs."""
import m4_lib as L
from m4_lib import pal, medallion, debuff, record

GRP = {"sky": "T1 天穹封印", "pillar": "T1 四柱共振（日耀/星旋/星云/星尘三行在 T5-b 登记）", "brick": "T4-a 古砖密令", "wind": "T4-a 静风咒",
       "dusk": "T4-b 暮帘", "carol": "T4-b 真名点唱", "wet": "T5-a 湿木咒", "hearth": "T5-a 炉心（霜月）", "magnet": "T5-a 磁乱结界",
       "gblock": "T5-b 通用封锁", "gmirror": "T5-c 通用镜像", "ganchor": "T5-c 通用锚定", "gsummon": "T5-c 通用唤引"}

# --------------------------------------------------------------------------------------------- seal symbols (7x7, local palettes)
SEALS = {}


def seal(key, name, label, bg, sym, spec, ring="gold", group=None, folder="Arcana"):
    SEALS[name] = (key, label, bg, sym, spec, ring, group or key, folder)


seal("sky", "SkySealSigil", "天穹封印：四芒星 + 紫尘，深夜蓝底", ("0a0e2c", "2a3a78"), [
    "p..w..p",
    "...w...",
    "..iwi..",
    "wwwWwww",
    "..iwi..",
    "...w...",
    "p..w..p"], "w=ffffff W=fff4b0 i=a8c0ff p=8a6ae0")

seal("pillar", "PillarSolarSigil", "四柱共振·日耀：太阳盘 + 八道光芒，红橙底", ("4a1006", "b03418"), [
    "y..y..y",
    ".y.y.y.",
    "..ooo..",
    "yyoWoyy",
    "..ooo..",
    ".y.y.y.",
    "y..y..y"], "y=ffd27a o=ffa030 W=fff4b0")
seal("pillar", "PillarVortexSigil", "四柱共振·星旋：青绿漩涡（逆时针螺线），深青底", ("08303a", "187a80"), [
    ".wwwww.",
    "w.....w",
    "w.ww..w",
    "w.w.w.w",
    "w.w.ww.",
    ".w.....",
    "..wwww."], "w=c8fff0")
seal("pillar", "PillarNebulaSigil", "四柱共振·星云：粉紫云团 + 星点，品红底", ("38083c", "9a2886"), [
    "..pp..w",
    ".pPPp..",
    "pPPPPpp",
    "pPPPPPp",
    ".ppPpp.",
    "w..pp..",
    "......w"], "p=e070c8 P=ffb0ec w=ffffff")
seal("pillar", "PillarStardustSigil", "四柱共振·星尘：一颗十字星 + 散落星点，亮蓝底", ("0a1850", "2a62c8"), [
    "w.....w",
    "...w...",
    "..www..",
    ".wwiww.",
    "..www..",
    "...w..w",
    "w.w...."], "w=ffffff i=a8d8ff")

seal("brick", "LihzahrdEdictSigil", "古砖密令：蜥蜴砖墙，中间刻着太阳纹", ("3a1a08", "8a4a18"), [
    "KKKKKKK",
    "bbKbbKb",
    "KKyyyKK",
    "bbyWybb",
    "KKyyyKK",
    "bKbbKbb",
    "KKKKKKK"], "K=2a1206 b=b0702c y=ffc040 W=fff0a0")
seal("wind", "StillWindSigil", "静风咒：一只垂着不动的风向袋（没有风），淡青底", ("224a52", "7ab8b8"), [
    "kkkkkkk",
    ".wwwww.",
    ".ooooo.",
    "..www..",
    "..ooo..",
    "...w...",
    "......."], "k=1c3c44 w=ffffff o=ff9a3a")
seal("dusk", "DuskVeilSigil", "暮帘：金杆上垂下的两幅帘，中间分开，暮紫粉底", ("38104c", "b0508a"), [
    "ggggggg",
    "PpP.PpP",
    "pPp.pPp",
    "PpP.PpP",
    "pPp.pPp",
    "PpP.PpP",
    "ppp.ppp"], "g=ffe08a P=ffb0d8 p=c05a9a")
seal("carol", "TrueNameCarolSigil", "真名点唱：一枚音符，顶上一点金火，暗靛底", ("160c30", "4a2a70"), [
    "...ww.y",
    "...w.w.",
    "...w..w",
    "...w...",
    ".www...",
    "wwww...",
    ".ww...."], "w=e8c8ff y=ffd27a")
seal("wet", "WetWoodSigil", "湿木咒：水滴落在一截年轮木桩上，深青绿底", ("082624", "1a5a50"), [
    "...u...",
    "..uUu..",
    ".uUuuu.",
    "..uuu..",
    ".NNNNN.",
    ".NtntN.",
    ".KKKKK."], "u=3c9cf0 U=a8dcff N=8f5e36 t=d6a46c n=6b4428 K=3b2416")

seal("gblock", "GenericBlockSigil", "通用封锁：一把铁锁，铁蓝底", ("1c2230", "485068"), [
    "..www..",
    ".w...w.",
    ".w...w.",
    "wwwwwww",
    "wuuKuuw",
    "wuuKuuw",
    "wwwwwww"], "w=c4c0d6 u=8a90a8 K=262236")
seal("gmirror", "GenericMirrorSigil", "通用镜像：一面椭圆手镜，带斜光，银白底", ("48506c", "a8b4d0"), [
    ".wwww..",
    "wuhhuw.",
    "whhuuuw",
    "wuuuuuw",
    ".wuuuw.",
    "..www..",
    "...b..."], "w=eef2ff u=8aa8d8 h=ffffff b=7a4520")
seal("ganchor", "GenericAnchorSigil", "通用锚定：一只船锚，深海蓝绿底", ("0c2a3a", "1c6a80"), [
    "..www..",
    "...w...",
    ".wwwww.",
    "...w...",
    "w..w..w",
    ".w.w.w.",
    "..www.."], "w=d8e8f4")
seal("gsummon", "GenericSummonSigil", "通用唤引：一口小钟，钟舌金色，紫灰底", ("241a3c", "5a4a88"), [
    "...y...",
    "..wWw..",
    "..wWw..",
    ".wWwww.",
    ".wWwww.",
    "wwwwwww",
    "..wyw.."], "w=b8a8e8 W=f4f0ff y=ffd27a")

# wards (silver ring)
seal("hearth", "HearthWard", "炉心（霜月镇印）：冰蓝水晶里的一簇火", ("143252", "5a9ad0"), [
    "...j...",
    "..jEj..",
    "..EeE..",
    ".EeEeE.",
    ".eEjEe.",
    "..eEe..",
    ".wwwww."], "j=ffe8a0 E=ff9a3a e=e05a1e w=e0f4ff", ring="silver")
seal("magnet", "MagnetWard", "磁乱结界（火星镇印）：一块马蹄形磁铁，铁白尖端，外星绿底", ("123626", "3a8a5a"), [
    "ww...ww",
    "rr...rr",
    "rr...rr",
    "rr...rr",
    ".rr.rr.",
    "..rrr..",
    "......."], "w=ffffff r=e04050", ring="silver")


def make_seals():
    out = {}
    for name, (key, label, bg, sym, spec, ring, group, folder) in SEALS.items():
        im = medallion(bg, sym, pal(spec), ring)
        out[name] = im
        ward = name.endswith("Ward")
        record("Arcana", name, im, "1（30x30 圆章，金环=秘印，银环=镇印）",
               f"{'镇印图标' if ward else '秘印物品'}：{label}",
               f"Content/Ritual/Arcana/<目录>/{name}.png", GRP[group])
    return out


# --------------------------------------------------------------------------------------------- counter debuffs (12x12 symbols)
DEBUFFS = {}


def deb(name, label, key, ramp, ol, sym, spec):
    DEBUFFS[name] = (label, key, ramp, ol, sym, spec)


deb("SkySealDebuff", "天穹封印：月总射线转速变慢", "sky", ("0a0e2c", "2a3a78", "5a6ad0", "c8d8ff"), "0a0e2c", [
    ".....w......",
    ".....w......",
    "....iwi.....",
    "....iwi...p.",
    "wwwwwWwwwww.",
    "....iwi.....",
    "....iwi.....",
    ".....w......",
    ".p...w...p..",
], "w=ffffff W=fff4b0 i=a8c0ff p=8a6ae0")
deb("PillarDebuff", "四柱共振（四根柱共用）：柱的护盾被削掉四分之一", "pillar", ("2a1a50", "5a3aa0", "a07ae0", "e8d8ff"), "2a1a50", [
    "..wwwwwwww..",
    ".wuuuuuuuuw.",
    ".wuuuuwuuuw.",
    ".wuuuwuuuuw.",
    ".wuuuuwuuuw.",
    ".wuuuwwuuuw.",
    "..wuuuwuuw..",
    "..wuuwuuuw..",
    "...wuuuuw...",
    "....wuuw....",
    ".....ww.....",
], "w=ffffff u=8a6ae0")
deb("LihzahrdEdictDebuff", "古砖密令：石巨人的激光与火球变少", "brick", ("3a1c08", "8a4a18", "d08a38", "ffd890"), "3a1c08", [
    "wwwwwwwwwwww",
    "wKwwwKwwwKww",
    "wwwwwwwwwwww",
    "wKKKKKKKKKKw",
    "wKoooooooKKw",
    "wKoyyKyyyoKw",
    "wKoooooooKKw",
    "wKKKKKKKKKKw",
    "wwwwwwwwwwww",
], "w=a05a20 K=3a1c08 o=d08a38 y=fff0a0")
deb("StillWindDebuff", "静风咒：猪龙鱼公爵的龙卷寿命减半", "wind", ("1c3c44", "3a8890", "8ad0d0", "f0ffff"), "1c3c44", [
    "kkkkkkkkkkkk",
    "..wwwwwwww..",
    "..oooooooo..",
    "...wwwwww...",
    "...oooooo...",
    "....wwww....",
    "....oooo....",
    ".....ww.....",
    ".....oo.....",
], "k=1c3c44 w=ffffff o=ff9a3a")
deb("DuskVeilDebuff", "暮帘：光之女皇的彩虹弹慢下来", "dusk", ("38104c", "8a3a90", "d070b0", "ffc0e0"), "38104c", [
    "gggggggggggg",
    "PpPp....PpPp",
    "pPpP....pPpP",
    "PpPp....PpPp",
    "pPpP....pPpP",
    "PpPp....PpPp",
    "pPpP....pPpP",
    "PpPp....PpPp",
    "pppp....pppp",
], "g=ffe08a P=ffb0d8 p=c05a9a")
deb("TrueNameCarolDebuff", "真名点唱：拜月教徒的真身被描上金边", "carol", ("160c30", "4a2a70", "a05ad0", "e8c8ff"), "160c30", [
    "....yyyy....",
    "..yyyyyyyy..",
    ".yyWWWWWWyy.",
    "yyWwwKKwwWyy",
    "yyWwKKKKwWyy",
    "yyWwwKKwwWyy",
    ".yyWWWWWWyy.",
    "..yyyyyyyy..",
    "....yyyy....",
], "y=ffd27a W=e8c8ff w=ffffff K=160c30")
deb("WetWoodDebuff", "湿木咒：哀木的火焰弹变少，伤害降低", "wet", ("082624", "1a5a50", "3a9a80", "a0f0d0"), "082624", [
    "............",
    ".NNNNNNNNN..",
    "NtttttttnN..",
    "NnnnnnnnnN..",
    ".NNNNNNNNN..",
    "..u.u.u.u...",
    "..u.u.u.u...",
    "..U.U.U.U...",
    ".....U......",
], "N=8f5e36 t=d6a46c n=6b4428 u=3c9cf0 U=a8dcff")
deb("HearthDebuff", "炉心：冰雪女王的冰弹变慢，范围内免冻结", "hearth", ("143252", "3a7ab0", "7ab8e8", "e0f4ff"), "143252", [
    ".....j......",
    "....jEj.....",
    "...jEeEj....",
    "..jEeEeEj...",
    "..EeEjEeE...",
    "..eEeEeEe...",
    "...eEEEe....",
    "..wwwwwww...",
    ".w.w.w.w.w..",
], "j=ffe8a0 E=ff9a3a e=e05a1e w=ffffff")
deb("MagnetDebuff", "磁乱结界：火星军官的护盾再生一半不出", "magnet", ("123626", "2a7a4a", "5ac080", "c8ffd8"), "123626", [
    "ww......ww..",
    "rr......rr..",
    "rr......rr..",
    "rr......rr..",
    "rrr....rrr..",
    ".rrr..rrr...",
    "..rrrrrr....",
    "...rrrr.....",
    "ss..s..ss.s.",
], "w=ffffff r=e04050 s=ffe08a")


def make_debuffs():
    out = {}
    for name, (label, key, ramp, ol, sym, spec) in DEBUFFS.items():
        im = debuff(ramp, sym, pal(spec), ol)
        out[name] = im
        record("Debuffs", name, im, "1（32x32，黑框 buff 图标）", f"克制减益图标：{label}",
               f"Content/Ritual/Arcana/<目录>/{name}.png", GRP[key])
    return out


if __name__ == "__main__":
    from PIL import Image
    s = make_seals(); d = make_debuffs()
    ours = [(n, i) for n, i in s.items()] + [(n, i) for n, i in d.items()]
    refs = [("Confused", L.ref("Confused")), ("Slow", L.ref("Slow")), ("Celestial", L.ref("Celestial_Sigil"))]
    for n, p in [("MirrorVeil", "Ritual/MirrorVeilSigil.png"), ("QSigil", "Ritual/Arcana/CrystalFork/QueenSlimeSigil.png"), ("TrueSight", "Ritual/Arcana/TrueSight/TrueSightSigil.png")]:
        refs.append((n, L.load(L.ROOT / "Content" / p)))
    L.comparison(r"C:\Users\yuanu\.kiro\crew\scratch\m4art\c3.png", ours, refs, rows=((3, 0), (1, 2)), wrap=1500)
