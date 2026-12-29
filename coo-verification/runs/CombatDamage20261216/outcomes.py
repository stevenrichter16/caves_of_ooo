from town import *
def brief(source):
 a=read(r/source);f=a['field_ref']
 return (a['metadata']['Turn'],[(i,b,f(raw,'StackCount') or 1) for i,b,raw in a['entries'].values() if f(raw,'InInventory')==a['pid'] and b in ('HealingTonic','TonicFlask')])
def stock(before,after,spent):
 t,s=brief(before);u,z=brief(after);print('stock:',before,after,t,s,u,z,flush=True)
 assert u==t+10*spent
 for b in ['HealingTonic','TonicFlask']:
  assert sum(n for i,bp,n in s if bp==b)-sum(n for i,bp,n in z if bp==b)==(spent if b=='HealingTonic' else 0)
def final(prefix):
 a=prefix+'aim'
 check(a,[('tap S','south'),('tap D','east'),('tap Tab','ground'),('tap Tab','body')])
 stock(src,a+'-paid',1);reload(a+'-again',a+'-paid')
 b=prefix+'shop'
 shop(b,True);stock(merchant,b+'-paid',1);reload(b+'-again',b+'-paid')
 c=prefix+'cover'
 check(c,[('tap A','west'),('tap A','beyond'),('tap D;wait 0.13;tap D;wait 0.13;rep 2 W','clear'),('rep 7 W;wait 0.18;rep 2 A','hidden')],False)
 stock(src,c+'-cancel',0)
 d=prefix+'floor'
 check(d,[('tap Numpad3;wait 0.18;tap Tab','ground')]);stock(src,d+'-paid',1)
 e=prefix+'west'
 check(e,[('rep 2 A','beyond')]);stock(src,e+'-paid',1)
if __name__=='__main__':final('new-')
