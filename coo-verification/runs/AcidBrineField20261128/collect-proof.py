from pathlib import Path
import json
import xml.etree.ElementTree as ET
run=Path(__file__).resolve().parent

def state(name):
    return json.loads((run/(name+'.json')).read_text())['data']['result']

def tests(name):
    root=ET.parse(run/(name+'.xml')).getroot()
    return {key:int(root.get(key)) for key in ('total','passed','failed','skipped')} | {'failedCases':[case.get('name') for case in root.iter('test-case') if case.get('result')=='Failed']}

def describe(name):
    s=state(name)
    return {k:s[k] for k in ('ZoneID','x','y','tick','hp')}

def gather(name, target, stock, output):
    before=state(name+'-before');after=state(name+'-after')
    entity=lambda s,id:next(row for row in s['context'] if row['ID']==id)
    return {'before':describe(name+'-before'),'after':describe(name+'-after'),
        'row':next(row for row in state(name+'-menu')['rows'] if row['Command'].startswith('SkimSource|')),
        'pool':{'id':target,'before':entity(before,target)['volume'],'after':entity(after,target)['volume']},
        'deposit':entity(after,stock),'product':next(item for item in after['items'] if item['ID']==output)}

paid=state('04-brew-paid');fresh=state('05-fresh-continued')
proof={'baselineRevision':'b49f96f89e0fdc3d37a79b3b0e695ed34fa88189','seed':65,'mode':'Unity main Editor GameBootstrap with private Quick archive',
    'oldMenu':state('old-nearby-actions'),'tool':next(row for row in fresh['gear'] if row['ID']=='2703'),
    'mire':gather('01-mire','11339','11214','23319'),'brine':gather('02-brine','12544','12543','23321'),
    'brew':{'preview':next(label for label in state('03-both-reagents-preview')['labels'] if 'acidic & electrified tonic' in label),
        'paid':next(item for item in paid['items'] if item['brew']),'continuesAt':describe('05-fresh-continued'),
        'continuedItem':next(item for item in fresh['items'] if item['brew'])},
    'native':{'old':tests('red-final-fixture'),'new':tests('verified-skim')},
    'protection':json.loads((run/'guard-after.json').read_text()),
    'preferences':json.loads((run/'preference-restoration.json').read_text()),
    'privateSave':json.loads((run/'archives/GalvanicBrew/receipt.json').read_text())['files']}
print(json.dumps(proof,indent=2,ensure_ascii=False))
