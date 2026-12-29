from bank import *
base=(3050,(16,12),'40/40',{'8822':60,'10327':70,'10346':0})
water=(3060,(16,12),'40/40',{'8822':60,'10327':66,'10346':4})
mire=(3060,(16,12),'40/40',{'8822':56,'10327':70,'10346':4})
choices=['fill with water (west)','fill with bog mire (northwest)']
def trybank(w,who,packfirst,preview=False):
 start(w,origin)
 try:
  for i,k in enumerate(['A','Numpad7']):
   rows=ground(w,k,'edge'+str(i));assert choices[i]+' [tonic flask]' in rows,rows
   if preview:
    j=rows.index(choices[i]+' [tonic flask]');distance=(j-rows.index('break'))//2
    n.step(w,f'rep {distance} Down;wait 0.3');capture(w,'finite-'+str(i));print('hint',n.snap(w,'hint'+str(i))[-2:],flush=True)
   game(w)
  rows=glass(w);assert sorted(l for l in rows if l.startswith('fill'))==sorted(choices),rows
  if preview:
   choose(w,'fill with water');capture(w,'pack-both');game(w);n.archive(w,w+'-cancel');assert stats(w+'-cancel')==base
   rows=glass(w)
  if packfirst:n.cmd(r/'play.py','pick',w,choices[who])
  else:
   game(w);rows=ground(w,['A','Numpad7'][who],'point');n.pick(w,rows,choices[who])
  log(w);game(w);n.archive(w,w+'-filled');assert stats(w+'-filled')==[water,mire][who]
 finally:n.step(w,'quit')
def returned(w,src,kind):
 start(w,src)
 try:
  ls=glass(w);assert any(x.startswith(choices[kind]) for x in ls)==False
  assert any(x.startswith('drink water') for x in ls)==(kind==0)
  game(w);n.archive(w,w+'-restore');assert stats(w+'-restore')==[water,mire][kind]
  if kind==0:
   glass(w);n.cmd(r/'play.py','pick',w,'drink water');log(w);game(w)
   rows=ground(w,'A','topup');assert choices[0]+' [tonic flask]' in rows,rows
   n.pick(w,rows,choices[0]);game(w);n.archive(w,w+'-again');res=stats(w+'-again')
   assert res[3]=={'8822':60,'10327':65,'10346':4}
 finally:n.step(w,'quit')
if __name__=='__main__':
 assert stats(origin)==base
 trybank('west',0,True,True);trybank('northwest',1,False)
 returned('keep-west','west-filled',0);returned('keep-mire','northwest-filled',1)
