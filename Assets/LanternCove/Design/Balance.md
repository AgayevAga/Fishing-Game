# Lantern Cove: balance

## Storm and deadly sea (2026-12-23, newest)

- The storm takes the rudder: noise plus a bolt every 6-10 s (1-1.6 s long) with the Storm Tern, 4.5-8 s with weaker boats. Scripted crossings with the Storm Tern: 32 s and 45 s, 9 % and 19 % damage, 11 and 31 degrees off course on average.
- The black sea outside the islands wrecks even the best boat in about 24 s.
- Storm music plays at 0.96; rain, waves and splashes at 0.13-0.36.
- Bubble Whale: boss, three stages, about 30 s for a good player.

## Stormy Seas, quests, no bait (2026-12-21, current; wins over everything below)

Tested with scripts only, not by hand.

- **No bait.** Luck = rod x cast length. A clued fish comes 35% of the time. Bait left in old saves is paid back in coins.
- **Stormy Seas**: swell 2.6 m, always rain. Scripted crossing: Storm Tern 42 s, health 0.97 to 0.76; Ice Tern wrecked after 70 s.
  With the Storm Tern the waves push about 30% as hard. Sail speed is up to 22% faster or slower with the wind.
- **Quest fish**: a strange fish at least every second bite off Parrot Isle; fire fish 75% of bites by the smoking rocks;
  the Dune Worm always, in the sand pit.
- **Dune Worm boss** (`FishingController.Worm.cs`, `SandWorm.cs`, `HudView.Boss.cs`): three stages, one bar in three parts that shows how tired it is.
  It can only be reeled in when the bar is full (worn out for 14 s). After a loss the next cast starts at the same stage.
  The scripted player needed 37 s from the first stage to worn out.
