from pathlib import Path
import json,subprocess,sys,hashlib,shutil,xml.etree.ElementTree as E
r=Path(__file__).resolve().parent;repo=Path('/Users/steven/caves-of-ooo');out=repo/'Docs/Verification/MachineSystems/SeamleafHarvestTrade20261213';out.mkdir(exist_ok=True)
observations={}
for name in ['seamleaf-start','loose-sprig','earned-at-sella','sold-reloaded','purchased-flask','earned-tonic','beside-hurt-arcanist','splash-persisted','safe-with-brew','wait-control','safe-drink-persisted','rebottled-persisted','examined-brew','reader-drink-persisted']:
 s=json.loads(subprocess.check_output([sys.executable,str(r/'read-sprig.py'),str(r/name)]))
 observations[name]={k:s[k] for k in ['tick','zone','playerCell','hp','purses']}
 observations[name]['goods']={k:v for k,v in s['items'].items() if v['heldBy']=='pack' or v['blueprint']=='SeamleafSprig' or k in ('9249','9250')}
 observations[name]['saveSHA256']=hashlib.sha256(next((r/name).glob('*/Quick.sav.gz')).read_bytes()).hexdigest()
assert observations['wait-control']['hp']=='6/40' and observations['safe-drink-persisted']['hp']=='12/40'
assert observations['splash-persisted']['goods'].get('9283') is None and observations['rebottled-persisted']['goods']['14714']['recordsTonicFlask']
for old,new in [('seamleaf-gather/ripe-sprig','harvest'),('raw-sprig-sale/sell-one-sprig','sale'),('splash-return/after-splash','patient'),('bottle-reader/keep-or-break','tonic')]:
 if (r/(old+'.png')).is_file():shutil.copyfile(r/(old+'.png'),out/(new+'.png'))
tests={}
for name in ['sprig-delivery','reader-red-exact','sprig-final-red','sprig-final']:
 p=r/(name+'.xml')
 if p.exists():
  x=E.parse(p).getroot();tests[name]={k:x.get(k) for k in ('total','passed','failed','skipped')}
(out/'observations.json').write_text(json.dumps({'run':str(r),'checkpoints':observations,'native':tests},indent=2)+'\n')
