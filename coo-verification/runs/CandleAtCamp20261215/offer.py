from operation import *
poor='../WorldWater20261214/all-done'
enough='../DrinkFreshWater20261214/read-drink-here-after'
def funds(src):
 a=read(r/src);b=a['player'];f=a['field_ref']
 print('OFFER',src,a['metadata']['Turn'],a['metadata']['ActiveZoneID'],a['cells'][a['pid']],a['metadata']['HPSummary'],f(b,'Drams'),b.count(b'StoneskinEffect'),flush=True)
def offer(w,src,ident):
 start(w,src)
 try:
  d=approach(w,ident);watch(w);print('DIRECTION',d,flush=True);n.archive(w,w+'-near');funds(w+'-near')
  rows=look(w,d,'menu');capture(w,'offer');print('FULL',rows[:26],flush=True)
  n.pick(w,rows,'examine');info=n.snap(w,'examined');print('EXAMINE',info[:30],flush=True)
  game(w);n.archive(w,w+'-back');funds(w+'-back')
  rows=look(w,d,'again')
  n.pick(w,rows,'donate');watch(w);game(w);n.archive(w,w+'-after');funds(w+'-after')
  rows=look(w,d,'later');game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 offer('river',poor,'17554')
 offer('well',enough,'12506')
