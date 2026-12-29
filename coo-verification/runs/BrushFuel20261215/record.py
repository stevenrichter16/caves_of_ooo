from note import *
from hashlib import sha256
assert list(records('red').values()).count('Failed')==3
assert len(records('green'))==439 and set(records('green').values())=={'Passed'}
compat=json.loads((p/'release-save-compatibility.json').read_text())
assert compat['tick']==24337 and compat['hp']=='11/43' and len(compat['inventory'])==32
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
log=(p/'shadeplay.log').read_text()
for term in ('cistern-unchanged (2760','cistern-east (2770','wall-unchanged (12850','before-height (13490',"continued-check (13590, (61, 3), '26/40', 2)","return-sand-check (13590, (61, 4), '24/40', 3)"):
 assert term in log,term
assert 'Traceback' not in log
for f in ('cistern/west','cistern/east','cistern/underfoot','continued/resume','wall-choice/shade-next-to-roll'):
 assert 'Shade here blocks midday glare.' in (p/(f+'.labels.txt')).read_text()
for f in ('cistern/bare','cistern/note','return-sand/resume','wall/roll'):
 assert 'Shade here' not in (p/(f+'.labels.txt')).read_text()
record(['01-exposed','02-sheltered','03-wall','04-tenth-action'],'''# Recognizing shelter in the Beating · December 15

## What a traveler needs

Before spending a turn, which piece of sand blocks the glare? The old ground descriptions were identical on open and protected squares. Naming the whole site would include exposed ground. A warning after stepping would come too late. A light traveler can now spot a place to wait. A return visitor can plan before midday. This is information about the floor, independent of headwear or the present hour. The existing glare system, portable shade, headwear and weather remain unchanged.

## Two existing expeditions

* At the cistern in Overworld.17.13.0, a 34-step walk from the older brine-rim checkpoint reached (75,17) at 2760. The old C and Examine gave no distinction. In the new reader the squares on each side of the note, (74,16) and (76,16), both identify shade. The note square and the ground underfoot do not. Reading left the clock at 2760. Stepping northeast retained the cue underfoot. A scorpion hit on the way. This walk tested discovery.
* An eastern attempt at another wall ended in a hound attack. On the separate expedition in Overworld.9.16.0, the traveler walked 55 steps from an earlier camp box to (60,4). C identified the sheltered ground beside the bedroll at 12850, outside Height. The bedroll itself is exposed. Starting on the same save at 13490 with no headwear, one step and nine waits reached 13590. Both branches had two levels of Parched after the ninth action. At ten, (61,3) still had two and the open sand at (61,4) had three. Fresh Continue retained both positions, conditions and the appropriate cue. Both branches also suffered a scorpion strike and poisoning. Their 26 and 24 HP are not a measure of protection.

The lesson here is to describe the actual footprint and the specific hazard. Shade never promised a cure or a safe place to rest.

## Checks and boundaries

Three expected failures with 23 passing controls, then all 439 focused cases passed. The map check covers sheltered and open ground in 400 surface coordinates, including 107 in the Beating. Cases cover Look, disclosure, other depths, stale cells, an oil film and reading during exposure. The dedicated fire reader stays compact. Checked by independent source and recorded-play reviewers. Private Apple silicon GameBootstrap player using ordinary controls and prior isolated saves. A separate copy continued at 24337, 11/43 HP with matching position, currency, 32 inventory records and tracked effect data. All four production hashes matched. No full regression, public rebuild, performance measurement or Intel run. Local logs under `~/coo-verification/runs/BeatingFloor20261215` include walk-wall.log, shadeplay.log, shade-menu.log and green.xml. Original cistern walk in CoatingWords20261215/rim-walk.log. The last F2 capture also shows the preexisting “a sand” wording and a tight top edge.
''','''## December 15 · The edge of the shade

C, Look and Examine identify sheltered Beating ground. At the wall, the tenth action left two stacks of Parched in shade and three next door. Both branches survived Continue. A second walk checked both sides of the cistern. All 439 focused checks passed, private player only.''',
'''## December 15 · Shelter is local

The floor reports the existing Beating interior rule, never the name of a ruin or nearby furniture. Protection from glare leaves other hazards and existing thirst intact. No machine status changes.''',
'''## December 15 · Reading a shelter before moving

At the same time and with the same gear, moving one square changed whether midday glare worsened thirst. Visible, explored ground now says where the protection begins.''',
'''Follow the observed dry cistern at BeatingFloor20261215/inspectwater.log. Compare the finite supply before drinking, after a partial draw, and on an empty Continue. The old description still claims water is present. Check other wells with the same supply traits. Move on to another environment afterward.''',
'''Choose a square in the shade''',
'''A bareheaded traveler can find a sheltered square at a wall or cistern before moving. The same ground rule keeps hazards visible. A matched ten-action comparison and fresh Continue verified that it blocks worsening glare without curing Parched.''')
