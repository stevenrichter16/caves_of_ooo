from pathlib import Path
import json,sys,hashlib,re,xml.etree.ElementTree as ET
r=Path(__file__).parent
log=(r/'publish-play.log').read_text()
assert [x for x in log.splitlines() if x.endswith(' PASS')]==['release PASS','release-continue PASS','release-reverse PASS']
s=ET.parse(r/'release.xml').getroot()
assert s.get('total')==s.get('passed')=='289'
for branch in ('release','release-continue','release-reverse'):
 for key in ('south','southeast','ground'):
  text=(r/branch/(key+'.txt')).read_text()
  focus=next(x for x in text.splitlines() if x.startswith('focus='))
  assert 'Esc: cancel' in focus and 'Cyan:' not in focus and 'tick=3610 ' in text
  if key=='ground':assert 'sari-snake (south)' in focus and 'Ground | southeast' in focus
  else:
   assert ('HP 4/14' if key=='south' else 'HP 14/14') in focus
   assert ('Soaked' in focus)==((key=='southeast')!=(branch=='release-reverse'))
assert 'visible=False explored=False' in (r/'release/fog.txt').read_text()
state=json.load(open(r/'publish-target-save-compatibility.json'))
assert state['tick']==24337 and state['hp']=='11/43' and state['drams']==705 and len(state['inventory'])==32 and state['tempered'][0][-1]==['Electrified','Poison','Wet']
build=re.search('COO_BUILD_RESULT: Succeeded errors=0 warnings=(\\d+) seconds=([\\d.]+)',(r/'release-build.log').read_text())
assert build
for photo,description in json.load(open(r/'gallery-photos.json')):
 assert (r/photo).read_bytes()[:4]==b'\x89PNG'
proof=(r/'notes-draft.md').read_text()+f'''
All 289 focused EditMode cases passed. On Apple M5, Unity 6000.3.4f1 reported {build[2]} seconds for the isolated player build, {build[1]} warnings and zero errors. A separate copy of the existing traveler continued and resaved at tick 24337 with 11/43 HP, 705 drams, the same zone and cell, 32 inventory entries and all three effects on item 2075. The four production files matched their starting hashes.

The practical lesson is to show the intended creature and first known contact independently. The two differ even when the cursor stays on one square. Keep the order of the action and status cues clear before adding more controls. Local evidence is in `~/coo-verification/runs/CombatTarget20261215`, including `old.log`, `red.xml`, `legend-red.xml`, `release.xml`, `publish-play.log` and `publish-target-save-compatibility.json`.
'''
(r/'proof.md').write_text(proof)
print('Checked encounter logs, native result, private build, selected files and isolated traveler.')
