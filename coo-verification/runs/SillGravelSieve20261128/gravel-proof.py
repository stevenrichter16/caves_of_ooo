from pathlib import Path
import json
import xml.etree.ElementTree as ET
run=Path(__file__).resolve().parent

def state(name):
    d=json.loads((run/(name+'.json')).read_text()); return d.get('data',{}).get('result',d)

def tests(name):
    root=ET.parse(run/(name+'.xml')).getroot()
    return {key:int(root.get(key)) for key in ('total','passed','failed','skipped')} | {'failedCases':[e.get('name') for e in root.iter('test-case') if e.get('result')=='Failed']}

cases=['red-gravel','gravel-baseline-broad','gravel-final-isolated','gravel-final-related','gravel-harvest-regression']
core=['covered-bank','exposed-bank','old-exact-drained-menu','both-at-first-open','both-open-actions','whole-packet','gravel-item-actions','two-fractions','traction-before','grit-choice','traction-paid','traction-crossed','received-well-manual','before-native-sand-mark','native-mark-choices','sand-mark-paid','fresh-comparison']
part=lambda s,k: next(e for e in s['rendered'] if e['blueprint']==k)
out={'seed':65,'baselineRevision':'976af524caae258d420db4bb8b1d93ee0d36e0a1','from':'ordinary retained seed65 AtAllotment520',
    'purchases':{'sieve':part(state('HandSieve-on-shelf'),'HandSieve'),'flask':part(state('LiquidFlask-on-shelf'),'LiquidFlask')},
    'observations':{item:state(item) for item in core if (run/(item+'.json')).exists()},
    'tests':{name:tests(name) for name in cases},
    'saveArchives':{p.parent.name:json.loads(p.read_text())['files'] for p in sorted((run/'archives').glob('*/receipt.json'))},
    'protected':state('guard-after'), 'preferences':state('preference-restoration')}
print(json.dumps(out,indent=2,ensure_ascii=False))
