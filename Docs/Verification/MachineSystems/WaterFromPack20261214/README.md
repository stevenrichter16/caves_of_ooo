# Water one plant from the pack

December 14, 2026 · Sodden field garden · Outdoor action audit

## Save a drink for the walk home

The traveler at (34,12) has two measures of water in one flask and eight of brine in another. Can they tell which action will carry the sumpsieve east of them to harvest without emptying the flask?

On the previous build the plant offered a measured dose. The flask offered pours in nine directions, then the single-measure pours. Pouring one worked, but the menu gave no way to tell whether that one measure would be enough. A skin had no pour shortcut. We considered leaving it alone or changing what a pour does. Keeping the two intentions separate lets someone water the plant or deliberately wet the ground.

The pack now names each useful visible planting, its direction, cost and additional growing rounds. Selecting it pays from the chosen vessel. The hint says when this covers the rest of the growing period. The plant still allows a paid **optional top-up** when that would add no useful growth. The pack omits that redundant choice. Neither path confers harvesting rights.

![Two extra growing rounds on damp soil](two-rounds.png)

![A single measure lasts until harvest](one-dose.png)

## Matched walks

An isolated Mac player entered the earned [camp garden](../CampGarden20261213/README.md) through Continue. Real keys drove GameBootstrap. The dry sprout at (35,12) had seven growing rounds left at tick 7450. Each choice below ended at 7460 with the same sprout, 18 rounds into its second stage and 39 wet rounds left. The brine stayed at eight throughout.

| Choice | Fresh water left in flask 9873 | Water left on the ground |
| --- | ---: | ---: |
| Water from flask in pack | 1 | 0 |
| Water from the crop menu | 1 | 0 |
| Pour one east | 1 | 0 |
| Pour both east | 0 | 1 |

The old build supplied the two pour controls. We also repeated the full pour during development and saw the new water pool. The final run repeated both measured routes. One measure brings moisture up to 40 before the turn passes. It never adds a flat 40 to the existing balance.

At the earlier damp checkpoint, the preview offered two useful rounds. Back preserved both drinks, the plant and tick 7060. The player could wait instead. After the later single dose, Continue kept the wet bed, remaining drink and exact two flasks. The traveler walked south and back, waited five rounds and saw ripe sumpsieve at 7530. **Harvest into your pack** at 7540 grew the existing pad stack from one to three and returned one seed. The prepared bed could be planted again. The pack offered no watering on the brine flask, on the covered sprout, at ripeness or after harvest.

![Optional top-up at the bed](top-up.png)

![Ripe crop and the choice of where to put its harvest](ripe.png)

## Coverage and limits

- All 40 crop blueprints and nine water containers were exercised in native checks. The four water-only forms were the waterskin, drawgourd shell, sunbladder shell and raingourd cup. Water-filled liquid, tonic and clay flasks, a greybladder cup and a writing ink vial covered the five measured shells. The live comparison used a liquid flask. There was no claim of nine separate field trips.
- The pack inspects only the current and adjacent cells. It skips hidden, flooded, unprepared, empty and ambiguous beds. Selection binds the vessel, bed, crop, location, supply and expected benefit. The two field writes settle together after callbacks. Earlier elapsed growth and unrelated changes survive cancellation.
- The first run reproduced 22 missing-action failures. The first broad run passed 659 of 660. Its old visual assertion demanded a rollback redraw even though the veto now precedes any moisture write. The revised generated sootroot check verifies the same dry mesh and no interim redraw on failure, and exactly one wet redraw on success from either menu. A separate comparison reproduced three failures in the original crop path, including a cancelled action that restored unrelated lost health. Both paths now keep that loss and reject a target that disappears during the callback.
- The final focused run passed all 807 cases. Independent source and recorded-play reviews covered both routes. The first recording searched for an obsolete harvest label. A fresh final replay selected the actual harvest row on the first trip after Continue.
- On an isolated copy of the current traveler, Continue and a new save matched tick 24337, location, 11/43 HP, money, 32 carried entries with counts and the existing three temper effects. All four live save and backup files matched their original hashes. No new save fields.
- Apple M5, Unity 6000.3.4f1. The private Mac test build succeeded with four warnings. The screenshots capture the running menu canvas. No timing benchmark, full regression, public rebuild or Deck verification. Local run data is in `~/coo-verification/runs/WaterFromPack20261214`.

The useful number is how much growth this dose adds. Seeing two rounds now or seven later gives the player a reason to keep walking and come back.
