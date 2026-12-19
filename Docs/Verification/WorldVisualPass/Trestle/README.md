# Trestle • The Sodden Causeway

[Watch the crossing, fight, broken plank and wade](Trestle.mp4) · 41 seconds at 24 fps. Edited foreground play, with pauses and enlarged details for a phone. Only the arrival coordinates, daylight clock and camera were controlled. The enemies, cargo, combat and mire damage came from play. Seed 65, 1440 × 900 window, normal desktop zoom. The stills below use direct crops.

## Two places to cross

At **(17,1)** a single bridge over 21 wet tiles gives travellers room to pass on opposite sides. The original flat strip put the cave stair in the mire. The new one must have a dry approach. Before and after at tick 39660.

![Long reach before and after](Reach.png)

At **(18,2)** a dry island connects two shorter crossings. Each turns away from the other across the island. The approach boards end at the steps. Water meets the grass at grade, with shade concentrated beneath the raised timber. Before and after at tick 39700.

![Island before and after](Island.png)

These were uncached, ordinary wilderness chunks. The earlier layout had 240 flat boards across each map. Fresh generation checks actual pools, solid landings, both ends of each crossing, each passing bay and dry routes to the map exits, centre, focal point and downward stairs after population. It can omit a deck that fails. A dry detour around the water stays available. Named places, districts, the steam seam and pump keep their own rules.

## A decision at water level

At (18,2) the player climbed east from (47,8). A sari-snake followed the player onto the deck. In the bay a rejoinder and a dagger hit left it bleeding, and the bleed finished the fight. The sack at (55,10) was already in this population. It moved to the corner of the bay with its rolled contents. The player took a speed tonic, left the mushroom and saved on top at (56,10). Continue restored both the position and the remaining stock.

The player walked down onto the east shore, broke the last loose approach board and crossed back to (44,8) with 41 HP. Taking the lower route at (50,8) left the player covered in bog mire with 38 HP. Saving and continuing underneath kept the player below the bridge. Coating damage continued on the way out to (50,5) and left 35 HP.

![Pursuit above and wading below the same bridge](AboveBelow.png)

## Loose timber

The board at (67,8) went from 8 HP to 7, 4, 2 and gone. The grass underneath stayed walkable. Connected end pieces and six damage states fit in 24 unused atlas slots. The first split and 75%, 50%, 25% and 10% states use remaining health. These four strikes skipped two bands. Only loose boards can break. Supporting timbers and steps stay protected until support loss is safe.

![Loose board before and after each strike](Damage.png)

## Checks

- Five fixed seeds (1, 17, 64, 65 and 777) produced 3, 4, 4, 4 and 4 eligible ordinary Causeways. All 19 passed the dry movement and reverse-step checks with 816 upper tiles over live mire and eight accessible downward stairs. Movement tests also walked the long span both ways after removal of a loose board and put a snake underneath the player. The island’s eastern crossing received the foreground combat and wading test.
- Visible survey rows matched across Continue on top (2,664), after board removal (2,663), under the deck (2,663) and in a saved pre-change flat Causeway (2,847). These comparisons cover the visible records. Position, inventory and the water effect were checked in play.

In the first wide run 1,238 of 1,248 checks passed. A preliminary change skipped notifications even if stock had changed underneath a permanent coating. Two salt-shore tests caught a full pool sprite after the pool emptied. Restored all simulation notifications and moved reuse into the desktop renderer, where the previous owner, visibility, material, liquid, volume and clean state can be checked. Added a depletion and removal regression for bog mire.

The other five failures and three inconclusive allocation measurements reproduced on a clean clone of c269d2883. One district test lacks models for AbandonedFieldWorkRig and PeatWorksStillCase. Four W2Content tests expect expiry at 910 and receive 9010. These are still open. The three allocation measurements concern (15,7), (16,7) and (17,7).

All 237 focused checks passed on the corrected build, including both salt shores, mire depletion and removal. The full suite was not repeated. The last foreground replay matched 2,664 rows on the deck and 2,664 after breaking the board. Wading still cost three HP.

## Desktop rendering

| Sample | Earlier | Trestle |
| --- | --- | --- |
| Long reach arrival, writes and time | 10,495 and 13.68 ms | 9,949 and 16.23 ms |
| Island arrival | 11,218 and 12.01 ms | 9,583 and 13.70 ms |
| Four steps east on the island, per pass | 947 and 9.94 ms | 699 and 9.29 ms |
| Board strikes, checked cells per pass | 785–792 | 42 |
| Board strikes, writes per pass | 588 | 36 |
| Board strikes, time per pass | 11.78–15.14 ms | 1.80–1.96 ms |

The first three rows compare the earlier flat layout and the filmed build before the pool optimization. The scene changed. Both arrivals cost more time despite fewer writes, with one fog upload each. Four steps still checked 2,000 cells each. Idle windows of 144 and 145 frames had no map pass or fog upload.

The last three rows compare the filmed crossing with a replay of the same save after the pool change. Normal pools project permanent liquid. The renderer reuses the last submitted picture of a quiet, visible pool only while its owner, volume and material still agree. The simulation retains all coating and removal callbacks. The four strikes had no fog uploads. Idle after reopening the sack took no map passes in 151 and 153 frames. The 24 steps back still checked 2,000 cells per step. Damage rolls and some wandering actor positions varied, so timings are samples. The replay broke the same board at 8 → 7 → 3 → 1 → gone. The same old ComputeBuffer disposal warning appeared on exit.

The footage covers daylight. Night, a prolonged memory test, removing structural supports and independent fog, weather and light on both floors remain outside this check.
