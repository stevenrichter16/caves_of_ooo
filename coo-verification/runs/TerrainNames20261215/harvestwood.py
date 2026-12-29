from cutwalk import *
cache='../LogCache20261215/trail-returned'
def frompack(w,word):
 pack(w);select(w,'hatchet');print(w,itemopts(w),flush=True)
 assert len([s for s in itemopts(w) if 'timber' in s])==1
 choose(w,word);capture(w,'chosen')
 print(n.snap(w,'check')[-24:],flush=True)
def atlog(w):
 start(w,cache)
 try:
  frompack(w,'timber')
  game(w);n.archive(w,w+'-back');assert observe(cache)==observe(w+'-back')
  frompack(w,'timber');n.step(w,'tap Enter;wait 0.27');watch(w);game(w)
  n.archive(w,w+'-paid');assert observe(w+'-paid')==observe('ground-cut')
  pack(w);select(w,'hatchet');print('afterward',itemopts(w),flush=True);assert not any('timber' in x or 'log east' in x for x in itemopts(w))
  game(w)
 finally:n.step(w,'quit')
def returntrip(w,save):
 start(w,save)
 try:
  n.archive(w,w+'-restored');assert observe(w+'-restored')==observe('ground-cut')
  choices=look(w,'D','spill');capture(w,'continued')
  n.pick(w,choices,'take items');print('on-ground',n.snap(w,'loose')[:24],flush=True)
  n.step(w,'tap Tab;wait 0.3');watch(w);game(w);n.archive(w,w+'-pack')
  turn,pos,owned=observe(w+'-pack')
  assert len(owned)==5 and all(o[3]==('equipped' if o[0]=='10337' else 'pack') for o in owned)
 finally:n.step(w,'quit')
def grove(w):
 save='../WaterFromPack20261214/grove-walk-beside'
 start(w,save)
 try:
  observe(save);frompack(w,'timber')
  n.step(w,'tap Enter;wait 0.29');watch(w);game(w);n.archive(w,w+'-timber')
  observe(w+'-timber')
  n.step(w,'tap Numpad3;wait 0.27');watch(w);n.archive(w,w+'-path');assert observe(w+'-path')[1]==(57,18)
 finally:n.step(w,'quit')
if __name__=='__main__':
 w=sys.argv[1];atlog(w);returntrip(w+'-fresh',w+'-paid');grove(w+'-grove')
