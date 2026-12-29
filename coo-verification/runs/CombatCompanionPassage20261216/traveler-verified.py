from replay import *
import hashlib,shutil
def state(s):
 a={};sys.argv=['',str(s)];exec((r/'walk.py').read_text().split('from collections import deque')[0],a)
 pid=a['pid'];f=a['field_ref'];e=a['entries']
 return {'tick':a['metadata']['Turn'],'zone':a['metadata']['ActiveZoneID'],'hp':a['metadata']['HPSummary'],'cell':a['cells'][pid],'drams':f(a['player'],'Drams'),'worn':sorted((i,bp) for i,bp,b in e.values() if f(b,'Equipped')==pid),'inventory':sorted((i,bp,f(b,'StackCount') or 1) for i,bp,b in e.values() if f(b,'InInventory')==pid),'tempered':sorted((i,bp,f(b,'TemperCount'),[x for x in ['Electrified','Poison','Wet'] if x.encode() in b]) for i,bp,b in e.values() if bp in ('ShortSword','Spear') and (f(b,'TemperCount') or 0)>0)}

original=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
finger=json.loads((r/'production-before.json').read_text())
assert all(hashlib.sha256((original/k).read_bytes()).hexdigest()==v for k,v in finger.items())
slot=(r/'verified-traveler-traveler-copy'/original.name);slot.mkdir(parents=True)
for k in finger:shutil.copy2(original/k,slot/k)
start('verified-traveler-savecheck','verified-traveler-traveler-copy');n.step('verified-traveler-savecheck','tap F5;wait 0.42;quit');n.cmd(r/'play.py','archive','verified-traveler-traveler-resaved')
before=state(r/'verified-traveler-traveler-copy');after=state(r/'verified-traveler-traveler-resaved');assert before==after
assert all(hashlib.sha256((original/k).read_bytes()).hexdigest()==v for k,v in finger.items())
(r/'verified-traveler-save-compatibility.json').write_text(json.dumps(after,indent=2)+'\n')
print('Verified original save',after['tick'],after['hp'],len(after['inventory']),after['tempered'])
