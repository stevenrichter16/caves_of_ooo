# Morrowfast · the turn at the water

Feature branch `feature/morrowfast-polish`, from Broadstep at 5e6eb1ae5. First playable pass 8ef011832. Review candidate 7df77e607.

Find the traveler at the cistern, see a way through the watch, follow wheel wear to the crossing and recognize the counter with someone standing at it. The [initial walk and direction study](Study.md) supplied shapes only. All of the game art is rebuilt in native pixels.

## Construction

- The three bells hang over the real passage. The center clears for a person. Carry the weight on the two actual columns. The moving winch reflection sits in the middle of the oval cistern. Both stalls show what people do there. The covered reserve is two cells high. Keep the bridge clear across both rows.
- `PeatWorksPalette.Stillcord` draws the cut caps, interior inlay, paving, turf, ruts, six bridge slices, work tables, fixtures, door states and water. `PeatWorksRelief.Stillcord` ties them to the live owner and visible support. The one-column atlas fix also draws the bottom half of the reserve in the right slot. A separate fog lookup keeps discovered floors stable.
- `PeatWorksFigures.Morrowfast` uses the bell, slate, quill, boot, coils, bowl, hat and cloak to differentiate Nemm, Hesta, Vennit, Pell, Orrit, Sella, Farra and Edden. The chef's counter and western orders retain the original stock, terms, menus and targets.
- Market light uses the existing grove field. The cistern opens to the sky. A weaker break reaches the bridge. Wall and canopy shade depends on the actual painted slices. Neither shadow nor painted bulb adds a gameplay claim. No new lights, loot, buildings, mechanics or conversations.

## Critique and replay

Three independent, informed agent readings of unnamed first-pass views and 60 Hz movement samples. The watch, work stalls and cistern read easily. The west-bank order sign vanished behind the reader. Raise the copper bulb above the shutter. Keep this badge while reading, release it if the post goes missing or out of view. A moving dark heel also needed a clearer bridge edge. Retain the approved common traveler pose, including the side-facing north stride. Later self-review caught regular diagonal bands of shingle in the wide survey. Replace them with interrupted patches near the creek. Keep the strongest contrast around the people and stalls.

- Seed 65, Overworld.3.6.0, 38,12 at ticks 3010 and 9010, 1280×800 default camera, ordinary sight and HUD. 907 visible cells, 12 actors. All 2,119 inventoried entries match the prior game. Camera position, visible and remembered masks and player marks matched over 14 views between the last two passes. Count the reveal as a survey only. Repeat at 1920×1080 on seed 234.
- 69 successful steps in the private player. Walk up to 40,3, back past the winch and around to the guesthouse. F5 at 32,14 tick 3390. Cross west to 22,14, return to 29,14 and F6. The rehydrated world kept its clock, player cell, and cast IDs, locations and floors. C W Enter opens the guesthouse from outside. Walk inside to 30,9 and return. C W Enter closes it. The verb changes back to open and visible cells return from 736 to 707.
- The expanded EditMode pass on the penultimate art build recorded 406 passes of 415. All 38 MorrowfastMarketTests passed, including shade removal against forced repaint, two-row barrel slicing and counter disclosure. Nine `FlatPixelCausewayUpperTests` failures match the design baseline by full test name. The final revision adjusted the cosmetic scattering, reflection and skylight, then replayed the walk. Matched standalone performance belongs to the cumulative town check.

Self-review and regression evidence only. Player approval is open.
