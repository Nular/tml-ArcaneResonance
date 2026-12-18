#!/usr/bin/env python3
"""Offline layout audit of this mod's panels (M5 B).  Run:  python tools/ui_layout_audit.py [lineheight ...]

The panels size and place everything from the screen size in UI units (pixels / UI scale) and the measured line height of the
vanilla MouseText font (UiDraw.LineHeight(1)). Nobody could measure that height here (the font is compressed inside Mouse_Text.xnb), so the
audit runs it for 24 and 30 (the range the vanilla font can have) unless you pass others. The formulas are copied from the code
(CodexPanel.Relayout, ResearchPanel.Relayout, AspectSynthesisPanel.Relayout, TrueNamePanel.Relayout, GlyphAssemblyPanel.Update /
AssemblyBoard, PillarSpreadView.PlaceAround); change both when you change one. Prints one line per check: OK or the overflow in pixels.
shortcut: the glyph palette uses the real glyph counts per lane (13 form + 3 circle, 23 effect, 8 enhance, 4 control, 2 trigger, 10 seal) but
the row count and preview lines are assumptions; the in-game numbers are the ones that count.
"""
import math
import sys

SCREENS = [(1366, 768, 1.0), (1366, 768, 1.45), (1920, 1080, 1.0), (1920, 1080, 1.45)]


def clamp(v, a, b):
    return max(a, min(b, v))


def codex(w, h, lh):
    out = []
    width = clamp(w - 560, 640, 940)
    width = min(width, w - 70)
    height = clamp(h - 190, 380, 640)
    height = min(height, h - 100)
    top = max(70, min((h - height) * 0.42, h - height - 24))
    W, H = int(width), int(height)
    pw, ph = W // 2 - 6 - 18, H - 18 - 26
    bh = max(28, lh + 8)
    sy = 18 + 12 + bh + 8
    sh = lh + 8
    nh = 2 * lh + 10
    next_top = 18 + ph - nh - 12
    well_top, well_bottom = sy + sh + 8, next_top - 8
    well = well_bottom - well_top
    out.append(("图录 左栏列表高度", well, well >= 4 * (lh + 6), f"{well}px，够 {well // (lh + 6)} 行"))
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
    W = int(min(clamp(w - 40, 640, 716), w - 16))
    H = int(min(clamp(h - 130, 440, 520), h - 60))
    pad, gap = 28, 10
    plaque_h, bh, pal_h = max(30, lh + 6), max(28, lh + 6), 56 + lh
    left_w, right_w = (150, 206) if W >= 700 else (130, 176)
    sheet_w = W - 2 * pad - left_w - right_w - 2 * gap
    main_top = pad + plaque_h + 10
    bottom = H - pad
    main_bottom = bottom - pal_h - 8
    main_h = main_bottom - main_top
    out.append(("研究桌 六角盘高度(需 231)", main_h - 231, main_h >= 231, f"{main_h}px，余 {main_h - 231}"))
    out.append(("研究桌 六角盘宽度(需约 254)", sheet_w - 254, sheet_w >= 254, f"{sheet_w}px"))
    btn_top = bottom - 4 * bh - 18
    scrap = btn_top - 8 - main_top
    out.append(("研究桌 右栏文字区(滚动)", scrap, scrap >= 100, f"{scrap}px"))
    pal_w = left_w + gap + sheet_w - 8
    slot = min(40, pal_w / 18)
    out.append(("研究桌 魔素托盘每格宽(计数 3 位约 21)", slot, slot >= 21, f"{slot:.1f}px"))
    out.append(("研究桌 底部不出屏", H - 0, H <= h - 40, f"桌 {W}x{H}，屏 {int(h)}"))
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
    line_h = lh + 2
    W = clamp(w - 24, 580, 860)
    inner = W - 2 * 28 - 12
    max_h = max(440, h - 80)
    plaque_h = max(30, lh + 6)
    head_h = max(40, plaque_h + 10)
    avail = max_h - 2 * 28 - head_h - 14
    out = []
    for rows in (4, 5, 6):
        found = None
        need = 0
        for pal_stride in (38, 34, 30, 27):
            cols = max(1, int((inner / 6) / pal_stride))
            pal_h = line_h + math.ceil(23 / cols) * pal_stride
            slots_top = line_h + pal_h + line_h + 6
            rows_bottom = slots_top + rows * 50  # row 50 high, the name stands left of the cells
            for preview, help_lines in ((5, 4), (5, 2), (3, 2), (3, 0), (2, 0), (1, 0)):
                need = rows_bottom + 10 + line_h + (preview + 2) * line_h + 6 + help_lines * line_h
                if need <= avail:
                    found = (pal_stride, preview, help_lines, need)
                    break
            if found:
                break
        label = f"字形装配 {rows} 行槽位（面板宽 {int(W)}）"
        if found:
            out.append((label, avail - found[3], True, f"格距 {found[0]}，预览 {found[1]} 行，帮助 {found[2]} 行，需 {int(found[3])}/{int(avail)}px"))
        else:
            out.append((label, avail - need, False, f"放不下：最小配置仍需 {int(need)}px，可用 {int(avail)}px"))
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
