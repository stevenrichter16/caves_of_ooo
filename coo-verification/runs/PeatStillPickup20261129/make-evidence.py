import hashlib
import json
import shutil
from pathlib import Path
from xml.etree import ElementTree as ET

run=Path(__file__).resolve().parent
dest=Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/PeatStillPickup20261129')

def sha(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()

def read(p):
    return json.loads(p.read_text())

def observed(name):
    return read(run/(name+'.json'))['data']['result']

def archive(name):
    d=read(run/'archives'/name/'receipt.json')
    assert all(sha(Path(d['archive'])/name)==pin for name,pin in d['files'].items())
    return {field:d[field] for field in ('archive','game','files')}

def tests(name):
    p=run/(name+'.xml')
    data=ET.parse(p).getroot()
    return {**{key:int(data.get(key)) for key in ('total','passed','failed','skipped')},
            'durationSeconds':float(data.get('duration')),
            'nonpassing':[t.get('name') for t in data.iter('test-case') if t.get('result')!='Passed'],
            'sha256':sha(p)}

def pieces(state, ids):
    return [e for e in state['objects'] if e['ID'] in ids or e['BlueprintName']=='FireClay']

def take(state,keys):
    return {key:state[key] for key in keys}

positions=['installed-baseline-continue','01-plan-for-the-cold-still','fire-clay-in-planned-box',
    'same-stock-through-continue','took-up-the-same-still','replanned-the-same-positions']
pinned={name:observed(name) for name in positions}
stocked=pinned['fire-clay-in-planned-box']
fresh=pinned['same-stock-through-continue']
replanned=pinned['replanned-the-same-positions']
assert stocked['plan']==fresh['plan']
assert stocked['stock']==fresh['stock']==replanned['stock'] and len(stocked['stock'])==1
assert stocked['plan']['Revision']+1==replanned['plan']['Revision']
selected=['15138','9873','13481','15135','15136','5af19e50c1904d1bae18f0978a67e61a']
material={}
for name in ['separate-mire-drawn','still-with-real-heat','exact-baked-fire-clay']:
    state=observed(name)
    material[name]={'tick':state['tick'],'hp':state['hp'],'objects':pieces(state,selected)}
base=tests('red')
final=tests('final')
assert base['passed']==35 and base['failed']==2
assert final['passed']==275 and final['failed']==0 and final['skipped']==0
pres=read(run/'guard-after.json')
prefs=read(run/'preference-restoration.json')
assert all(not v['changed'] for v in pres.values())
assert all(v['matched'] for v in prefs.values())
archives={name:archive(name) for name in ('BothPlaced','StockedDraft','Replanned')}
screens=['01-plan-for-the-cold-still-offer.png','02-loading-approaches.png',
         '03-bake-the-fire-clay.png','04-stocked-draft-after-continue.png']
if (run/'archives/ShortRoute/receipt.json').is_file():
    archives['ShortRoute']=archive('ShortRoute')
    screens.append('05-cleared-step-with-the-same-draft.png')
    for name in ('intact-route-from-replanned-save','short-route-from-the-same-layout','player-crossed-the-cleared-step','short-route-through-continue'):
        pinned[name]=observed(name)
    after=pinned['short-route-from-the-same-layout']
    assert after['plan']==replanned['plan'] and after['stock']==stocked['stock'] and after['routeProbe']==20
    p=observed('same-layout-after-crossing-draw')
    material['same-layout-after-crossing-draw']=take(p,('tick','hp','patches'))
    material['same-layout-after-crossing-draw']['pools']=[e for e in p['objects'] if e['BlueprintName']=='PouredLiquidPool']
dest.mkdir(parents=True,exist_ok=True)
for screen in screens:
    shutil.copyfile(run/'screens'/screen,dest/screen)
offer=observed('01-plan-for-the-cold-still-offer')
previous=observed('baseline-unbound-still')
receipt={
  'setup':{'seed':65,'zone':'Overworld.17.7.0','hardware':'Apple M5','unity':'6000.3.4f1',
           'source':'PeatPumpedMire20261128/PumpAtPeat','suppliedObjects':[observed('one-supplied-box')]},
  'previousStillCommands':[row['Command'] for row in previous['rows']],
  'planOffer':next(row for row in offer['rows'] if row['Command'].startswith('PlanFieldPickup|')),
  'loadingDetails':next(row for row in observed('pickup-access-document')['sections'] if row['Heading']=='Pickup access'),
  'staleNotice':observed('old-draft-now-stale')['status'],
  'observations':pinned,'materials':material,'nativeTests':{'baseline':base,'final':final},
  'archives':archives,'screenshots':{name:sha(dest/name) for name in screens},
  'preservation':pres,'preferences':prefs,
  'routeProbeLimits':'Existing cardinal route helper with fixed start 55,5, exact loading 41,3, and the traveler as a single-cell mover. The trial assigned no buyer and carried no buyer load.'
}
(dest/'observations.json').write_text(json.dumps(receipt,indent=2)+'\n')
