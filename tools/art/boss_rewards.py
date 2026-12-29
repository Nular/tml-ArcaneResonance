"""Original 2x2 sprites for the four treasure bags and gilded relics."""
from PIL import Image
from pxlib import art, check, hx, save, tile_sheet, up

NAMES = ("Twinbloom", "Starwell", "Curator", "OffKey")
GOLD = {k: hx(v) for k, v in zip("Oblgyaw", "512336 8d4127 ca7026 f7ac2a ffd74f ffea85 fffbd5".split())}
# Each pouch uses a different fabric; the moth's lining changes from fire to rain.
FABRIC = (
    "361d3b 661f40 ab3544 eb5147 ff954d ffc478",
    "17194b 303279 21529c 278fbf 39dacc 95ffdf",
    "31162e 5f203a 9f2644 c73e44 f27153 ffd38b",
    "251237 43205e 652894 9047ce bc75e9 e7b4ff",
)
LINING = "192042 2e356a 355299 337ec8 51cdd3 a3f8e1"
TRIM = (
    "bd3943 ff8c53 fffab0",
    "17478a 57e8e2 e1ffff",
    "2e4269 3cbcdf a2ffee",
    "667822 c4db34 f9ffa0",
)


def stamp(im, x, y, rows, inks):
    glyph = art(rows, inks)
    im.alpha_composite(glyph, (x, y))


def bag(i):
    outline = (
        "....00..00......",
        "...0530045000...",
        "...0445522440...",
        "....03324320....",
        "...0OayyyygO0...",
        "..0yOllgglbOy0..",
        "..003443332200..",
        "..044333322210..",
        ".05443333222110.",
        ".04433333222110.",
        "0544333332221110",
        "0443333322221110",
        "0333322222211110",
        "0233222222111110",
        "0011111111111100",
        ".0bgggglllbbbO0.",
        "..000000000000..",
    )
    cloth = {k: hx(v) for k, v in zip("012345", FABRIC[i].split())}
    inks = GOLD | cloth | {k: hx(v) for k, v in zip("rst", TRIM[i].split())}
    im = art(outline, inks)
    if i == 0:
        blue = {k: hx(v) for k, v in zip("012345", LINING.split())}
        right = art(outline, inks | blue)
        im.paste(right.crop((8, 0, 16, 17)), (8, 0))
        stamp(im, 1, 6, (
            ".....O..O.....",
            ".OO..OggO..OO.",
            ".gasObyybOaaO.",
            ".brsgOwwOgylO.",
            "..ObsOttOygO..",
            "...bgOysOgl...",
            "..OaOlgglOyO..",
            "..Og..bb..lO..",
        ), inks)
    elif i == 1:
        stamp(im, 1, 6, (
            "......yy......",
            ".....gaag.....",
            "..OOOawwaOOO..",
            "OatsgrttrgstaO",
            ".OssbrssrbssO.",
            "..OrrOggOrrO..",
            "....OssrsO....",
            ".....t..s.....",
        ), inks)
    elif i == 2:
        stamp(im, 1, 6, (
            ".....OggO.....",
            "..aaaOssOaaa..",
            ".awyygttgyyaO.",
            ".alggrssrgglO.",
            ".ayygrssrggyO.",
            "OgbblyggylbbgO",
            ".OOOObllbOOOO.",
            "....4.OO.4....",
        ), inks)
    else:
        stamp(im, 1, 5, (
            "......54......",
            ".....4224.....",
            "....420024....",
            "...43000034...",
            "..5300000034..",
            "..40ts00st03..",
            "..431s00s023..",
            ".422300003224.",
            "....4gssg3....",
            "....O.tt.O....",
        ), inks)
    return im


