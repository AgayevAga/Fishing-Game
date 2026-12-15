# Lantern Cove: story bible

The look stays cute. The story underneath is as dark as we can make it, told mostly by
implication. It is never the main thing: notes, bottles and Barnaby's lines pace themselves
with the player's level, and nothing blocks fishing.

In-game text lives in `Scripts/StoryData.cs`. Keep this file and that one in step.

## The rule that drives everything

**She takes whoever took the most from her.** On each Long Night the island's best fisher
walks into the Well carrying a lit lantern. So the player's progression *is* the threat:
every level, every record, every full bag makes Barnaby sadder. Wren's last letter says it
outright at level 7: "STOP BEING SO GOOD AT IT." The player can't stop, and that's the point.

## What is true (island 1)

- **The Hungry Winter, year 0.** Nobody had caught a fish in nine days, and the Bell baby died.
  Odile Marrow, the lighthouse keeper, climbed to the crater lake on the mountain (the
  villagers call it *the Well*) and asked the water for help. Something answered.
- **The pact.** The sea will never be empty. In return, every Long Night (midwinter) one
  islander walks into the Well carrying a lit lantern "so She can find them". A lantern burns
  over every door, one for each person given. *She comes herself for the ones that go out.*
- **Years 1–28.** The first lot fell on Tomas Bell, aged 9 (the marker at Willow Pond). After
  him the island drew lots every year. Families tried to leave, but the fog always brings
  boats back to the dock.
- **Year 28.** Too few people were left to draw lots, so Barnaby proposed "inviting help"
  and wrote the FISHER WANTED notice himself.
- **Year 29.** Barnaby's own name was drawn. He hid in the net shed. His daughter **Pip**
  (7) took his lantern off its hook and walked up the mountain alone in his place. Odile's
  log for that year only says she "will not write what happened". Barnaby has kept Pip's
  lantern polished, and her plate set, ever since.
- **Year 30.** Odile, too old for the lighthouse stairs, carried her own light up. Barnaby
  "keeps the count" now: the last twelve tallies on the stone are in his neat hand.
- **Years 30–41.** A stranger every year. Each is welcomed and fed, given a lantern with
  their name already painted on it, praised for every fish, and walked up the mountain on
  the Long Night. **Wren** was number 41, last winter.
- **The coins.** The tide returns what the given had in their pockets. Barnaby pays the new
  fisher with it, "a coin at a time". Every coin the player has earned came from the dead.
- **The player** is hire number 42. Their lantern was painted before they arrived.
- **Ending of island 1 (level 10).** Barnaby breaks: the Long Night is *tonight*. He tells the
  player to take Pip's little boat from the north cove when the fog comes in, not to light
  their lantern, and not to look back. The last bottle, from inside the Well, is in Wren's slow
  handwriting: *"pip says this isn't the only island she is under."*

## The Long Night (playable, `Scripts/LongNight.cs`)

It triggers after Barnaby's level-10 talk, at the next dusk, or at once if the player tells him
they're ready (a time-lapse sunset). Fog rolls in, the bell tolls three times, fishing stops
("Nothing bites on the Long Night"), the music drains away to a drone, and every lantern in the
village is lit. At the stall, Barnaby holds the player's unlit lantern and they choose:

| Choice | What happens | What it cost | Barnaby, a year later |
|---|---|---|---|
| **The Fog**: take Pip's boat | Row into fog, lighthouse always ahead. A second little boat rows alongside, humming the night tune; Pip: "Keep rowing. She's under the next one too." Then the other boat is empty, and your lantern is lit. You never lit it. | Someone else walked up in your place. | "The fog brought you back. It brings everyone back... Do you know who walked up, the night you left?" |
| **The Well**: carry your lantern up | Every villager stands round the Well holding a lantern, not looking. Barnaby's hand on your shoulder. The water is warm, lights far down like a town. "It doesn't hurt. That's the worst part." Pip takes your hand: "Are you the new one? There's always a new one." | You. Maybe. | Greets you as a *new fisher*, then: "No. I know you. I watched you walk in... Why are you still wet? It's been a year." |
| **The Unlit Lantern**: stay in the dark | Knocking from under the floorboards; warm lake water under the door; every lantern in the village goes out one by one. Morning: every door open. Barnaby sets out two plates. The nets have never been so full. | She went where the light was: the whole Bell family. | "The Bells' house is empty. All of them... Their lanterns were lit. Yours wasn't." |

After the chapter card ("Ending N of 3. The next island is coming."), the player wakes a year
later and the island goes on. **Island 2 must accept all three endings as canon-compatible**:
the player arrives at island 2 either by boat through the fog, out of the Well, or after
leaving a village they emptied. Never confirm whether the player is alive.

## The island changes as you level (`Scripts/IslandMood.cs`)

Never announced. A lantern for each person given hangs under the eaves, and more appear with
every level (40% of the hooks at level 1, all of them at 10). From level 4 chimneys go cold one
house at a time. From level 5 the fog never fully lifts, and at night a warm light breathes
under the middle of Misty Lake, stronger each level. The night music box goes a little flatter
with every level (`Soundscape.cs`). After the player puts 10 species in the Trophy Tank, a pale
fish nobody caught appears in it and always turns to face them.