- **Sea lanterns** pay no coins. Lighting one only shows the way.
- **Boats**: Tern (gift), Ice Tern (190 coins, 3 wood, 3 rope, 3 brass: just what Sol's fish pay), Storm Tern. The Sea Tern is no longer sold.
- **Lines**: Fireproof Line 90 coins, 2 rope, 1 glass (Snowdrift only). Weighted Anchor-Line 150 coins, 3 rope, 2 brass (Dune Isle only).
- **Rewards**: jungle 3 wood, 3 rope, 3 brass; snow 4 wood, 4 rope, 3 brass. Each secret 10 coins.

## The boat and the fight (2026-12-20)

The fight was tried with a scripted player only: commons take 4 to 5 s, a Rosy Salmon 6 s, a Mythic 11 s; just holding the
button lands a common but loses a Mythic. The economy has not been simulated or played through. This section wins over the ones below.

**Goal.** First half: buy the boat. Second half: sail to nine dark sea lanterns and light them.

| Boatyard line | Steps (coins, lanterns lit first) |
|---|---|
| Boat | Tern 30 (0), Sea Tern 110 (3), Storm Tern 180 (6): range 92 / 128 / 185 m from the island's centre |
| Sail | oars 4 m/s, then 6 for 35 (0), 8 for 75 (2), 10.5 for 130 (5) |
| Lamp | 45 (1), 95 (4): night bites at sea 20% / 40% sooner, a little luckier |
| Fish box | 6 fish for 30 (0), 14 fish for 80 (3) |

The first boat also costs 2 driftwood and 1 rope. Four neighbours give finds and 5 to 20 coins once
each, for common fish, so the boat can't stall on bad luck.

**The fight** (`FishingController.Fight.cs`) has no HUD. A running fish yanks the view its way and heaves in
waves (24 to 46 degrees a second), and the mouse gets 15 to 40% heavier against it. Ease off and it takes line.
Reeling during a run heats the line up, so reel in short pulls. Dives and leaps: let go of the button. The line
hums and goes orange, then red. Finds don't fight.
**There are no mistakes to count** (user, 2026-12-21). The line only snaps from extreme force: it frays while you reel with
tension above 0.95 and snaps after 1.3 s of that (plus 0.3 s per line upgrade; calm fish 35% gentler; it does not heal while you reel; 2026-12-23, holding M1 used to win). Let go and it heals in 2 s; keep reeling and it
hardly heals. A fish on a slack line doesn't get tired. Scripted players, first gear:
| Fish | Never lets go | Clumsy (slow, steers badly) | Reads the fish | Does nothing |
|---|---|---|---|---|
| Silver Mackerel (Common) | caught 15 s | caught 10 s | | |
| Aurora Discus (Rare) | snaps after 7 s | caught 32 s | caught 11 s | never lost, never caught |
| Scarab Tang (Epic) | caught 41 s, line 74% frayed | caught 39 s | | never lost, never caught |
| Dune Worm (boss) | snaps after 8 s | caught in about 70 s | | never lost |

**The first boat** costs 30 coins, 2 driftwood, 1 rope. Until you have the materials, a missing one comes up
at the third bite at the latest. Materials go straight to the shelf (`Tackle.Shed`), never into the bag.

**Bag shapes** are measured from the fish pictures; `BagGrid.Fit` stretches a picture up to 1.32 to fill its
squares. Two catches of any size can lie beside the bag (`Inventory.side`).

**Waiting.** A fish stops to look for 2.6 s; a twitch then skips the nibbles and has a 30% chance of a
bigger one. Twitching once it is coming scares it off.

## One small village (2026-12-19)

`Island.VillageOnly = true` gives one small island (about 90 m across). Set it to false and rebuild the scene
for the big island. Where this differs from the cozy economy below, this wins:

| Rod | Kinds found | Opens | Kinds reachable before the next gift |
|---|---|---|---|
| Twig | 0 | Harbor, Coral Lagoon, Willow Pond | 25 |
| Willow | 6 | Open Sea (north shore) | 30 |
| Keeper's | 12 | Western Deeps (west rocks) | 31 |
| Wren's | 18 | Legendary fish, in any water | 34 |
| Lantern | 25 | the two Mystic fish | 36 |

River and Misty Lake fish live in Willow Pond. Rustfin rises in the harbor, Moonmaw in the pond on foggy or
cloudy nights.

## Cozy economy (2026-12-19)

You fish to find out what happens next, not to make a number grow. This replaces the levels, the Tackle
Tree and the simulator ladders further down, which are kept only as history.

- **Fish prices**: `Price = round(sqrt(value))`, 2 to 42 coins. Big x1.25, HUGE x1.5, golden x2, the fish
  Barnaby fancies today x1.5. `value` itself still paces the hidden story XP.
- **Rods** (5, given by Barnaby, never sold), by kinds of fish found:

| Rod | Kinds found | Opens | Luck |
|---|---|---|---|
| Twig | 0 | Harbor, Lagoon, Pond | 1 |
| Willow (made for Pip) | 6 | River | 1.25 |
| Keeper's (Odile's) | 12 | Open Sea, Deeps | 1.5 |
| Wren's | 18 | Misty Lake | 1.8 |
| Lantern | 25 | the two Mystic fish | 2.2 |

  Kinds reachable before each gift: 22, 25, 31, 34, so nobody can get stuck.
- **Bags**: 0 / 60 / 160 / 320 coins. **Bait** (10 a pack): 5 / 10 / 20 / 35 / 60. **Shack**: 80 / 150 / 250 / 400.
- **Clues** (`Scripts/Clues.cs`): Barnaby shares one per in-game day when you sell; a fish you don't know
  that gets away leaves one. A clued fish comes 40% of the time with its favourite bait, 12% without.
- **Losing a fish** costs time only: the bait comes back. There is no streak to lose.
- **Fights**: Common and Uncommon fish need 2 to 4 tugs, have wide zones, no red zones and one extra miss.
  Rare fish are in between; Epic and rarer keep the old fight.
- **Old saves** (version 1) convert on load: coins capped at 250, rod from the journal, nearest bag. The
  original is kept as `lanterncove_save.json.v1`.
- Not simulated yet: how long each rod takes. Check it by playing.

---

# History: earlier versions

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

## Rarity and gear (2026-12-16; replaces levels and the Tackle Tree for now)

Sim: `Design/rarity_sim.py` with `Design/rarity_sim_config.json` (fish list exported from
`FishTable.All`). Same fight model as above, with a click timing error of σ = 65 ms, which
reproduces the old table within ~15 points.

Each bite rolls a rarity first, then a fish of that rarity that can bite here and now. Tier
weight = base × luck^power, base per 1000 = 600 / 250 / 100 / 38 / 9 / 2.5 / 0.5 and power =
0 / 0.5 / 1 / 1.4 / 1.8 / 2.1 / 2.4 (Common … Mystic). Luck = rod × bait × (1 + 0.25 × cast
power). Seven fish bite anywhere at any time so that every tier can bite in every water.

