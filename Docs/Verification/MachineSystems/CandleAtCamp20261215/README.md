# Lighting a wickrush candle

There is a lit torch in the pack, a burning campfire to the north and a cold candle to the west. Which one just went out?

The first time through, spending the last fire-moss on the candle said it lit the torch. Putting out the candle also named the torch. The nearby campfire already credited the right object when lighting it. In all three cases the game changed the correct light. The same flame behavior serves a torch and a wickrush candle, so the menus and results now take the name and any text mark from the chosen item.

![A nearby campfire can light the candle without spending moss.](1-source.png)
![The same candle can take the last fire-moss instead.](2-source.png)
![After Continue the candle has about 47 turns of light.](3-kept.png)
![Putting it out saves the remaining 23.5 fuel.](4-out.png)

## One camp, two ways to light the candle

The private Mac game continued the earlier Grovelands trip in Overworld.2.6.0 at (28,2) with 44/44 HP and 104 drams. Setup placed one unlit wickrush candle (15347) on the ground at (27,2). The campfire (15346), torch (15341) and final fire-moss (7133) were already present. This checks using the candle, not acquiring it. After setup, the original input driver handled the same starting save before and after the change.

| Action | Tick | Candle fuel | Fire-moss left | Torch fuel |
| --- | --- | --- | --- | --- |
| Open C west, choose Ignite and back out | 3660 | 24/24 | 1 | 50 |
| Use the nearby campfire | 3670 | 23.5/24 | 1 | 50 |
| Use fire-moss instead | 3670 | 23.5/24 | 0 | 50 |
| Continue the fire-moss branch | 3670 | 23.5/24 | 0 | 50 |
| Put out the candle on the ground | 3670 | 23.5/24 | 0 | 50 |

Both ways took one turn. The campfire went from 19.5 to 19 fuel in both. The moss choice now says “You spend one fire-moss to light the wickrush candle.” Both ways end with “You extinguish the wickrush candle.” The candle went from about 47 turns to zero while keeping its unburned fuel. The packed torch stayed lit. At this camp, using the fire saves the moss. No extra confirmation is needed to make that choice clear.

## Verification

* Six failing cases and five passing controls isolated the wording problem. The final focused run passed 725 of 725 in 53.37 seconds. The two blueprints with TorchLight were tested with flame, flint and fire-moss. Further cases covered a marked candle, a vanished payment and a public lamp viewed from the light and the lamp. Flint and lamp coverage here is native. The private play comparison used the fire and the moss. It did not test lighting from the packed torch, picking up the candle or waiting for it to burn out. Independent reviewers checked the design, source and recorded play.
* The screenshots show the menus. The recorded message log supplies the result text. The saved light flags for the two items were checked separately after backing out, lighting, extinguishing and continuing. The torch stayed on throughout. No saved fields, costs, access rules or flame behavior changed.
* Continuing and saving a separate copy of the original traveler retained tick 24337, Overworld.16.2.0 at (73,8), 11/43 HP, 705 drams, all 32 carried entries and the three tracked effects on the same item. All four original save file hashes matched.
* Apple M5, Unity 6000.3.4f1. The private Mac build had four warnings. The player logged a ComputeBuffer cleanup warning at shutdown. No full regression, public Mac replacement, Intel run or performance measurement. Local evidence is in `~/coo-verification/runs/CandleAtCamp20261215`, including `readerred.xml`, `verified.xml`, `enabled.txt`, the before and after play logs and the traveler comparison.
