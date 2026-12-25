# The island tongue

Everybody out here speaks it. The subtitles are the translation. The code is `Scripts/Tongue.cs` (words) and
`Scripts/Speech.cs` (voices); the 225 recorded syllables are in `Resources/Voice`, made by `ArtSource/score/tongue.py`.

## Sounds
Every word is made of open syllables: one consonant (b m w d n l g y p t k h s r, or none) and one vowel (a e i o u).
So *ba*, *me*, *lu*. Nobody ever has to say two consonants in a row. That is why it sounds round and soft.

## Small grammar
| | how | example |
|---|---|---|
| many | word + **-mi** | pipo (fish), bubulumi (bubbles) |
| past | word + **-do** | sayido (said): sayi (say) + do |
| going on | word + **-la** | nolila (looking): noli (look) + la |
| not | **nu** before the word | nuke (cannot) |
| question | ends in **ka**, and the voice goes up | Tu ha pipo ka? (You have fish?) |

There is no word for *a*, *the*, *is* or *are*.

## Words to listen for
| | | | |
|---|---|---|---|
| hello | lumi | fish | pipo |
| thanks | suma | boat | tolu |
| please | sela | sea | mawa |
| friend | nabu | island | isolu |
| mother | mama | lantern | lumina |
| home | beya | moon / sun | luna / solu |
| love | limu | bubble | bubulu |
| yes / no | ya / nu | east | esuta |

Names keep their own sound, as near as the tongue gets: Barnaby is *Barunabu*, Besbu is *Besubu*.
What Besbu *means* is not decided here: that belongs to the story.

Any word that is not in the book gets its own, always the same one, worked out from its letters. So new lines
need no work: write the English, and they can say it. To choose a word yourself, add it to `Book` in `Tongue.cs`.

## Voices
Three throats (light, deep, little), and each person has a pitch and a pace of their own (`Speech.Of`). Bram is the deepest,
Sol the slowest, Kiki the fastest. The talking fish keep their bubbly voice, and the silent one says nothing.
Lines start higher than they end, the first beat of a long word is the strong one, and CAPITALS are loud.
