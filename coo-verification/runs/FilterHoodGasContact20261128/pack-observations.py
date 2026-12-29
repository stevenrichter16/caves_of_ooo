from pathlib import Path
import hashlib
import json
import xml.etree.ElementTree as ET

run=Path(__file__).resolve().parent
def obj(name):
    data=json.loads((run/(name+'.json')).read_text())
    return data.get('data',{}).get('result',data)

def counts(name):
    path=run/(name+'.xml')
    root=ET.parse(path).getroot()
    return {**{k:int(root.attrib[k]) for k in ('passed','failed','skipped','inconclusive')},
            'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),
            'exceptions':{row.get('name'):row.findtext('failure/message') or row.findtext('reason/message')
                          for row in root.findall('.//test-case') if row.get('result')!='Passed'}}

def events(label):
    before=obj(label+'-pre-events')['events']
    after=obj(label+'-events')['events']
    overlap=max(n for n in range(min(len(before),len(after))+1)
                  if (before[len(before)-n:] if n else [])==after[:n])
    fresh=after[overlap:]
    return [{**row,'payload':json.loads(row['PayloadJson'])} for row in fresh]

records=['source-pin','hood-carried','sill-torch-spot','torch-held','brine-arrival','at-mire-before-fire',
         'natural-ignition','wait-for-first-plume-2','old-cloud-status','new-cloud-status','read-without-time',
         'bare-before','bare-after','worn-before','worn-worn','worn-after',
         'worn-final-before','worn-final-worn','worn-final-after','fresh-worn-contact','fresh-worn-gear',
         'final-stop','final-environment','guard-after','preference-restoration']
data={'scope':'Flat Editor on Apple M5. Earned hood and recovered torch. Existing natural mire deliberately lit via ordinary action.',
      'observations':{k:obj(k) for k in records},
      'exactNewContactEvents':{k:events(k) for k in ('bare','worn','worn-final')},
      'privateArchives':{name:json.loads((run/'archives'/name/'receipt.json').read_text())
                         for name in ('HoodCarried','TorchHeld','FirstPlume','ContactBare','ContactWorn','ContactWornFinal')},
      'tests':{name:counts(name) for name in ('red','compact-red','final-green')}}
for label, expected_intake, expected_hit in [('bare',100,5),('worn',50,1),('worn-final',50,1)]:
    new=data['exactNewContactEvents'][label]
    doses=[e['payload']['intake'] for e in new if e['Kind']=='Applied']
    hits=[e['payload']['ActualDamage'] for e in new if e['Kind']=='DamageDealt' and 'Gas' in e['payload']['attributes']]
    assert doses==[expected_intake]*2 and hits==[expected_hit]*2,(label,doses,hits)
    assert all(e['ActorId']=='11384' for e in new if e['Kind']=='Applied'),label
(run/'observations.json').write_text(json.dumps(data,indent=2)+'\n')
