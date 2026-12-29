from pathlib import Path
import json
import xml.etree.ElementTree as ET
run=Path(__file__).resolve().parent

def state(name):
    return json.loads((run/(name+'.json')).read_text())['data']['result']

def fixture(name):
    s=state(name)
    return {k:s[k] for k in ('zone','x','y','tick','hp','money','paid','torch')} | {'positionedTools':[e for e in s['nearby'] if e['ID'] in ('12918','12919','12905')]}

def menu(name):
    s=state(name)
    return [{'label':r['Display'],'command':r['Command'],'hint':r['Hint']} for r in s['rows']]

def tests(name):
    root=ET.parse(run/(name+'.xml')).getroot()
    return {key:int(root.get(key)) for key in ('total','passed','failed','skipped')} | {'failedCases':[e.get('name') for e in root.iter('test-case') if e.get('result')=='Failed']}

out={'baselineRevision':'527c93c4de174206eb1b07e56f7af5e7c910d0be', 'seed':65,
    'context':'Unity Editor actual GameBootstrap with an isolated copy of existing paid Slip road save',
    'start':fixture('paid-road-tool-survey'), 'old':fixture('dark-at-paid-road'),'oldMenu':menu('old-paid-lamp-menu'),
    'candidate':fixture('candidate-before'),'candidateMenu':menu('paid-lamp-wick-menu'), 'paid':fixture('wick-paid'), 'fresh':fixture('wick-after-continue'),
    'light':{key:state('road-light-'+key) for key in ('before','after','fresh')},
    'native':{'old':tests('red-wick'),'final':tests('wick-final')},
    'saveArchives':{name:json.loads((run/'archives'/name/'receipt.json').read_text())['files'] for name in ('DarkAtPaidRoad','LitAtRoad','CarriedRoadWick')},
    'protected':json.loads((run/'guard-after.json').read_text()),'preferences':json.loads((run/'preference-restoration.json').read_text())}
if (run/'portable-road-light-level.json').exists():
    out['carried']=fixture('portable-road-light') | {'light':state('portable-road-light-level')}
print(json.dumps(out,indent=2,ensure_ascii=False))
