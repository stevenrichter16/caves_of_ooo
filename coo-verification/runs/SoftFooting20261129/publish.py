import gzip
import hashlib
import json
import shutil
import xml.etree.ElementTree as ET
from pathlib import Path

run = Path(__file__).resolve().parent
out = Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/SoftFooting20261129')
def read(name):
    data=json.loads((run/f'{name}.json').read_text())
    return data.get('data',{}).get('result',data)
def player(name):
    data=read(name)
    return {key:data[key] for key in ('x','y','turn','energy','hp','speed','underfoot','softCost') if key in data}

def freight(name):
    data=read(name)
    return {key:data[key] for key in ('tick','porter','worker','phase','energy','speed','held','Box','cargo',
                                     'Fare','purse','pay','shelf','shelfContents','workerHp','playerHp')}

native_cases = {}
for src, dst in [('red.xml','red.xml.gz'),('accepted-focused.xml','focused.xml.gz')]:
    xml=(run/src).read_bytes()
    (out/dst).write_bytes(gzip.compress(xml, mtime=0))
    tree=ET.fromstring(xml)
    native_cases[src]={k:int(tree.get(k)) for k in ('total','passed','failed','skipped')}
assert native_cases['accepted-focused.xml']['failed']==0 and native_cases['accepted-focused.xml']['passed']==205

baseline={name:player(name) for name in ('south-door-baseline','duckboard-baseline','bare-bank-baseline')}
site={name:player(name) for name in ('fresh-arrival','fresh-firm-bank','fresh-duckboard','fresh-approach',
                                   'fresh-soft-step','fresh-continue','fresh-leaves-soft')}
assert site['fresh-soft-step']==site['fresh-continue']
assert site['fresh-soft-step']['turn']-site['fresh-approach']['turn']==15
assert site['fresh-duckboard']['turn']-site['fresh-firm-bank']['turn']==10
assert site['fresh-leaves-soft']['turn']-site['fresh-continue']['turn']==10

loaded={name:freight(name) for name in ('firm-carrying','firm-delivery','soft-carrying','soft-walk-1',
                                      'soft-fresh-continue','soft-delivery')}
assert loaded['soft-walk-1']==loaded['soft-fresh-continue']
assert loaded['firm-delivery']['tick']==1300 and loaded['soft-delivery']['tick']==1310
assert loaded['firm-delivery']['cargo']==loaded['soft-delivery']['cargo']
assert loaded['firm-delivery']['pay']==loaded['soft-delivery']['pay']==7
assert loaded['firm-carrying']['energy']==1000 and loaded['soft-carrying']['energy']==500

screens={}
for label in ('01-soft-peat-and-firm-alternative','02-porter-estimate-with-soft-ground','03-soft-peat-examine'):
    path=max((run/'screens').glob(label+'*.png'),key=lambda f:f.stat().st_mtime_ns)
    dest=out/f'{label}.png'
    shutil.copyfile(path,dest)
    screens[dest.name]=hashlib.sha256(dest.read_bytes()).hexdigest()
receipt = {
    'freshPeatWorks': site, 'priorPeatWorks':baseline, 'examine':read('peat-examine'),
    'controlledGleanersSurfacesSupplied':read('soft-supplied'),
    'loadedFreight':loaded, 'firmQuote':read('firm-quote'), 'softQuote':read('soft-quote'),
    'unityEditMode':native_cases, 'screenshotPins':screens,
    'preservation':read('guard-after'),
    'knownPreviousModelGap':'Unmodeled AbandonedFieldWorkRig and PeatWorksStillCase in broader Sodden model coverage.',
}
(out/'observations.json').write_text(json.dumps(receipt,indent=2)+'\n')
print({'fresh':site['fresh-soft-step'],'continued':site['fresh-continue'],
       'firm and soft delivery':[loaded['firm-delivery']['tick'],loaded['soft-delivery']['tick']],
       'checks':native_cases})
