from reply import *
import json,struct
def report(source):
 a=read(r/source); f=a['field_ref']; p=a['pid']
 def stat(b,name):
  k=a['string'](name)*2;idx=b.find(k)
  assert idx>=0,name
  return struct.unpack_from('<i',b,idx+len(k)+2)[0]
 x={'tick':a['metadata']['Turn'],'hp':a['metadata']['HPSummary'],'xp':stat(a['player'],'Experience'),'cell':a['cells'][p],'drams':f(a['player'],'Drams'),'bag':sorted((i,bp,f(b,'StackCount') or 1,f(b,'Volume')) for _,(i,bp,b) in a['entries'].items() if f(b,'InInventory')==p),'flask':[(i,a['cells'].get(k),f(b,'Volume'),f(b,'InInventory')==p) for k,(i,bp,b) in a['entries'].items() if i=='9873'],'snakes':sorted((i,a['cells'][k],stat(b,'Hitpoints')) for k,(i,bp,b) in a['entries'].items() if bp=='SariSnake' and k in a['cells'])}
 return x
out={}
for w,source in [('fresh-wait',near),('fresh-point',near),('fresh-flask',near),('fresh-solowait',single),('direct-1','../CombatAim20261216/proof-after')]+[('last'+str(i),'../CombatDamage20261216/low-foe-after1') for i in (1,2,3)]:
 a=report(source); b=report(w+'-save'); c=report(w+'-again-save')
 assert b==c and a['tick']+10==b['tick'] and a['cell']==b['cell'] and a['drams']==b['drams'],(w,b,c)
 assert a['xp']+(21 if w in ('fresh-point','direct-1') or w.startswith('last') else 0)==b['xp'],(w,a['xp'],b['xp'])
 assert len(b['flask'])==1 and a['flask'][0][2]==b['flask'][0][2]
 assert [row for row in a['bag'] if row[0]!='9873']==[row for row in b['bag'] if row[0]!='9873']
 print(w,b['tick'],b['hp'],b['xp'],b['snakes'],b['flask'])
 out[w]=dict(start=a,after=b,continued=c)
(r/'matched.json').write_text(json.dumps(out,indent=2))
