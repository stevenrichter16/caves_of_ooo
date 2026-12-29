from pathlib import Path
import xml.etree.ElementTree as ET,shutil,json
p=Path(__file__).parent
r=ET.parse(p/'final.xml').getroot()
s=ET.parse(p/'proof.xml').getroot()
assert r.get('passed')=='582' and r.get('total')=='583' and s.get('result')=='Passed'
a={z.get('fullname') for z in r.iter('test-case') if z.get('result')=='Failed'}
assert len(a)==1 and a.issubset({z.get('fullname') for z in s.iter('test-case') if z.get('result')=='Passed'})
assert 'receipt verified-kept (7560, None, 41.7' in (p/'verified.log').read_text()
assert json.loads((p/'final-save-compatibility.json').read_text())['tick']==24337
d=Path('Docs/Verification/MachineSystems/TorchReadiness20261215');d.mkdir()
for (src,_),dest in zip(json.loads((p/'gallery-photos.json').read_text()),['before','soaked','blocked','ready','continued']):
 shutil.copyfile(p/src,d/(dest+'.png'))
(d/'README.md').write_text((p/'receipt.md').read_text().replace('NATIVE_RESULT',f"The broad focused run passed 582 of 583 cases. After correcting the visibility setup in the sole failing test, all {s.get('passed')} cases in the overlapping rerun passed, including that exact case. The player code was unchanged."))
link='[Play evidence](Verification/MachineSystems/TorchReadiness20261215/README.md)'
for name,note in [
('MACHINE-SYSTEMS-EXECUTION-PLAN','**December 15 — Damp lights.** At 27% the torch showed that moisture permitted lighting and the fire was too far away. Moving west and lighting took one turn each. Fresh Continue kept the lit torch at 41.7 fuel. All 583 focused cases are covered after a visibility fixture correction and targeted rerun.'),
('MACHINE-SYSTEMS-DESIGN','**Lighting a damp tool.** Torch and wickrush candle ignition stops above 35% moisture. Shock increases above 20%. Light names the current source or explains the obstacle. If the source changes, choose again before spending a strike.'),
('WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP','**Second pass — Cinderhold.** A traveler with a damp light can stop drying once moisture permits ignition, step beside a visible flame or bring a portable source. The reader and Light distinguish moisture from access. No new weather penalty.')]:
 f=Path('Docs/'+name+'.md');f.write_text(note+' '+link+'\n\n'+f.read_text())
f=Path('Docs/PLAYER-ACTION-AUDIT-PLAN.md');s=f.read_text();i=s.index('## Next checks outdoors');j=s.index('## Air out from a wet item',i)
f.write_text(s[:i]+'''## Next checks outdoors

A hot fire in Cinderhold offers to dry a carried torch from 27% to 2%. The item has no matching option. Compare the two approaches from the same checkpoint. Then move to a different interaction with the ground or a planted object.

## Lighting a damp tool

The torch warns about a missing fire while saying 27% is dry enough. After one step west, lighting cost one action and fresh Continue kept the flame. Both portable lights and the independent shock threshold are covered. '''+link+'\n\n'+s[j:])
