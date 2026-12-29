from pathlib import Path
import hashlib, json, shutil, xml.etree.ElementTree as ET
run=Path(__file__).resolve().parent
folder=Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/FieldPickupDraft20261129')
folder.mkdir(parents=True,exist_ok=True)

def data(label):
    return json.loads((run/f'{label}.json').read_text())['data']['result']

box=data('one-supplied-box')['ID']
def field(label):
    stage=data(label)
    return {
        **{k:stage[k] for k in ('zone','tick','x','y','hp','xp','lastClaim')},
        'fixtures':[
            {k:e[k] for k in ('ID','BlueprintName','x','y','hp','volume','guard','draw','reserved','attacked','contents','plan')}
            for e in stage['local'] if e['ID'] in {box,'15194','15195','17257'}
        ],
        'stock_or_box_in_pack':[e for e in stage['pack'] if e['ID'] in {box,'10241'}],
    }

def archive_info(path):
    receipt=json.loads(path.read_text())
    for name, digest in receipt['files'].items():
        assert hashlib.sha256((Path(receipt['archive'])/name).read_bytes()).hexdigest()==digest
    return {'archive':receipt['archive'],'files':receipt['files']}

def counts(filename):
    result=ET.parse(run.parent.parent/'results'/(filename+'.xml')).getroot()
    return {k:int(result.get(k)) for k in ('total','passed','failed','skipped')}

screens={}
for name in ('01-plan-pickup','02-draft-roles','03-restored-draft','04-storage-moved'):
    png=run/'screens'/(name+'.png')
    shutil.copyfile(png,folder/png.name)
    screens[png.name]=hashlib.sha256(png.read_bytes()).hexdigest()
labels=('starting','ordinary-approach','returned-to-loading','box-standing','planned-state','stocked-by-normal-action',
        'restored','took-up-stocked-box','cleared')
assert data('planned-state')['tick']==data('box-standing')['tick']==5650
assert data('stocked-by-normal-action')['tick']==data('restored')['tick']==5650
assert data('cleared')['tick']==data('took-up-stocked-box')['tick']
records={
    'controlled_box':box,'earned_stock':'10241','seed':65,
    'states': {label:field(label) for label in labels},
    'draft_menu': data('planned-menu')['status'],
    'restored_draft_menu': data('restored-menu')['status'],
    'invalid_placement_menu': data('invalid-placement-menu')['status'],
    'tests':{
        'red':counts('field-pickup-plan-red-20261129'),
        'exact':counts('field-pickup-plan-exact-20261129'),
    },
    'archives':{
        'source':archive_info(run.parent/'TwoFieldSitePreviews20261129/archives/CoverAssigned/receipt.json'),
        'native_f5':archive_info(run/'archives/PlannedAndStocked/receipt.json'),
    },
    'preferences':json.loads((run/'preference-restoration.json').read_text()),
    'preservation':json.loads((run/'guard-after.json').read_text()),
    'screens':screens,
}
(folder/'observations.json').write_text(json.dumps(records,indent=2,ensure_ascii=False)+'\n')
