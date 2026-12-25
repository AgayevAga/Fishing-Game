# Lantern Cove: the story

This is the user's story (2026-12-21). It replaces everything written before. In-game text lives in
**The story is told only by villagers, talking fish and cutscenes**: no narrator lines, story cards or paper notes
(user, 2026-12-21). `Scripts/StoryData.cs` (Barnaby; the paper notes are hidden), `Scripts/Villager.cs` (neighbours), `Scripts/Chapter.cs`
(the dream, the golden fish, the boat) and `Scripts/Chapter.Quests.cs` (islands 2 to 4). Keep them in step with this file.

## Backstory

The hero's family lived on the island **Besbu**. They were so poor that his dad sold him and his mom.
He grew up far away and remembers only one word from home: **"BESBU"**. He loves fishing; he got
that from his family.

## Opening

The first time he stands still, he falls asleep and dreams: everything is on fire, his mom is forced
away from him, and she says "BESBU". Then he wakes up.

**Show it, don't tell it** (user, 2026-12-21): no card or narrator says "you remember one word". The dream shows it almost
without words, and only Mom says "Besbu". It comes back as a flash when Lulu begs him to stay, and in the library.

## Why he sails (user, 2026-12-21)

The player must always know why. From the first dream on he asks everybody "what is Besbu?"; every island answers
"not me, but maybe somebody over there", and every task has a reason the player is told first. Goals never name
a place nobody has told him about yet (the goal note, compass, sea chart and workbench say "???").

- **Intro** (new game): he steps off the mailboat with a rod and a bundle, doesn't know where he is from, and Barnaby
  asks for 3 fish for the village's supper (nine of them, three small fish).
- **First fish bites, the second never comes**: he sits still ~10 s over the float and falls asleep: the fire dream.
  Fen heard him shout: "What's Besbu?" Nobody knows. Ask Barnaby.
- **Supper scene**: Barnaby doesn't know either, but old Sol on Parrot Isle might. No boat, no wood. The twins: the
  golden fish grants one wish. The golden fish knows he wants Besbu and a boat; he wishes for the village anyway,
  and the village builds the boat: "Now go and find your Besbu. Ask for Sol."
- **Parrot Isle**: Bram doesn't know: ask Sol. Sol doesn't know, but Halvar on Snowdrift writes down every word;
  ice all round it, so Bram's iron nose; the three strange fish keep the wood, rope and brass the current brings.
- **Snowdrift**: Sigrid: Halvar's books are frozen shut. Yuki: the fires went out; five fire fish light them. The
  book thaws: Besbu is in it, copied from a book in the old library past the sand people. Sigrid shows the storm, gives Storm Tern materials.
- **Dune Isle**: Tarik knows the old library, but nobody sails on without water: the worm drank the oasis. After the fight he
  points the way to the library.

## The chain of islands

1. **Lantern Cove** (built). The village is poor. The twins, Nettie and Nib, tell him about the golden
   fish in the cove. He catches it and wishes for the village: food or money (the player chooses). As
   thanks, the villagers build him a boat, and Barnaby gives him a compass. The village has a map table.

2. **Parrot Isle (jungle)** (built). Catch three fish: one blind, one deaf, one silent. Each gives 3
   materials for the ice upgrade. A villager (Lulu) is scared of the stormy seas and begs him not to go.
3. **Snowdrift Isle (snow)** (built). The villagers are cold. He brings 5 fire fish from a fire islet.
   To catch them he needs a rod-line upgrade sold on the snow isle. People there tell of the stormy
   seas, which need a storm upgrade to cross.
4. **Dune Isle** (island built: oasis village with Zahra and Tarik, the dry well, the sand pit; quest built; big, two places). An oasis is dried up by a Dune Worm in the sand pit. He needs
   a Weighted Anchor-Line, sold there. Then the **Library islet** (built, `Chapter.cs`): no librarian (user, 2026-12-23: "no bruno, player reads books and sleeps"). He reads until he falls asleep
   and the flashback comes. Claude's addition, to be confirmed: he wakes up on an old map that shows Besbu, seven islands along.

