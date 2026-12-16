# Leave the book by the fire

Planting a seed on grass at a drover’s camp worked under a blanket and at the fire. The blanket stayed easy to reach. The fire disappeared into Everything here as soon as a crop or book occupied the same tile. The original planting question became a navigation problem.

Keep the top object and the full picker. Add a named route to the installed fire, just as for the nearby bedroll. This costs one fewer selection than opening the full list. If it displaced Take, implied a cold fire was ready for rest or repeated the primary fire, the shortcut would make the menu worse.

![Before the change, dropping the watering grimoire hid Rest inside Everything here.](1-first.png)
![Take, Read and Examine still belong to the book. Campfire underfoot opens the fire.](2-leave-the-book.png)
![The original fire offers both rest choices while the book stays on the ground.](3-rest-here.png)
![A growing gladroot can stay where it was planted.](4-leave-the-crop.png)
![A newly built fire with no fuel offers Fuel fire and explains why Rest is unavailable.](5-rest-here.png)

## What happened in play

* From the same Workshop checkpoint at (17,19) in Overworld.10.11.0, C then period kept Take and Read on watering grimoire 2130. Campfire underfoot and Everything here → campfire opened identical choices. Back kept tick 3710, 343/400 HP, the book, four seeds and fire 2072.
* Rest advanced to 3770 and healed to 400/400. A fresh Continue kept those values and both objects in place. Take moved the exact book to the pack at 3780. C then period now opened the fire directly with no duplicate.
* A separate branch left gladroot crop 2738 above the same fire with three seeds in the pack. The shortcut and the full picker agreed. The nearby planted bedroll kept its own shortcut.
* At (15,15) the cold fire to the east had no underfoot shortcut. Stepping east took one action to 3650. Dropping the book over built fire 2737 left Fuel fire reachable, including timber and resin. Rest stayed unavailable with an explanation. Back from those choices spent no fuel or time.

## Verification and limits

Seven expected failures and 30 passing controls preceded the fix. All 1,078 focused EditMode cases passed afterward. The input tests cover the permanent fire, built fire and installed portable hearth, the loose kit, cooking coals, torch, wreck, stale and hidden targets, two fires, the full list and time spent opening the menu. A cold fire still uses its own fuel and rest checks. The portable hearth was exercised in tests only.

Private GameBootstrap Mac player on Apple M5, Unity 6000.3.4f1, with recorded key input and menu captures. The scenario supplied gear and elevated health. No claim about natural acquisition. A separate Continue and resave of an isolated traveler copy matched tick 24337, position (73,8) in Overworld.16.2.0, 11/43 HP, 705 drams, 32 carried entries and the three tracked temper effects. The original four save hashes matched. Independent design, source and recorded play reviews. No whole-suite run, hardware benchmark or new public build.
