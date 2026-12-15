# Finding a prepared bed from the pack

Can someone holding a sumpsieve seed use the bed they can see without decoding map coordinates or wasting a turn? The earlier pack offered an active Plant here on untilled ground. Choosing it was the only way to learn what was missing. The bed itself already had a clear three-seed chooser.

A carried seed now names each usable bed by direction. A highlighted Plant here explains the actual obstacle and suggests a hoe for unprepared soil. Hiding the row would have hidden the remedy. A new target picker would have added a step. Planting underfoot stays free. Working an adjacent prepared bed takes one action. The acceptance check is whether a traveler can pick the right bed from the pack as easily as from the ground. Two beds in the same direction would need a more precise cue if reach ever increases.

## In the private Mac player

At the earned first-cut checkpoint in Overworld.15.7.0, the traveler stood at (34,12) with a prepared bed one cell east. The old prompt named (35,12). The new prompt explained the soil requirement before Enter. Refusal and Back kept the position, tick 7550 and all three seed stacks. Choosing east from the seed or choosing sumpsieve from the same bed with C each spent seed 23329 and created sumpsieve 23330 at (35,12) by tick 7560. Both fresh Continues kept that result, four gladroot seeds and two emberwheat seeds. The occupied bed disappeared from both planting menus. The carried emberwheat still offered Plant here. This comparison did not execute that last action, re-till, or grow the second crop.

The dry seedling reader also said rain had already watered the bed. That refers to the bed’s earlier use of the shower and needs separate clarification. A directional action label cannot fix that ambiguity.

## Boundaries and checks

* Tests exercised all 40 shipped seed types with actual adjacent planting. Gladroot and emberwheat allow ordinary plantable ground. The other 38 require cultivation. Native checks include eight directions, visibility, flooding with water and oil, barren and occupied ground, movement and loss or replacement of the bed.
* Initial native run had 17 failures and three controls. Six late changes then reproduced stale settlement or reversed damage. Two more reproduced repayment of an independent debit or acceptance of a changed stack. Planting now verifies the same bed, seedling, actor and seed after callbacks. It pays one seed at commit. Rollback removes the new crop and leaves independent changes alone.
* The first broader run passed 630 of 645. Seven planting fixtures needed real terrain, a physical actor or assertions against the new refusal. The expanded final run passed 667 of 676. One remaining assertion looked for a second status message instead of the selected row’s visible explanation. After correcting that test, all 46 overlapping focused cases passed.
* Eight failures also reproduced on the previous source f61e9d94a in the same clone, with the same test names. Five concern prepared-ground texture identity, two concern carry penalties on merge, and one concerns seed-keeper stock. These remain open. No full regression claim.
* Independent design, source and recorded play reviews completed. Apple M5, Unity 6000.3.4f1 EditMode and an isolated GameBootstrap player. A separate copy of the traveler continued and saved with tick 24337, cell, zone, 11/43 HP, 705 drams, 32 inventory entries and the checked item effects intact. Four production file hashes matched. No schema change, public rebuild, hardware timing or Deck test. Local run evidence is in ~/coo-verification/runs/SeedDirections20261215.

[Before, the pack used map coordinates](before.png) · [Why the ground underfoot needs tilling](underfoot.png) · [Plant in the prepared bed to the east](east.png) · [The same bed offers three possible seeds](world.png) · [The new sumpsieve needs water after Continue](continued.png)
