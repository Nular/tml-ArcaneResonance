#!/usr/bin/env python3
"""Offline layout audit of this mod's panels (M5 B).  Run:  python tools/ui_layout_audit.py [lineheight ...]

The font line height and screen sizes are samples in UI pixels. Keep this quick check
runnable without .NET or tModLoader. The compiled regression in tools/rite_matrix/UiRegression.cs
also exercises the actual CodexLayout / AssemblyLayout, live glyph table and individual hit targets.
"""
from collections import Counter
import math
from pathlib import Path
import re
import sys

GLYPHS = (Path(__file__).resolve().parents[1] / "Common/Casting/Glyph.cs").read_text(encoding="utf-8")
LANES = Counter(re.findall(r"new\(GlyphId\.\w+, GlyphKind\.(\w+),", GLYPHS))
SCREENS = [(1366, 768, 1.0), (1366, 768, 1.45), (1920, 1080, 1.0), (1920, 1080, 1.45)]


def clamp(v, a, b):
    return max(a, min(b, v))


def codex(w, h, lh):
    out = []
    w, h = int(w), int(h)
    W = min(clamp(w - 560, 640, 940), w - 70)
    # Allow four rows even when every visible row is a category. Deduct the 4px well border on both sides.
    row = lh + 10
    fixed = 18 + 26 + 12 + max(28, lh + 8) + (lh + 8) + 8 + (2 * lh + 10) + 12
    H = min(max(clamp(h - 190, 380, 640), fixed + 3 * 8 + 4 * row), h - 40)
    gap = clamp((H - fixed - 4 * row) // 3, 1, 8)
    tree = H - fixed - 3 * gap
    top = min(h - H - 20, max(70, int((h - H) * 0.42)))
    pw, ph = W // 2 - 6 - 18, H - 18 - 26
    out.append(("图录 左栏列表高度", tree, tree >= 4 * row, f"{tree}px，够 {tree // row} 行分类"))
    room = pw - 28 - 22 - 18
    cols = max(1, room // 50)
    out.append(("图录 物品图标换行", room, cols * 50 <= room, f"正文宽 {room}px，每行 {cols} 件"))
    rule = max(66, 16 + 2 * lh + 8)
    out.append(("图录 右栏页眉不压分隔线", rule - (14 + 2 * lh), rule - (14 + 2 * lh) >= 0, f"余 {rule - (14 + 2 * lh)}px"))
    text_h = ph - rule - 10 - 16
    out.append(("图录 右栏正文高度", text_h, text_h >= 120, f"{text_h}px"))
    out.append(("图录 书底部不出屏", h - (top + H), top + H <= h - 20, f"书 {W}x{H}，顶 {int(top)}，底距屏 {int(h - top - H)}px"))
    out.append(("图录 书签不出屏右缘", w - (W + (w - W) / 2 + 26), (w - W) / 2 + W + 26 <= w, f"书签右缘距屏 {int(w - ((w - W) / 2 + W + 26))}px"))
    # four-pillar spread (560x400) inside the screen
    ok = h >= 416 and w >= 576
    out.append(("四柱合页 560x400 在屏内", h - 416, ok, "放得下" if ok else f"屏高 {int(h)} < 416，上下被截 {416 - int(h)}px（已知限制）"))
    return out


def desk(w, h, lh):
    out = []
    W = min(clamp(int(w) - 40, 640, 774), int(w) - 16)
    H = min(clamp(int(h) - 130, 440, 548), int(h) - 60)
    pad, gap = (16 if H < 460 or W < 640 else 24), 8
    bh, pal_h = max(28, lh + 6), 8 + 2 * max(26, lh + 4)
    content = W - 2 * pad
    left_w, right_w = min(152, int(content * 0.22)), min(226, int(content * 0.32))
    main_h = H - 2 * pad - 2 * gap - bh - pal_h
    board_h = main_h - max(bh, math.ceil(lh * 0.85) * 2) - gap
    sheet_w = content - left_w - right_w - 2 * gap
    radius = min(21, (sheet_w - 12) / (math.sqrt(3) * 7), (board_h - 12) / 11)
    out.append(("研究桌 六角格半径", radius, radius >= 11, f"{radius:.1f}px，盘面 {sheet_w}×{board_h}"))
    scrap = main_h - 2 * bh - 5 - gap - 23
    out.append(("研究桌 右栏文字区(滚动)", scrap, scrap >= 2 * lh, f"{scrap}px"))
    slot = (content - 8) // 9
    icon = max(1, min(24, slot // 2 - 4, slot - 32))
    amount = slot - icon - 8
    out.append(("研究桌 两排魔素每格的计数宽度", amount, amount >= 24, f"{amount}px，图标另占 {icon}px"))
    out.append(("研究桌 底部不出屏", H, H <= h - 40, f"桌 {W}x{H}，屏 {int(h)}"))
    return out


def synth(w, h, lh):
    W = int(min(clamp(w - 40, 420, 520), w - 16))
    H = int(min(clamp(h - 130, 340, 400), h - 60))
    pad = 28
    bh = max(28, lh + 6)
    slot_y = pad + bh + 24
    slot_h = 72 + lh + 6
    go_y = slot_y + slot_h + 8
    st_y = go_y + bh + 10
    left = H - st_y - pad
    return [("合成页 状态文字区(需 2 行)", left - 2 * (lh + 3), left >= 2 * (lh + 3), f"{left}px，{left // (lh + 3)} 行")]


def truename(w, h, lh):
    W = int(min(clamp(w - 40, 560, 680), w - 16))
    H = int(min(clamp(h - 130, 470, 520), h - 60))
    pad = 28
    main_top = pad + max(40, max(30, lh + 6) + 10)
    main_h = H - pad - main_top
    # circle block: centre 122 + ring 108 below the page top, then 3 text lines of (lh+4)
    need = 122 + 118 + 2 * (lh + 4) + (lh + 4)
    return [("真名之书 圆环加两行线索", main_h - 12 - need, main_h - 12 >= need, f"页高 {main_h - 12}px，需 {need}px")]


def glyph(w, h, lh):
    # Independent fit check with a long label and the largest book available at each visible row count.
    line = lh + 2
    inner = min(int(w) - 24, 860) - 68
    frame = 70 + max(40, line + 14)
    tab = line + 4
    footer = 8 + 2 * line
    longest = max(LANES.values())

    def grid(width, stride):
        return math.ceil(longest / max(1, width // stride)) * stride

    out = []
    for rows, cells, heads, seals in ((4, 3, 0, 0), (5, 6, 1, 0), (6, 12, 2, 2)):
        height = int(h) - frame - 80
        pitch = 50
        row_width = inner
        mode = "六栏"
        for stride in range(38, 29, -1):
            content = tab + grid(inner // 6, stride) + 6 + rows * pitch
            if content + footer <= height:
                break
        else:
            mode = "侧栏"
            lane = min(240, inner // 3)
            row_width -= lane + 16
            tabs = 3 * tab + 4
            ideal = max(rows * pitch, tabs + 4 * 38) + footer
            height = min(int(h) - frame - 20, max(ideal, height))
            pitch = max(line + 3, 30, min(pitch, (height - footer) // rows))
            for stride in range(38, 17, -1):
                content = max(tabs + grid(lane, stride), rows * pitch)
                if content + footer <= height:
                    break
        gaps = 12 * (int(heads > 0) + int(seals > 0))
        cell = min(34, pitch - 14, (row_width - 84 - gaps) // (cells + seals)) - 4
        preview = min(5, (height - content - 8) // line - 1)
        ok = len(LANES) == 6 and preview >= 1 and stride >= 22 and cell >= 18 and pitch >= line
        label = f"字形装配 {rows} 行槽位（面板宽 {inner + 68}）"
        detail = f"{mode}，格宽 {cell}，预览 {preview} 行，至少需 {content + footer}/{height}px"
        out.append((label, height - content - footer, ok, detail))
    return out


def main():
    lhs = [int(a) for a in sys.argv[1:]] or [24, 30]
    bad = 0
    for lh in lhs:
        for sw, sh, scale in SCREENS:
            w, h = sw / scale, sh / scale
            print(f"\n== 行高 {lh}，屏 {sw}x{sh}，界面缩放 {scale}（界面单位 {int(w)}x{int(h)}）")
            for fn in (codex, desk, synth, truename, glyph):
                for name, _, ok, note in fn(w, h, lh):
                    print(f"  {'OK ' if ok else '!! '} {name}: {note}")
                    bad += 0 if ok else 1
    print(f"\n{bad} 项不通过")
    return int(bad > 0)


if __name__ == "__main__":
    sys.exit(main())
