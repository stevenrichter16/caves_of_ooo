# Stage a fish catch at the Stump ledge

Both Mac builds opened private copies of the same seed-65 archive at
tick 8460. The traveler stood at `(44,12)`, with the earned mended trap at
`(45,12)` and the empty camp box at `(45,13)`. An earlier trial supplied
the box. No wildlife or terrain was changed for this replay. The previous
build showed one catch and the ordinary **Take the fish** action. The
traveler could also reach and open the empty box from the same square.

The updated build added **Store 1 fish in camp box**. One action put a
physical lake perch in that box. The sky-sari landed a critical hit on
the same turn and took the traveler from 38 to 8 HP. The fish was already
in the box when the traveler saved at tick 8470. Fresh Continue showed
the same perch in the box and an empty trap. The traveler left the fish
in the cache.

Both new checks failed at baseline, and all 211 focused Unity checks
passed. Those checks cover a full or reserved box, rollback after a
late interruption, hand collection, and transferring with a full pack.
Reading both saves confirmed the original trap and box, one physical
perch in storage, and six fish left out of seven in the same pond. The
universal build had zero errors and four warnings. Apple M5 play kept
the source fixture, 866 normal saves, preferences and retained apps.

A player can store this catch for a later expedition. The current local
wildlife rules already recognize a box containing perch. The proven
kitchen for the raw fish is Morrowfast. A buyer or NPC resupply stop at
this ledge is still a design candidate.

[Transfer choice](02-store-offer.png) · [The catch goes into the box](03-cache-filled.png) · [Cache after Continue](06-cache-after-continue.png) · [Empty trap](07-empty-trap.png) · [Build and save receipt](receipt.json)
