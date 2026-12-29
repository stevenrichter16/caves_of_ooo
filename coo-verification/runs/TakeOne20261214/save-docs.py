import sys,json,shutil,xml.etree.ElementTree as E
from pathlib import Path
r=Path(__file__).parent
base=Path('Docs'); folder='Verification/MachineSystems/TakeOne20261214';d=base/folder;d.mkdir(parents=True,exist_ok=True)
suite=E.parse(r/'final-wide.xml').getroot()
assert int(suite.get('failed'))==0 and int(suite.get('passed'))>=150
compat=json.loads((r/'final-save-compatibility.json').read_text())
assert (r/'continued-ground-eaten').exists() and (r/'continued-crate-eaten').exists()
def head(f,msg):
 p=base/f
 old=p.read_text()
 assert folder not in old
 if f=='PLAYER-ACTION-AUDIT-PLAN.md':
  at=old.index('## Trade with a short purse');p.write_text(old[:at]+msg+'\n\n'+old[at:])
 else:p.write_text(msg+'\n\n'+old)
link='[Cinderhold pickup playtest]('+folder+'/README.md)'
head('PLAYER-ACTION-AUDIT-PLAN.md','## Take one when the whole stack is too heavy\n\nWith three pounds free and two two-pound rations in sight, try taking one from the pile, then from an open crate. Check the pack, the remainder, the turn cost and fresh Continue. Compare with taking both immediately when both fit. '+link)
head('MACHINE-SYSTEMS-EXECUTION-PLAN.md','**December 14 — Take one from a pile or crate.** At Cinderhold the traveler kept their clay and took one of two dried meats. The original stack stayed on the ground or inside the same crate. After Continue the traveler ate the carried piece. Keyboard, pointer and virtual controller input each worked. '+link)
head('MACHINE-SYSTEMS-DESIGN.md','**Carry part of a harvest.** A traveler can take one physically separable unit from a visible loose stack or an accessible ordinary container, keeping its material, label and source history. Whole pickup stays immediate when it fits. Reserved freight and mission custody retain their own transfer rules. '+link)
head('WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md','**Second pass — Leave part of the load for later.** Partial pickup lets a traveler collect a small usable amount while keeping room for another find. The same action applies to food, materials and unsellable loose reagents. Tested on a Cinderhold pile and open crate. '+link)
for a,b in [('final-pile/take-one.png','ground.png'),('final-pad/take-one.png','crate.png'),('continued-crate/carried-piece.png','carried.png')]:shutil.copy2(r/a,d/b)
n=suite.get('passed')
def hp(s):
 a=json.loads(next((r/s).glob('*/Quick.json')).read_text());return a['HPSummary']
j={'focusedPassed':int(n),'eligibleBlueprintsPerSource':282,'originalSource':'2707','crate':'18295','tickBefore':4290,'tickAfterPickup':4300,'tickAfterEating':4310,'crateHPAfterEating':hp('continued-crate-eaten'),'compatibility':{'tick':compat['tick'],'hp':compat['hp'],'drams':compat['drams'],'carriedEntries':len(compat['inventory'])},'originalSHA256':json.loads((r/'production-before.json').read_text())}
(d/'receipt.json').write_text(json.dumps(j,indent=2)+'\n')
(d/'README.md').write_text(f'''# Taking one piece at Cinderhold

The traveler could carry three more pounds. Two pieces of dried meat weighed four pounds together. On the former release, the floor and crate each refused the whole lot. Dropping a pound of fire clay let the traveler pick up both. With **Take one**, they could keep the clay and bring one ration. G still collected the whole stack when it fit. With room for both, C on the food also offered the deliberate single-unit choice.

| Situation | What happened |
| --- | --- |
| Floor pile at (64,8) | G opened the pickup list. Selecting the meat and pressing 1 put one piece in the pack at tick 4300. Original stack 2707 stayed on the ground with one piece. |
| Open salvage crate 18295 at (65,7) | On separate copies of the same tick-4290 save, the pointer button and the virtual controller’s X took exactly one piece. The other remained in the crate. The pack went from 19/22 to 21/22 lb. |
| Fresh Continue | The carried piece and the original remainder kept their separate identities and locations. Eating the carried ration at tick 4310 left its mate in the original source. The crate branch ended at {hp('continued-crate-eaten')} HP. |
| Single stack underfoot | With room for only one, G opened the choice. Cancel left tick and custody unchanged. With room for both, G moved the original two-piece stack immediately. |

## Coverage

{n} focused native checks passed. The catalog tests exercised all **282** eligible authored stacks on the floor and in an ordinary crate, with mass, labels, value, ownership and real remainder checks. The 320 named stack templates also included one currency, 17 with individual contents, charges or active effects, 12 indivisible through the existing split rules and eight with reserved identity or quest triggers. Coins continue through the purse, while special freight and recipe escrow retain their own access rules. Four loose unsellable reagents keep their trade restriction after pickup. Legacy stacks with different unit weights stay separate. Cases also exercised interrupted transfers, stale location, locked storage, clay provenance, normal merging and rollback.

One action cost ten ticks on this traveler. The alternative of dropping clay and taking both came from the matched previous-release playtest. Native Mac play on Apple M5 used the usual game controls with a virtual keyboard, mouse and gamepad. The screenshot captures show the actual game menu. This was a functional check, with no frame-rate or long-run performance measurement. Nearby combat could change HP between matched runs. A copied current traveler loaded and saved again with {compat['drams']} drams, {len(compat['inventory'])} carried entries and the same sword effects. All four original save files matched their starting hashes.

[Ground choice](ground.png) · [Crate choice](crate.png) · [Carried piece after Continue](carried.png) · [Machine-readable receipt](receipt.json)

## Next everyday action

In another branch an unread God Recipe Book offered Read in the pack. The same book at the traveler’s feet offered Take and Examine. Picking it up and reading it taught recipes at tick 4320. The earned book-on-ground checkpoint at tick 4300, two failing native cases and the design review are in the local TakeOne20261214 verification run. Reading a ground book remains open.
''')
