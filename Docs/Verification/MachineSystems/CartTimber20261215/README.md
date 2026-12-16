# What to save from the overturned cart

The traveler can see a snapped axle and empty shafts. At (61,2) looking east, the old menu offered a leather strip, Break and ignition. The same carried hatchet that worked on a loose beam had no action on the wreck. An intact landing post still supports a ferry and remains outside this rule.

Now either C or a sound hatchet in hand or pack can dismantle a surviving wooden wreck for two salvaged timber. Break still gives no timber. The warning mentions a strap only when one really hangs from the cart. Saving the leather takes another action with a suitable blade. Leaving the wreck alone keeps its other uses. The extra turn matters in a place with wildlife.

![Take the wood now or cut the loose strap off first.](1-decision.png)
![The carried hatchet warns about the same strap.](2-advice.png)
![While the cart burns, cooking is available and cutting is blocked.](3-blocked.png)
![The doused wreck still has wood. The strap is gone.](4-decision.png)
![After Continue, one offcut and two timber remain in the pack.](5-timber.png)

## Matched play

Private Mac GameBootstrap, ordinary controls and isolated copies. The cart was already present on (62,2) in Overworld.10.11.0. For the test, a stored hatchet and the carried manual exchanged payloads on the copies. The carried hatchet kept slot ID 10242. The traveler already had a separate equipped cutting blade. No claim of earning that hatchet on the walk.

| Choice | Observed result |
| --- | --- |
| Open and back out | Both menus warned about the strap. Tick 2470, same cart 12336, same materials. |
| Dismantle directly with C | At 2480 the cart was gone. Timber 12404 ×2, no offcut. |
| Save the loose strip, then use the packed hatchet | Offcut 12404 at 2480. The strip and its warning disappeared. Timber 12405 ×2 at 2490. The hatchet stayed in the pack. |
| Continue after both actions | The same products and quantities survived. C showed grass. Walking east onto (62,2) succeeded at 2500. The traveler reached the square at 1 HP. Attacks and poison varied between runs. |
| Load a pre-harness cart | No free strap appeared. One use of the hatchet at 2500 removed the cart and paid two timber at 2510. |
| Burning or doused | A burning cart refused dismantling and offered cooking for one raw meat. The tool had no cutting row there. A separately saved, soaked 10/12 wreck with a burned strap paid two timber and no leather at 2500. These were distinct visits. |
| Walk to the intact landing post | The traveler walked six steps with an existing hatchet to (10,13) in Overworld.16.8.0 at 3120. No timber from the post through either menu. The post and original timber remained. |

Keeping the loose strap was a genuine choice because direct salvage saved a turn. Future salvage should warn about any visible secondary material before it disappears. A generic wood rule would also offer to cut up freight and working structures.

## Checks and limits

25 of 132 focused tests failed against the old runtime with the expanded test matrix. The first larger pass found one outdated list of breakable harvest sources. Added the cart to that list and tested actual break loss with and without a hatchet. All 1,277 targeted EditMode cases then passed. They include custody changes during the action, full and partial pack overflow, damaged tools, both posts, storage and visibility exclusions, one-time old-save restoration, cart art, harness loss and save/load.

Independent source and recorded-play reviews found no blocker. On a separate copy of the current traveler, Continue and saving retained tick 24337, position, HP, 705 drams, 32 carried entries and three tracked effects. The four original file hashes matched. No full regression or public app change. Apple M5, Unity 6000.3.4f1, private build with four warnings and no errors. No benchmark. See ~/coo-verification/runs/CartTimber20261215 for original frames, logs, setup and native results.
