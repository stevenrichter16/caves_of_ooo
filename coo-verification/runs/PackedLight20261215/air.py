from catch import *
shelter='../AwningDrying20261201/old-standing'
def survey(w):
 start(w,shelter)
 try:
  rows=n.cm(w,'A','cloth');print('shelter',rows[:31],flush=True);game(w)
  pack(w);print('items',[t for t in inventory_rows(w) if 'torch' in t.lower()],flush=True)
  select(w,'torch');print('torch menu',itemopts(w),flush=True);capturetext(w,'old')
  if any('examine' in t.lower() for t in itemopts(w)):
   choose(w,'examine');n.step(w,'tap Enter;wait 0.32');print('reader',capturetext(w,'examined')[:777],flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':survey('check')
