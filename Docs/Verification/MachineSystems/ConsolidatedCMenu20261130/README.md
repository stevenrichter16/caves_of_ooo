# Consolidated camp and pour menus

The Mac test opened the same installed Peat Works camp still and saved
at (41,3). The first screen went from 19 rows to 8, including
Everything here. Brewing, pickup planning and fixture management use
their own submenus. Escape returns to the preceding menu and restores
its highlight. F1 returns to the same selected destination.

| Native action | Result |
| --- | --- |
| Opened menus, selected a bake destination, read details and backed out | Turn 5170, with 12 mire and the empty linked box. |
| Selected Linked camp box on the bake row and confirmed | Turn 5180, with one fire clay in that box and four mire left. The torch paid ten fuel plus its ordinary burn. |
| Opened Manage box, backed out and selected Open | The box showed the exact clay. Taking it up, moving it and handing it over were in Manage box. Pack up camp and Break box were separate choices. |
| Chose 1 measure on the mire flask in Pour | Turn 5190, with three mire remaining and twelve brine undisturbed. |
| Relaunched the app and chose Continue | Same clay in the same box, same remaining flask contents and the same turn. |

The focused EditMode suite passed 385 of 388 tests. The three failures
reproduced with the same messages on the previous source. They were
existing expectations for the case of the word “green,” a fire warning
when moving a box, and a settling hint fixture. The suite includes one
action charged per pour, both quantities, F1 selection restoration,
nested Back, ordinary camp-box actions and the stale destination,
full pack and rollback tests for baking.

The signed arm64 and x86_64 Mac app built from `1ebcb6967` with zero
errors and four warnings. Actual play ran on Apple Silicon. Both
launches used private Quick saves. The 866 normal save files, the
original fixtures and retained apps matched their initial hashes.
The two preference domains were restored.

[Native save and screenshot receipt](observations.json)
