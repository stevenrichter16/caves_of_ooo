from pathlib import Path
import hashlib
import json
import xml.etree.ElementTree as ET

run=Path(__file__).resolve().parent
def obj(name):
    doc=json.loads((run/(name+'.json')).read_text())
    return doc.get('data',{}).get('result',doc)
def counts(name):
    path=run/(name+'.xml')
    root=ET.parse(path).getroot()
    return {**{k:int(root.attrib[k]) for k in ('passed','failed','skipped','inconclusive')},
        'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),
        'exceptions':{row.get('name'):row.findtext('failure/message') or row.findtext('reason/message') for row in root.findall('.//test-case') if row.get('result')!='Passed'}}
records=['source-pin','brine-crust-start','brew-selected-crust','brew-paid','peat-atlas','ordinary-peat-arrival',
         'screen-in-original-locker','took-one-screen','buckler-released','screen-equipped',
         'poured-clean-water','wet-on-dry-shoulder','charged-earned','ground-action-before',
         'ordinary-ground-action','ordinary-ground-result','fresh-charged','ordinary-wait-result',
         'new-ground-action-before','new-highlighted-grounding','new-ground-result','new-tile-readout',
         'fresh-grounded','fresh-tile-readout','final-stop','final-environment','guard-after',
         'preference-restoration']
data={'scope':'Flat Editor on Apple M5. Ordinary earned items, mixture and water. Player-created contact charge.',
      'observations':{name:obj(name) for name in records},
      'privateArchives':{name:json.loads((run/'archives'/name/'receipt.json').read_text()) for name in ('CrustBrewed','ScreenWorn','ScreenWornWet','Charged','Grounded','Waited','NewGrounded')},
      'tests':{name:counts(name) for name in ('red','green')}}
(run/'observations.json').write_text(json.dumps(data,indent=2)+'\n')
