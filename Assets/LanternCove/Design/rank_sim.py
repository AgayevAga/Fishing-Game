import json, sys, math, random
import os; here = os.path.dirname(os.path.abspath(__file__)); src = open(os.path.join(here, "rarity_sim.py")).read().split("\ntable()")[0]
sys.argv = ["rarity_sim.py", os.path.join(here, "sim_fish.json"), os.path.join(here, "rarity_sim_config.json")]
exec(src)
P = json.load(open(os.path.join(here, "rank_sim_config.json")))

def rod(i):
    n = P["rods"]; f = i / (n - 1)
    return {"luck": P["luck_top"] ** f, "pull": 1 + 0.7 * f, "arc": 0.15 * f,
            "strain": 0 if f < 0.3 else 1 if f < 0.7 else 2,
            "mult": P["rod_mult"] ** i, "cost": 0 if i == 0 else P["rod_cost0"] * P["rod_grow"] ** (i - 1)}
def bag(i):
    n = P["bags"]; f = i / (n - 1)
    return {"cap": round((6 + 6 * f)) * round(6 + 14 * f), "cost": 0 if i == 0 else P["bag_cost0"] * P["bag_grow"] ** (i - 1)}
def rank(r):
    return {"mult": P["rank_mult"] ** r, "luck": 1 + P["rank_luck"] * r, "cost": 0 if r == 0 else P["rank_cost0"] * P["rank_grow"] ** (r - 1)}

# base coins/sec and secs per catch for each rod (no bait), cached
random.seed(7)
base = {}
for i in range(P["rods"]):
    for r in range(0, P["ranks"] + 1, 3):
        rd = dict(rod(i)); rd["luck"] *= rank(r)["luck"]
        e, c, s, rare, lost = ev(rd, None, 1500)
        base[(i, r)] = (e / s, s)
def B(i, r):
    r3 = min(base, key=lambda k: (k[0] != i, abs(k[1] - r)))
    return base[r3]

def career(hours=10):
    coins = 0; t = 0; ri = bi = rk = 0; log = []
    while t < hours * 3600 and rk < P["ranks"]:
        cps, spc = B(ri, rk)
        cap = bag(bi)["cap"]
        trip_fish = min(cap * 0.75, 30) if rk else min(cap * 0.75, 12)
        fish_t = trip_fish * spc
        earned = cps * fish_t * rod(ri)["mult"] * rank(rk)["mult"]
        t += fish_t + P["trip_secs"]; coins += earned
        # buy all: rods first, bag if it is cheaper than a third of the next rod
        while True:
            nr = rod(ri + 1)["cost"] if ri + 1 < P["rods"] else 1e300
            nb = bag(bi + 1)["cost"] if bi + 1 < P["bags"] else 1e300
            if nb <= coins and nb < nr / 3:
                coins -= nb; bi += 1
                if rk == 0: log.append(('bag', round(t/60,1), bi+1))
            elif nr <= coins:
                coins -= nr; ri += 1
                if rk == 0: log.append(('rod', round(t/60,1), ri+1))
            elif nb <= coins: coins -= nb; bi += 1
            else: break
        nk = rank(rk + 1)["cost"]
        if coins >= nk:
            log.append((round(t / 60), rk + 1, ri, bi)); coins -= nk; rk += 1; ri = 0; bi = 0
    return log, (round(t/60), rk, ri, bi)

for i in (0, 5, 10, 15, 19):
    r = rod(i); print(f"rod {i+1:2d} luck {r['luck']:.2f} x{r['mult']:,.0f} cost {r['cost']:,.0f}  base {B(i,0)[0]*60:.1f}/min")
for i in (0, 4, 8, 11): print("bag", i+1, bag(i))
for r in (1, 5, 10, 15): print("rank", r, {k: f"{v:,.2f}" for k, v in rank(r).items()})
log, end = career()
print("rank ups (min, rank, rod tier at rank-up, bag tier):"); print(log); print("end", end)
