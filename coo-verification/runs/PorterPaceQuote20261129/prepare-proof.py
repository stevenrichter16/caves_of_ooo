from pathlib import Path
import gzip
import hashlib
import json
import shutil
import xml.etree.ElementTree as xml

run=Path(__file__).resolve().parent
proof=Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/PorterPaceQuote20261129')

def read(name):
    data=json.loads((run/f'{name}.json').read_text())
    return data['data']['result'] if 'success' in data else data

def counts(name,expected):
    body=(run/f'{name}.xml').read_bytes()
    result=xml.fromstring(body)
    actual={k:int(result.get(k)) for k in ('passed','failed','skipped','inconclusive')}
    assert tuple(actual.values())==expected,(name,actual)
    (proof/f'{name}.xml.gz').write_bytes(gzip.compress(body,mtime=0))
    return actual

proof.mkdir(parents=True,exist_ok=True)
assert read('play-before')==read('play-after')
assert read('normal-saves')=={'count':884,'changed':[]}
guard=read('guard-after')
assert all(not row['changed'] for row in guard.values()),guard
assert 'Accepted native comparison' in (run/'native-final.log').read_text()
checkpoint=read('source-pin')
report={'testResults':{name:counts(name,expected) for name,expected in (
            ('red-final',(1,2,0,0)),('green',(127,0,0,0)),('adjacent',(70,0,0,0)))},
        'originalCheckpointBackupPins':checkpoint['files'],
        'forkControl':'The archived backup starts at tick 1020. Both trials supplied one authored pair of Ironshod Boots. Only the fitted trial used Interact to give it.',
        'preservation':guard,
        'matched':{name:{stage:read(f'{name}-{stage}') for stage in ('before','supplied-boots','ready','quote-row','booked','early-carry','delivery')} for name in ('control','fitted')},
        'fittedOutfitOffer':read('fitted-outfit-row'), 'fittedFreshContinue':read('fitted-fresh-continue'),
        'screens':{}}
trials=report['matched']
for stage in ('before','ready','booked','early-carry','delivery'):
    for key in ('Box','cargo','shelf','worker','workerHp'):
        assert trials['control'][stage][key]==trials['fitted'][stage][key],(stage,key)
assert trials['control']['ready']['route']==trials['fitted']['ready']['route']
assert trials['control']['delivery']['tick'] < trials['fitted']['delivery']['tick']
assert len(trials['control']['ready']['route']) == 25
assert trials['control']['delivery']['Fare'] == trials['fitted']['delivery']['Fare'] == 7
assert trials['fitted']['delivery']['purse'] == trials['control']['delivery']['purse'] == 43
for name in ('01-fitting-boots','02-control-quote','03-fitted-quote','04-fitted-fresh-continue','05-fitted-delivery'):
    source=run/'screens'/f'{name}.png'
    assert source.read_bytes().endswith(b'IEND\xaeB`\x82')
    shutil.copyfile(source,proof/source.name)
    report['screens'][source.name]=hashlib.sha256(source.read_bytes()).hexdigest()
(proof/'observations.json').write_text(json.dumps(report,indent=2)+'\n')
print(json.dumps({name:{stage:trials[name][stage]['tick'] for stage in ('booked','early-carry','delivery')} for name in trials}))
