# Frontier pen evidence

The [campaign](../../DL-012.md) registers the alternatives and player question. All automated comparisons were designed by agents. The reviewer has not rerun this campaign in Unity.

| Receipt | What it establishes |
| --- | --- |
| [Published baseline](baseline-unity.json) | Eleven existing Unity tests cover the original generated pen and its reserve rules. |
| [First generated comparison](generation-before.xml.gz) | The generated pen initially had no seed gleaner. This is a failing test against the earlier generator with the new role type available to the test. |
| [Incorrect grain prediction](grain-location-correction.xml.gz) | The first comparison looked on the ground for harvested grain. The hand-harvest action had already packed it. The revised check locates it there and eats it. |
| [Core turn and custody comparisons](core-competition.xml.gz) | Two tests, five arms. Three arms reload the same starting bytes with the player initially placed beside the gate. The clock schedules the player, grazer and gleaner. Other generated actors remain physically present and unscheduled. Two further arms examine conversation interruption, resumption and private stock. |
| [Core generation](core-generation.xml.gz) | Seven cases cover the first dusk boundary, revisiting after inactive time, the version-31 world manifest and a census of seeds 61–68. Unity and the core runner use different hash implementations. |
| [Ownership mutation](private-stock-mutant.diff), [mutated result](private-stock-mutant.xml.gz), [restored result](private-stock-restored.xml.gz) | Removing the public-row check made the gleaner cut an owned row. Restoring the check made both tests pass. |
| [First keyboard trip](first-native-trip.json.gz) | Seven intended checks passed, including the return and the physical seed beside the original row. The ordinary Duelist already had two matching seeds. The pickup merged stacks and the recorder required a surviving standalone item ID. The attempt stopped before planting. |
| [First native regression](first-regression.json.gz) | The selected run finished 219 cases and identified the redundant saved zone identifier in the new role. The fix derives site identity from the existing frontier pen address and the actual row. |

The first native trip took the keyboard-controlled Duelist out of the pen and back via the world map. The gleaner took three active turns to reach and thresh the row. It was due at tick 600 and the recorder observed the seed at tick 630, after 16 paid waits. The pen actors received no scheduled turns while their zone was inactive. A programmatic reader supplied the route and chose keys. These are observed timings for one run.


[Second keyboard trip](second-native-trip.json.gz) reached all nine registered player checks with zero reported failures or errors. The player used both starting seeds on the glade outing and returned with two edible grains. The earned third seed planted a third bed, and all three plants survived F5/F6. The trip cost 59 local actions and three map moves, including ten paid observation waits. Its report still says `complete: false`. The generic connected-journey recorder also required ten captures and this run produced seven. The [conditional forecast](pen-01-gleaner-forecast-page-0.png) and [threshed-row Examine](pen-03-cut-row-reader-page-0.png) are retained. [Core recheck after removing the redundant location field](core-final-source.xml.gz) passed both cases.
