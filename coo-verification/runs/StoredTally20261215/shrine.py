from operation import *
import struct
def amount(src,wallet,layers):
 a=read(r/src);b=a['player'];f=a['field_ref'];cash=f(b,'Drams') or 0;skin=[]
 for m in re.finditer(b'StoneskinEffect, CavesOfOoo, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null',b):
  skin.append((struct.unpack_from('<i',b,m.end())[0],f(b[m.end():m.end()+83],'Reduction')))
 print('OFFER',src,a['metadata']['Turn'],a['metadata']['ActiveZoneID'],a['cells'][a['pid']],a['metadata']['HPSummary'],cash,skin,flush=True)
 assert wallet==cash and layers==len(skin) and all(d==150 and pts==1 for d,pts in skin)
def visit(w,src,d,before,already,pay,tick):
 start(w,src)
 try:
  amount(src,before,already);rows=look(w,d,'menu');capture(w,'offer');print('FULL',rows[:24],flush=True)
  n.pick(w,rows,'examine');info=n.snap(w,'examined');print('EXAMINE',info[:26],flush=True);capture(w,'reader')
  game(w);n.archive(w,w+'-back');amount(w+'-back',before,already)
  rows=look(w,d,'again')
  if pay:
   n.pick(w,rows,'donate');watch(w);game(w)
  else:
   if w=='river':n.step(w,'tap O;wait 0.24');watch(w)
   game(w)
  n.archive(w,w+'-after');amount(w+'-after',before-(5 if pay else 0),already+int(pay))
  assert read(r/(w+'-after'))['metadata']['Turn']==tick
  rows=look(w,d,'later');capture(w,'later-offer');game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 visit('river','../BreakPreview20261215/river-near','Numpad3',2,0,False,4380)
 visit('well','../BreakPreview20261215/well-near','Numpad9',50,0,True,3250)
 visit('second','well-after','Numpad9',45,1,True,3250)
 visit('reopen','second-after','Numpad9',40,2,False,3250)
