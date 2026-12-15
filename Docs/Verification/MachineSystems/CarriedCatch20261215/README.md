# Take a fish from a packed trap

At the Stump, the traveler had a lake perch inside a trap in their pack. Examine said to set it down. [Set down was unavailable](before.png). Why should getting supper out require another stretch of fishable shore?

A traveler who is staying can [take the fish at the shore](shore.png) in one turn and leave the trap working. A traveler moving camp can now [take the catch from the packed trap](pack.png) in one turn after lifting it. Placing a working trap still needs fishable water. This keeps packing useful without collecting a second time or forcing the player to find a new site. An adjacent camp box remains a separate destination at a placed trap.

## Two trips from the same ledge

The private Mac player used ordinary controls from the earned Stump catch at 8460, seed 65, cell (44,12). The neighboring camp box was supplied in the older checkpoint. The traveler was under attack. One attempt died and the first script looked for “fish trap” instead of “mended fish trap”. The following branches succeeded.

| Action | Tick | Result |
| --- | --- | --- |
| C east, Manage fitting, Take up | 8470 | Trap 71547 in the pack, one lake perch still inside. |
| Open the packed trap, Back and save | 8470 | Still one held fish, no loose perch. |
| Take 1 lake perch | 8480 | One new perch 71589, empty trap still packed. Burden rose from 52 to 53 lb. |
| Fresh Continue | 8480 | Same fish, empty trap, no second Take. The [perch menu](perch.png) offers Eat. |
| Separate branch from 8460, C east, Take the fish | 8470 | One perch. Trap 71547 remained in place, empty. |

Both paths left pond 58374 with six fish at 8460. The packed trap retained 60 progress and its last tick of 8460. The difference in injury came from combat. The live test stayed on the ledge, with no claim for a long walk inland, a box transfer or eating the fish.

## What prevents a second catch?

Use only the exact recorded species in a personally carried, loose kit. Show how many fit, keep the rest in order and check again at payment. No new save fields. A change to the species, placement, owner or capacity must invalidate the choice. Independent review found that restoring an old list could erase a separate change made during the action. The new interruption test reproduced that failure. The trap now releases the fish only at final settlement. Future checks of packed equipment should distinguish recovering stored goods from starting another production cycle.

All 11 initial cases failed before the change. One of three added interruption cases failed before the settlement fix. The final focused run passed 352/352 in 54.6 seconds on Apple M5, Unity 6000.3.4f1. Coverage includes both the two-fish woven and four-fish wicker forms, lake and cutlass perch in a mixed catch, inland retrieval, partial capacity, stale choices, independent changes, interruption, pond accounting and existing fixture actions. Independent source and recorded-play reviews found no remaining blocker for this scope. This is a targeted run. Whole-game regression, performance profiling and Deck were outside it.

On an isolated copy, Continue and resave preserved the traveler's tick 24337, position, 11/43 HP, 705 drams, 32 inventory entries and three effects on item 2075. All four original files matched their pre-run hashes. Local evidence is in `~/coo-verification/runs/CarriedCatch20261215`, particularly `pack.log`, `record.log`, `hand.log`, `release.xml` and `release-save-compatibility.json`. Screenshot sheet 29 shows the comparison.
