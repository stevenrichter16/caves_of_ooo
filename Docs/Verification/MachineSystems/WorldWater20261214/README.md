# Water on a built fire

December 14, 2026 · Outdoor action audit

## The decision at camp

When I leave a lit camp, how do I keep my fuel without carrying my hearth away or pouring out every drink? In the earlier build, the portable hearth allowed a splash or the entire flask. If you can take the hearth with you, packing it already puts it out for free. A built campfire stays in place. At that fire even emptying a full flask left it burning, with all 12 measures in a puddle.

A returning traveler can now leave the hearth installed. **Put out** uses just enough liquid to bring the fire below cooking heat. **Cool** offers a partial dose when the chosen vessel falls short and describes the shortfall before payment. Other vessels stay untouched. A player can still pour one measure to bank a fire, or pour a full flask for maximum cooling and any excess on the ground. A quantity slider would make players guess the temperature. An extra menu that spent the whole flask under a different name would add no useful choice.

## Matched play

A Mac player with a private profile continued an earned save at tick 3410. The traveler built an unlit campfire on the grass at (44,19), fed it one salvaged timber, lit it with one fire-moss and saved. Each comparison starts at tick 3440, with fire 15343 at 441.5 degrees, 9.5 fuel and 12 water in flask 9873. Temperatures below are from the save after the turn. The menu shows fuel and turns remaining.

| Choice | Flask | New ground water | Fuel | Result a turn later |
| --- | ---: | ---: | ---: | --- |
| Earlier build, pour 12 | 0 | 12 | 9 | Still burning, 433.17° |
| Cancel the new preview | 12 | 0 | 9.5 | Same turn and untouched flame, 441.5° |
| Pour one | 11 | 0 | 9 | Burning lower, 393.97° |
| Put out | 4 | 0 | 9.5 | Out, 119.57° |
| Pour all 12 | 0 | 1 | 9.5 | Out, 25° |

A new process continued the measured branch at 3450. The same fire was dark with 9.5 fuel, rest unavailable, and the same flask showed 4/12 water. Taking up a portable hearth is still an alternative. A separate traveler used the inventory action on installed hearth 9886, spending 8 of 12 and keeping 9.75 fuel while a nearby sari-snake attacked. At an overturned cart, the existing single-water Douse action still left a soaked cart, 11 in the flask and no cooking option. Its cold counterpart offered ignition instead. The two cart trials had different combat damage, so their HP is not a comparison of water effects.

The useful difference is what stays in the flask. Four drinks travel with the player immediately. The single surplus measure from a full pour is a puddle and requires collection. Both work through the same heat event. Ordinary burning objects already have their own targeted Douse action, even when the object blocks ground pouring.

[Put out preview](dose.png) · [Full pour preview](pour.png) · [Campfire after Continue](continue.png) · [Water left after Continue](flask.png)

## Two ways to spend one fire-moss

Two actions on the same cold fire sounded interchangeable. Both spent the last fire-moss and advanced the same turn. **Light coals** produced a cooking fire with about 19 turns left. The old **Kindle campfire** choice set the fixture itself ablaze. The next turn showed 8.625 fuel and a spreading fire. In this grove the Rot Choir reacted and the traveler became Disliked. The metal portable hearth cannot catch fire this way.

The [fire-moss warning](warning.png) now explicitly says **set campfire ablaze**. The warning describes a possible spread. This test did not observe a neighboring plant catching fire. Carried fire-moss and lit torches both show the warning. Choosing a cooking source instead says **light coals**. This is a real difference in what the player can cause. Merging the two rows by ingredient would hide the decision.

On the uncontrolled branch the measured 12-water action in the intermediate build left the fire burning at 355.83 degrees. Smothering the same fire with one fire clay worked. On the same saved coals, the emergency chooser now offered fire clay and the liquid flask. Selecting the flask spent one fresh water and left the fixture soaked, with zero flame turns, 8.625 fuel and 11 water in the flask. A separate Continue retained the soaked state, fuel, water and zero flame turns. This is the existing emergency Douse rule, just like the cart. A cooking fire still charges for actual cooling. A separate deliberate ground pour keeps its own quantity and surplus.

## Scope

The direct dose uses one visible, nearby finite fire and one selected, unstacked vessel. It does not borrow from another stack, apply liquid to creatures on the same tile or irrigate nearby soil. Ordinary pours can still leave a residual pool and apply ground contact. Player-built fires use their existing field-fire marker. Public and surrendered fixtures retain their ownership rules. No save format or temperature threshold changed.


## Verification

- Initial focused run had 23 failures in 70 cases. The next 130 passed. An expanded run caught a missing Douse tip on the waterskin. All 897 focused cases passed after restoring it alongside Put out and Cool. A later comparison of open fire and cooking coals exposed two more issues in the intermediate build. Two test assumptions also needed correcting. The metal portable hearth has zero combustibility, so it must refuse a spreading blaze. Its fuel still lights normally. All 594 follow-up cases passed after these corrections. After shortening the warning, all 304 cases in the final focused run passed. The runs overlap.
- Native cases cover the liquid flask, clay flask, tonic flask, greybladder cup, emptied ink vial refilled with water, and waterskin. They include the last unit, a partial dose, different vessels together, brine and mire, incompatible liquids, a hidden target, stale costs, a forced drop and a veto. Only the liquid flask was played in the Mac comparison.
- Independent source and recorded-play reviews found no remaining blocker. The repeated, cut-off cost beside the warning was removed after reviewing the Mac capture.
- A private copy of the normal traveler continued and resaved on turn 24,337 with 11/43 HP, 32 inventory entries and the three existing temper effects. The original four save and backup files matched their starting checksums.
- Private Mac player, ordinary keyboard controls and archived checkpoints. Logs and save comparisons are in `~/coo-verification/runs/WorldWater20261214`. The test player built with four warnings. No full regression, controller or performance run.
