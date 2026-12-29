from tally import *
def store(w):
 start(w,'in-sack-near')
 try:
  pack(w);select(w,"drover's tally");choose(w,'put in burlap sack west');n.step(w,'tap Enter;wait 0.36');watch(w);game(w);n.archive(w,w+'-stored');entry(w+'-stored')
  a=look(w,'A','sack');n.pick(w,a,'open');print('OPEN',capturetext(w,'contents')[:843],flush=True);print(state(w)[:443],flush=True);game(w)
 finally:n.step(w,'quit')
store('tally-cache')
