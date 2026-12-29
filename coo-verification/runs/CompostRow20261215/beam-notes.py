from note import *
from hashlib import sha256
from collections import Counter
assert Counter(records('baseline').values())=={'Passed':79,'Failed':17}
assert Counter(records('final').values())=={'Passed':628}
assert 'COO_BUILD_RESULT: Succeeded errors=0' in (p/'run-final').read_text()
compat=json.loads((p/'last-save-compatibility.json').read_text())
assert compat['tick']==24337 and compat['hp']=='11/43' and len(compat['inventory'])==32
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
for k in ('cut','pack','kept'):
 assert "CHECK beam-"+k+"-after (3620, (28, 2), [], 3," in (p/(k+'.log')).read_text()
assert 'CHECK beam-again-walked (3630, (28, 1), [], 3,' in (p/'again.log').read_text()
assert 'CHECK next-visit-revisited (3650, (28, 2), [], 1,' in (p/'fuelcheck.log').read_text()
doc="""# Keep the beam or take the wood?

In the Grovelands a sound hatchet could cut a standing tree to the east. Directly north, the same tool offered no action on a loose roof timber with one charred end. The traveler could move its entire 60 lb weight, or walk around.

**C on a fallen beam** and **Pack → hatchet** now offer two salvaged timber for one action. Both warn that cutting uses the entire beam. Hauling preserves a movable obstacle. A passing traveler can still walk around. The choice matters when the traveler wants wood or wants a barrier they can move again. On this walk the clear route around the obstacle was free.

## Matched private Mac walks

The earlier BrushFuel20261215/beam.log and beam-haul.log establish the baseline. One controlled copy exchanged the payload of a pack fire clay for a sound hatchet in a barrel. No claim of finding a hatchet in play. The traveler walked from (37,15) to (28,2) in Overworld.2.6.0. At tick 3610 the old save had beam 7181 on (28,1), tree 4898 east, hatchet 15341 in the pack and one timber 15311.

| Choice | Observed result |
| --- | --- |
| Haul intact in the earlier comparison | Strength 8 required. Taking hold and releasing were free. A south step at Speed 76 took 14 ticks. Fresh Continue kept the beam at (28,2) and one timber in the pack. |
| Inspect and back out | At tick 3610 the same beam, tree, hatchet and stock remained. |
| Cut from C or from the hatchet, on separate copies | At 3620 the beam was gone. Both routes kept the tool, tree and original timber and added exactly two units in 15344. East still offered three. |
| Continue while gripping the beam | C said to let go. The hatchet offered only the tree. Release kept 3610. Cutting then matched the other two runs. |
| Fresh Continue after cutting | Three timber remained and C showed grass. Walking north put the traveler on the former beam square at 3630. |
| Make a fire there in a separate branch | Built an unlit fire at 3630. The original timber went first, for 10 fuel. The next action took one of the two cut lengths, bringing fuel to 20. Continue kept fire 15346 unlit, 20/30 fuel, the hatchet and the other cut length at 3650. |

## Coverage and limits

* The nine declared timber sources share the existing wood cutter. The fallen beam is the only new source. The pallet and field rig keep their existing actions. The barrel, cured body, coffer, frame, anvil and millstone gain none. No material, fire, collision or art rules changed. The normal generator can place this beam in the Spread, Grovelands, Sodden, Ruins, Cave and Jungle. Only the Grovelands had this live comparison.
* An ordinary older beam gains the action when loaded. A removed definition stays removed. Storage, walls, hidden cells, changed yields, ownership, porter reservations, grips and cargo sleds were negative controls. Late reservations on either path kept the source without awarding timber. Overflow on the ground survived a session replacement. Existing grip rollback tests now exercise a real pallet because it allows dismantling while hauled. The same penalty, grip and rollback assertions remain.
* A test setup error in tag assignment was corrected before the baseline. Native baseline had 17 failing cases and 79 passes. All 628 final focused cases passed, including generated shortcuts and presentation checks. Independent design, source and recorded gameplay reviews found no blocker. The fuel follow-up was checked separately by the root. The private Mac build succeeded with four warnings. Pack text is small. The menu captures do not prove every map sprite, every site or controller usability.
* The isolated traveler copy retained tick 24337, zone, cell, HP 11/43, drams, 32 carried entries and checked temper effects through Continue and resave. Four production hashes matched. No public package change, full regression, performance benchmark, Intel execution or Deck claim. Logs, saves and test results are in ~/coo-verification/runs/BeamSalvage20261215.
* Keep the cost of losing a useful object next to the choice. If hauling proves to have no practical benefit where a beam is found, revisit the placement before increasing salvage rewards.
"""
record(['01-choice','02-hatchet','03-release','04-output','05-camp'],doc,
"""## December 15 · Fallen roof timber

A pack or equipped hatchet can cut a loose beam for two timber. Both entries disclose the loss. Keep hauling for an intact move. Matched Grovelands walks, saved grip, cleared passage, camp fuel and an isolated traveler resave passed. All 628 focused tests passed. Private Mac only.""",
"""## December 15 · A movable barrier is also timber

A loose fallen beam has one physical fate. Haul and release to keep it, or cut it once for two timber. Release a grip and recover a fitted sled first. The ordinary harvest transaction supplies portable fuel and crafting stock. No new machine, free output or unattended work.""",
"""## December 15 · Route work and material recovery

Cutting or hauling the beam both clear the same square. Decisions depend on what to keep, a movable barrier or two lengths of timber. The traveler walked into the gap after Continue and used a length at a fire in another branch. No route reward or machine gate changed.""",
"""On the Grovelands compost row in BeamSalvage20261215/pocket-check-beside at (20,3), tick 3690, C shows a pile instead of the single useful plant or find on top. Everything here and then selecting the object exposes Harvest. Compare the ordinary row, actual loose goods and multiple targets. Preserve access to the row and avoid naming hidden rewards.""",
"December 15 · Cut a loose beam from C or a carried hatchet",
"""The same old beam yielded two timber from either menu, with its loss explained. Continue kept the open square. A separate campfire used one of the recovered lengths and kept 20 fuel on return. Held or sled-fitted beams must be released or freed first. All 628 focused tests passed.""")
f=Path('Docs/PLAYER-ACTION-AUDIT-PLAN.md')
s=f.read_text();old='Inherited blueprint data gives eight sources.'
assert s.count(old)==1
f.write_text(s.replace(old,'Inherited blueprint data now gives nine sources. A loose `FallenBeam` yields 2 after releasing any grip and recovering a fitted sled.'))
