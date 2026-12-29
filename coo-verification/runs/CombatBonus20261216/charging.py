from proofs import *
from ground import src
def study(j):
 with session(j,src) as w:
  a=act(w,'watch;charge;tap X;wait .24;rep 5 E;wait .31','shop')
  capture(j,'book')
  assert '> Cudgel' in (r/j/'book.labels.txt').read_text()
  b=act(w,'tap Enter;wait .18;tap Right;tap Enter;wait .26;rep 8 Down;wait .34','choose')
  capture(j,'pick')
  assert '> Charging Strike' in (r/j/'pick.labels.txt').read_text()
  c=act(w,'tap Enter;wait .18;tap Right;tap Enter;wait .28','learn')
  capture(j,'learned')
  z=act(w,'tap Escape;wait .25;charge','after')
  print((r/j/'charge.txt').read_text(),flush=True)
  assert 'Cudgel_ChargingStrike' in (r/j/'charge.txt').read_text() and mode(z)=='Normal'
  n.archive(j,'earned-save')
def branch(s):
 w,kind,*args=s.split(':')
 if kind=='study':return study(w)
 origin=args[0] if kind=='reload' else 'earned-save'
 with session(w,origin) as j:
  def read(tag,keys,snap=True):
   z=act(j,keys+';wait .21;charge',tag,snap)
   print(tag,mode(z),(r/j/'charge.txt').read_text().splitlines()[-1],flush=True)
   print(*[l for l in z.splitlines() if l.startswith(('cursor=','patch frame='))],brief(z)[-2:],flush=True)
   return z
  before=read('before','watch;wait .17',False)
  if kind=='reload':
   prev=origin[:-5];a=(r/prev/'result.txt').read_text()
   def front(x):return [l for l in x.splitlines() if l.startswith(('zone=','effects=','patch frame=','subject '))]
   assert sorted(front(a))==sorted(front(before)),(front(a),front(before))
   assert (r/prev/'charge.txt').read_text().splitlines()[-1]==(r/j/'charge.txt').read_text().splitlines()[0]
   n.archive(j,j+'-saved')
   assert compare(origin)==compare(j+'-saved')
   print('reloaded',origin,flush=True);return
  item=args[0] if args else 'Cudgel'
  stage='' if kind=='missing' else 'stage-charge '+item+' '+kind+';wait .3;'
  aim=read('aim',stage+'tap Digit3;wait .28')
  assert 'CommandChargingStrike' in (r/j/'charge.txt').read_text()
  direction={'north':'tap Numpad8','south':'tap Numpad2','cancel':'pad East','pad':'pad DpadRight'}.get(kind,'tap Numpad6')
  result=read('result',direction+';wait 1.1')
  print(brief(result)[-14:],flush=True)
  if mode(result)=='Normal':
   log=act(w,'tap F2;wait .35','history') if kind in ('enemy','north') else ''
   if log and mode(log)=='LogHistoryOpen':
    capture(w,'report')
    if 'charge stops' in result and 'charge stops' not in (r/w/'report.labels.txt').read_text():
     act(w,'tap Left;wait .28','older');capture(w,'earlier')
    act(w,'tap Escape;wait .24','return')
   if 'hp=0 ' not in place(result):n.archive(j,j+'-save')
if __name__=='__main__':branch(sys.argv[1])
