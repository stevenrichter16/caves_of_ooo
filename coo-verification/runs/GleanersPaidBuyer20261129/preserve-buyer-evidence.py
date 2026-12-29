from pathlib import Path
import gzip,hashlib,json,shutil
from xml.etree import ElementTree as ET
run=Path(__file__).resolve().parent
out=Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/GleanersPaidBuyer20261129')
results=run.parent.parent/'results'

def read(name):
    data=json.loads((run/f'{name}.json').read_text()); return data.get('data',{}).get('result',data)

def sha(file): return hashlib.sha256(file.read_bytes()).hexdigest()

native={}
for label,name in [('oldRuntime','gleaners-buyer-red-20261129'),('beforeReturnFix','gleaners-buyer-return-red-20261129'),('final','gleaners-buyer-delivery-final-20261129')]:
    xml=results/f'{name}.xml'; root=ET.parse(xml).getroot()
    native[label]={'xml':xml.name,'sha256':sha(xml),'counts':{k:int(root.get(k)) for k in ('total','passed','failed','skipped')},
        'purchaseCases':{t.get('name'):t.get('result') for t in root.findall('.//test-suite[@name="GleanersClayBuyerTests"]//test-case')}}
assert native['oldRuntime']['counts']['failed']==5 and native['beforeReturnFix']['counts']['failed']==1
assert native['final']['counts']['failed']==0 and len(native['final']['purchaseCases'])==8

stages=('buyer-initial','player-packed-sale-box','intact-booked','intact-outbound-01','intact-outbound-02','intact-outbound-07','intact-paid',
        'intact-return-04','before-steward-recovery-fix','displacement-fresh-continue','steward-recovery-01','steward-recovery-03',
        'exact-two-clay-released','ordinary-repaired-well','fresh-continued-repair','actual-water-after-continue')
observations={k:read(k) for k in stages}
a=observations['ordinary-repaired-well'];b=observations['fresh-continued-repair']
assert all(a[k]==b[k] for k in ('drams','phase','Payout','wellReady','stock','cargo','box','holder','contained','publicPhase'))
assert a['wellReady'] and a['drams']==59 and a['Payout']==0 and a['phase']=='Released'
archive={}
for f in sorted((run/'archives').glob('*/receipt.json')):
    receipt=json.loads(f.read_text()); folder=Path(receipt['archive']); hashes=receipt['files']
    assert all(sha(folder/name)==checksum for name,checksum in hashes.items())
    for name in hashes:
        if '.gz' in name:
            with gzip.open(folder/name,'rb') as g:
                while g.read(1024*1024): pass
    archive[f.parent.name]={'game':receipt['game'],'files':hashes}
images={}
for prefix in ('01-funded-quote','02-payment-at-pickup','03-steward-back-at-well','04-water-at-the-restored-well'):
    f=run/'screens'/f'{prefix}.png';t=out/f.name;shutil.copyfile(f,t);images[t.name]=sha(t)
controls={'exactHostileDeparture':read('exact-hostile-departure')}
if (run/'open-branch-summary.json').is_file():
    controls['wallOnlyContrast']=read('exact-crossing-opened'); controls['openBranch']=read('open-branch-summary')
else:
    controls['openBranchStatus']='A stand-in path probe is recorded separately. This receipt establishes only the intact walk.'
proof={'base':'c99faa67489dcecb78cb79ec8ee4129f366ebc34','seed':65,'engine':'Unity 6000.3.4f1','host':'Apple Silicon Editor',
       'staging':read('stage-buyer'),'observations':observations,'controls':controls,'menuReceipts':{k:read(k) for k in ('purchase-quote','take-payment-menu','release-two-menu','repair-well-menu','fresh-well-actions')},
       'testResults':native,'archives':archive,'screenshots':images,'normalEnvironment':{'final':read('final-environment'),'guard':read('guard-after'),'preferences':read('preference-restoration')}}
(out/'observations.json').write_text(json.dumps(proof,indent=2,ensure_ascii=False)+'\n')
