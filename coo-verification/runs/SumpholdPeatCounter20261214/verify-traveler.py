import sys,subprocess,json,hashlib,shutil
from pathlib import Path
r=Path(__file__).resolve().parent;finger=json.loads((r/'production-before.json').read_text())
owner=finger['slot']; trial='c6079358f8fc4e4d83fd8416612932e3'
target=Path.home()/'Library/Application Support/CavesOfOooPlaytests/Sumphold Peat Counter/Saves'
assert set(p.name for p in target.iterdir())<={trial,'.DS_Store'}
(target/trial).rename(r/'final-trial-slot')
driver=r/'traveler-keys.py';driver.write_text((r/'play.py').read_text().replace(trial,owner))
def run(*args):return subprocess.check_output([sys.executable,str(driver),*args],text=True)
def state(s):
 a={};sys.argv=['',str(s)];exec((r/'walk.py').read_text().split('from collections import deque')[0],a)
 pid=a['pid'];f=a['field_ref'];e=a['entries']
 return {'tick':a['metadata']['Turn'],'zone':a['metadata']['ActiveZoneID'],'hp':a['metadata']['HPSummary'],'cell':a['cells'][pid],'drams':f(a['player'],'Drams'),'inventory':sorted((i,bp,f(b,'StackCount') or 1) for i,bp,b in e.values() if f(b,'InInventory')==pid),'tempered':sorted((i,bp,f(b,'TemperCount'),[x for x in ['Electrified','Poison','Wet'] if x.encode() in b]) for i,bp,b in e.values() if bp in ('ShortSword','Spear') and (f(b,'TemperCount') or 0)>0)}
run('start','current-traveler','traveler-source');print(run('keys','current-traveler','wait 0.65;tap C;wait 1.2')[:210],flush=True)
run('keys','current-traveler','tap F5;wait 0.5;quit');run('archive','traveler-resaved')
before=state(r/'traveler-source');after=state(r/'traveler-resaved');assert before==after,(before,after)
original=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves'/owner
assert all(hashlib.sha256((original/k).read_bytes()).hexdigest()==v for k,v in finger['files'].items())
(r/'traveler-result.json').write_text(json.dumps(after,indent=2)+'\n');print('Verified',len(after['inventory']),'items',after['tick'],after['zone'],after['hp'],after['drams'],flush=True)
