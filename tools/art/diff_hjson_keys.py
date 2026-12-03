import hjson, sys

def flatten(obj, prefix=""):
    out = {}
    if isinstance(obj, dict):
        for k, v in obj.items():
            key = f"{prefix}.{k}" if prefix else k
            out.update(flatten(v, key))
    else:
        out[prefix] = obj
    return out

def load(path):
    with open(path, encoding="utf-8") as f:
        return hjson.load(f)

zh_main = flatten(load("Localization/zh-Hans/Mods.ArcaneResonance.hjson"))
en_main = flatten(load("Localization/en-US/Mods.ArcaneResonance.hjson"))
zh_codex = flatten(load("Localization/zh-Hans/Codex.hjson")) if __import__("os").path.exists("Localization/zh-Hans/Codex.hjson") else None

only_zh_main = sorted(set(zh_main) - set(en_main))
print(f"main hjson: zh-only keys = {len(only_zh_main)}")
for k in only_zh_main:
    print("  ", k)
