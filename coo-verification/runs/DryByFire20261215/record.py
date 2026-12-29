from pathlib import Path
import xml.etree.ElementTree as ET,shutil,json,sys
p=Path(__file__).parent
r=ET.parse(p/(sys.argv[1]+'.xml')).getroot()
assert r.get('total')=='752' and r.get('passed')=='751'
proof=ET.parse(p/'proof.xml').getroot()
assert proof.get('result')=='Passed'
fail=[z.get('fullname') for z in r.iter('test-case') if z.get('result')=='Failed']
assert len(fail)==1 and 'DryGear' in fail[0] and fail[0] in {z.get('fullname') for z in proof.iter('test-case') if z.get('result')=='Passed'}
assert any('PackDryHeatRejectsInvalidMoisture' in z.get('name') for z in proof.iter('test-case'))
q=proof.get('passed')
n=r.get('passed')
assert len([e for e in r.iter('test-case') if 'PackDryHeat' in e.get('name')])==24
assert 'matched tick, exact item' in (p/'same.log').read_text()
assert json.loads((p/'release-save-compatibility.json').read_text())['tick']==24337
d=Path('Docs/Verification/MachineSystems/DryByFire20261215');d.mkdir()
for (src,_),dest in zip(json.loads((p/'gallery-photos.json').read_text()),['before','pack','fire','continued']):
 shutil.copyfile(p/src,d/(dest+'.png'))
(d/'README.md').write_text((p/'receipt.md').read_text().replace('NATIVE_RESULT',f'Before implementation, 13 new cases failed and nine controls passed. The broader run passed 751 of 752 cases. A turn-cost fixture had set moisture to 100 in a field whose maximum is 1. After constructing a fully wet item at 1 and adding a separate out-of-range refusal test, {q}/{q} focused cases passed in the overlapping rerun, including the turn-cost check. No player code changed for that rerun. Coverage includes campfire, built field campfire, installed camp hearth, cooking coals and the permanent oven rule. A rain comparison kept both the awning and hearth choices usable on one item.'))
link='[Play evidence](Verification/MachineSystems/DryByFire20261215/README.md)'
for name,note in [
('MACHINE-SYSTEMS-EXECUTION-PLAN',f'**December 15 — Dry gear from the pack.** A Cinderhold torch and the west campfire both offered 27% to 2%. Either action took one turn, with 42 torch fuel retained through fresh Continue. Bleeding varied. The focused run passed 751/752. A corrected wetness fixture and separate invalid-state check passed in a {q}/{q} overlapping rerun.'),
('MACHINE-SYSTEMS-DESIGN','**Dry gear by a nearby fire.** Directly carried wet gear can use a visible working hearth within reach. The existing heat and custody checks govern both entry points. Diagonal heat does not extend the reach of an awning.'),
('WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP','**Second pass — Choose shelter or heat.** A wet item can show the direction and result for a nearby hearth alongside shelter in the rain. Neither requires dropping the equipment or refueling an already usable fire.')]:
 f=Path('Docs/'+name+'.md');f.write_text(note+' '+link+'\n\n'+f.read_text())
f=Path('Docs/PLAYER-ACTION-AUDIT-PLAN.md');s=f.read_text();i=s.index('## Next checks outdoors');j=s.index('## Lighting a damp tool',i)
f.write_text(s[:i]+'''## Next checks outdoors

At the camp garden after the first harvest, C offers three seeds on a prepared bed to the east. The carried sumpsieve seed shows coordinates, and an active Plant here fails for lack of prepared soil. Check direction, refusal and actual settlement for ordinary and prepared-only seeds.

## Dry gear beside a hearth

The nearby fire and the wet item share one guarded drying action. At Cinderhold the torch stayed in the pack and both branches reached 2% after one turn. The independent bleeding roll differed. '''+link+'\n\n'+s[j:])
