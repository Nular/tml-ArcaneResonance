"""守钟战锤的单目标直伤估算。独立整数算法，与 VigilRegression 的逐项对照一起维护。"""

from itertools import product

BASES = (20, 32, 52, 76, 112, 160, 220, 300)
GRIPS = {"素柄": 100, "疾": 90, "重": 125}
SPEEDS = (75, 100, 115, 125, 150, 200)
PATTERNS = ("横挥", "下砸", "交替")


def nearest(n, d):
    """正数就近取整，恰好一半时向上。"""
    return (2 * n + d) // (2 * d)


def attacks(base, grip, speed, *, old_floor=False):
    # speed 为总攻速百分数。对照组重现先缩放、再给成品周期设下限的问题。
    for ticks, power in [(36, 100), (54, 140)]:
        damage = nearest(base * grip * power, 10000)
        if old_floor:
            duration = max(ticks * 2 // 3, nearest(ticks * grip, speed))
        else:
            duration = nearest(ticks * grip, min(speed, 150))
        yield damage, duration


def rates(base, grip, speed, *, old_floor=False):
    (a, ta), (b, tb) = attacks(base, grip, speed, old_floor=old_floor)
    return a * 60 / ta, b * 60 / tb, (a + b) * 60 / (ta + tb)


def comparisons(old_floor):
    for base, (name, grip), speed in product(BASES, GRIPS.items(), SPEEDS):
        plain = rates(base, 100, speed, old_floor=old_floor)
        other = rates(base, grip, speed, old_floor=old_floor)
        for pattern, ref, value in zip(PATTERNS, plain, other):
            yield 100 * (value / ref - 1), (base, name, speed, pattern)


def main():
    print("素柄，100% 攻速，单体全中，忽略防御、暴击、字形与其他触发")
    print("挥法基础值，未计贴身加成。横挥/下砸单击 | 横挥、下砸、交替每秒直伤")
    for base in BASES:
        (a, _), (b, _) = attacks(base, 100, 100)
        print(f"{a:3d} / {b:3d}    |", " ".join(f"{x:6.1f}" for x in rates(base, 100, 100)))
    print("素柄横挥，每秒直伤估算。贴身 | 投射含回响 | 投射触发落雷")
    for tier, base in enumerate(BASES, 1):
        contact = 125 if tier >= 3 else 112 if tier == 2 else 100
        throw = (112 if tier >= 6 else 88) if tier >= 3 else 0
        strike = 118 if tier >= 5 else 0
        if max(throw, strike) >= contact:
            raise SystemExit(f"第 {tier} 阶贴身命中失去优势")
        estimates = [f"{base * mult / 60:6.1f}" if mult else "     —" for mult in (contact, throw, strike)]
        print(f"{tier} 阶", " | ".join(estimates))
    for title, old in [("成品周期保底", True), ("先限攻速", False)]:
        data = list(comparisons(old))
        low, high = min(data), max(data)
        print(f"{title}，与同档同攻速素柄比，共 {len(data)} 组")
        print(f"最低 {low[0]:+.3f}% {low[1]}，最高 {high[0]:+.3f}% {high[1]}")
    # 假设每个有效帧的第一刻都能命中，双方站定，正反交替。
    strikes = [36 + 21 + 90 * i for i in range(5)]
    protected = []
    for tick in strikes:
        if not protected or tick >= protected[-1] + 300:
            protected.append(tick)
    print(f"前五次背击 {strikes}，同一人实际受护 {protected}")
    if len(data) != 432 or max(abs(low[0]), abs(high[0])) > 3 or protected != [57, 417]:
        raise SystemExit("复查战锤提案的节拍与保护冷却")


if __name__ == "__main__":
    main()
