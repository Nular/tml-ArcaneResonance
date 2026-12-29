"""A matched pair of sprites. The fill is clipped in-game to the stored amount."""
from pxlib import ROOT, PAL, art, hx, tile_sheet, up

POT = [
    ".....OOOOOO.....",
    "....OgyyygBO....",
    "....OBbbbBbO....",
    "....oygggBbo....",
    "...odyyyyygDo...",
    "..ohlmdmddDDoD..",
    ".ohhdDDDDDDDmDo.",
    ".olldDDDDDDDDDo.",
    ".olmDDDDDDDDDDo.",
    ".olmDDDDDDDDDDo.",
    ".olmDDDDDDDDDDo.",
    ".omdDDDDDDDDDDo.",
    "..odmDDDDDDmDo..",
    "..OgylllllmgBO..",
    "..OBggbgbbBbBO..",
    "...OOOOOOOOOO...",
]
FLUID = [
    "................",
    "................",
    "................",
    "................",
    "................",
    ".....w55544.....",
    "....h5555554....",
    "....555555544...",
    "...h555555544...",
    "...5555555444...",
    "...5555554444...",
    "...4555554444...",
    ".....444444.....",
    "................",
    "................",
    "................",
]

if __name__ == "__main__":
    target = ROOT / "Content" / "Alchemy"
    palette = PAL | {"D": hx("203456"), "m": hx("569aa9"), "o": hx("172138"),
                     "d": hx("336777"), "l": hx("8ee0da"), "O": hx("3b2334")}
    jar = art(POT, palette)
    up(jar).save(target / "AspectJarItem.png")
    up(tile_sheet(jar, 2, 2)).save(target / "AspectJarTile.png")
    up(art(FLUID)).save(target / "JarLiquid.png")