## Legends as story (`Scripts/Legends.cs`)

The five legendary fish carry small story beats in their rumours and catch lines:
- **Old Whiskers** (Willow Pond): three rusted hooks in its lip, yours is the fourth. Earlier strangers fished here.
- **Rustfin** (river): "carries the river's luck". Its warm scales are a hint the island pays out to keep you.
- **The Gale King** (open sea, storms): the storm eases when it is landed.
- **Moonmaw** (Misty Lake, night): milky eyes that look back at you. The first face of the Mother Below.
- **The Bellringer** (Deeps): a brass bell in its jaw scratched BELL: the family of Tomas Bell, the first child given (Odile's log, the Willow Pond marker).

## Who is who

| Who | Truth | How the player meets them |
|---|---|---|
| Barnaby (walrus) | Kind, grieving, completely complicit. He loves the player and will still walk them up. | Stall, talks that darken by level, greetings by mood (cheerful → tired → haunted → guilty) |
| Pip (walrus pup, 7) | Given in year 29 in her father's place. Not gone: "down there", with the others. | Her drawing; the ledger's baby tooth; Barnaby's letter; the last bottle |
| Wren | Hire 41. Letters home sealed in bottles, going from delight to terror. | Four bottles (harbor, river, lake, deeps) plus the one from below |
| Odile Marrow | Made the pact. Kept the count 30 years, then walked in herself. | Keeper's log at the lighthouse |
| Tomas Bell (9) | The first one given. | Marker at Willow Pond, the first entry in Odile's log |
| *She* / the Lady / the Mother Below | Huge, hungry, patient. Pays generously. Never seen directly. | Pip's drawing (too many arms, each holding a lantern), the pact stone |

## Note list (island 1)

| Lv | Id | Where | Beat |
|---|---|---|---|
| 1 | poster | Board by the stall | "No family preferred." Twelve older notices under it |
| 2 | wren1 | Bottle, Lantern Harbor | Happy first week; the lantern custom; shut houses |
| 2 | drawing | Windmill Meadow | Pip's drawing of the Lady |
| 3 | tomas | Willow Pond marker | "He went swimming" / "NO HE DIDN'T. WE WALKED HIM UP." |
| 3 | wren2 | Bottle, river | Lantern with Wren's name over the door; Barnaby crying |
| 4 | ledger | Under the bridge | Coins come from the dead; Pip's tooth |
| 5 | pact | Stone at the Well | The terms; 41 tallies, the last 12 in Barnaby's hand |
| 5 | wren3 | Bottle, Misty Lake | The escape attempt; the lighthouse always ahead; relit lantern |
| 6 | odile | Lighthouse Point | Origin of the pact; year 29 left unwritten |
| 7 | wren4 | Bottle, the Deeps | Long Night; how She chooses; "STOP BEING SO GOOD AT IT." |
| 8 | letter | By the falls | Barnaby to Pip: it was his name; she went alone |
| 9 | lantern | Behind the stall | The player's own lantern, painted before they came. LONG NIGHT 42. |
| 10 | below | Bottle, Misty Lake | From inside: warm, lanterns, Pip; She is under every island |
| 10 | (event) | The Long Night | Three endings, see above |

## Threads to pick up on later islands

Every island should follow the same shape: a cosy surface, a pact underneath, and someone
kind who is complicit.

- **She is under all of them.** Each island has its own pact and its own price. The price
  isn't always people: memories, names, a season, the island's children's voices.
- **The fog and the lighthouse.** Nobody escapes Lantern Cove, so how does Pip's boat get
  out? Maybe it doesn't, and island 2 is somewhere you *arrive* after the Long Night.
  Keep this ambiguous until island 2 decides it.
- **Is the player still alive?** Never confirm it. Seed doubt: the player's lantern on
  Lantern Cove keeps burning (Barnaby keeps it lit), and NPCs on later islands can see the
  light on the horizon.
- **The coins.** Later merchants pay in coins from other islands' drowned. A collector NPC
  can recognise them ("this one was my brother's").
- **Pip** should be heard again: messages in bottles on other islands, written in a child's
  hand, getting less childlike each time.
- **Barnaby's fate.** On a later island, a bottle in Barnaby's hand: the Long Night came and
  the fisher was gone, so he carried the lantern himself. Or he didn't. Decide later, but
  plant it.
- **The level cap is the clock.** Each island's level cap is its Long Night. Mastering an
  island should always feel like a trap closing.

## Tone rules

- Show, don't explain. Never name what She is. Never show her.
- Horror lives in small domestic details: a plate still set, crusts eaten, a baby tooth on a
  string, a name painted too neatly.
- Barnaby is never a villain. The player should want to forgive him and be unable to.
- No gore. Darkness comes from implication, guilt and children.
- Fishing stays joyful. The story makes the joy feel complicit; it never makes fishing
  unpleasant.
