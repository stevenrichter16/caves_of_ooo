from inventoryfuel import *
import traceback
def spent(w,src,needle,dir,baseline=None,back=False):
 start(w,src)
 try:
  print('case',w,needle,flush=True)
  before=stock(src);v=record_vials(src)
  def preview(tag):
   pack(w);print('listed', [x for x in inventory_rows(w) if needle in x.lower()],flush=True)
   select(w,needle);opts=itemopts(w);print('options',opts,flush=True);assert len([o for o in opts if o.lower().startswith('feed ')])==1
   choose(w,'feed ');t=capturetext(w,tag)
   print('visible',t[-540:],flush=True)
  preview('offer')
  if back:
   game(w);n.archive(w,w+'-back');assert before==stock(w+'-back') and v==record_vials(w+'-back')
   preview('again')
  n.step(w,'tap Enter;wait 0.24');watch(w);game(w)
  n.archive(w,w+'-saved');got=stock(w+'-saved');v2=record_vials(w+'-saved')
  assert got[0]==before[0]+10
  look(w,dir,'hearth');capture(w,'after');game(w)
  if baseline:
   base='../VentCamp20261215/h-'+baseline
   assert sorted(got[1])==sorted(stock(base)[1]) and got[0]==stock(base)[0] and v2==record_vials(base)
   print(w,'matched C',flush=True)
 finally:n.step(w,'quit')
def cont(w,src,d):
 return_to(w,src,d)
 assert record_vials(src)==record_vials(w+'-resaved')
 print(w,'continued',flush=True)
if __name__=='__main__':
 tag=sys.argv[1]
 jobs=[(spent,(tag+'-timber',south,'salvaged timber','S','short-done',True)),(spent,(tag+'-lamp',north,'lamp oil','W','lamp-paid')),(spent,(tag+'-flask',north,'tonic flask','W','flask-paid')),(spent,(tag+'-resin',south,'pitchpod resin','S'))]
 for b,d in [('resin','S'),('flask','W'),('timber','S'),('lamp','W')]: jobs.append((cont,(tag+'-cont-'+b,tag+'-'+b+'-saved',d)))
 for fn,args in jobs:
  if fn==cont and not (r/args[1]).exists():continue
  try:fn(*args)
  except Exception:traceback.print_exc()
