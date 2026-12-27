"""Original two-faced bell hammer. Run from any directory with Python 3."""
import math
from pathlib import Path
import struct
import zlib

OUT = Path(__file__).resolve().parents[2] / "Content" / "Hammers"
COLORS = {
    ".": "00000000", "#": "171323", "b": "483047", "o": "9c5436", "s": "cf8039",
    "g": "f0b654", "y": "ffe494", "w": "fff7d0", "n": "283051", "r": "424d75",
    "l": "8695bb", "i": "cddaf1", "c": "4bb1b8", "t": "adfff0", "p": "773f39",
}
# Hammer axis +X. The two rims have different silhouettes, with a notch in the iron.
HEAD = [
    "..############..",
    ".#wwwwyy#yywyg#.",
    ".#ylrrrn#rrrlo#.",
    ".#gsssssosssgo#.",
    "..#b#oyyygo#b#..",
    "...#nynnnngn#...",
    "..#rgyntcnybr#..",
    ".#ogyncttcnysb#.",
    ".#wyntwyywtnyo#.",
    ".#ggnctggtcnso#.",
    "..#osynggnyob#..",
    "...#rgysygor#...",
    "..#l#booob#rn#..",
    ".#ywygsssgyygs#.",
    ".#ilrrrrrrrnlo#.",
    ".#snnnnbnnnnno#.",
    ".#gyggggggssgo#.",
    "..##os####so##..",
    "....##....##....",
]
HANDLE = [
    "..##..............####....",
    ".#yg##############syyg##..",
    "#gts#ygyyyyyyyyygyolwiso##",
    "#ycsbopoopooopooosnrnroonn",
    "#so#opbopbopbopbposnnobbb#",
    ".##.##############bsoo##..",
    "..................####....",
]


def chunk(tag, data):
    return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))


def write(name, rows):
    raw = b"".join((b"\0" + b"".join(bytes.fromhex(COLORS[c].ljust(8, "f")) * 2 for c in row)) * 2 for row in rows)
    header = struct.pack(">IIBBBBB", len(rows[0]) * 2, len(rows) * 2, 8, 6, 0, 0, 0)
    (OUT / (name + ".png")).write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header)
                                       + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def sample(x, y, shortened=0):
    if 22 <= x < 38 and 0 <= y < len(HEAD) and HEAD[y][x - 22] != ".":
        return HEAD[y][x - 22]
    if x < 14:
        x -= shortened
    if 0 <= x < 26 and 6 <= y <= 12:
        return HANDLE[y - 6][x]
    return "."


if __name__ == "__main__":
    assert all(len(row) == 16 for row in HEAD) and all(len(row) == 26 for row in HANDLE)
    write("VigilSwing", [[sample(x, y) for x in range(38)] for y in range(19)])
    # A shorter haft and a three-quarter view fit the inventory slot.
    def icon(x, y):
        u, v = x - 17, y - 9
        return sample(round(29 + (u - v) / math.sqrt(2)), round(9 + (u + v) / math.sqrt(2)), 7)
    write("VigilHammer", [[icon(x, y) for x in range(28)] for y in range(28)])
