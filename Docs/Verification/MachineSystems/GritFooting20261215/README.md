# Is this ice worth a measure of sand?

December 15, 2026 · Outdoor action audit · Seed 65

A traveler has one measure of silver sand, three turns of slippery ice to the west and a cave bear to the north. Stepping west now risks sliding. Scattering the sand costs one action before crossing. The same patch of sheet ice was dry a turn earlier.

## What changed

The pack previously gave the same direction and price on both versions of the tile. Coarse grit gave a general description. The ground menu already named visible coatings, but a player choosing a direction from the pack could not see the difference. Both materials now show the same short preview from either menu. It distinguishes preparation, an actual slip risk and refreshing existing grit. The hint reads the same active liquid as movement and shows its current timer when finite. The 12 turns start when the player scatters grit. Only slipping is prevented on this square. Contact, temperature and other dangers still apply.

![Dry sheet ice before the spill](dry.png)

![One sand and three turns of slippery ice in the pack](pack.png)

![The matching action on the frozen puddle](ground.png)

## Matched play

- Using the earned [ice approach](../NaturalIcePour20261201/README.md), the traveler stood at (47,20) in Overworld.12.3.3. At 10080 sheet 72045 had no slippery coating. At 10090 the earlier pour left one frozen water in puddle 72085 on that same sheet. The two choices now read differently. Cancel kept sand 10241, the puddle and the clock intact.
- With **C** on the frozen puddle, one silver sand was spent. At 10100 the ice had two turns left and grit had eleven. A fresh Continue kept both timers and the exact puddle. Stepping west to (46,20) at 10110 left one turn of ice and ten of grit.
- The untreated traveler also reached (46,20) in one step, becoming wet. A slip is a chance. This play comparison cannot prove that grit prevented a particular roll. Four attempts to scatter silver sand from the pack ended in a lethal bear hit before a new save. The private pre-action save left on disk after death is excluded. The pack preview and cancellation were verified there. A separate comparison with coarse grit confirmed both ways of spending a unit.
- At the [screened salvage](../CinderholdScreenedStock20261201/README.md) site, coarse grit 19993 from the pack or from **C** on (64,8) produced the same 4330 → 4340 step. Both left 11 turns of grip on otherwise ordinary ground. The loose pile, including its own grit, was still there.

![The frozen puddle and the remaining grip after Continue](continued.png)

The bear makes the cost of spending a turn real. Keep the option to take a chance, wait or prepare a crossing rather than automatically using the last measure. In this case the useful information was the difference between a surface's name and what a step would do.

## Verification

- The first test run had 20 expected failures among 53 checks. The expanded run exposed a lost oil or ice example in the silver sand reader. Restoring that example and keeping the two most common previews short preserved nine choices in the pack. Final result was **426/426** focused native cases. Independent source and recorded gameplay reviews completed.
- Both materials were exercised against oil, ice, gel and pebble-sundew dew. Controls included bare ice, grass, water, acid, a projected oil pool, expired protection, refreshing, hidden cells, unrelated materials, stale choices and rollback. Neither movement nor the trade route rules changed.
- A separate copy of the current traveler continued and saved at 24337 with the same position, 11/43 HP, money, 32 inventory entries and all three existing temper effects. All four production and backup hashes matched.
- Private GameBootstrap Mac player, keyboard input, Apple M5, Unity 6000.3.4f1, four build warnings. No public rebuild, full regression, performance benchmark or Deck trial. Evidence at `~/coo-verification/runs/GritFooting20261215` includes the interrupted branches in proof.log and crossing.log, plus control.log, paired.log and release.xml.
