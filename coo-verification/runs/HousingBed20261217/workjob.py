from hut import *
def brief(w,label,keys='wait .09',take=True):
 do(w,keys)
 line=held(w)
 (r/w/(label+'.txt')).write_text(state(w))
 print(label,state(w).splitlines()[0],line.split(' pack=')[0],line.split(' box=',1)[-1].split(' panel=')[0][:215],flush=True)
 if take:
  rows=n.snap(w,'proof-'+label)
  print(rows[-9:],flush=True)
  return rows
def job(w,src='second-box',tight=False):
 start(w,src)
 do(w,'pantry tightroom' if tight else 'wait .1')
 a=reveal(w,'A','spike')
 idx=a.index('make steam condenser')
 steps=sum(1 for x in a[:idx] if len(x)==1)-1
 rows=brief(w,'preview',f'rep {steps} Down')
 assert '1 fire clay' in ' '.join(rows[-4:]),rows[-7:]
 return rows
def payment(w,direction='northeast',key='tap Enter'):
 tick=now(w)
 preview=n.snap(w,'for-payment')
 assert direction in ' '.join(preview[-6:]),preview[-10:]
 brief(w,'paid',key+';wait .29',False)
 assert state(w).startswith('input=Normal') and now(w)==tick+10
 got=held(w).split(' box=')
 assert 'SteamCondenser' not in got[0] and 'SteamCondenser' not in got[1] and 'SteamCondenserx1' in got[2],got[2][:112]
 n.archive(w,w+'-paid')
 closebuild(w)
def check(w,src):
 start(w,src);do(w,'wait .14');record(w,'return')
 assert 'SteamCondenserx1' in held(w).split(' box=')[2]
 a=reveal(w,'Numpad9','orders');send(w,a,'open')
 brief(w,'inside')
def stock(w,key='A'):
 a=reveal(w,key,'materials');send(w,a,'open')
 return brief(w,'contents')
def craftbox(w):
 do(w,'tap I;wait .35;tap Tab;wait .2;rep 7 Down;tap Enter')
 a=n.snap(w,'timber')
 k=next(i[0] for i in a if ') make camp box' in i)
 assert 'salvaged timber (x5)' in a
 do(w,'tap '+k.upper()+';wait .33')
 leave(w)
 place(w,0,0,1,-1,'camp box','handoff')
 n.step(w,'scene boxes')
 n.archive(w,w+'-two')
