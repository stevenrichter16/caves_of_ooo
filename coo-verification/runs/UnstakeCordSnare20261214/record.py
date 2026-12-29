from pathlib import Path
import sys,json,shutil,hashlib,xml.etree.ElementTree as ET
r=Path(__file__).resolve().parent;v=r/'verified'
sys.path.insert(0,str(v));s={};exec((v/'field-snare.py').read_text().split("if __name__")[0],s);summary=s['summary']
proof=Path('Docs/Verification/MachineSystems')/r.name;proof.mkdir(exist_ok=True)
def tally(name):
 root=ET.parse(r/(name+'.xml')).getroot();return {f:int(root.get(f)) for f in ('total','passed','failed')}
assert tally('reviewed')==dict(total=468,passed=468,failed=0)
screens={'unstake-a-loop.png':'lift/loop-menu-proof.png','full-pack.png':'at-capacity/full-pack-refusal.png','clear-an-older-loop.png':'legacy-loop/loop-menu-proof.png'}
for name,source in screens.items():shutil.copy2(v/source,proof/name)
data={name:summary(name) for name in ['new-armed','armed-continued','lifted','walked-clear-continued','sprung-continued','cleared-old-continued','refused-full','fit-now']}
compat=json.loads((v/'final-save-compatibility.json').read_text())
data.update({'native':{name:tally(name) for name in ['red','rollback-red','reviewed']},'capacity_setup':'Only in the isolated capacity comparison, hard weight was changed from 150 to 26 lb. The earned traveler dropped one hearthbulb through the pack menu.','current_traveler':{'tick':compat['tick'],'hp':compat['hp'],'inventory_entries':len(compat['inventory']),'tempered':compat['tempered']},'normal_save_sha256':json.loads((r/'production-before.json').read_text())})
(proof/'receipt.json').write_text(json.dumps(data,indent=2)+'\n')
(proof/'README.md').write_text("""# Take down an unused cord snare

At the Morrowfast allotment, a traveler could spend one of two earned coils on a snare. Standing next to the intact loop brought up only Examine. The useful choice is whether to leave the loop armed or recover the cord for a well line, a different trap site, or later work.

On a private Mac player the traveler laid the loop east of (65,10). Continue at turn 2100 restored the same loop and the actual coil it held. Choosing **Unstake snare** returned one coil at 2110. The two compatible coils were back in their original stack. The traveler stepped onto the cleared square at 2120 and retained both coils on Continue. In the comparison from exactly 2100, walking east caught the traveler, tore the loop and left one coil in the pack. Continue retained the root and the spent material.

The prior released game had already saved another intact loop at the same location. **Clear snare (no cord returned)** removed it in one action, which persisted through Continue. That save had recorded no recoverable item. A separate private branch changed only the pack limit from 150 to 26 lb. The menu explained why the coil would not fit. Selecting the disabled action left the loop armed and time at 2100. Dropping a one-pound hearthbulb made room, then the same loop returned its coil.

New loops retain the exact singleton or a separate unit from the paid stack. Unstaking is available to a traveler who can reach and see the loop. The loop itself has no maker lock. Labels, recipe access, weight, price and modifications survive recovery. Two coalescible coils can share a stack. A sprung loop retains no payout. The portable spring trap still recovers its loaded frame. Fishing gear retains its own packing and catch rules. Fixed spike, bear and fire traps and pressure plates retain their jamming rules.

Seven initial checks reproduced the missing action. A separate failing check showed that a callback consuming the last free coil while placement failed could also lose the reserved coil. The corrected code passed 468 focused native cases, including both callback orders, mismatched stock, capacity, hidden or spent items covered by the comparison suites, and save graph restoration. A fresh Continue and save on a copy of the current traveler retained turn 24337, 11/43 HP, 32 carried entries and three quench effects on sword 2075. The four original save files matched their starting SHA-256 values. The playtest used ordinary controls in a private Apple silicon player. The existing public package predates this change.

[Recover a coil](unstake-a-loop.png) · [A full pack](full-pack.png) · [A loop from an older save](clear-an-older-loop.png) · [Recorded quantities and checks](receipt.json)
""")
docs={'MACHINE-SYSTEMS-EXECUTION-PLAN.md':'**December 14 — Unstake a cord snare.** At the allotment a traveler recovered the paid coil in one action after Continue and walked across the cleared square. Stepping into the armed loop instead spent the cord and rooted the traveler. An older loop can be cleared. A full pack explains how to make room. 468 focused cases passed.','MACHINE-SYSTEMS-DESIGN.md':'**Recover materials from an intact device.** Newly staked cord loops hold the paid physical coil until the first creature springs them or a neighbor takes them down. Clearing a previously saved loop can make passage possible even when no recoverable material was recorded.','WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':'**Second pass — Move a field trap.** One earned coil can cover a different approach tomorrow if the traveler returns before anything springs the loop. The same coil can go back to repairing a well line. Compare those choices with spending the coil by walking into the trap.'}
for name,addition in docs.items():
 p=Path('Docs')/name;p.write_text(addition+' [Play evidence](Verification/MachineSystems/'+r.name+'/README.md)\n\n'+p.read_text())
p=Path('Docs/PLAYER-ACTION-AUDIT-PLAN.md');s=p.read_text();k=s.index('## Inspect a material before using it');p.write_text(s[:k]+'''## Take back an unused trap

Try taking down a misplaced trap before anybody steps on it. Compare one paid coil, a stack, a loop laid on an older release, a full pack, a loaded spring trap, and an installed hazard. Return after Continue and try walking through the cleared square. [Allotment comparison](Verification/MachineSystems/UnstakeCordSnare20261214/README.md)

'''+s[k:])
(r/'commit-files').write_text((r/'owned').read_text()+'\n'.join('Docs/'+n for n in [*docs,'PLAYER-ACTION-AUDIT-PLAN.md'])+'\n'+'\n'.join(str(x) for x in sorted(proof.iterdir()))+'\n')