# Left half of each cast figure. One art pixel represents two screen pixels.
FIGURES = (
    (
        "........OO..",
        "OO.....OagO.",
        "OaOOO...OlO.",
        "OgwaaOO..ObO",
        "OlygaayO.Oyg",
        ".bylygggOgaw",
        ".OgbgyylOgyg",
        ".bgbllgbyOly",
        "..bggblbOagy",
        "..OblgOOgaww",
        "...OblglOayy",
        "...OyaOgOggl",
        "..OgyblgOblg",
        "...Oaggb.Oll",
        "....ObgyO.Ob",
        ".....Olb....",
        "....OglO....",
        "....blO.....",
        "....OO......",
        "............",
    ),
    (
        ".........OO.",
        "........OwgO",
        ".........OlO",
        "..........Ob",
        "..........Oy",
        ".........Oag",
        "O.......Ogyy",
        "OyOOOOOgyawO",
        "OgaaaayygbOw",
        ".bwgggglOgOy",
        ".OlybllggbOb",
        "..Obgyagllbg",
        "....ObllObgy",
        "......OO.Oya",
        "........OygO",
        "........OlO.",
        ".........Olg",
        "..........OO",
        "............",
        "............",
    ),
    (
        "..........OO",
        ".........Ogg",
        "..OO....Ogwa",
        ".OagOOOOgygy",
        ".ObyaaaagOll",
        ".OgywwaalOgy",
        ".OyaalggOgyw",
        ".OayyglyOgaw",
        ".OaallggOgyy",
        ".OyyaylyObgg",
        ".OallggglObl",
        ".OyyyaaylOgl",
        "OgyyggllgOly",
        "Obblllllblgg",
        ".OOOOggglObg",
        "...OgOOOb.Ob",
        "...Ob...O...",
        "..Oyg.......",
        "..ObO.......",
        "...O........",
    ),
    (
        ".......O....",
        "......OaO...",
        "......OygO..",
        "......OgllOO",
        "......Olygaa",
        "......Oagglb",
        ".....OgybOOO",
        ".....OgbOwyO",
        "...O.OybOggO",
        "..OyOOggbOOO",
        ".Oagggbyylbb",
        ".Obylgbbgayg",
        "..OygOggbgaa",
        "..OybOlglbyg",
        ".OglblOagObg",
        ".OgblyOggOll",
        "OglOybOlybOb",
        "ObOgO.OgbO.O",
        "..Ob..OlO...",
        "......O.....",
    ),
)

ICONS = (
    (
        ".....O..",
        "OO..OaO.",
        "OayO.ObO",
        "OgyyOgyy",
        ".blglOww",
        "..Ogbygy",
        "..ObgOya",
        "..OgyObg",
        "...OglOl",
        "....Ol.O",
        "...OgO..",
        "...OO...",
    ),
    (
        "......Og",
        ".......l",
        "......Oy",
        "O....Oag",
        "OyOOOgwO",
        "OgaayOya",
        ".bggglOg",
        "..OllOgg",
        "....ObOb",
        ".....OgO",
        "......Ol",
        ".......O",
    ),
    (
        "......OO",
        ".O...Oyg",
        ".OyOOgya",
        ".OaayObg",
        ".OgllOgw",
        ".OaygOya",
        ".OglgObg",
        "OayyylOg",
        "Obllbgbl",
        ".OOOgOOl",
        "..OgO..O",
        "..OO....",
    ),
    (
        "....O...",
        "....Og.O",
        "....Oayg",
        "....OgbO",
        "...OglOO",
        "..OygOwO",
        ".OaggbOO",
        "..Oglyay",
        "..OylOgl",
        ".OgblOyl",
        ".ObOgbOb",
        "O..Ob..O",
    ),
)
PLINTH = (
    "...OOOOOOOOO",
    "..Owaayayyyy",
    "..Obgggggygg",
    "...OblllOlyw",
    "...OgOblOgyy",
    "..OygbbllOgl",
    ".Owyaggggggg",
    "Ogggggglllll",
    "OOOOOOOOOOOO",
)
FOOT = (
    "..OOOOOO",
    ".Owaayyy",
    ".Obggyyg",
    "..OllObg",
    ".OgbylgO",
    "Oayggggg",
    "Obllllll",
    "OOOOOOOO",
)


def gilt(half):
    # Edges facing away from the top left reflect darker amber.
    shade = str.maketrans("Oblgyaw", "Obblgya")
    return art([row + row[::-1].translate(shade) for row in half], GOLD)


def export(image, name, size):
    texture = up(image)
    assert check(texture, name)
    save(texture, f"Content/BossRewards/{name}.png", size)


def build():
    plinth = gilt(PLINTH)
    foot = gilt(FOOT)
    crowns = Image.new("RGBA", (96, 20))
    bases = Image.new("RGBA", (96, 32))
    for i, name in enumerate(NAMES):
        export(bag(i), name + "Bag", (32, 34))
        relic = Image.new("RGBA", (16, 20))
        icon = gilt(ICONS[i])
        crown = gilt(FIGURES[i])
        if i == 1:
            # One trailing lure arcs to the left above the ray's wings.
            crown.paste(art((
                "..OOO.......",
                ".OwayOO.....",
                "..OllgaO....",
                ".....ObO....",
                "......OgO...",
            ), GOLD), (5, 0))
            icon.paste(art((
                "..OwO.....",
                "...ObO....",
            ), GOLD), (3, 0))
        relic.paste(icon, (0, 0))
        relic.paste(foot, (0, 12))
        export(relic, name + "Relic", (32, 40))
        crowns.paste(crown, (i * 24, 0))
        bases.paste(plinth, (i * 24, 23))
    export(crowns, "BossRelicTile_Crowns", (192, 40))
    export(tile_sheet(bases, 12, 4), "BossRelicTile", (216, 72))


if __name__ == "__main__":
    build()
