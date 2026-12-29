from note import *
from hashlib import sha256
red=records('red'); tests=records('final')
assert list(red.values()).count('Failed')==17
assert len(tests)==844 and set(tests.values())=={'Passed'} and set(red)<=set(tests)
compat=json.loads((p/'release-save-compatibility.json').read_text())
assert compat['tick']==24337 and compat['hp']=='11/43' and len(compat['inventory'])==32
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
assert 'OK matches, exact pack and no phantom strikes.' in (p/'pin.log').read_text()
assert 'chest.  [HP 14/14]' in (p/'contrast.log').read_text()
assert 'chest is charred' in (p/'contrast.log').read_text()
record(['01-choices','02-resume','03-opening','04-chest','05-spread'],
"""# December 15 · A path through the vines

Can I reach the chest without setting the bank alight? At the edge of the Sodden, the square that stopped the traveler announced only reeds. Finding the wall's ordinary Break required a second picker. The packed hatchet offered no clearing action. Fourteen deliberate strikes opened the way and left an inexplicable pile of chipped stone.

## The choice

Keep ordinary force for a traveler without tools. A woodcutting tool can now cut one obstruction at a time. It need not be equipped. Fire still spreads according to the world around it. A second automatic swing would conceal the chance to stop, reconsider or move. A mandatory tool or a free harvest would distort the choice. I expected a traveler with a hatchet to prefer a controlled cut near storage. That choice would be weak if the plant regrew on reload, the cut took as long as ordinary force, or surrounding items were damaged anyway.

## What the traveler did

The earned water-bank save began at 16,12 on tick 3060. Forty-one ordinary steps brought the traveler to 57,17 in Overworld.16.8.0, with 40/40 HP, a carried hatchet and one fire-moss. No items, health or scenery were supplied for this check. All alternatives start from the same save at 3470.

* **Back.** Interact east now names the 14/14 vine wall over the reeds. Closing the menu kept tick 3470, the nearby ground and carried items.
* **Cut.** C east and the hatchet's own menu independently left wall 10296 at 7/14 on tick 3480. Both kept the same pack and left the southeast wall at 14/14. A fresh Continue showed the two distinct amounts on the hatchet. The second east cut removed just that wall at 3490. No timber or stone appeared.
* **Return.** After another Continue the reeds were the first target. Stepping east onto 58,17 reached tick 3500 with 40/40 HP. The grass, reeds, two neighboring walls, chest 10302 at 14/14 and carried supplies matched. The chest offered Open from the gap. Its contents were not inspected.
* **Force.** This loadout still needed fourteen ordinary strikes. It reached the same opening at 3610 without the former stone drop. This is one traveler's result.
* **Kindle.** One fire-moss lit the wall. Fire spread to other vines, the traveler and the chest. At 3520 the chest had 10/14 HP and was charred. At 3700 the traveler had 31/40 HP, the wall still had 11/14 and the neighboring walls had 12/14 each. The earlier run showed the same progression. The new log describes fire damage without crediting a fresh swing to the waiting traveler.

## Boundaries and evidence

A visible, solid, nonportable plant wall or woody hedge qualifies. The two authored matches are VineWall and Hedge. The carried or equipped Hatchet has the woodcutting capability. Dagger and ShortSword cut flexible stock. Trees, hollow logs, brush, mushrooms, crops, storage, creatures, multi-cell structures and stone retain their own actions. Each accepted chop spends one action and routes ten points of work through ordinary resistance, hardness and destruction listeners. Exact tool, disclosure, position and structure are rechecked before the irreversible step. A resisted attempt still costs the turn. Only the inherited stone rubble is suppressed for plant walls, including on old saves. Clearing an obstruction leaves any hazard underneath it.

Seventeen expected failures and 59 passing controls preceded the change. All 844 focused Unity EditMode cases passed in 69.9 seconds on Apple M5. These include both barriers, ordinary stone and custom wreckage, stale and hidden targets, cancellation by a damage listener, veto, gear, target priority and fire attribution. A hedge was exercised in tests only. Independent design and source review prompted inline resolution while claims are held. Independent recorded-play review found no blocker and noted the small pack text. No physical Deck, Intel, reentrant callback stress, full regression or public Mac build claim.

The private Mac GameBootstrap player used normal controls. The saved-square comparison initially counted the player as scenery after moving into the gap. Excluding that exact actor from scenery and checking position separately reconciled the records. An isolated copy of the existing traveler continued and resaved with the same tick 24337, position, zone, 11/43 HP, drams, 32 carried entries and checked temper effects. Four production save hashes matched. Local logs, checkpoints, test results and snapshots are in `~/coo-verification/runs/HaulRequirements20261215`.

The useful comparison was what survived beside the opening. Test a real adjacent object whenever an indirect alternative can spread.""",
"""## December 15 · Make a precise opening in the Sodden

A carried hatchet took two turns to reach the intact chest. This traveler needed fourteen ordinary strikes. Fire damaged both chest and traveler and left the gap blocked. Continue kept the partial cut and later the opening. Both plant barriers covered, 844 focused passes, independent reviews and private traveler-copy check. Public Mac remains 88e44dbb4.""",
"""## December 15 · Remove the obstruction and leave its ground

The terrain menu prefers a disclosed solid owner to overlapping ground cover and keeps ordinary objects first. Woodcutting can target a living plant wall or woody hedge from either the tool or the world. One paid structural blow uses the same listeners, hardness and wreckage rules as other damage. Fire retains ignition credit without reporting a deliberate strike. A cleared square can still be hazardous.""",
"""## December 15 · Open a path beside a cache

A carried woodcutting tool can selectively clear plant barriers one square at a time. A matched chest stayed at 14/14 after the traveler opened a route and fell to 10/14 when fire spread. This demonstrates local access and preserved surroundings. No remote routing or security guarantee follows.""",
"""On the upper cave floor near 27,8, inspect a tar seep with a carried torch and a flask. Compare what the surface promises with what C and the carried items offer. Check whether a real cost, hazard or missing action explains any difference, and compare another pool before changing a rule.""",
"""December 15 · Choose how to clear a vine wall""",
"""C used to name only the reeds. Either C or a packed hatchet now cuts the exact visible barrier. Two cuts opened the way to a chest at full health. Fire in the same place damaged the chest and traveler. Continued saves kept both the partial cut and the opening. Hedges share the action in tests.""")
