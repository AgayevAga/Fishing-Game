"""Lantern Cove rarity + gear balance sim. Run: python3 -I sim.py <fish.json> [config.json]

Fight model (calibrated to Design/Balance.md's Reel Ring table): each tug is a click whose
timing error is normal with sigma SIGMA seconds; at the ring's spin that is an angular error.
Inside half the green zone = hit, inside 15% of the zone = perfect (1.5x). A miss adds strain
(a thrash zone sometimes adds 2). The line snaps at StrainMax.
"""
import json, math, random, sys

fish = json.load(open(sys.argv[1]))
cfg = json.load(open(sys.argv[2])) if len(sys.argv) > 2 else {}

BASE_W = [600, 250, 100, 38, 9, 2.5, 0.5]
POW = [0, 0.5, 1, 1.4, 1.8, 2.1, 2.4]
TIMES = [(1, 0.15), (2, 0.45), (4, 0.15), (8, 0.25)]
WEATHER = [(1, 0.45), (2, 0.25), (4, 0.15), (8, 0.05), (16, 0.10)]
SIGMA = cfg.get("sigma", 0.085)

RODS = cfg["rods"]
BAITS = cfg["baits"]
BAGS = cfg["bags"]
for f in fish:
    if f["name"] in cfg.get("value", {}): f["value"] = cfg["value"][f["name"]]
    if f["name"] in cfg.get("str", {}): f["str"] = cfg["str"][f["name"]]


def odds(luck):
    w = [BASE_W[i] * max(1, luck) ** POW[i] for i in range(7)]
    t = sum(w)
    return [x / t for x in w]


def avail(z, t, w):
    return [f for f in fish if (f["zones"] & z) and (f["times"] & t) and (f["weather"] & w)]


def roll(z, t, w, luck):
    al = avail(z, t, w)
    o = odds(luck)
    r = random.random(); rolled = 0
    for i in range(6, 0, -1):
        r -= o[i]
        if r <= 0: rolled = i; break
    for tt in list(range(rolled, -1, -1)) + list(range(rolled + 1, 7)):
        tier = [f for f in al if f["rar"] == tt]
        if tier:
            tw = sum(f["weight"] for f in tier); x = random.random() * tw
            for f in tier:
                x -= f["weight"]
                if x <= 0: return f
            return tier[-1]


def fight(f, size_tier, rod, mercy):
    s = f["str"]
    need = 3 + round(s * 5) + size_tier
    spin = (140 + s * 130) * (1 + 0.08 * size_tier)
    W = max(24, 78 - s * 40 - 6 * size_tier) * (1 + rod.get("arc", 0))
    st = f["style"]
    if st == "Twin": W *= 0.8 * 1.6   # two zones: roughly 1.6x the chances
    if st in ("Ghost", "Lure"): W *= 1.2 * 0.8   # bonus width, but you are half-blind
    if st == "Surger": spin *= 0.85
    strain_max = 3 + rod.get("strain", 0) + (mercy if f["rar"] >= 4 else 0)
    danger = (1 if s >= 0.55 else 0) + (1 if s >= 0.8 else 0)
    prog = strain = hits = misses = 0
    clicks = 0
    while prog < 1:
        clicks += 1
        sp = spin * min(1.35, 1 + 0.03 * hits + 0.07 * misses)
        err = abs(random.gauss(0, SIGMA * sp))
        if err < W * 0.15:
            prog += 1.5 * rod["pull"] / need; hits += 1
        elif err < W * 0.5:
            prog += rod["pull"] / need; hits += 1
        else:
            misses += 1
            strain += 2 if random.random() < 0.18 * danger else 1
            if strain >= strain_max: return False, clicks
    return True, clicks


def size_roll():
    r = random.random()
    return (2, 2.5) if r > 0.94 else (1, 1.5) if r > 0.75 else (0, 1.0)


def cast_once(rod, bait, power=0.7):
    t = random.choices([x for x, _ in TIMES], [p for _, p in TIMES])[0]
    w = random.choices([x for x, _ in WEATHER], [p for _, p in WEATHER])[0]
    z = 1 << random.randrange(7)
    luck = rod["luck"] * (bait["luck"] if bait else 1) * (1 + 0.25 * power)
    f = roll(z, t, w, luck)
    tier, mult = size_roll()
    ok, clicks = fight(f, tier, rod, cfg.get("mercy", 0))
    coins = 0 if f["junk"] else f["value"] * mult * cfg.get("bonus_mult", 1.25)
    secs = cfg.get("cast_secs", 13) + clicks * 1.1 + (2.5 if ok else 0)
    return f, ok, coins if ok else 0, secs


