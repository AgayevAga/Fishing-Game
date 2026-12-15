# Lantern Cove: progression and balance

The numbers come from a Monte Carlo simulation: a player who fishes the best open water,
sells, buys upgrades as soon as they can afford them, and plays the Reel Ring with a timing
error of σ = 60 ms. Code: `Scripts/Progression.cs` (levels, gates, upgrades) and
`FishingController.SetupRing` (fight).

## Targets

- Level 10 (island cap) in about 1 h 20 min of play (it was 2 h 15 min; the user found that
  grindy). A new level every ~8 minutes, with something new at each: water, fish, a fight
  style, a story note.
- Upgrades are limited by coins, not handed out on arrival. The last rod (2,600 coins) is
  still a goal at level 10 and carries into island 2.
- Fully upgraded gear never trivialises the rarest fights: a HUGE Storm Marlin still snaps
  about 28% of the time.

## Angler level

XP to the next level: 70, 160, 270, 400, 580, 760, 980, 1240, 1520 (levels 1→2 … 9→10).

XP per fish = round((4 + 0.6 × value) × tier), with tier ×1 / ×1.3 (Big) / ×1.8 (HUGE),
+30 for a new species, 1 for junk. Requests give reward ÷ 2. A story note gives 15. A fish put
in the Trophy Tank gives 20. Bite waits are 1.4–4.2 s (were 2.2–6.5 s) with fewer fake nibbles.

| Water | Level |
|---|---|
| Lantern Harbor, Coral Lagoon | 1 |
| Open Sea, Willow Pond | 2 |
| Whispering River | 3 |
| Misty Lake | 5 |
| Lighthouse Deeps | 7 |

Simulated pacing: level 2 at 3 min, level 5 at 17 min, level 6 at 24 min, level 8 at
46 min, level 10 at 78 min. At level 10 the Lantern Rod, Steel Line, Golden Reel and Abyss
Bait are still unbought, and about 1,650 coins are spare: the Shack branch absorbs that.

## Reel Ring

- Tugs needed = 3 + round(strength × 5) + tier (a Minnow needs 4, a HUGE Marlin 10).
- Spin = (140 + 130 × strength) °/s × (1 + 0.08 × tier) × (1 − Steady Drag). It speeds up
  3% per hit and 7% per miss, capped at ×1.35.
- Green zone = max(24°, 78 − 40 × strength − 6 × tier) × (1 + reel bonus). The gold core is 30%
  of it.
- Red thrash zones: one from strength 0.55, two from 0.8. Each is 28° wide.
- Good tug = Pull ÷ needed. Perfect = 1.5 × that. Miss = +1 strain, thrash = +2 (+1 with Silk Line).
- The line snaps at 3 strain (4 with Braided Line, 5 with Steel Line).
- After a hit the green zone jumps 110–250° ahead of the marker. A strong fish may reverse
  direction (chance = strength × 0.5).

| Fish | Base gear: snap % / clicks | Full gear: snap % / clicks |
|---|---|---|
| Minnow | 0 / 3.2 | 0 / 2.0 |
| Carp, HUGE | 7 / 6.7 | 0 / 4.0 |
| Salmon, HUGE | 50 / 7.3 | 0 / 4.9 |
| Angler, normal | 21 / 6.6 | 0 / 4.1 |
| Marlin, normal | 54 / 7.0 | 0.3 / 4.9 |
| Marlin, HUGE | 98 / 5.2 | 28 / 8.0 |

## Fight styles (one per species, `FishTable.StyleFor`)

