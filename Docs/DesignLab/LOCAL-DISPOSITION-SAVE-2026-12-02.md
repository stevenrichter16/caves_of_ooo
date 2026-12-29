# Local question: settled disposition must survive a complete session save

Registered against local `b14f05126`. No Unity or publication. The preceding
throw/partial-drop corrections establish immediate command behavior. Qualify
the result across the production GameSessionState graph, including a second
actor whose pickup can auto-equip the unit. Entity-only round trips do not
establish simultaneous world, inventory and equipment custody.

Four bounded cases: clone refusal after an independent torch drop; outer
refusal after successful preparation; successful partial drop; successful
partial drop followed by another actor's pickup. Expect exactly three daggers
and one torch, one authoritative location per physical item, unchanged IDs,
the torch solely on the ground, and the correct original stack count after
whole-session reload. Use a restored unit through actual pickup/equipment and
throw commands, save again, and verify its new ground location. These are
assisted core command sequences, not native Continue, ordinary NPC turns or
fresh-process persistence. Passing establishes invariants, not a new repair.

## Result — invariant qualified without another runtime change

All four cases passed on `b14f05126`. Each captures the actual complete
GameSessionState graph twice, reconstructs the zone, clock, player, second
actor and reachable items, and checks exact IDs, counts and unique custody.
After the first load, the restored/newly picked-up dagger is actually thrown
from equipment; after the second load the same ID remains at its landing cell.
The independent torch remains at the original drop cell through the first load.
Normal retry after a refused partial drop also succeeds.

The constructed session uses one supplied empty zone (`Overworld.4.4.12`), two
Player-template actors, a supplied three-dagger stack and one torch. The
second actor's commands are called directly, not through an ordinary AI turn.
The test initializer is removed from the source after the action; any clone
keeps its harmless copied probe with its static callback cleared. No position,
quantity, inventory or equipment is supplied to repair the restored graph.

| Receipt | Outcome | Scope |
| --- | --- | --- |
| `disposition-save-baseline.xml` | 4 pass | New whole-session sequences on current production. |
| `disposition-save-mutant.xml` | 2 pass / 2 fail | Compiled pre-fix partial-drop source pair from `754c7c99a`; both independent-work refusals fail custody checks before saving. |
| `disposition-save-final.xml` | 31 pass, zero skips | Restored current source; four save cases plus 27 adjacent throw/partial-drop cases. |

No new production defect or patch is claimed. The counter-check establishes
sensitivity to the previously repaired invalid custody, not a save-format
failure. The earlier 800-case production selection remains its own checkpoint;
31 focused passes are not added to it or represented as a new combined run.

[Evidence and reproduction](evidence/2026-12-02-disposition-save/README.md).
Same-process plain .NET only, with the previously disclosed API stubs and hash
substitutions. No native Continue, process restart, natural-world acquisition,
balance, independent review, profiling or human-understanding claim.