def table():
    print("Fight snap % (no mercy / mercy) by fish and rod")
    for nm in ["Sunny Minnow", "Rosy Salmon", "Storm Marlin", "Coral Dragonet", "Sun Emperor", "Abyssal Leviathan", "Prism Spirit", "Void Lanternfish"]:
        f = next(x for x in fish if x["name"] == nm)
        row = []
        for rod in RODS:
            lost = sum(not fight(f, 0, rod, cfg.get("mercy", 0))[0] for _ in range(3000))
            row.append(f"{lost / 30:4.0f}")
        print(f"  {nm:18s} str {f['str']:.2f}: " + " ".join(row))


def ev(rod, bait, n=20000):
    coins = secs = 0; rare = [0] * 7; lost_rare = 0
    for _ in range(n):
        f, ok, c, s = cast_once(rod, bait)
        coins += c; secs += s
        if ok: rare[f["rar"]] += 1
        elif f["rar"] >= 4: lost_rare += 1
    cost = (bait["cost"] / bait["pack"]) if bait else 0
    return coins / n, cost, secs / n, rare, lost_rare


def report():
    print("\nEV per cast (coins), bait cost per cast, net coins/min, mythic+ per hour")
    for rod in RODS:
        line = []
        for bait in [None] + BAITS:
            e, c, s, rare, lost = ev(rod, bait, 6000)
            net = (e - c) / s * 60
            mph = sum(rare[4:]) / 6000 * 3600 / s
            line.append(f"{(bait or {'name':'none'})['name'][:6]:6s} {e:6.1f}-{c:5.1f} {net:6.0f}/m {mph:4.1f}/h")
        print(f"{rod['name']:14s} | " + " | ".join(line))


def career(seed=1):
    """A greedy player: fishes with the bait that earns the most per minute, sells when the
    bag is full, buys the next rod or bag as soon as it can. Returns the minute of each buy."""
    random.seed(seed)
    coins = 0; t = 0.0; rod_i = 0; bag_i = 0
    events = []
    best_bait = {}
    for ri, rod in enumerate(RODS):
        bestb, bestv = None, -1e9
        for b in [None] + BAITS:
            e, c, s, _, _ = ev(rod, b, 1500)
            v = (e - c) / s
            if v > bestv: bestv, bestb = v, b
        best_bait[ri] = bestb
    bag = {}; bag_value = 0; firsts = {}
    while t < 240 * 60 and rod_i < len(RODS) - 1 or (t < 240 * 60 and bag_i < len(BAGS) - 1):
        rod = RODS[rod_i]; bagc = BAGS[bag_i]
        bait = best_bait[rod_i]
        if bait and coins < bait["cost"]: bait = None
        if bait: coins -= bait["cost"] / bait["pack"]
        f, ok, c, s = cast_once(rod, bait)
        t += s
        if ok and not f["junk"]:
            if f["rar"] not in firsts: firsts[f["rar"]] = t / 60
            key = f["name"]
            if key in bag and bag[key] < bagc["stack"]: bag[key] += 1; bag_value += c
            elif key not in bag and len(bag) < bagc["slots"]: bag[key] = 1; bag_value += c
            elif f["rar"] >= 2 and cfg.get("rare_room", False): bag_value += c   # rare fish make room
            full = len(bag) >= bagc["slots"] and all(v >= bagc["stack"] for v in bag.values())
            if full or (len(bag) >= bagc["slots"] and random.random() < 0.12):
                t += cfg.get("trip_secs", 50); coins += bag_value; bag = {}; bag_value = 0
                if rod_i < len(RODS) - 1 and coins >= RODS[rod_i + 1]["cost"] and (bag_i >= len(BAGS) - 1 or RODS[rod_i + 1]["cost"] <= BAGS[bag_i + 1]["cost"] * 2.5 or coins >= RODS[rod_i + 1]["cost"] + BAGS[bag_i + 1]["cost"]):
                    coins -= RODS[rod_i + 1]["cost"]; rod_i += 1; events.append((round(t / 60), RODS[rod_i]["name"]))
                if bag_i < len(BAGS) - 1 and coins >= BAGS[bag_i + 1]["cost"]:
                    coins -= BAGS[bag_i + 1]["cost"]; bag_i += 1; events.append((round(t / 60), BAGS[bag_i]["name"]))
    return events, {k: round(v) for k, v in sorted(firsts.items())}


table()
report()
for s in (1, 2, 3):
    ev_, firsts = career(s)
    print("career", s, ev_, "first tier catches (min):", firsts)