| Style | Fish | What it asks of you | Compensation |
|---|---|---|---|
| Steady | Minnow, Perch, Boot, Carp, Frostfin Char | Plain timing | (none) |
| Darter | Mackerel, Clownfin, Glassfin Trout | Turns round after every hit | (none) |
| Puffer | Puffer, Frogfish | Zone swells and shrinks (55–130%) | (none) |
| Drifter | Starlight Jelly, Lily Koi, Sunset Ray | Zone slides 40–80 °/s | (none) |
| Twin-tail | Rosy Salmon, Crystal Trout, Moonscale Koi | Two zones at 180°, each 80% wide (the koi's also rotate) | (none) |
| Surger | Thunder Pike, Storm Marlin | +9% spin per hit (max ×1.45); a miss calms it 20% | Base spin ×0.85 |
| Wriggler | Lantern Eel | Flips direction every 0.8–1.9 s | (none) |
| Ghost | Misty Ghostfish | Zone visible 1.3 s, fades 0.4 s, hidden 0.7 s | Zone ×1.2 |
| Deep-glow | Abyss Angler | Ring dark; zone only in a flash every 1.25 s | Zone ×1.2 |

The sim above does not model styles; hand-test them, especially Ghost and Deep-glow.

## Tackle Tree (23 nodes, 6 branches, each a chain)

| Branch | Tier 1 | Tier 2 | Tier 3 | Tier 4 |
|---|---|---|---|---|
| Bag | Sturdy Sack (Lv1, 45): 5→7 slots | Deep Pockets (Lv3, 190): stack 8→12 | Fisher's Pack (Lv5, 650): 9 slots | Cold Crate (Lv7, 1700): 10 slots, stack 16 |
| Rod | Ash (Lv2, 70): pull +15% | Willow (Lv4, 280): +30% | Old Oak (Lv6, 1000): +50% | Lantern (Lv9, 2900): +75% |
| Line | Braided (Lv2, 90): 4 strain | Silk (Lv5, 600): thrash costs 1 | Steel (Lv8, 2200): 5 strain | (none) |
| Reel | Smooth (Lv2, 60): zones +10% | Brass Bearings (Lv4, 300): +20% | Steady Drag (Lv6, 1000): spin −12% | Golden (Lv9, 2600): +35% |
| Bait | Worm Tin (Lv1, 30): bites 15% sooner | Shiny Spinner (Lv3, 180): rare +25% | Glow Lure (Lv6, 900): Big/HUGE +50% | Abyss Bait (Lv8, 2000): 35% sooner, rare +50% |
| Shack | Fisher's Shack (Lv2, 150) | Trophy Tank (Lv4, 450) | Shell Chimes (Lv6, 1000) | Lantern Arch (Lv8, 2200) |

The Shack branch is cosmetic and story only: it never makes fishing easier. It is the coin sink
for players who outpace the gear.

The bag starts at 5 slots × 8 fish (40 fish) and ends at 10 × 16 (160), so early trips back to
the village matter and each bag upgrade is felt. Old saves keep their bag contents when stacks shrink. The Trophy Tank also takes one fish of each species (its sale
value is the cost).

Total cost: 15,320 coins for gear, plus 3,800 for the Shack. You buy at Barnaby's stall; you can browse the tree anywhere
(press U).

## Bottles

Each bottle note drifts in one water. Per cast there, chance = 8% + 6% × casts since the
last bottle (a pity timer), so each one turns up within about 5–10 casts once its level is
reached.

## Reasons to keep casting (`Scripts/Thrills.cs`, `Scripts/Legends.cs`)

Added 2026-12-15 after "it's still grinding". Each is a short-term pull layered on the long level curve.

| System | Rule |
|---|---|
| Streak | +1 per landed fish (legends count). Coins ×(1 + 0.1 per fish), capped at ×2 at 10. Any snap or escape resets it; losing 3+ shows a notice. |
| Golden fish | 3% base, +0.4% per streak step (max +4%), +2% from each of two gifts. Shadow glints gold before the bite. Sells ×4, earns the golden star. |
| Fish of the day | One reachable species per in-game day sells ×3 (seeded by day, re-rolled when a new zone opens). |
| Stars | 3 per species: caught, Big or HUGE, golden. 20 species → 60 stars. |
| Barnaby's gifts | At 5/10/16/22/28/36/44/54 stars: coins, golden chance, +10% sell (×2), +5 stack (×2), golden lures. |
| Sunken chests | 45% of junk bites, 1.5% of real bites. 20% golden lure, 12% big treasure (220 + 60×level), else 35–80 + 15×level. +10 XP. |
| Legends | 5, one per wild water, level-gated (3/4/6/7/9), with time/weather windows. A big shadow circles a spot 6–14 m from shore; a cast within 7 m hooks it. 15 pulls, +2 line strain, three fight phases with a different style each. First catch pays 450–2400 coins and 140–420 XP; repeats pay a third. One rises at a time; 45 s quiet at start, 4 min after a catch, 2.5 min after an escape; each legend rests one day. |
