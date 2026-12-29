import hashlib
import json
import xml.etree.ElementTree as ET
from pathlib import Path

run=Path(__file__).resolve().parent
def obj(name):
    data=json.loads((run/(name+'.json')).read_text())
    return data.get('data',{}).get('result',data)
def counts(name):
    f=run/(name+'.xml')
    root=ET.parse(f).getroot()
    return {**{k:int(root.attrib[k]) for k in ('passed','failed','skipped','inconclusive')},
        'sha256':hashlib.sha256(f.read_bytes()).hexdigest(),
        'exceptions':{row.get('name'):row.findtext('failure/message') or row.findtext('reason/message') for row in root.findall('.//test-case') if row.get('result')!='Passed'}}
names=['source-pin','ripe-plant-before','gripfrond-gathered','gripfrond-worn','live-wall-brace','fresh-real-brace',
       'blocked-west-brace','successful-move-released-brace','ditch-hedge-wrap-actions','at-hedge-with-wrap',
       'boots-in-original-crate','stump-boots-worn','braced-delayed-before','bare-delayed-before',
       'braced-delayed-trace-1','bare-delayed-trace-2','braced-delayed-pretrace','bare-delayed-pretrace',
       'braced-delayed-outcome','bare-delayed-outcome','braced-delayed-slam-log','bare-delayed-slam-log',
       'braced-turn-1','braced-turn-2','braced-turn-3','braced-turn-4','braced-trace-4',
       'old-wrap-reader','old-boots-reader','new-wrap-reader','new-boots-reader','new-wrap-without-turn',
       'new-boots-without-turn','fresh-after-absorption','final-environment','guard-after','preference-restoration']
o={k:obj(k) for k in names}
assert o['braced-delayed-before']==o['bare-delayed-before']
for key,x in [('braced-delayed-outcome',13),('bare-delayed-outcome',16)]:
    assert (o[key]['x'],o[key]['y'])==(x,11) and o[key]['braced'] is None,o[key]
result={'scope':'Ordinary GameBootstrap in Flat Editor on Apple M5. Existing procedural actors selected actions without forcing.',
        'observations':o,
        'privateArchives':{key:json.loads((run/'archives'/key/'receipt.json').read_text()) for key in
            ('WrapWorn','BracedAtStone','AtHedge','BootsWorn','SlamReadyDelayed','ActualSlamBracedDelayed','ActualSlamBareDelayed')},
        'tests':{name:counts(name) for name in ('red','green')}}
(run/'observations.json').write_text(json.dumps(result,indent=2)+'\n')
