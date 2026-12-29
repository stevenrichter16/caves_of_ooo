from dryfuel import *
import traceback
base='../TerrainNames20261215/spent-coals-putout'
def check(src,how):
 camps=fr(src)
 a=read(r/src);f=a['field_ref'];pid=a['pid']
 goods={i:f(b,'StackCount') or f(b,'Strikes') or f(b,'Volume') or 0 for i,bp,b in a['entries'].values() if f(b,'InInventory')==pid}
 east=next(x[3:] for x in camps if x[0]=='2738')
 assert pose(src,False)==(4310,(15,15),'343/400',0)
 assert east==((8.625,25.,True,.98,False) if how=='wait' else (8.125,441.5,True,.19,False)),east
 assert [goods[i] for i in ('2151','2297','2267','2287','2234','2231')]==[2-int(how=='moss'),12-int(how=='flint'),8,9,3,1],goods
 return (camps,goods)
def run(how):
 w='final-'+how;start(w,base)
 try:
  rows=look(w,'D','before')
  assert '99% moisture' in ' '.join(rows) and any('ignite >>' in a.lower() for a in rows)
  if how=='wait':game(w);n.step(w,'tap Period;wait 0.24')
  else:
   n.pick(w,rows,'ignite');opts=n.snap(w,'sources')
   print(w,opts[:26],flush=True)
   assert opts.count('light coals')==3 and 'can spread' not in opts
   choice={'moss':'fire-moss','flint':'flint striker','flame':'campfire'}[how]
   if how=='moss':n.step(w,'tap Down;wait 0.08;tap Down;wait 0.22');capture(w,'choose-moss')
   if how=='moss':n.step(w,'tap Enter;wait 0.32')
   else:n.pick(w,opts,choice)
  watch(w);game(w)
  if how in ('flint','flame'):
   n.step(w,'tap F2;wait 0.28');text=capturetext(w,'result-log')
   assert ('You light the coals from the nearby campfire.' if how=='flame' else 'You light the coals with the flint striker. 11 strikes left.') in text, text[-346:]
   game(w)
  n.archive(w,how+'-finished');check(how+'-finished',how)
  after=look(w,'D','result')
  assert ('about 17 turns' in ' '.join(after))==(how!='wait')
  capture(w,'east-fire');print('OK',w,flush=True)
 finally:n.step(w,'quit')
def again(how):
 w='return-'+how;old=how+'-finished';start(w,old)
 try:
  rows=look(w,'D','continued');capture(w,'rest-ready')
  assert '19% moisture' in ' '.join(rows) and 'heals 57' in ' '.join(rows)
  game(w);n.archive(w,w+'-same')
  assert check(w+'-same',how)==check(old,how)
  print('OK',w,flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':
 for case in sys.argv[1:]:
  try:
   if case.startswith('again-'):again(case[6:])
   else:run(case)
  except Exception:traceback.print_exc()
