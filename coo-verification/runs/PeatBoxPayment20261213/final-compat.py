from pathlib import Path
import sys,subprocess,json
r=Path(__file__).resolve().parent
own='d7b0103b7d1e435eb34962bece31b0bb';test='c6079358f8fc4e4d83fd8416612932e3'
home=Path.home()
target=home/'Library/Application Support/CavesOfOooPlaytests/Peat Box Payment/Saves'
backup=home/'Documents/Caves of Ooo Save Backups/2026-12-13 185058 - Current Traveler'
post=r.parent/'LedgerSecondPatch20261213/traveler-compat/saved-temper'
def summary(src):
 a={};sys.argv=['',str(src)];exec((r/'walk.py').read_text().split('from collections import deque')[0],a)
 e=a['entries'];f=a['field_ref'];p=a['pid'];m=a['metadata'];sword=next(b for i,bp,b in e.values() if i=='2075' and bp=='ShortSword')
 return {'tick':m['Turn'],'zone':m['ActiveZoneID'],'version':m['SaveVersion'],'cell':a['cells'][p],'hp':m['HPSummary'],'money':f(a['player'],'Drams'),'items':sorted((i,bp,f(b,'StackCount') or 1) for i,bp,b in e.values() if f(b,'InInventory')==p),'temper':f(sword,'TemperCount') or 0,'effects':[v for v in ('Electrified','Poison','Wet') if v.encode() in sword]}
driver=r/'traveler.py';driver.write_text((r/'play.py').read_text().replace(test,own))
assert (backup/own/'Quick.sav.gz').is_file() and (post/own/'Quick.json').is_file()
assert {p.name for p in target.iterdir()}<={test,'.DS_Store'} and not (r/'saved-field-slot-final').exists()
(target/test).rename(r/'saved-field-slot-final')
def call(*a):return subprocess.check_output([sys.executable,str(driver),*a],text=True)
result={}
for tag,src in [('pre-forge',backup),('post-quench',post)]:
 call('start','final-compat-'+tag,str(src));st=call('keys','final-compat-'+tag,'wait 0.65;tap C;wait 1.2');assert 'input=Normal' in st and 'hp=43 drams=496' in st
 call('keys','final-compat-'+tag,'tap F5;wait 0.45;quit');dest='final-resaved-'+tag;call('archive',dest)
 a=summary(src);assert a==summary(r/dest);result[tag]={k:v for k,v in a.items() if k!='items'};result[tag]['packEntryCount']=len(a['items']);print(result[tag],flush=True)
(target/own).rename(r/'private-traveler-exact-final-slot')
(r/'saved-field-slot-final').rename(target/test)
(r/'final-traveler.json').write_text(json.dumps(result,indent=2)+'\n')
