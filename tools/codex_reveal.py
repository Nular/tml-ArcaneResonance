#!/usr/bin/env python3
"""Offline copy of the codex reveal rules (CodexPlayer.Reveal / RevealFrom), M5 B.  Run from the repo root:

    python tools/codex_reveal.py [--open id,id,...] [--why id] [--late]

--late = the Lunatic Cultist is down: the late-game pages gated by CodexEntry.RevealOnly (CodexData.M5B.cs) may be pending.

Starting state = the pages that open from the start (no .Locked(...)), plus the ones named by --open. It then applies the two rules of
docs/dev/m3/r4-codex.md section 1 exactly like the game does and prints, per category, how many pages are open / pending / hidden, and
the pending pages. --why id prints which open page makes <id> pending. It reads the same files as tools/codex_check.py (entry table, zh-Hans hjson,
aliases of CodexIndex.cs). It cannot know the unlock rules (they are C# lambdas), so it answers "what shows at the start" and "what does a
page you open drag in", not "what is open at progress X"; for that use the debugger action "图录：按当前进度列各章 ..." in the game.
shortcut: Chinese keywords only (the alias table is Chinese); the English text uses titles only, as the game does.
"""
import glob
import re
import sys

sys.path.insert(0, "tools")
import codex_check as cc  # noqa: E402

TEXT_KEYS = ("Lore", "What", "How", "Obtain")
ASCII_WORD = re.compile(r"[A-Za-z0-9]")


def is_word(c):
    return bool(ASCII_WORD.match(c))


def parse_table():
    entries = {}
    cats = []
    order = []
    for path in sorted(glob.glob("Content/Codex/CodexData*.cs")):
        text = open(path, encoding="utf-8").read()
        m = re.search(r"CategoryOrder = \{(.*?)\};", text, re.S)
        if m:
            cats = re.findall(r'"(\w+)"', m.group(1))
        for part in re.split(r'(?=\bE\("[\w.]+",\s*"\w+"\))', text):
            h = re.match(r'E\("([\w.]+)",\s*"(\w+)"\)', part)
            if not h:
                continue
            body = part.split(";", 1)[0]
            entries[h.group(1)] = {"cat": h.group(2), "locked": ".Locked(" in body, "prefix": (re.search(r'\.TextPrefix\("(\w+)"\)', body) or [None, None])[1], "see": set()}
            order.append(h.group(1))
            for mm in re.finditer(r"\.See\(([^)]*)\)", body):
                entries[h.group(1)]["see"].update(re.findall(r'"([\w.]+)"', mm.group(1)))
            for mm in re.finditer(r'\.Step\("\w+",[^;]*?"([a-z]+\.[a-z0-9_]+)"\)', body):
                entries[h.group(1)]["see"].add(mm.group(1))
    for path in sorted(glob.glob("Content/Codex/CodexData*.cs")):
        text = open(path, encoding="utf-8").read()
        for mm in re.finditer(r'Get\("([\w.]+)"\)\??\.See\(([^)]*)\)', text):
            if mm.group(1) in entries:
                entries[mm.group(1)]["see"].update(re.findall(r'"([\w.]+)"', mm.group(2)))
    return entries, cats, order


def load_texts(entries):
    t = cc.flat(cc.load("Localization/zh-Hans_Mods.ArcaneResonance.Codex.hjson"))
    for pre in sorted({e["prefix"] for e in entries.values() if e["prefix"]}):
        t.update(cc.flat(cc.load(f"Localization/zh-Hans_Mods.ArcaneResonance.Codex.{pre}.hjson")))
    return t


def aliases():
    out = {}
    src = open("Content/Codex/CodexIndex.cs", encoding="utf-8").read()
    for m in re.finditer(r'\["([\w.]+)"\]\s*=\s*new\[\]\s*\{([^}]*)\}', src):
        out.setdefault(m.group(1), []).extend(re.findall(r'"([^"]+)"', m.group(2)))
    for path in glob.glob("Content/**/*.cs", recursive=True):
        for m in re.finditer(r'RegisterAlias\("([\w.]+)",([^;]*)\);', open(path, encoding="utf-8").read()):
            out.setdefault(m.group(1), []).extend(re.findall(r'"([^"]+)"', m.group(2)))
    return out


