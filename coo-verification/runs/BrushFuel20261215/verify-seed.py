from seed import *
def blocked(w):
 start(w,startpool)
 try:
  s=units(startpool);rows=n.cm(w,'Period','seen');print('pool',rows[:25],flush=True)
  assert sum('plant' in x.lower() for x in rows)==1
  text=row(w,rows,'plant here','flood');assert 'flooded' in text and 'bank' in text
  n.pick(w,rows,'plant here');game(w);n.archive(w,w+'-back');assert units(w+'-back')==s
  pack(w);select(w,'emberwheat seed');print(itemopts(w),flush=True)
  choose(w,'plant here');m=capturetext(w,'seed');print(m[-225:],flush=True);assert 'flooded' in m
  n.step(w,'tap Enter;wait 0.26');game(w);n.archive(w,w+'-pack');assert units(w+'-pack')==s
  n.step(w,'tap D;wait 0.36');n.archive(w,w+'-east');units(w+'-east')
  rows=n.cm(w,'Period','clear');n.pick(w,rows,'plant a seed');print(capturetext(w,'both')[-265:],flush=True)
  n.step(w,'tap A;wait 0.45');game(w);n.archive(w,w+'-crop');log(w)
  t,c,stock,items=units(w+'-crop');assert t==2770 and c==(50,17) and any(b=='EmberwheatCrop' for _,b,_ in items) and stock[1][2]==1 and stock[0][2]==4
 finally:n.step(w,'quit')
def reload(w,src):
 start(w,src)
 try:
  n.archive(w,w+'-kept');assert units(src)==units(w+'-kept')
  rows=n.cm(w,'Period','check');print('crop',rows[:25],flush=True);capturetext(w,'crop');assert 'crop' in str(rows) and not any('plant here' in x for x in rows)
 finally:n.step(w,'quit')
if __name__=='__main__':
 name=sys.argv[1];blocked(name)
 reload(name+'-continue',name+'-crop')
 reload(name+'-old','early-out')
 reload(name+'-oldroot','early-gladroot-out')
