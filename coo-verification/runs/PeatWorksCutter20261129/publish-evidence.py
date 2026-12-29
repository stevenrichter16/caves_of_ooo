from pathlib import Path
import hashlib,json,shutil
run=Path('/Users/steven/coo-verification/runs/PeatWorksCutter20261129')
repo=Path('/Users/steven/caves-of-ooo')
results=run.parent.parent/'results'
docs=repo/'Docs/Verification/MachineSystems/PeatWorksCutter20261129'

def value(stem):
    path=run/(stem+'.json')
    return json.loads(path.read_text())['data']['result']

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def arc(label):
    receipt=json.loads((run/'archives'/label/'receipt.json').read_text())
    saved=Path(receipt['archive'])
    assert all(sha(saved/path)==digest for path,digest in receipt['files'].items())
    return {'turn':json.loads((saved/'Quick.json').read_text())['Turn'],'archive':str(saved),'sha256':receipt['files']}

def route(stem):
    raw=value(stem)
    raw['pools']=[p for p in raw['pools'] if p['x'] in (52,53,54) and p['y'] in (2,3)]
    return raw

birth=route('cutter-as-generated')
seen=route('cutter-ordinary-visit')
restored=route('visit-after-continue')
keys=('tick','actor','name','rig','x','y','at','hp','load','capacity','ready','pools')
assert all(seen[k]==restored[k] for k in keys)
screenshot='01-ressa-and-the-repair-bill.png'
shutil.copyfile(run/'screens'/screenshot,docs/screenshot)
report={'site':'Peat Works','seed':65,'editor':'Unity 6000.3.4f1 on Apple M5','firstArrival':birth,
        'examined':value('cutter-examine'),'visit':seen,'visitReload':restored,'nativeVisitSave':arc('VisitorSeen'),
        'scope':'One new native visitor and exact compatibility read. Route checks invoke the existing carrier’s route helper in the loaded game.',
        'setupControls':value('supplied-route-tools'),'blocked':route('cutter-route-before-pumping'),
        'repeatAt3600':route('cutter-route-intact-recheck-1'),
        'exploratoryDryRead':{'outward':28,'inward':28,'independentlyObserved':True,'archiveRetained':False},
        'crossingWalkCutoff':value('first-crossing-walk-health-cutoff'),
        'drainedComparison':'open',
        'tests':{'red':{'pass':5,'fail':1,'sha256':sha(results/'peat_works_cutter_site_red_20261129.xml')},
                 'focused':{'pass':205,'fail':0,'sha256':sha(results/'peat_works_cutter_site_final_20261129.xml')}},
        'fileGuards':json.loads((run/'guard-after.json').read_text()), 'preferences':json.loads((run/'preference-restoration.json').read_text()),
        'screenshots':{screenshot:sha(docs/screenshot)}}
if (run/'cutter-route-after-pumping.json').exists(): report['drained']=route('cutter-route-after-pumping')
if (run/'archives/CutterAtPeat/receipt.json').exists(): report['routeSave']=arc('CutterAtPeat')
if (run/'cutter-after-continue.json').exists(): report['routeReload']=route('cutter-after-continue')
assert all(not item['changed'] for item in report['fileGuards'].values())
(docs/'observations.json').write_text(json.dumps(report,indent=2)+'\n')
