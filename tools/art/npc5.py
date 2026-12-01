"""Town NPC sheets (M2-5 A1 scholar, B2 witch): 40x1400 = 25 frames of 40x56, Guide layout (AnimationType = Guide),
plus 26x26 head icons. Characters face LEFT like vanilla town NPC sheets.

Run from the repo root:  python tools/art/npc5.py
Frame roles (from the Guide layout, checked against ExampleMod's ExamplePerson.png):
  0-1 stand, 2-15 walk (body up 1 art px on 3-5 and 10-12), 16 talk (hand out), 17 arm forward,
  18 sit, 19 stand, 20 talk (mouth open), 21-24 throw attack (arm up, forward, forward, half).
Each frame is composed from parts at art resolution (20x28), then x2.
"""
import math
from PIL import Image
from pxlib import hx, art, up, save, check
from sprites2 import P2, outline_auto

PN = dict(P2)
PN.update({k: hx(v) for k, v in {
    "ä": "a0603c", "ö": "dc9a6a", "ü": "f4c896",  # skin dark / mid / light
    "β": "1c1420", "δ": "3a2c30",  # boots
}.items()})

BOB = {3, 4, 5, 10, 11, 12}


def A(rows, name):
    return art(rows, PN, name=name)


def robe(out, mid, lite, seam, belt=None):
    rows = [
        "...OppppO...",
        "..OppSpppO..",
        "..OpPSppvO..",
        "..OpPSppvO..",
        "..OpPSpvvO..",
        ".OppPSppvvO.",
        ".OpPPSppvvO.",
        ".OpPPSppvvO.",
        "OppPPSpppvvO",
        "OpPPPSppvvvO",
        "OSSSSSSSSSSO",
    ]
    if belt is not None:
        rows[belt] = rows[belt][:2] + "B" * 8 + rows[belt][10:]
    m = {"O": out, "p": mid, "P": lite, "v": out if out != mid else mid, "S": seam}
    return ["".join(m.get(ch, ch) for ch in r) for r in rows]


SLEEVE = ["OpO", "OPO", "OpO", "OpO", "OpO", "äöä"]
ARM_FWD = ["OOOO..", "pPppüö", "OOOOöä"]
ARM_UP = ["üö", "Op", "OP", "Op", "Op"]


def recol(rows, m):
    return ["".join(m.get(ch, ch) for ch in r) for r in rows]


def build(head_rows, head_xy, robe_rows, cols, mouth, blink=None):
    """cols maps the sleeve/arm placeholders (O p P) to the robe colours."""
    frames = []
    for f in range(25):
        im = Image.new("RGBA", (20, 28), (0, 0, 0, 0))
        dy = -1 if f in BOB else 0
        # feet
        if 2 <= f <= 15:
            t = (f - 2) / 14 * math.tau
            fa, fb = 8 + round(2 * math.sin(t)), 11 - round(2 * math.sin(t))
        elif f == 18:
            fa, fb = 5, 7
        else:
            fa, fb = 8, 11
        feet = Image.new("RGBA", (20, 28), (0, 0, 0, 0)); fp = feet.load()
        for x in (fa, fa + 1):
            fp[x, 26] = PN["β"]; fp[x, 25] = PN["δ"]
        for x in (fb, fb + 1):
            fp[x, 26] = PN["β"]; fp[x, 25] = PN["δ"]
        im.alpha_composite(feet)
        im.alpha_composite(A(robe_rows, "robe"), (4, 15 + dy) if f != 18 else (4, 16))
        hr = list(head_rows)
        if f == 20 and mouth:
            r, c, ch = mouth; hr[r] = hr[r][:c] + ch + hr[r][c + 1:]
        im.alpha_composite(A(hr, "head"), (head_xy[0], head_xy[1] + dy + (1 if f == 18 else 0)))
        # front arm
        swing = round(math.sin((f - 2) / 14 * math.tau)) if 2 <= f <= 15 else 0
        if f in (17, 22, 23):
            im.alpha_composite(A(recol(ARM_FWD, cols), "arm_fwd"), (0, 17 + dy))
        elif f == 21:
            im.alpha_composite(A(recol(ARM_UP, cols), "arm_up"), (4, 11 + dy))
        elif f in (16, 24):
            im.alpha_composite(A(recol(SLEEVE, cols), "sleeve"), (4, 16 + dy))
        else:
            im.alpha_composite(A(recol(SLEEVE, cols), "sleeve"), (6 - swing, 16 + dy + (1 if f == 18 else 0)))
        frames.append(up(im))
    sheet = Image.new("RGBA", (40, 1400), (0, 0, 0, 0))
    for f, im in enumerate(frames):
        sheet.paste(im, (0, f * 56))
    return sheet


def head_icon(head_rows, outline):
    hd = A(head_rows, "head")
    im = Image.new("RGBA", (13, 13), (0, 0, 0, 0))
    im.alpha_composite(hd, ((13 - hd.width) // 2, 13 - hd.height - 1 if hd.height < 12 else 0))
    return up(outline_auto(im, PN[outline]))


# Scholar: grey hair and beard, brass spectacles, deep blue-violet robe with a gold seam.
SCHOLAR_HEAD = [
    "..sQQQs.",
    ".sQuuQqs",
    ".üüüQqqs",
    "üySyüqqs",
    "üüüüöqqs",
    ".üöööqs.",
    ".öuuöss.",
    "..uuö...",
]
SCHOLAR_ROBE = robe("V", "v", "p", "g")
SCHOLAR_ARM = {"O": "V", "p": "v", "P": "p"}

# Witch: tall bent hat with an ember band, red hair, black-violet robe with a green belt.
WITCH_HEAD = [
    ".......VvV.",
    "......Vpv..",
    "......Vpv..",
    ".....VppvV.",
    ".....VPpvV.",
    "....VPppvvV",
    "....VEEEEeV",
    "VvvvvvvvvvV",
    "..üüüeeef..",
    ".üSüüöeef..",
    "üüüüööeff..",
    ".üäöööeff..",
    "..ööö.eff..",
    "...ö...f...",
]
WITCH_ROBE = [r.replace("B", "L") for r in robe("S", "V", "v", "V", belt=4)]
WITCH_ARM = {"O": "S", "p": "V", "P": "v"}


def main():
    jobs = [
        ("Content/Npcs/ScholarNPC.png", build(SCHOLAR_HEAD, (6, 7), SCHOLAR_ROBE, SCHOLAR_ARM, (6, 2, "ä")), (40, 1400)),
        ("Content/Npcs/ScholarNPC_Head.png", head_icon(SCHOLAR_HEAD, "S"), (26, 26)),
        ("Content/Npcs/WitchNpc.png", build(WITCH_HEAD, (4, 1), WITCH_ROBE, WITCH_ARM, (11, 2, "M")), (40, 1400)),
        ("Content/Npcs/WitchNpc_Head.png", head_icon(WITCH_HEAD[3:], "S"), (26, 26)),
    ]
    for rel, im, size in jobs:
        check(im, rel.split("/")[-1])
        save(im, rel, size)


if __name__ == "__main__":
    main()
