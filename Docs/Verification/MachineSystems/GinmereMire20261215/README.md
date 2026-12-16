# Does the first step into mire count?

Yes. The test that suggested a missed first contact depended on which liquid definitions another test left behind. The game loaded the correct liquid. This change is confined to tests and documentation.

## A matched walk

From the existing private Ginmere rope checkpoint in Overworld.2.7.2 at tick 2380 I walked six cells north. No supplies or terrain were added. At (24,11) on tick 2440, the traveler had 40/40 HP and no coating. C northwest and Examine showed 60 measures of bog mire and described the continuing damage. Back left the clock unchanged.

| From the same bank | Result |
| --- | --- |
| North onto dry ground at (24,10) | Tick 2450. 40/40 HP and no coat. |
| Northwest into the mire at (23,10) | Tick 2450. 39/40 HP and a bog mire coating. The pool still held 60 measures. |
| Fresh Continue in the pool | Same position, tick, HP, coating and liquid readout. |
| East onto the same dry cell as the first walk | Tick 2460. The coat remained and HP fell to 38/40. |

The warning matters while planning a route. A step back onto dry land does not immediately wash the traveler. Fire protection, agility and the end of the coating were outside this check.

![Before entering Ginmere’s mire, Examine warns of ongoing acid damage.](1-mire-nw.png)

## What the tests missed

Two Ginmere checks passed alone and failed both in the wider baseline and with the nest reader. A blueprint factory alone had allowed a legacy water designation to stand in for the actual pool liquid. Loading the shipped definitions exposed nine failed cases. Correcting just the name left all nine red because a pool and its terrain source have different lifetimes.

* A whole pool covers its cell immediately. Removing it clears the owned coating. A nearby surviving pool keeps its own coverage across a tick.
* To check the separate terrain source, the test deliberately removes only the surviving coating. The source renews it for four turns and a tick leaves three. Six repetitions keep the removed cell dry. This is a test setup, distinct from the walk above.
* Ginmere and the Sodden use bog mire with both ordinary removal and destruction. Beating basins use brine. The Stump controls keep permanent spray water, dry raised cups and a separate temporary brine pool. No pure-water layer should appear on the mire or brine.

All 302 focused EditMode checks passed, including all nine previously failing cases. Independent design, source and recording reviews completed. Private Mac GameBootstrap only. No change to production, save format or public app. Four original save hashes still match. The adjacent nest check used this same runtime on an isolated traveler copy. No full regression or hardware performance claim. Runs are in `~/coo-verification/runs/GinmereMire20261215`.

A useful follow-up emerged in the walk. The same pool offered Skim from the bank and lost that action underfoot.
