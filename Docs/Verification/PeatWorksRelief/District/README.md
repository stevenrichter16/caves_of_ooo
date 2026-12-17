# Cutbank Crossing and Sella’s dressing shelter

The crossing has two distinct approaches. Worn clay leads around the south shore. The roofed notice, pennant and red edging identify the northern passage. The paint stays on the boards regardless of payment or the watcher’s position.

At the shelter, look for the linen markers and stepping stones. The clinic has blue-green stone inlay and a cloth-covered bench. The sleeping room has an ochre weave. The bench art follows its repair state. New flowers and cotton grass cluster in patches, leaving clearings. The ground patterns and low plants are decorative. The rectangular pools, usable reeds, terrain, sight rules, travel costs and collisions are unchanged.

## Matched walks on December 17, 2026

All images are 1440 × 900 captures from the Unity 6000.3.4f1 Mac player. Before was the working baseline at 6855b69c5. Both builds used the same isolated world 2 version 8 slot and ordinary gameplay inputs, starting at (62,12) in the crossing at tick 3240. Zoom matches within each pair.

| View | Before | After |
| --- | --- | --- |
| South corner at night (60,21) | [Before](south-before.png) | [After](south-after.png) |
| Toll approach at dawn (34,3) | [Before](toll-before.png) | [After](toll-after.png) |
| Shelter entrance at dawn (34,12) | [Before](doors-before.png) | [After](doors-after.png) |
| Dressing room (34,8) | [Before](indoors-before.png) | [After](indoors-after.png) |

Walked the southern detour west into the shelter, reached the dressing bench, circled the lower boards, visited the garden and bunk room, saved, returned east and took the northern boards to the passage post. The first art pass showed repetitive gravel and too many hard angles near the garden. The second softened the track, introduced stepping stones and distinguished the rooms.

The watcher warned and attacked on both matched walks. The final walk ended at (36,3) at tick 6120 after the traveler counterattacked and the watcher died. Combat rolls differed between runs. The bleeding message briefly covered the flag. The keeper and watcher still have simpler silhouettes than the traveler.

A fresh launch with Continue reopened the pre-combat autosave in the crossing at (0,12), tick 5630, 40/40 HP and 22 drams. Walked back into the shelter and reached (34,12) at tick 6090. The private save contained one observed terrain record for each of the three district sites. Old Peat Works data retains its key. No personal save or release build was used.

## Verification

- Six new cases failed before implementation. The final targeted EditMode run covered regional rendering, shadows, hazards, generation, world projection, persistence and save tests. Of 796 cases, 793 passed and none failed. Three allocation checks were inconclusive because the counter missed its positive control. The test build succeeded with four warnings.
- Checks include removing visible and hidden landmarks, broken board connections under occupants, hazards on water, malformed map data and remembering a removed walkway in all three zones. The original travel texture checks still run on a regular causeway.
- On the Apple M5 the first 80 environment redraws averaged 54.32 ms before and 10.33 ms after, with maxima of 72.88 and 16.21 ms. This measures one walk and only the environment pass. It does not measure overall frame rate or establish results on other hardware.
- Local evidence in the PeatBankArt20261217 run includes safePrev, west1, west2, west2resume, west-all.xml and the seven-view Sodden-Crossing-Shelter.html comparison. No live repair was attempted during this walk.
