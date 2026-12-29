from note import *
from hashlib import sha256
for label,count in [('red',13),('hint-red',3)]:
 assert list(records(label).values()).count('Failed')==count
for label,total,passed,inc in [('checked',1243,1240,3),('reader',392,392,0)]:
 tests=records(label)
 assert len(tests)==total and list(tests.values()).count('Passed')==passed
 assert list(tests.values()).count('Inconclusive')==inc
 assert 'COO_BUILD_RESULT: Succeeded errors=0' in (p/('run-'+label)).read_text()
compat=json.loads((p/'last-save-compatibility.json').read_text())
assert compat['tick']==24337 and compat['hp']=='11/43' and len(compat['inventory'])==32
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
assert 'CHECKED' in (p/'comparison.log').read_text()
doc="""# One handful for supper

Beside an empty fire on the sand, the traveler could read that dry brush catches easily. Breaking it left bare sand. The fire still had no fuel. Lighting the whole patch would commit the traveler to that spot and risk spreading fire.

**C on dry brush → Gather kindling** now spends one action and removes that patch. Take the one-pound handful elsewhere or use it on a nearby fire. A full pack leaves it on the ground. Feeding adds up to 5 fuel and costs one action. Lighting is separate. The disabled Relight choice on an empty fire now suggests gathering kindling.

## What happened in the private Mac player

* **On the sand.** Resumed the earlier fire in Overworld.9.16.0 at (5,7), tick 12310. The existing patch northeast gained the choice. Reading it and backing out spent nothing. Gathering at 12320 left sand. On two branches the fire east and the pack both used the same handful 118014 and left fire 118013 at 5/30, unlit at 12330. Backing out of the pack preserved the item. Fresh Continue kept the fire cold at 5/30. Neither the patch nor the handful returned.
* **On grass.** Resumed the earlier field checkpoint in Overworld.2.6.0 at (43,19), tick 3420. Four northwest steps and two west reached (37,15). At 3480 the intact brush northwest offered both gathering and kindling the standing patch. Lighting it in place spent one fire-moss. The brush took four damage and disappeared. The log reported the Rot Choir now considered the traveler Disliked. There was no portable yield.
* **A short stop or a long one.** From the same arrival, built an empty fire west and gathered the brush. At 3500 the fire offered both fuels. Choosing one handful kept the timber. Choosing one timber kept the handful. Lighting each with one fire-moss gave the following readings at 3520.

| Chosen fuel | Cold fire | After lighting | Time shown |
| --- | --- | --- | --- |
| Brush kindling | 5/30 | 4.5/30 | About 9 turns |
| Salvaged timber | 10/30 | 9.5/30 | About 19 turns |

Continued the short fire and waited eight turns. At 3600 the last half unit remained. One more wait left zero fuel and zero flame turns. The longer fire was read after lighting. Its full duration was not timed.

**Meal check.** A separate private copy swapped one carried clay payload for one raw meat payload from the same test world. That supplied the ingredient. Feeding, lighting, cooking and saving used ordinary controls. The campfire offered cooking after Continue. One action cooked the meat and left 4/30 at 3530. Fresh Continue kept the cooked meat, spare timber, clear patch and about eight turns of flame. The final hint build also loaded that outcome. This tests cooking and retention. Acquiring the food and eating it were outside this comparison.

## Scope and checks

* Dry brush is the only authored DryPlant source in Objects.json. The same saved Harvestable action works on old and new patches. The dry output uses the existing low-tier combustible ingredient and fire menus. Trees, dead trees, grass and saltbriar retain their own rules. Brush supplies neither timber nor a free flame. Surface contamination, wetness, freezing, burning, physical protection, concealed sources and stale attempts cannot grant a dry handful.
* Native controls cover underfoot and diagonal access, stacking, overflow, interrupted transfer, moving the source during transfer, empty-fire guidance, existing and removed definitions, two loads and sprite eligibility. The sprite check covers the native eligibility rule. The private captures show the menus. They do not establish every rendered biome.
* Before implementation 13 focused cases failed. An intermediate pass caught an undeclared action cost in both menu tests and an invalid freeze fixture. The corrected tests use the terrain temperature. The broader Unity EditMode pass on Apple M5 took 103.5 seconds with 1,240 passes, zero failures and three inconclusive Sodden allocation checks whose counters missed their positive controls. Three additional hint cases failed before the wording change. All 392 final focused cases passed in 13.6 seconds. The suites overlap. No whole-runtime or allocation performance claim.
* Independent design, source and recorded-play review covered the decision, old saves, visual admission, cancellation and limits. The isolated traveler copy retained tick 24337, 11/43 HP, position, drams, 32 pack entries and the checked temper effects after saving. The four production files matched their starting hashes. Public Mac unchanged.
* Private evidence is in ~/coo-verification/runs/BrushFuel20261215. See campcheck.log, trailcheck.log, meal.log, reader-play.log, comparison.log, checked.xml and reader.xml. The earlier no-yield Break control is in HaulRequirements20261215/brush-break.log.

**Design result.** A handful covers a meal, so keeping timber for a longer stop is a real option. Gathering costs an extra action compared with using timber already in the pack. Keeping the handful portable matters because a patch that burns quickly in place is a poor cooking station. Check what a traveler can do before the last turn of flame whenever adding a small fuel."""
plan="""## December 15 · Cook over gathered brush

A single patch now provides one small fuel item. At the same fire, brush left nine turns after ignition and timber showed nineteen. A supplied raw meal cooked in one action. A fresh Continue kept the food, the remaining heat and the spare timber. Both feeding menus and the last turn of the small fire were verified. The public Mac remains at the earlier field-and-fire build."""
design="""## December 15 · Let the traveler carry a short fire’s worth of fuel

C on clean, dry brush gathers one handful and leaves the underlying terrain. Its combustible property supplies up to five fuel through the same pack and hearth actions as other dry fuel. Ignition still needs a source. The patch can instead be left alone, broken or lit where it stands. Choose the handful to save timber for other work."""
mapnote="""## December 15 · A short stop on the trail

One dry patch can supply the fuel for supper. Two matched branches compared a handful with a piece of timber, then spent the same ignition item. The smaller fire lasted long enough to cook and expired when predicted. This adds an outdoor use of gathering, carrying and cooking. Machine acceptance and route guarantees are unchanged."""
head='December 15 · Gather kindling for an empty fire'
quick="""In an existing camp on sand, breaking dry brush left nothing. Gathering it now gives one handful. Both C at the fire and the pack spent exactly that unit for 5 fuel. On grass, lighting the patch directly consumed it. Gathering preserved the option to use it elsewhere."""
following=(p/'next-summary.txt').read_text().strip()
record(['01-empty','02-patch','03-pack','04-choice','05-meal'],doc,plan,design,mapnote,following,head,quick)
