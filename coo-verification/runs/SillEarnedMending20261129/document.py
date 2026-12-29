from pathlib import Path
import hashlib
import json
import shutil
import xml.etree.ElementTree as ET

run=Path(__file__).parent
out=Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/SillEarnedMending20261129')
def load(name):
    return json.loads((run/(name+'.json')).read_text())
def native(name):
    return load(name)['data']['result']
def suite(name):
    root=ET.parse(run.parent.parent/'results'/(name+'.xml')).getroot()
    return {**{k:int(root.attrib[k]) for k in ('total','passed','failed','skipped')},
        'failureNames':[case.attrib['name'] for case in root.iter('test-case') if case.attrib['result']=='Failed']}
def quote(name):
    return [row for row in native(name)['rows'] if row['Command'].startswith('TreatPatient|')]
def state(name):
    value=native(name)
    return {k:v for k,v in value.items() if k not in ('targets',)} | {
        'patient':next((owner for owner in value['targets'] if owner['ID']=='10070'),None)}
archive_names=('TwoMendleaf','MendleafAtSill','EarnedMending','EarnedMendingAtKesset','TreatedKesset')
archives={}
for folder in archive_names:
    record=json.loads((run/'archives'/folder/'receipt.json').read_text())
    assert all(hashlib.sha256((Path(record['archive'])/name).read_bytes()).hexdigest()==expected for name,expected in record['files'].items())
    archives[folder]=record
before=state('aid-continue-before')
assert before==state('aid-before-exchange')
after=state('aid-committed')
assert after==state('aid-fresh-continue')
assert after['patient']['hp']-before['patient']['hp']==7
end=suite('sill-brewed-aid-release-20261129')
assert end['failed']==0 and end['passed']==419, end
for name in ('01-harvest-mendleaf.png','02-concentrate-mendleaf.png','04-earned-aid-choice.png','05-kesset-treated.png'):
    shutil.copyfile(run/'screens'/name,out/name)
(out/'observations.json').write_text(json.dumps({
    'gameSeed':65,'editor':'Unity 6000.3.4f1','plant':'7130','still':'9990',
    'ordinaryHarvest':state('after-mendleaf-1'),'arrivedAtStill':state('mendleaf-at-still'),
    'concentrated':state('concentrate-paid'),'brewed':state('mending-paid'),
    'oldMenu':quote('earned-dose-old-menu'),'newMenu':quote('aid-ready-menu'),
    'woundReader':native('aid-wounded-reader')['lines'],
    'beforeReadAndAction':before,'afterActionAndFreshContinue':after,'saveReceipts':archives,
    'nativeTestsBefore':suite('sill-brewed-aid-red-final-20261129'),'nativeTestsAfter':end,
    'preservation':{**load('guard-after'),'preferences':load('preference-restoration')},
},indent=2,ensure_ascii=False)+'\n')
