from pathlib import Path
import json,shutil,hashlib
run=Path(__file__).resolve().parent
repo=Path('/Users/steven/caves-of-ooo')
report=repo/'Docs/Verification/MachineSystems/PeatWorksPaidClay20261129'

def read(name):
    data=json.loads((run/(name+'.json')).read_text())
    return data.get('data',{}).get('result',data)

baked=read('clay-from-original-mire-at-shed')
stocked=read('stored-exact-clay')
waiting=read('actual-occupied-landing-wait')
continued=read('native-continue-while-blocked')
payout=read('native-exact-payout')
handed=read('handed-exact-two-measures')
fixed=read('same-rig-restored')
resumed=read('fresh-continue-after-rig-repair')
assert stocked['contents'][0]['ID']==waiting['order']['cargo']==handed['order']['cargo']
assert waiting['order']['Escrow']==16 and continued['order']==waiting['order']
assert payout['drams']==waiting['drams']+16 and fixed['rig']['repaired']
assert all(fixed[k]==resumed[k] for k in ('tick','player','buyer','contents','order','drams','rig','box','pack'))
summary={'nativeFixture':'Apple M5, Unity 6000.3.4f1 Editor, GameBootstrap',
         'nativeRemovals':read('isolated-four-original-pursuers'),'setupBox':read('tracked-empty-shed-box'),
         'world':{name:{key:obj[key] for key in ('tick','player','hp','drams','buyer','buyerHP','box','still','reserved','contents','plan','order','rig','nativeMire')}
                  for name,obj in [('baked',baked),('stocked',stocked),('waiting',waiting),('continued',continued),('payout',payout),('handed',handed),('fixed',fixed),('resumed',resumed)]},
         'oldSeedInput':read('landing-wildlife'),'beforeAfterGuards':read('guard-after'),
         'archives':{stage:json.loads((run/'archives'/stage/'receipt.json').read_text())['files'] for stage in ('KitRecovered','Stocked','Booked','Collected','Delivered','Repaired')},
         'screens':{},'nativeTests':{'firstRed':5,'terminalRed':1,'finalPassed':230}}
report.mkdir(parents=True,exist_ok=True)
for name in ('01-bake-clay-at-peat-works','02-book-exact-peat-works-clay','03-box-stays-while-landing-is-occupied','03-collect-clay-payment','04-repair-the-same-rig'):
    p=run/'screens'/(name+'.png');shutil.copyfile(p,report/p.name)
    summary['screens'][p.name]=hashlib.sha256(p.read_bytes()).hexdigest()
(report/'observations.json').write_text(json.dumps(summary,indent=2)+'\n')
print({k:[v['tick'],v['player'],v['buyer'],v['drams']] for k,v in summary['world'].items()})
