# The last water in a puddle

At a puddle by the vents, I have a half-full sunbladder shell, an empty cup and a real waterskin. I want to finish filling the shell. The choice should tell me which container has room, which will get the last measure and how much water will remain on the ground.

The previous C menu showed seven choices. Only the three measured flasks displayed levels. Filling the shell worked, but the log credited the waterskin. Examine also called an empty drawgourd shell a waterskin. I kept the existing direct action for one choice. A second prompt would add an input to every draw.

![The shell holds 1/2. Taking the last water will fill it.](1-chosen.png)
![Choosing the cup instead would leave it at 1/4.](2-chosen.png)
![An empty drawgourd shell explains how to refill it.](3-empty.png)
![After Continue the sunbladder shell still holds both drinks.](4-full.png)

## What changed

* At a water source, the picker keeps personal marks and current levels. Matching unmarked fills still share a row. The four water carriers preview how much fits and the resulting level. Pools also show how much would remain. The preview describes the water available now. The action checks the supply again when chosen.
* The waterskin, drawgourd shell, sunbladder shell and raingourd cup still take only fresh water. The five measured vessels still follow their own mixing and capacity rules. Both families name the filled item and report what actually went in.
* The C menu checks that the source is visible before reading its name or quantity. It checks that particular source again at selection. The ordinary pack action retains its first eligible nearby water source. Choose C to specify the source.

## Field setup

The private Mac game continued a copy of the earlier puddle run in Overworld.10.11.0. The traveler stood at (47,6) by the last measure of water at (46,6). The four water carriers came from a temporary test setup using the shipped items. Three flasks were already present. The verification build used the original input harness. This was a controlled test with raised health and does not verify obtaining or growing the carriers.

| Action | Tick | Sunbladder shell | Raingourd cup | Puddle |
| --- | --- | --- | --- | --- |
| Open the seven choices and back out | 2630 | 1/2 | 0/4 | 1 |
| C toward the puddle, choose the shell | 2640 | 2/2 | 0/4 | Gone |
| From the same start, fill the shell from the pack | 2640 | 2/2 | 0/4 | Gone |
| From the same start, choose the cup instead | 2640 | 1/2 | 1/4 | Gone |
| Continue the C shell branch in a fresh process | 2640 | 2/2 | 0/4 | Gone |
| Drink once from that shell | 2650 | 1/2 | 0/4 | Gone |

Both routes to the shell reported “You fill the sunbladder shell. (+1 water, 2/2)”. The waterskin and drawgourd shell stayed at 0/3. The follow-up read “You drink from the sunbladder shell. (1/2 left)”. These outcomes come from game messages and saved quantities. The screenshots show the menu and Examine. The empty and full messages were read without forcing a disabled action.

## Checks and limits

* The first 50 cases had 14 failures. The corrections passed the 667 focused cases. Independent review then identified a hidden source under visible ground. Three disclosure checks and one live menu selection test reproduced it, including a stale command that spent water. All four passed after binding the visible source.
* The expanded set passed 799 of 799 in 43.36 seconds in Unity. Pairs with different personal marks and the same starting level were checked on all nine kinds, including liquid, tonic and clay flasks, the ink vial and greybladder cup. Independent source and recorded gameplay reviews found no remaining blocker.
* A copy of the existing traveler continued and saved again at tick 24337, Overworld.16.2.0 (73,8), 11/43 HP and 705 drams. The 32 carried entries and three tracked equipment effects matched. All four original file hashes matched after testing. No save format change.
* Apple M5, Unity 6000.3.4f1, private Mac build with four warnings. The player reported a ComputeBuffer cleanup warning at exit. No public package, full regression, Intel test or performance benchmark. Local evidence in `~/coo-verification/runs/WaterCarrierNames20261215` includes `red.xml`, `veilred.xml`, `visible.xml`, the four `shore-` field logs and the save comparison.
