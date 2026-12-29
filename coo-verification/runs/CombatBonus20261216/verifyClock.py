from proofs import *
def obs(j,tag):
 base=r/j
 lines=(base/(tag+'.clock')).read_text().splitlines()
 x=dict(a.split('=',1) for a in lines[0].split()[1:])
 txt=(base/(tag+'.txt')).read_text()
 return x,[l.split()[1:4] for l in lines[1:]],txt
def check(j,a,b,cost,player,snakes=1):
 old,prev,left=obs(j,a)
 new,events,right=obs(j,b)
 assert events[:len(prev)]==prev,(j,b,'base')
 delta=events[len(prev):]
 hero=[p[2] for p in delta if p[1]=='hero']
 assert hero==player,(j,b,hero)
 assert int(new['tick'])-int(old['tick'])==cost,(j,b,new)
 for suffix in '01':
  acts=[p[2] for p in delta if p[1]=='urqu:-1:s'+suffix]
  assert [a for a in acts if a!='ActionBlocked']==['Begin','End']*snakes and acts.count('ActionBlocked')<=snakes,(j,b,acts)
 if player[0]=='Begin' and 'ActionBlocked' in player:
  assert new['at']==old['at'],(j,b,new['at'])
  if new['cold']: assert abs(float(old['cold'])-float(new['cold'])-.105)<.0001
 assert new['input']==new['current']=='True' and new['energy']=='1000'
 print(j,b,old['tick'],new['tick'],new['at'],new['hp'],new['cold'],hero,'both x',snakes)
def same(j,a,k):
 x,_,s=obs(j,a);y,_,t=obs(k,'start')
 assert x==y,(x,y)
 assert frame(s)==frame(t),(j,k,'frame')
 assert sorted(s.splitlines()[3:7])==sorted(t.splitlines()[3:7]),(j,k,'effects or ground')
 if k.startswith('re-'):assert compare(j+'-save')==compare(k+'-resaved')
 print('continue',j,k,x['tick'],x['hp'],x['cold'])
blocked=['Begin','ActionBlocked','End'];normal=['End','Begin']
check('first','0-step','2-wait',20,['End']+blocked,2)
check('loaded','start','0-south',20,['End']+blocked,2)
check('new-step','start','0-step',20,['End']+blocked,2)
check('new-step','0-step','2-wait',10,blocked)
check('new-normal','start','0-south',10,normal)
check('new-normal','0-south','1-wait',10,normal)
for name,action in [('wait','wait'),('south','south'),('controller','pad'),('padwait','rt')]:
 j='new-'+name
 same('first','0-step',j)
 check(j,'start','0-'+action,10,blocked)
 same(j,'0-'+action,'re-'+name)
 check('re-'+name,'start','0-'+('stay' if name=='south' else action),10,blocked)
same('new-step','0-step','re-step')
check('re-step','start','0-south',10,blocked)
same('new-normal','1-wait','re-normal')
check('re-normal','start','0-wait',10,normal)
j='quiet-end';prev='0-isolate'
for i in range(1,9):
 nxt=str(i)+'-'+('wait' if i<8 else 'south')
 check(j,prev,nxt,10,blocked+(['Begin'] if i==8 else []),0)
 prev=nxt
assert obs(j,prev)[0]['blocked']=='False'
check(j,prev,'9-south',10,normal,0)
assert obs(j,'9-south')[0]['at']!=obs(j,prev)[0]['at']
