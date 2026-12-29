from note import *
from hashlib import sha256
assert list(records('red').values()).count('Failed')==10
assert list(records('rope-red').values()).count('Failed')==1
tests=records('verified')
assert len(tests)>100 and set(tests.values())=={'Passed'}
count=len(tests)
assert sum('LocalStair' in key for key in tests)>=10 and any('LocalClimbIsOffered' in key for key in tests)
compat=json.loads((p/'last-save-compatibility.json').read_text())
assert compat['tick']==24337 and compat['hp']=='11/43' and len(compat['inventory'])==32
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
assert 'OK unrigged' in (p/'pin.log').read_text()
assert all(x in (p/'linked.log').read_text()for x in ('OK descent','OK ascent','return ['))
record(['01-earlier','02-beside','03-descend','04-ascend'],
f"""# December 15 · Climbing from the interaction menu

Can a traveler who has found the stairs change levels without knowing a punctuation shortcut? The first walk at Overworld.12.3.1 exposed an odd choice. A traveler with silver sand could mark an exit on the stair but had no way to climb from C. Examine described the treads. An extra key reminder alone would leave an obvious selection missing. Automatic approach could move someone into danger.

## What changed

Beside the stairs, C explains how to step onto them and interact underfoot. Once there, use C then period and choose the direction. A pile still puts pickup first. The row is tied to the visible stair, costs one action and uses the same arrival, turn processing and autosave as the travel keys. If the actor moved, the selected stair disappeared or changed, or the return is missing, the local action cannot start a walk or open the map. The ordinary shortcuts keep their own distant travel behavior. The separate Helmwood water passage keeps its own rules.

Both ordinary stair directions are covered by their Parts, including entrances that acquire their return through the existing climb-out rule. A rigged rope also gains those Parts. It says climb up or down the rope and uses the reader's existing check that both landings still agree. A bare pin offers no descent. No zone generation, save schema, travel cost or resource change.

## Matched journeys

* The earlier earned coat expedition at 9170 began at 19,10 with 27/42 HP. Twenty steps reached 39,12. Inspecting the step to the east and closing the menu kept 9370. Moving one square onto stair 64921 reached 9380. F1 returned to the action and cancel kept 9380.
* Shift-period and Shift-comma established the baseline. From the matching position, C underfoot and **descend stairs** reached 40,12 on depth two at 9390. Save and launch a fresh private player. Continue showed **ascend stairs** on 68540. Taking it returned to the original 40,12 and stair at 9400. Both paths kept the same HP, recorded stair identities and positions. A separate walk onto the real cut rope at 51,7 offered no shortcut.
* The first ten focused checks failed before the stair change. The actual paired rope fixture then caught a misleading stairs label. Final focused EditMode run on clone4 passed {count}/{count}. Includes both directions, stale selections, visibility, movement, a pile, missing return, reciprocal rope links, the keyed travel search, cave exits and the distinct water passages. The installed rope and broken reverse link were tested natively. No live rigging, hazard or controller claim.
* Private Mac GameBootstrap, ordinary key inputs and menu captures. The landing overlay alone does not show the world. Travel is established by the active zone, saves, positions and return menu. Independent design, source and recorded play review. The private traveler-copy Continue retained tick 24337, 11/43 HP, 705 drams, 32 entries and the recorded equipment effects. All four original save hashes matched. Local evidence in ~/coo-verification/runs/CaveStairs20261215 and the earlier stairs-live.log in FerrySlate20261215. No new public app, full regression or performance comparison.

The decisive check was to stand on the same spot after Continue and take the way back. The rope case also shows why the words on a contextual action must fit the object that supplies it.""",
f"""## December 15 · Take the stairs with C

A real descent, Continue and ascent matched both travel keys at 9380, 9390 and 9400. Adjacent guidance, direct local travel, rope labels and reciprocal-link checks. Focused {count}/{count}. Private player only. Public app unchanged.""",
"""## December 15 · Travel from the object underfoot

The selected stair supplies the direction. A connected rope supplies its own wording. The local action shares the existing vertical transition while omitting long-distance search and map fallback. No new travel state or change to machine acceptance.""",
"""## December 15 · Use the crossing that is actually here

Standing on a stair now lets the player take it from C. A paid, linked rope also offers a climb through the corresponding stair capability. No automatic approach, generated link or new route credit.""",
"""Try a visible vine wall with a carried hatchet or another ordinary cutting tool, then compare the tile menu with the tool and with ordinary break. Check what can actually be cleared, what remains and whether the player can cross it after Continue. Compare a plant barrier with a stone wall before assuming anything should drop.""",
"""December 15 · Climb underfoot""",
f"""An earned walk found the stairs offered marking and pouring without a climb. C now explains the approach and offers the trip in both directions. The round trip with Continue matched the keys. A real loose anchor stayed inert. Connected ropes and invalid links checked natively. Focused {count}/{count}.""")
