from tally import *
def readpacked(w):
 start(w,'near-at-tally')
 try:
  rows=look(w,'A','ground');n.pick(w,rows,'take');watch(w);game(w)
  n.step(w,'tap A;wait 0.25');watch(w);n.archive(w,w+'-near');entry(w+'-near')
  pack(w);select(w,"drover's tally");actions=itemopts(w);print('PACK',actions,flush=True);choose(w,'read');n.step(w,'tap Enter;wait 0.4');print('READ',n.snap(w,'pack-read')[:5],flush=True);game(w);n.archive(w,w+'-read');entry(w+'-read')
  a=look(w,'A','sack');game(w)
  if any('put in sack west' in l.lower() for l in actions):
   pack(w);select(w,"drover's tally");choose(w,'put in sack west');n.step(w,'tap Enter;wait 0.4');watch(w);game(w);n.archive(w,w+'-stored');entry(w+'-stored')
   a=look(w,'A','sack2');n.pick(w,a,'open');print('OPEN',n.snap(w,'contents')[:22],flush=True);print(state(w)[:437],flush=True);game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':readpacked('in-sack')
