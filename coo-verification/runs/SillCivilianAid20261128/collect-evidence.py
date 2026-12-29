from pathlib import Path
from xml.etree import ElementTree as E
import json, shutil

run=Path(__file__).resolve().parent
repo=Path('/Users/steven/caves-of-ooo')
out=repo/'Docs/Verification/MachineSystems/SillCivilianAid20261128'
out.mkdir(parents=True,exist_ok=True)

def load(name):
    return json.loads((run/(name+'.json')).read_text())['data']['result']

def summary(file):
    extent=E.parse(run/file).getroot()
    return {**{k:int(extent.get(k)) for k in ('total','passed','failed','skipped')},
            'failedCases':[n.get('name') for n in extent.iter('test-case') if n.get('result')=='Failed']}

live_names=(
    'ready','approach-nw','intercept','after-flurry','safe-approach','safe-before-actions',
    'urgent','urgent-menu','urgent-wound-reader','urgent-unchanged',
    'calm-ready','calm-wound-reader','calm-offer','paid','paid-log',
    'fresh-continue','fresh-full-health-menu','fresh-unchanged','final-editor')
live={name:load(name) for name in live_names}
assert live['calm-ready']['tick']==2260 and live['paid']['tick']==2270
assert live['fresh-continue']['tonics']==live['paid']['tonics']==[{'id':'2706','units':1}]
assert not live['final-editor']['playing'] and live['final-editor']['saveRoot'] is None
assert next(p for p in live['fresh-continue']['targets'] if p['aid'])['hp']==20
native={k:summary(v) for k,v in (
    ('baseline','red.xml'),('paymentAndPursuitOrder','receipt-red.xml'),('candidate','final-native.xml'))}
assert native['baseline']['failed']==7 and native['paymentAndPursuitOrder']['failed']==2
assert native['candidate']['passed']>=130 and native['candidate']['failed']==0,native
preserve=json.loads((run/'guard-after.json').read_text())
assert not any(v['changed'] for v in preserve.values()),preserve
archives={}
for checkpoint in ('SillCalmEarnedBaseline','SillTreatedFinal'):
    archives[checkpoint]=json.loads((run/'archives'/checkpoint/'receipt.json').read_text())['files']
data={'native':native,'observed':live,'privateSaveHashes':archives,
      'preservation':preserve,
      'preferences':json.loads((run/'preference-restoration.json').read_text())}
(out/'observations.json').write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n')
for n in ('urgent-menu','calm-wound','calm-offer','care-complete','fresh-full-health'):
    shutil.copy2(run/'screens'/(n+'.png'),out/(n+'.png'))
print(native,preserve)
