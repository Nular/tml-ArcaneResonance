"""Download a few vanilla Terraria item sprites from the official wiki for side-by-side comparison.

Run from the repo root:  python tools/art/fetch_refs.py
Files go to tools/art/refs/ (not packed into the mod; reference only, not redistributed).
"""
import urllib.request
from pathlib import Path

OUT = Path(__file__).resolve().parent / "refs"
NAMES = [
    "Amethyst_Staff", "Diamond_Staff", "Crystal_Ball", "Crystal_Shard", "Life_Crystal", "Mana_Crystal",
    "Daybloom", "Daybloom_Seeds", "Fireblossom", "Fireblossom_Seeds", "Work_Bench", "Alchemy_Table",
    "Bewitching_Table", "Magic_Mirror", "Last_Prism", "Amethyst", "Obsidian_Skull", "Spell_Tome",
    "Shiny_Stone", "Pedestal", "Crystal_Serpent", "Philosopher's_Stone", "Confused", "On_Fire!",
]
UA = {"User-Agent": "Mozilla/5.0 (ArcaneResonance art reference fetch)"}


def main():
    import sys
    OUT.mkdir(parents=True, exist_ok=True)
    for n in sys.argv[1:] or NAMES:  # extra names on the command line replace the default list
        url = f"https://terraria.wiki.gg/wiki/Special:FilePath/{urllib.parse.quote(n)}.png"
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=20) as r:
                data = r.read()
            (OUT / f"{n}.png").write_bytes(data)
            print("ok", n, len(data))
        except Exception as e:  # reference fetch is best effort
            print("fail", n, e)


if __name__ == "__main__":
    import urllib.parse
    main()
