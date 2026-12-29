from pathlib import Path
import hashlib
import json
import shutil
import xml.etree.ElementTree as ET

run=Path(__file__).resolve().parent
repo=Path('/Users/steven/caves-of-ooo')
output=repo/'Docs/Verification/MachineSystems/TwoFieldSitePreviews20261129'
results=run.parent.parent/'results'
names=['01-causeway-forecast','02-causeway-covered','03-causeway-exposed','04-stump-coverage']

def data(name):
    return json.loads((run/(name+'.json')).read_text())['data']['result']

def select(items, keys):
    return {k:items[k] for k in keys}

def branch(name):
    final=data(name+'-final')
    menu=data(name+'-menu')
    examine=data(name+'-reader')
    record={
        **select(final,['zone','x','y','tick','hp','xp','lastClaim']),
        'world_menu':menu['status'],
        'examine':examine['sections'][0]['Text'],
        'entities':[
            select(entity, ['ID','BlueprintName','x','y','visible','hp','draw','volume','reserved','spent','attacked','stopped','guard','cause','contents'])
            for entity in final['local']
            if entity['ID'] in {'17257','15194','15195','18104','71584','71585'}
        ],
    }
    if name in ('cover','exposed'):
        candidate=[r for r in data(name+'-forecast')['rows'] if r['Command'].startswith('AssignFieldGuard|')][0]
        initial=data(name+'-initial')
        forecast=data(name+'-before-assignment')
        record['initial_tick']=initial['tick']
        record['forecast_tick']=forecast['tick']
        record['forecast']=candidate['Hint']
        record['frame_before_confirm']=next(x for x in forecast['local'] if x['ID']=='15194')['guard']
    return record

def test_counts(name):
    root=ET.parse(results/(name+'.xml')).getroot()
    return {key:int(root.get(key)) for key in ['total','passed','failed','skipped']}

def pinned_receipt(path):
    data=json.loads(path.read_text())
    for filename,want in data['files'].items():
        assert hashlib.sha256((Path(data['archive'])/filename).read_bytes()).hexdigest()==want
    return {'archive':data['archive'],'files':data['files']}

output.mkdir(parents=True,exist_ok=True)
manifest={
    'seed':65,
    'records':{name:branch(name) for name in ('cover','exposed','fresh','stump')},
    'red':test_counts('field-site-coverage-dual-red-20261129'),
    'green':test_counts('field-site-coverage-dual-exact-20261129'),
    'archives':{
        'causeway_source':pinned_receipt(run.parent/'CausewayMawReaction20261129'/'archives/ControlledAtBank/receipt.json'),
        'stump_source':pinned_receipt(run.parent/'FieldGuardAssign20261129'/'archives/GuardAssigned/receipt.json'),
        'native_f5':pinned_receipt(run/'archives/CoverAssigned/receipt.json'),
    },
    'restoration':json.loads((run/'guard-after.json').read_text()),
    'preferences':json.loads((run/'preference-restoration.json').read_text()),
    'frames':{},
}
for name in names:
    png=run/'screens'/(name+'.png')
    target=output/png.name
    shutil.copyfile(png,target)
    manifest['frames'][png.name]=hashlib.sha256(png.read_bytes()).hexdigest()
(output/'observations.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False)+'\n')
