from note import *
from collections import Counter
from hashlib import sha256
assert Counter(records('red').values())=={'Failed':15,'Passed':9}
a=records('final');b=records('checked')
assert len(a)==480 and sum(v=='Failed' for v in a.values())==1
assert 'hidden speaker' in next(k for k,v in a.items() if v=='Failed')
assert set(a).issubset(b) and Counter(b.values())=={'Passed':483}
assert 'COO_BUILD_RESULT: Succeeded errors=0' in (p/'run-final').read_text()
compat=json.loads((p/'last-save-compatibility.json').read_text())
assert compat['tick']==24337 and compat['hp']=='11/43' and len(compat['inventory'])==32
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
live=(p/'leaves.log').read_text();reloaded=(p/'result.log').read_text()
assert 'You search the pockets and find nothing.' in live and 'leaves-cancel (3690,' in live
assert 'result-reloaded (3710,' in reloaded and "('15344', 'MendleafSprig', 2)" in reloaded
doc="""# The plant and the pockets

A traveler standing in a Grovelands compost row could see a mendleaf plant to the west and a compost find to the east. **C** called each a pile. Examine simply repeated the names. Only **Everything here → select the object** revealed an action, and both said Harvest.

Now the first menu offers **Harvest** on the plant and **Search the pockets** on the find. The plant tells you how many sprigs to expect. The pockets warn that the one search can come up empty. Everything here still lets you inspect the underlying row and grass.

## Same position in the private Mac player

The previous walk in BeamSalvage20261215/pockets.log and pickbaseline.log reached (20,3) in Overworld.2.6.0 at 3690. The branch had a supplied hatchet from an earlier test. Neither action requires it. Continued that same old save.

| Input | What happened |
| --- | --- |
| East, Everything here, inspect the compost row, then back out of the west menu | No time or stock spent. The two original sources, both rows and 104 drams remained. |
| East, Search the pockets | At 3700 the log said “You search the pockets and find nothing.” Find 7124 was gone. The row and purse were unchanged. |
| West, Harvest | The menu quoted 1–2 sprigs. At 3710 the pack held two mendleaf sprigs in stack 15344. Plant 7128 was gone. |
| Fresh Continue | Both squares opened on their original compost rows 7084 and 7086. Neither offered a repeat. The purse stayed at 104 and the same two sprigs offered a recipe that needs a working alchemy still. No alchemy performed. |

The shorter path saved two selections per source. If an actual choice exists, keep the list. An item, creature, second source or modified row retains the normal pile. This change concerns how the menu opens. The row remains a separate world object, with no change to terrain, placement, yield, cost or the hidden 60% roll.

## Boundary and verification

* Native tests opened the actual interaction menu over the row for all nine declared visible forage sources and the two ordinary searches. The hollow stump uses its own search label. Custom saved verbs remain. Controlled empty and successful searches stayed spent on reload. The only live search here was empty. The stump and successful payments have native coverage.
* An invisible object was selectable in a counterexample. World interaction now omits explicitly hidden owners from its target selection, description, picker and ID lookup. An unrendered owner keeps its prior treatment. A native Glowmaw control checks the hidden and visible states. No live creature encounter was staged.
* Initial native checks had 15 failures and nine passes. The first broader run passed 479 of 480. An older hidden-speaker control expected an extra picker just for an invisible resident. Independent review agreed that the visible chair should open directly. The revised test requires that exact target, an occupied reason, no chat or picker, and only the chair in the target list. Visible speakers and dropped goods retain the previous assertions. All 483 final focused cases passed, including the earlier 480. Only tests changed after the private build.
* Independent design, source and recorded gameplay review completed. The Mac test build had four warnings. The pack text is small. A separate traveler copy continued and resaved at 24337 with the same zone, cell, HP 11/43, drams, 32 pack entries and checked temper effects. All four production hashes matched. No full regression, public build, performance or cross-platform claim. Evidence is in ~/coo-verification/runs/CompostRow20261215.
"""
record(['01-before','02-pockets','03-plant','04-empty','05-continued'],doc,
"""## December 15 · Grovelands compost rows

C opens a single visible find or plant on a passive row directly. Inspect the row through Everything here. Search and harvest each spent one action, both stayed spent on Continue and the exact sprigs survived. Hidden occupants no longer enter the interaction picker. All 483 focused cases passed. Private Mac and isolated traveler copy.""",
"""## December 15 · A find above a compost row

Present the sole disclosed action first over a passive row. A plant can advertise an ordinary yield. A pocket search cannot promise a reward. The underlying object stays accessible. No change to resource rolls, machine status or settlement behavior.""",
"""## December 15 · A field opportunity from either direction

Two opposite choices on a Grovelands walk now name the action at first contact. One earned sprig stack survived Continue. A working still remains an optional next step. No new route or production gate.""",
"""Follow the two earned sprigs to basket 7132 at the Grovelands waysite. See CompostRow20261215/basket.log and basket-check-beside at (42,19), tick 3930. The light woven basket describes carrying things and opens with one honeycomb. The pack offers Put in, but the basket has no Take. Compare an ordinary loose basket and a locally assigned cache. Protect the exact contents, owner and total weight. Check carried storage and freight rules before changing eligibility.""",
"December 15 · A find hidden by its compost row",
"""The first C menu now offers the lone plant or pocket search. A real pile still opens the list. One empty search and two sprigs persisted through Continue. All eleven comparable sources were exercised in native menus. Final focused checks passed 483/483.""")
