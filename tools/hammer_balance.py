"""守钟战锤的单目标直伤估算。独立整数算法，与 VigilRegression 的逐项对照一起维护。"""

from itertools import product

BASES = (20, 32, 52, 76, 112, 160, 220, 300)
GRIPS = {"素柄": 100, "疾": 90, "重": 125}
SPEEDS = (75, 100, 115, 125, 150, 200)
PATTERNS = ("横挥", "下砸", "交替")
MIN_TICKS = 12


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
            duration = max(MIN_TICKS, nearest(ticks * grip, max(speed, 25)))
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


def etch(charge, voices, detonate=True, etched=True, lights=3, cycles=60):
    """三轻一重循环的每秒伤害（以锤的基础伤害为 1）。逐刻推进，与 EtchRules 对照：直伤七成、存五成、每 40 刻付一次。"""
    contact, force = 1.25, 1 + 0.38 * charge + 0.12 * min(lights, 3)
    total = stored = 0.0
    layers = steps = tick = 0
    timer = 40

    def wait(ticks):
        nonlocal total, stored, layers, steps, timer, tick
        tick += ticks
        for _ in range(ticks):
            if stored <= 0:
                continue
            timer -= 1
            if timer == 0:
                timer = 40
                pay = stored / steps
                total += pay
                stored -= pay
                steps -= 1
                if steps == 0:
                    stored, layers = 0.0, 0

    for _ in range(cycles):
        for _ in range(lights):
            total += contact * (0.7 if etched else 1)
            if etched:
                if stored <= 0:
                    timer = 40
                stored += contact * 0.5
                layers, steps = min(10, layers + 1), 12
            wait(36)
        total += 1.4 * contact * force
        if etched and detonate:
            total += stored * (1 + 0.02 * layers) * (1 + 0.1 * (voices - 1)) * (1 + 0.12 * charge)
            stored, layers = 0.0, 0
        wait(54 + 18 * charge)
    return total * 60 / tick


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
    for title, old in [("旧版成品周期保底", True), ("按实际攻速", False)]:
        data = list(comparisons(old))
        low, high = min(data), max(data)
        print(f"{title}，与同档同攻速素柄比，共 {len(data)} 组")
        print(f"最低 {low[0]:+.3f}% {low[1]}，最高 {high[0]:+.3f}% {high[1]}")
    for speed, expected in [(150, (24, 36)), (200, (18, 27)), (250, (14, 22)), (600, (12, 12))]:
        ticks = tuple(ticks for _, ticks in attacks(BASES[0], 100, speed))
        print(f"素柄 {speed}% 攻速，横挥/下砸 {ticks[0]}/{ticks[1]} 刻")
        if ticks != expected:
            raise SystemExit("复查高攻速挥击周期")
    print("铭痕握柄与素柄之比，三轻一重，单体，两种音")
    ratios = []
    for charge in range(4):
        plain = etch(charge, 2, etched=False)
        ratios.append(etch(charge, 2) / plain)
        print(f"蓄 {charge} 环  引爆 {ratios[-1]:.3f}  只叠不引爆 {etch(charge, 2, detonate=False) / plain:.3f}")
    long = etch(3, 4, lights=10) / etch(3, 4, etched=False, lights=10)
    print(f"十轻一重满蓄，四种音（书先铺垫）{long:.3f}")
    print(f"脚下贴身合计 {(1.25 + 0.86) / 1.25:.3f} 倍，延时 {(1.25 + 1.09) / 1.25:.3f} 倍")
    if not 1.05 < min(ratios) <= max(ratios) < 1.35:
        raise SystemExit("铭痕握柄偏离预期收益，复查 EtchRules")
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
