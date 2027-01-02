# Posy · The artist in the grass

Branch feature/posy-polish continues from 73d3ea781. At ordinary zoom the traveler must be able to cross the work with their boots still in view, pick out an individual socket and see which side of a dwelling is open. The well, frame, doorways, residents and river come from the current settlement.

## The arrangement

[Direction and references](Study.md). The lore's immobile artist is represented in amber, dyed petals and turf. No new character, dialogue, quest or blocker. A ring of six sprays unfurls into the paths. Color pairs travel down the two sides of the river. The second much smaller setting is under the setters' bench and sorting frame. Wind and light come from the existing presentation clock. Four new native figure sets put a cut-glass crown on the elder, a book under the scribe's arm, a fan of bright goods at the merchant's shoulder and a garland on the village residents. The two quest roles retain their own art.

Regenerate with `node Tools/Towns/posy.mjs`. Pass `--check` to verify both the packed sheet and the layout. The 604 occupied cells contain only the cut pieces. The ground in between is painted at runtime. The town page uses the two original lighting endpoints. Every socket is driven by SortingFramePart.Places. Two sets of 27 inserts plus a single completed crest cover the 729 combinations. The completed crest requires six striking pieces. The blue-green shore marks are kept on the first step, with separate nearby targets preserved.

## Read and corrections

Two independent unlabeled readers both saw a woman with a raised finger. Both first thought her portrait was vertical and lost the hood among the earrings. Opened grass seams, removed a hanging jewel, toned down the long locks and attached occlusion to the moving foot tile. At the second read both could find the traveler along the jaw and through the curls. A small upright rack originally read as a ladder. Enlarged the sockets, grouped the work area and made a complete frame open out like the great fan. These are independent critiques and self-review. Player judgment is still pending.

In the first movement sample the sorting frame disappeared when the destination became occupied, and the Wet label led contact by three frames. The second sample at 60 Hz kept the station under the moving body and Wet arrived on frame 7, after crossing the shore around 5. The three arcs in the next row were individual pool outlines. Suppressing them while standing in the same run of disclosed permanent water cleared the last false splash. A third sample checked the crossing. Timing samples do not measure throughput.

## Replay

Seed 65, Overworld.5.9.0, private standalone, Flat16x24, normal HUD and sight. The well is at 40,12. Start one cell north at tick 3010 or 9010. The 21 camera marks matched the previous build in position, tick, sight count and camera. All 544 non-grass object rows matched intake. Walk to 38,13 and step south across the frame. Continue to the bench, save with F5 back at 40,11, walk to 46,10 by the descent and then west through 44,4 to the crown. Enter the west doorway at 26,14. Wade south at 37,19 and come back. Enter the east doorway at 51,14 and inspect the light at 53,11 before F6. The completed walk took 102 steps and restored the occupants, tick 3130 and position. Earlier attempts at the two exact interior targets encountered occupied paths. They are omitted from the count. Seed 234 sampled 21 marks at 1920×1080 before the final shore and completion cues.

A separate save used colored low-value items from the private fixture. Select the existing SortPiece world action from 38,13. Replace a dim red with bright red. Save. Fill the other places, compare with a forced redraw and step through the full frame, then load. The first automation pass mistakenly returned the menu to Look. The corrected replay uses the normal return state and verifies the saved digits after F6. No test inventory, reveals or command shortcuts are shipped.

PosyTownTests passed all eight cases. Of 329 in the broader run, 326 passed. Both PosyAuthoredRolesShareWorldAndReaderWithoutSimulationMutation cases and ForeignReceivingAuthorityCannotAcquireTheScopedAppearance also failed by name against 1a0f43e67. These concern an injured tile identity and a changed biome in a separate 3D path. This pass leaves those shared rules alone.

After the crest change, all 78 focused cases passed. The final private inventory trip went from 222221 to 222222 and back to 200000 by reloading tick 3070. Its 14×20 capture of the completed frame at (463,377) matched the forced draw in all RGB channels. The later reload had different ambient light and facing, as expected on a live clock. The 21 broader comparisons use ab54c9cf9 with the empty frame. Timing runs remain separate from shots.