| Gear | Cost | Luck | Other |
|---|---|---|---|
| Twig / Bamboo / Willow / Coral / Moonsteel / Starlight rod | 0 / 150 / 600 / 1,800 / 4,500 / 10,000 | 1 / 1.3 / 1.7 / 2.2 / 2.9 / 3.8 | pull 1 → 1.7, zones up to +15%, line +1 (Coral, Moonsteel), +2 (Starlight) |
| Worms / Shrimp / Glow Grubs / Golden Squid / Star Bait (10 per pack, 1 per cast) | 10 / 30 / 80 / 200 / 600 | 1.2 / 1.35 / 1.7 / 2.2 / 3 | bites 10–30% sooner |
| Old Sack / Wicker Basket / Fisher's Creel / Cold Crate | 0 / 300 / 1,000 / 3,000 | | 6×6 / 7×8 / 8×10 / 10×12 (kinds × fish each) |

- Each bait earns back more than it costs from the rod of its tier up; on weaker rods the top
  baits are a gamble (more rare fish, fewer coins).
- Mythic and rarer fish give the line one extra strain. Snap % for a Mystic: 38 (Twig) → 2 (Starlight).
- A Rare-or-better catch with a full bag lets the cheapest stack of less rare fish go instead.
- Barnaby's two bag gifts add 2 fish per slot each (were 5).
- Simulated greedy player: Bamboo ~5–10 min, Willow ~20–27, Coral ~40–50, Moonsteel ~70–80,
  Starlight ~100–115. First Epic ~10 min, Mythic ~25–40, Legendary ~20–50, Mystic ~50–75.

## Ladders and ranks (2026-12-16, second pass; the simulator loop, after Ninja Legends' swords, belts and ranks)

Sim: `Design/rank_sim.py` with `Design/rank_sim_config.json` (uses `rarity_sim.py`, `rarity_sim_config.json`
and `sim_fish.json`). A greedy player sells every ~30 fish (12 before the first rank), presses
Buy All after every sale, and ranks up as soon as it can.

First pass (rods ×2.2 a step up to 44M, ranks ×7) broke from rank 7 on: the rank multiplier made the
whole ladder cheap, so every rank rebought all 20 rods in one trip. Now the ladders span the whole
game and each rank reaches about one rod further.

| | Count | Price | Effect |
|---|---|---|---|
| Rods | 20 | 30 × 4.5^(n−2): 30, 2.7K (5), 5M (10), 9.3B (15), 17T (20) | coins ×1.8 per step (×70.8K at the top), luck 1 → 3.8, pull, zones, line |
| Bags | 12 | 60 × 12^(n−2): 60, 100K (5), 2.1B (9), 3.7T (12) | 6×6 → 12×20 (kinds × fish each) |
| Ranks | 15 | 3,000 × 4.5^(r−1): 3K, 270K (4), 500M (9), 4.2T (15) | coins ×3 per rank, luck +3% per rank; rods and bags reset |
| Bait | 5 | unchanged (10–600 a pack) | luck; gets cheap as coins grow, on purpose |

- Luck now pushes Common down (power −1): Common is 60% on the Twig Rod, 45% on rod 6, 33% on rod 10,
  11% on rod 20. Odds are shown as percents that add up to 100%.
- Every catch and every reward is multiplied by rod × rank; XP uses the base value.
- Pacing (sim): rank 1 ~20 min (rod 5), rank 5 ~1h45 (rod 9), rank 10 ~3h40 (rod 17), rank 15 ~5h (rod 20).
- Old saves: each owned rod or bag becomes its place on the ladder (Coral Rod → rod 8,
  Fisher's Creel → bag 5).

## Boat (2026-12-23)
`Boat.Sturdy = 0.6`: every knock costs 1/0.6 of what it did, so all hulls last 40% less long. A better hull still divides
the damage by its toughness. In the Stormy Seas two big waves taken side-on sink anything but the Storm Tern.

## Fewer fish, no rarity (2026-12-24; replaces the rarity part above)

Four fish per island plus the story fish and the Old Boot, all in `FishTable.Settle()`. Every fish of an island bites at any
hour and in any weather, with nearly equal odds (5 % boot). Better rods give bigger fish, not rarer ones, and each rod has its
own colour (`RodLook.cs`). The other species are kept in `FishTable.Every` but never bite.
