# Route journal on the western Morrowfast approach

November 29, 2026, America/Chicago. Native GameBootstrap play in
Unity 6000.3.4f1 on Apple silicon with the flat world view.

Press F4 or open **Character → Route journal** to record a walk. The
journal keeps the exact route and lets the player mark specific visits
as required stops. It reports gaps where movement breaks the course.
The existing local hire still takes its ordinary path. This slice
records the player's route for later carrier guidance.

## Native play

Fresh Continue started from the worked seed 65 allotment. The traveler
gathered two raw hearthbulbs and one seed, started recording at
`Overworld.2.6.0 (61,11)`, then walked a bend and marked the tenth
step at (71,12). The walk crossed from (79,22) to (0,22) in Morrowfast
and kept all 23 points, including the start and crossing arrival.
The game was at tick 810 after the step. The crossing autosave held
tick 800, the actual destination and all the same draft points.
Fresh Continue restored that draft.

The traveler went on to (21,14), beside the west-bank counter. At
tick 1010 the journal saved the walk as **west bank**. A second fresh
Continue and route review matched all 44 points, the single required
stop, both item identities and their counts. The traveler still had
40 health. Naming spent no game time.

On a separate copy of the crossing draft, clicking **Cancel** kept all
23 points. Clicking **Save** after naming a route committed those points
without spending a turn. The ordinary reader kept its own navigation.

## Verification

The four initial route cases failed on the compiling baseline. The
regression cases cover bends, repeat visits, normal walking entry
points, exact crossings and displaced landings, waits and refused
moves, relocation gaps, and serialization. The final run passed 157
cases with one explicit save contract generator skipped. It includes
local freight, movement payment, world map and save contract checks.
Independent review verified the native evidence and reviewed the fixes
for auto-walking and naming. All 884 normal quick-save files and 87
pre-existing tracked changes kept their original hashes. The Editor
released the private save root and restored its input settings.

- [Crossing and required stop](01-crossing-and-required-stop.png)
- [Name and save the route](02-name-and-save-a-route.png)
- [Named route after fresh Continue](03-named-route-after-continue.png)
- [Recorded world state and save pins](observations.json)
