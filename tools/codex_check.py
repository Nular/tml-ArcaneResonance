#!/usr/bin/env python3
"""Codex manual check (F2). Run from the repo root:  python tools/codex_check.py

Reads Content/Codex/CodexData*.cs (entry table) and the Codex hjson files, then checks that
- every entry has Title, and Lore / What / How (warning when missing);
- every locked entry (.Locked(...)) has a Hint; every route step (.Step("sN", ...)) has its text;
- every category has a Name;
- zh-Hans and en-US have exactly the same keys;
- no hjson key belongs to an entry that is not in the table (a typo or a removed page).
M4 T0 (0-12): a page that says .TextPrefix("X") keeps its text in Localization/<lang>_Mods.ArcaneResonance.Codex.X.hjson; those files are read too
(merged with the main Codex file, so a page is checked against its own group file), and a group file that no page names is an error.
M5 B: every page should have a Brief (warning when missing: the hover card then falls back to the first sentence); an empty Brief, or one longer than
BRIEF_MAX characters (40 zh, 120 en), is an error.
Needs the 'hjson' package (pip install hjson). Exit code 1 when an error is found.
With --catalog it prints the page list as a Markdown table (category, id, title, how it unlocks).
"""
import glob
import re
import sys

import hjson

ROOT = "."
errors, warnings = [], []
BRIEF_MAX = {"zh-Hans": 40, "en-US": 120}  # M5 B: the longest Briefs today are 30 and 115


def load(path):
    with open(path, encoding="utf-8") as f:
        return hjson.loads("{" + f.read() + "}")  # the files have no root braces


def flat(d, prefix=""):
    out = {}
    for k, v in d.items():
        key = f"{prefix}.{k}" if prefix else k
        if isinstance(v, dict):
            out.update(flat(v, key))
        else:
            out[key] = v
    return out


def parse_entries():
    entries = {}
    cats = []
    for path in sorted(glob.glob(f"{ROOT}/Content/Codex/CodexData*.cs")):
        text = open(path, encoding="utf-8").read()
        m = re.search(r"CategoryOrder = \{(.*?)\};", text, re.S)
        if m:
            cats = re.findall(r'"(\w+)"', m.group(1))
        parts = re.split(r'(?=\bE\("[\w.]+",\s*"\w+"\))', text)
        for part in parts:
            h = re.match(r'E\("([\w.]+)",\s*"(\w+)"\)', part)
            if not h:
                continue
            body = part.split(";", 1)[0]
            entries[h.group(1)] = {
                "cat": h.group(2),
                "locked": ".Locked(" in body,
                "steps": re.findall(r'\.Step\("(\w+)"', body),
                # every other "category.name" literal is a link (See(...) or a step link) and must be a real entry
                "links": re.findall(r'"([a-z]+\.[a-z0-9_]+)"', body[h.end():]),
                "prefix": (re.search(r'\.TextPrefix\("(\w+)"\)', body) or [None, None])[1],
            }
    return entries, cats


def catalog(entries, cats, t):
    print("| 分类 | 页面 id | 标题 | 解锁条件 |")
    print("|---|---|---|---|")
    for cat in cats:
        for eid, e in entries.items():
            if e["cat"] != cat:
                continue
            title = t.get(f"Entries.{eid}.Title", eid)
            hint = t.get(f"Entries.{eid}.Hint", "开局就开放") if e["locked"] else "开局就开放"
            print(f"| {t.get(f'Categories.{cat}.Name', cat)} | {eid} | {title} | {hint} |")


def main():
    entries, cats = parse_entries()
    if not entries:
        print("no entries found; run from the repo root")
        return 1
    texts = {}
    prefixes = sorted({e["prefix"] for e in entries.values() if e["prefix"]})
    for lang in ("zh-Hans", "en-US"):
        merged = flat(load(f"{ROOT}/Localization/{lang}_Mods.ArcaneResonance.Codex.hjson"))
        for pre in prefixes:
            path = f"{ROOT}/Localization/{lang}_Mods.ArcaneResonance.Codex.{pre}.hjson"
            if not glob.glob(path):
                errors.append(f"{lang}: page group {pre} has no file {path}")
                continue
            for k, v in flat(load(path)).items():
                if k in merged:
                    errors.append(f"{lang}: key {k} is in the main Codex file and in the {pre} file")
                merged[k] = v
        texts[lang] = merged
        # a group file nobody names is dead text
        for path in glob.glob(f"{ROOT}/Localization/{lang}_Mods.ArcaneResonance.Codex.*.hjson"):
            pre = path.replace("\\", "/").rsplit(".Codex.", 1)[1][: -len(".hjson")]
            if pre not in prefixes:
                errors.append(f"{lang}: {path} is not named by any page (.TextPrefix(\"{pre}\"))")

    for eid, e in entries.items():
        if e["cat"] not in cats:
            errors.append(f"{eid}: unknown category {e['cat']}")
        for link in e["links"]:
            if link not in entries:
                errors.append(f"{eid}: links to unknown entry {link}")

    for lang, t in texts.items():
        for cat in cats:
            if f"Categories.{cat}.Name" not in t:
                errors.append(f"{lang}: missing Categories.{cat}.Name")
        for eid, e in entries.items():
            base = f"Entries.{eid}"
            if f"{base}.Title" not in t:
                errors.append(f"{lang}: {eid} has no Title")
            for block in ("Lore", "What", "How"):
                if f"{base}.{block}" not in t:
                    warnings.append(f"{lang}: {eid} has no {block}")
            if e["locked"] and f"{base}.Hint" not in t:
                errors.append(f"{lang}: {eid} is locked but has no Hint")
            # M5 B: the hover card of a keyword shows Entries.{id}.Brief (one line); without it the game falls back to the first sentence
            brief = t.get(f"{base}.Brief")
            if brief is None:
                warnings.append(f"{lang}: {eid} has no Brief (the hover card falls back to the first sentence)")
            elif not str(brief).strip():
                errors.append(f"{lang}: {eid} has an empty Brief")
            elif len(str(brief).strip()) > BRIEF_MAX[lang]:
                errors.append(f"{lang}: {eid} Brief is {len(str(brief).strip())} characters, more than {BRIEF_MAX[lang]} (a hover card holds one line)")
            for s in e["steps"]:
                if f"{base}.Step.{s}" not in t:
                    errors.append(f"{lang}: {eid} step {s} has no text")
        for key in t:
            m = re.match(r"Entries\.(.+)\.(Title|Brief|Lore|What|How|Obtain|Hint|Witness|Step\.\w+)$", key)
            if key.startswith("Entries.") and (not m or m.group(1) not in entries):
                errors.append(f"{lang}: key {key} belongs to no entry in the table")

    zh, en = set(texts["zh-Hans"]), set(texts["en-US"])
    for k in sorted(zh - en):
        errors.append(f"en-US is missing {k}")
    for k in sorted(en - zh):
        errors.append(f"zh-Hans is missing {k}")

    if "--catalog" in sys.argv:
        catalog(entries, cats, texts["zh-Hans"])
        return 0
    print(f"{len(entries)} entries, {len(cats)} categories, {len(zh)} zh keys, {len(en)} en keys")
    for w in warnings:
        print("warning:", w)
    for e in errors:
        print("ERROR:", e)
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
