import hashlib
import json
import shutil
from pathlib import Path

run=Path(__file__).resolve().parent
repo=Path('/Users/steven/caves-of-ooo')
out=repo/'Docs/Verification/MachineSystems/SeasonalChaffFieldHearth20261127'

def read(path): return json.loads(path.read_text())
def receipt(name): return read(run/f'{name}.json')['data']['result']
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()

relevant={'CampHearth','Emberwheat','ToastedEmberwheat','FireMoss','SalvagedTimber',
          'KnotflaxSeedHeads','KnotflaxSeed','DryKnotflaxChaff','HealingTonic'}

def stage(name):
    state=receipt(name)
    result={key:state[key] for key in ('zone','x','y','tick','hp','drams') if key in state}
    if 'pack' in state:
        result['pack']=[item for item in state['pack'] if item['BlueprintName'] in relevant]
    if 'targets' in state:
        result['targets']=[obj for obj in state['targets'] if obj['ID']=='9886']
    return result

rest=('seasonal-dry-hem-inside','seasonal-rest-first','seasonal-rest-hotkey','seasonal-rest-to-6000','seasonal-rest-to-6900',
      'seasonal-rest-to-7800','seasonal-rest-to-8700','seasonal-rest-to-9600')
stages=('seasonal-east-approach','seasonal-stand-in-reach','seasonal-exact-earned-heads',
        'seasonal-exact-produced-chaff','seasonal-stump-clearing','seasonal-bought-hearth-deployed',
        'seasonal-chaff-fuels-exact-hearth','seasonal-chaff-burning','seasonal-one-toasted-grain','seasonal-chaff-fresh-continue')
archives=('GrainCarried','SeasonDryHemDoor','SeasonFirstGuestRest','SeasonRestedDryHem','SeasonEarnedHeads',
          'SeasonWinnowedCarry','SeasonChaffPlacedHearth','SeasonChaffFueledHearth','SeasonChaffCooked')
pins={}
for label in archives:
    record=read(run/'archives'/label/'receipt.json'); directory=Path(record['archive']); meta=read(directory/'Quick.json')
    hashes={name:sha(directory/name) for name in record['files']}
    assert hashes==record['files'],label
    pins[label]={'tick':meta['Turn'],'zone':meta['ActiveZoneID'],'files':hashes}
assert receipt('seasonal-one-toasted-grain')['pack']==receipt('seasonal-chaff-fresh-continue')['pack']
state={'seed':65,'sourceCommit':'3221776f9c893cece008fc6ac643a070c8e747a1',
       'gameplayRuntimeCommit':'2e98519f42372a0e6a6b5074ab4cf5061aadf080',
       'weather':receipt('seasonal-allotment-weather'),'rest':[stage(name) for name in rest],
       'stages':{name:stage(name) for name in stages},'archives':pins,
       'fieldDetails': {name:[row for row in receipt(name)['rows'] if any(text in row['Display'].lower() for text in fragments)]
                        for name,fragments in (('seasonal-dry-frame-quote',['winnow']),('seasonal-exact-chaff-fuel-quote',['chaff','timber']))},
       'preservation':read(run/'guard-after.json'),'editorState':receipt('season-chaff-fresh-close-environment'),
       'archiveRoot':str(run/'archives')}
out.mkdir(parents=True,exist_ok=True)
for current,desired in (('chaff-01-gatherable-stand','01-ready-knotflax'),('chaff-02-fair-frame','02-frame-keeps-chaff'),
                        ('chaff-03-fuel-alternatives','03-chaff-fuel-quote'),('chaff-04-toast-with-timber-saved','04-meal-made')):
    shutil.copyfile(run/'screens'/f'{current}.png',out/f'{desired}.png')
(out/'observations.json').write_text(json.dumps(state,ensure_ascii=False,indent=2)+'\n')
