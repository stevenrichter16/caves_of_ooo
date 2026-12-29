from verify import *
def decide():
 w='reserve-water'
 start(w,'../CampGarden20261213/growing-with-refill')
 try:
  water(w);assert any('2 growing rounds' in t for t in itemopts(w))
  choose(w,'water sumpsieve east')
  capture(w,'two-rounds')
  game(w);n.archive(w,'cancelled-water')
  assert observe('cancelled-water')==observe('../CampGarden20261213/growing-with-refill')
 finally:n.step(w,'quit')
def main():
 w='final-pack'
 start(w,dry)
 try:
  water(w);choose(w,'water sumpsieve east');capture(w,'one-dose')
  n.step(w,'tap Enter;wait 0.35');log(w);game(w)
  n.archive(w,'final-pack-paid')
  assert observe('final-pack-paid')==observe('field-paid')==observe('old-one-after')
  rows=n.cm(w,'D','post');print('post',rows,flush=True)
  assert any('optional top-up' in t for t in rows)
  capture(w,'top-up');game(w)
  water(w);assert not any(t.startswith('water ') for t in itemopts(w))
 finally:n.step(w,'quit')
def runbed():
 w='final-bed';start(w,dry)
 try:
  rows=n.cm(w,'D','bed');print('options',rows,flush=True)
  assert sum(x.startswith('water ') for x in rows)==1,rows
  capture(w,'crop-first')
  n.pick(w,rows,'water with');log(w);game(w);n.archive(w,w+'-paid')
  assert observe(w+'-paid')==observe('final-pack-paid')
 finally:n.step(w,'quit')
def gather():
 w='final-continue';start(w,'final-pack-paid')
 try:
  n.archive(w,w+'-wet')
  assert observe(w+'-wet')==observe('final-pack-paid')
  rows=n.cm(w,'D','continued');n.pick(w,rows,'examine');capture(w,'moist-bed')
  assert 'Enough water to reach harvest' in (r/w/'moist-bed.labels.txt').read_text()
  game(w);n.step(w,'tap S;wait 0.2;tap W;wait 0.2')
  assert 'at=34,12 ' in state(w) and 'tick=7480 ' in state(w),state(w)[:123]
  n.step(w,'rep 5 Period;wait 0.3');log(w)
  rows=n.cm(w,'D','harvest');capture(w,'ripe')
  n.pick(w,rows,'harvest into your pack');log(w);game(w)
  n.archive(w,w+'-harvest');assert observe(w+'-harvest')==observe('ripe-check-picked')
  for point in ['final-pack-paid',w+'-harvest']:
   a=read(r/point);f=a['field_ref']
   print('packed',point,[(i,bp,f(b,'StackCount') or 1)for k,(i,bp,b) in a['entries'].items() if f(b,'InInventory')==a['pid'] and 'Sumpsieve' in bp],flush=True)
  water(w);assert not any(t.startswith('water ') for t in itemopts(w));game(w)
  print('empty bed',n.cm(w,'D','bed-ready'),flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':
 import traceback
 for fn in [main,runbed,gather,decide]:
  try:fn()
  except Exception:traceback.print_exc()
