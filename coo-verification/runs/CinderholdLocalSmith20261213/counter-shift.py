from pathlib import Path
import subprocess,json,sys,re
r=Path(__file__).resolve().parent; tag=sys.argv[1]
moss='c6079358f8fc4e4d83fd8416612932e3';ore='50e670c30b6d48feb82756df64bd1cbc'
t=Path.home()/'Library/Application Support/CavesOfOooPlaytests/Cinderhold Smith Shift/Saves'
driver=r/'moss-player.py';driver.write_text((r/'play.py').read_text().replace(ore,moss))
source=r.parent/'CinderholdFireMoss20261130/sold'
def call(*args):return subprocess.check_output([sys.executable,str(driver),*args],text=True)
def keys(w,s):return call('keys',w,s)
def start(w,src):
 call('start',w,str(src));st=keys(w,'wait 0.55;tap C;wait 1.2');assert 'input=Normal' in st and 'hp=42 drams=12' in st
def archive(w,n):keys(w,'tap F5;wait 0.35');call('archive',n)
def read(src):
 a={};sys.argv=['',str(src)];exec((r/'stock.py').read_text().split('def held')[0],a)
 player_key,(_,_,player)=next((k,v) for k,v in a['entries'].items() if k in a['cells'] and v[1]=='Player');a.update(actor=player_key,player_at=a['cells'][player_key],player=player)
 p=a['player'];s=a['smith'];e=a['entries'];f=a['field_ref'];b=a['body'];m=a['metadata'];rows=[]
 for k,(i,bp,bb) in e.items():
  if bp in ('FireMoss','LongSword','FrostLichen','SparkRoot','ChoirIron') and f(bb,'InInventory') in (s,a['actor']):
   rows.append([i,bp,e[f(bb,'InInventory')][0],f(bb,'StackCount') or 1,f(bb,'TemperCount') or 0,b'Burning' in bb])
 return dict(tick=m['Turn'],generation=f(b,'Generation'),last=f(b,'LastSpecialTick'),smith=a['sid'],smithCell=a['cells'][s],playerCell=a['player_at'],sitting=b'SittingEffect' in b,rows=sorted(rows),money=f(p,'Drams'),heldSchedule=f(b,'NextCollectionTick') or 0)
def capture(w,name):
 archive(w,name);data=read(r/name);evidence[name]=data;return data
if __name__=='__main__':
 assert set(p.name for p in t.iterdir())<={ore,'.DS_Store'} and not (r/(tag+'-ore-slot')).exists()
 if (t/ore).exists():(t/ore).rename(r/(tag+'-ore-slot'))
 evidence={'start':read(source)}
 w=tag+'-moss-shift';start(w,source)
 keys(w,'rep 7 Period;wait 0.3');before=capture(w,tag+'-standing-before')
 assert before['tick']==7500 and before['generation']==0,before
 keys(w,'tap Period;wait 0.3');last=capture(w,tag+'-standing-due');print(last,flush=True)
 latest=tag+'-standing-due'
 if tag!='prior':
  for n in (1,3,5,10):
   if last['generation']:break
   keys(w,f'rep {n} Period;wait 0.3');latest=tag+'-idle-'+str(n);last=capture(w,latest);print(last,flush=True)
 keys(w,'labels standing-at-work');keys(w,'quit')
 w=tag+'-standing-continue';start(w,r/latest)
 after=capture(w,tag+'-standing-reopened')
 print('fresh Continue',after,flush=True)
 if tag!='prior' and after['generation']:
  keys(w,'tap C;tap A;tap C;wait 2.3;tap C;wait 0.4;labels counter-stock')
  state=(r/w/'state.txt').read_text();assert 'input=TradeOpen' in state,state[:400]
  assert 'flame-quenched long sword' in state.lower(),state[-3000:]
  keys(w,'tap Escape;wait 0.3')
  evidence['after-open']=capture(w,tag+'-inspected-stock')
 keys(w,'quit')
 (t/moss).rename(r/(tag+'-moss-slot'))
 if (r/(tag+'-ore-slot')).exists():(r/(tag+'-ore-slot')).rename(t/ore)
 (r/(tag+'-moss.json')).write_text(json.dumps(evidence,indent=2)+'\n')
