# Lantern Cove UI spec: "Harbor"

Picked by the player-designer on 2026-12-16 from the mockup canvas
(https://claude.ai/artifact/P99CXWdifuhyM1NtMRB5M5, board "Harbor: sand, sea blue, dock wood").
Mood reference: bright, clean, rounded cozy-sim UI (in the spirit of Slime Rancher 2, nothing copied).
Change this file first, then the code, so every screen follows the same rules.

## Colours (all from the world palette in Palette.cs)

| Role | Hex | Where it comes from |
|---|---|---|
| Ink (outlines, body text) | `#2E2233` | Palette.Eye, the world's ink lines |
| Card face | `#FFF1D6` | Palette.Horizon, warm sand-cream |
| Nested / sunken | `#EAD7A6` | Palette.Seabed, wet sand |
| Accent (highlights, ribbons, selected) | `#2B86D3` | Palette.WaterDeep, sea blue |
| Accent light | `#A9F2EA` | Palette.WaterLight, sea glass |
| Gold (coins, stars, rewards) | `#FFC93C` | Palette.Raincoat |
| Warning / hot | `#FF7F6E` | Palette.Roof, coral |
| Wood (tackle tray, display boxes) | `#D39A5E` to `#9C6740` | Palette.Dock / DockDark |
| Muted text | `#6F6A86` | lavender-grey from the shadow tint |

Never: pure white panels, navy, dark smoked glass, generic neon, or a new colour that is not in the world.

## Shapes

- Cards: sand face, 3–4 px ink outline, a hard 5 px ink drop shadow straight down, radius 16–20.
- Pills for single values (time, coins, level). Cards only for lists.
- Titles: Lilita One, cream with an ink outline. Body: Nunito ExtraBold in ink.
- Wood plus brass rivets only for "gear" (bag tray, journal display box), never for plain info.

## Layout rules

- At most 5 HUD elements on screen at once while walking: level (top-left), clock (top-right),
  requests (left, hanging tags), bag tray plus coin jar (bottom-right), key hints (bottom-left).
- Everything else (streaks, fish of the day, hot spots) appears as a short tilted message, then goes away.
- No explanatory sentences living permanently on screen.
- The journal is a collection grid with big fish pictures and a detail panel, not a table.

## Build order (all done 2026-12-16)

1. Global palette swap (UiSkin in UiArt.cs) + bag as a wooden tackle tray. ✓
2. Level pill (top left), clock pill (top right, weather icon only when not clear), coin jar beside the tray, key hints (bottom left). ✓
3. Requests as hanging tags; streak pill only during a streak; fish of the day as a 6 s "TODAY" message that waits for other cards. ✓
4. Journal grid (HudView.Journal.cs) + detail panel; WASD/arrows or mouse to select. ✓
5. Sea-blue ribbons on the Tackle Tree, catch card and journal; menus with sand buttons and plum ink text. ✓

## Text colour rules (TextSkin)

- Text reads the first solid panel under it (parent or, failing that, by position).
- On sand cards and very light accents (yellow), text is plum ink with no outline.
- On blue or coral, cream text with an ink outline.
- Text drawn straight on an icon (level disc, burst badge) keeps its own colour.

## Paper notebook look (2026-12-20, the user's pick; overrides the older look above)

Mockups: https://claude.ai/artifact/CiLVV8TrWuBz42YRVmWjFM (B was picked). Pieces are modelled in `ArtSource/uikit.py`,
photographed by the menu "Lantern Cove/Rebuild UI Pictures" into `Art/Ui/`, and listed in `Models/Ui/UiPictures.asset`
(only the listed ones go into a build).

- `UiArt.Sheet / Ribbon / Slot / KeyCap` and the icon functions hand out the pictures. "Plain" pieces are grey and take a tint.
  Without the library they fall back to the old drawn shapes.
- A bubble named "Ribbon" becomes a folded ribbon; its tails stick out past the size asked for.
- Notes: fish count, clock and "To do" are pinned paper. Key hints, bait and coins have no card: outlined labels on the world,
  marked `OnWorld` so the skin leaves them alone.
- Prompts wider than 430 sit higher, clear of the hints and the jar. Hints and jar hide during a fight.
- Journal: an open notebook, squares on the left page, the chosen fish on the right page, brass rings between.