5. **Bubble Isle** (built 2026-12-23, retold more plainly 2026-12-24 after the user's playtest). A side story only: **nothing here belongs to the main story**, it just opens the way to the next island.
   Suds: the only way on is down, in one of Fizz's big bubbles. Fizz and Marina are sisters: Marina wanted to visit home for a week, Fizz told her not to bother coming back and blew her a bubble while cross.
   It wobbled, Marina got there, and Fizz was too ashamed to answer her for nine years (shown as a flashback on the beach). Three golden bubbles hold Marina's messages. Fizz's paws shake, so Blip hopes for fresh soap
   (three Soap Breams, about every other bite at the latest while they are needed), and the Bubble Whale (a boss, three stages) has the only breath long enough. She is only met from the end of the dock and always floats in deep water; the big bubble rides out over the bay beside her and goes under far from the shore. You take Fizz's answer down. Every voice in a bubble is named, and the goal note says plainly what to do.
6. **Under** (built 2026-12-23, no story of its own). A village in an air bubble on the sea floor, reached by bubble only. Marina buys fish and keeps two cups out, Otto minds the door, Finn captains a sunk ship.
   Going back up to Fizz closes the side story: Marina won't let anybody use her cup.

## Mechanics the story asks for

- Winds and waves at sea; fog so the next island can't be seen (built).
- Compass (built). The map: a **map table** in the village with a sea chart up to the stormy waters (built; not a HUD minimap).
- The stormy sea between Snowdrift and Dune Isle: always a storm, huge waves; the Storm Tern (hull step 4) holds her course (built).
- Nobody gives compass directions (2026-12-23): people drop a clue in passing ("keep the morning sun on your nose"), the player works it out. Outside the good sea lies the black, deadly sea.
- Cutscenes with subtitles at key moments (built: `Cutscene.cs`).
- Falling asleep when idle: the eyes close, the fire dream is a real 3D scene (`DreamSet.cs`, staged far off the map), wake-up sounds and a blink (built).
- More detail and easter eggs (seven built: `EasterEgg.cs`).
- **No bait.** Only a better rod (more chance) and a stronger line (built).
- An interactive tutorial.

## What Claude made up (only where the user said to)

- The twins' lines, the wish choice (food or coins) and the boat-gift scene.
- Sol knows the three fish. The blind one needs noise (twitch four times), the deaf one stillness, the silent one bites
  without a sound. They pay 3 driftwood, 3 rope and 3 brass, and are let go.
- The Dune Worm is a boss like the worm in the Dune films (user's wish): it never speaks, never floats, and can only be
  caught when its tiredness bar is full. Three stages: under the sand, leaping, the sandstorm.
- Yuki asks for the fire fish; the "smoking rocks" are the fire islet. Tarik tells of the Dune Worm, which drank the oasis:
  beaten, it spouts the water back and digs away, and the oasis fills again.
- The secrets: other boot, ninth banana, tiny snowman, Lulu's uncle's hat, sandcastle library, rubber duck, marshmallow.
- 2026-12-21, all scenes remade as films: the opening (Barnaby counts eleven fish, Juniper waters the soup, the twins whisper of a
  secret, a glint of gold), the wish and the feast (Nib's quiet line: "...supper. My wish came true."), the boat with eyes shut,
  Lulu's plea, the fires on Snowdrift, the Dune Worm's entrance, the oasis filling, the library, first sight of each island, the wreck.
- The fire dream: Mom alone between burning houses, two masked figures take her to a boat, she reaches back for you. "BESBU!"
- 2026-12-23, Bubble Isle: Suds's welcome
  (the bubbles fly east, nobody ever flew after them), the four who live there, the horn, and all eight fish.
- 2026-12-23, the island tongue: see `Language.md`. "Besbu" has no meaning in it: that is for the story to say.
