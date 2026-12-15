# Cooking at a cold permanent fire

Would you spend torch fuel to cook when the flame timer says zero? At the Sumphold campfire you can already cook. A traveler scouting for a place to come back to needs that answer even with no raw food in the pack.

Keep both numbers. At zero turns, add “Cooking needs no flame here.” to the second line only when this disclosed ground fire actually supplies permanent cooking heat. Hiding the timer would make the fire a poor guide to other uses. Requiring a relight would add a cost to a working service. The cue tells you nothing about safety, resting or lighting a torch.

![A traveler in Sumphold can cook here even at zero flame turns.](1-state.png)
![Examine gives the same answer before you choose a meal.](2-examine.png)
![The cold field fire still needs fuel and a flame.](3-state.png)
![The burning camp hearth shows its remaining time and one sheaf.](4-state.png)

## What happened

- Private Mac GameBootstrap, earned Sumphold position (67,14), tick 8820. C northeast and Examine both showed 200 / 200 fuel, zero flame turns and the short explanation. The existing Cook submenu offered both foods. Choosing the hearthbulb made roasted hearthbulb 22831 in one turn. Fresh Continue at 8830 kept that roast, the two raw perch, the explanation and the direct cook row for the pair.
- A second run from 8820 used the carried hearthbulb instead. Same tick, roast and two perch on save. Only the C result was reloaded.
- At 3640 the field fire showed zero fuel and zero turns without the hint. This traveler lacked comparable raw food. At 4280 a lit camp hearth showed 9.75 / 30, about 39 turns and one sheaf available to cook. These two visits checked the displays. The native cases cover unavailable heat.
- The first comparison of the older hearth save failed because it searched serialized payloads for food-related words. Tonic 2706 then appeared in that search. Comparing every directly carried ID, kind and count confirmed it already existed with quantity two. The existing migration added one recipe book. A fresh second Continue kept all nine entries, the position and tick.

## Limits and follow-up

Three new checks failed before the fix. All 598 targeted EditMode cases passed afterward, including the finite sources, zero and full permanent fuel, visibility, removing the source and changing its capability. Independent source and recorded-play reviewers found no blocker. A separate copy of the traveler's save loaded and saved at tick 24337 with the same position, HP, 705 drams, 32 carried entries and three tracked effects. Four original file hashes matched.

Apple M5, Unity 6000.3.4f1, private build with four warnings and zero errors. No public package change, performance benchmark or full regression. Logs and original captures are under ~/coo-verification/runs/CampfireService20261215. The test for future cases is whether the visible service and timer agree without requiring the player to try an unnecessary action.
