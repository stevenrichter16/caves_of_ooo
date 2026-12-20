# 24–25 · Detours and local reports

[40 passing checks](tests.log) in the isolated .NET runner cover 16 earlier planner, nine production and 15 adaptation cases. The [freight fixture](../../../../Assets/Tests/EditMode/Gameplay/Economy/FirstFreightCircuitTests.Detour.cs) generates Sill–Quillhold on seed 64. The player stays underground. The [local fixture](../../../../Assets/Tests/EditMode/Gameplay/World/Travel/WayReportsTests.cs) uses independent searchers with real inventories, actions, sight limits and simple test appointments.

| Situation | Observed outcome |
|---|---|
| Same first landing blocked after departure | A strict order keeps its exact crossing and waits. A flexible order revises the future walk after spending the unsuccessful turn. |
| Continue immediately after diversion | The same revised walk, exact outward counter, return stop and physical carrier complete both deliveries. Total wages remain four drams. |
| Bystander on the path | The worker yields. The original path is still valid when the bystander moves. |
| One stone wall | A four-step approach becomes six checked steps. The scheduled visit and homecoming remain. |
| Hostile approach | The traveler backs up one safe step, waits and resumes after the area clears. |
| Report of an opening | A loaded observer’s six-step detour becomes four. Closing the opening before adoption preserves the six-step walk. |
| Missing worker sighting | Only local communication can redirect the searcher under way or waiting at the initial search tile. Subsequent unseen movement of the subject does not change the reported place. The bundle stays with its owner. |
| Recall | A searcher at home, walking or holding signs in exactly once. |

A witness can inspect at most four suggested cells per survey. These local NPC reports retain the original identity, correction and delivery time through save and load. One repeated sighting supplies one source. Private and day-old reports do not relay. Memory currently retains 32 observations per actor. A fresh observation never grants a movement right, a wage or an automatic change of custody.

A failed preflight may adjust only future steps and the corresponding visit indices. The agreement’s revision and past movement stand. Ordinary diversion uses at most 24 already loaded zones and a permitted directional crossing between neighboring chunks. Multiple-cell hauls and appointments without an explicit walk authority keep their own terms. This milestone does not authorize any sled detour or independent offscreen combat.