def plain(w):
    return len(w) >= 2 and not any(c in w for c in ":：·（）() ")


def build_index(entries, texts):
    al = aliases()
    seen_words = set()
    by_first = {}
    for eid in entries:
        words = [texts.get(f"Entries.{eid}.Title", "")] + al.get(eid, [])
        for w in words:
            if plain(w) and w not in seen_words:
                seen_words.add(w)
                by_first.setdefault(w[0], []).append((w, eid))
    for lst in by_first.values():
        lst.sort(key=lambda p: -len(p[0]))
    return by_first


def find(text, current, by_first):
    hits = []
    used = set()
    i = 0
    while i < len(text):
        found = False
        for word, eid in by_first.get(text[i], []):
            if eid == current or eid in used or not text.startswith(word, i):
                continue
            if is_word(word[0]) and i > 0 and is_word(text[i - 1]):
                continue
            end = i + len(word)
            if is_word(word[-1]) and end < len(text) and is_word(text[end]):
                continue
            hits.append((word, eid))
            used.add(eid)
            i = end
            found = True
            break
        if not found:
            i += 1
    return hits


def gated():
    """Pages that CodexData.M5B.cs gates with RevealOnly (hidden until the Lunatic Cultist is down)."""
    src = open("Content/Codex/CodexData.M5B.cs", encoding="utf-8").read()
    m = re.search(r"foreach \(string id in new\[\] \{([^}]*)\}\)\s*CodexRegistry\.Get\(id\)\?\.RevealOnly", src, re.S)
    return set(re.findall(r'"([\w.]+)"', m.group(1))) if m else set()


def reveal(entries, cats, order, texts, opened, late=False):
    by_first = build_index(entries, texts)
    seen = {}  # id -> why
    for eid in order:
        if eid not in opened:
            continue
        for r in entries[eid]["see"]:
            seen.setdefault(r, f"{eid} 参见/路线")
        for key in TEXT_KEYS:
            for para in texts.get(f"Entries.{eid}.{key}", "").split("\n"):
                for word, hit in find(para, eid, by_first):
                    seen.setdefault(hit, f"{eid}.{key} 里的“{word}”")
    for cat in cats:
        any_open = any(entries[e]["cat"] == cat and e in opened for e in order)
        nxt = next((e for e in order if entries[e]["cat"] == cat and e not in opened), None)
        if any_open and nxt:
            seen.setdefault(nxt, f"{cat} 的下一页")
    if not late:
        for g in gated():
            seen.pop(g, None)  # the gate is closed: the page stays hidden although something leads to it
    return seen


def main():
    args = sys.argv[1:]
    extra = set(args[args.index("--open") + 1].split(",")) if "--open" in args else set()
    why = args[args.index("--why") + 1] if "--why" in args else None
    entries, cats, order = parse_table()
    texts = load_texts(entries)
    opened = {e for e, d in entries.items() if not d["locked"]} | extra
    seen = reveal(entries, cats, order, texts, opened, "--late" in args)
    visible = opened | set(seen) | {e for e, d in entries.items() if d["cat"] == "guide"}
    print(f"{len(entries)} 页：起手已开 {len(opened)}，待解锁 {len(visible - opened)}，隐藏 {len(entries) - len(visible)}")
    for cat in cats:
        ids = [e for e in order if entries[e]["cat"] == cat]
        o = [e for e in ids if e in opened]
        p = [e for e in ids if e in visible and e not in opened]
        print(f"{cat}: 已开 {len(o)} / 待解锁 {len(p)} / 隐藏 {len(ids) - len(o) - len(p)}" + ("  （整章不列）" if not o and not p else ""))
        if p:
            print("    待解锁：" + "、".join(p))
    if why:
        print(f"{why}: {seen.get(why, '不是待解锁（要么已开，要么隐藏）')}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
