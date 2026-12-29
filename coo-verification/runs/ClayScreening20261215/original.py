from drawer import *
def drop(w,what):
 game(w);pack(w);select(w,what);print('to drop',what,itemopts(w),flush=True);choose(w,'Drop')
 n.step(w,'tap Enter;wait 0.35');print(state(w)[:245],flush=True);game(w)
def pickup(w):
 rows=n.cm(w,'S','tray');print(rows[:14],flush=True);n.pick(w,rows,'manage fitting')
 rows=n.snap(w,'manage');print(rows,flush=True);n.pick(w,rows,'take up')
 n.step(w,'wait 0.3');log(w);game(w)
def check(w,pic):
 pack(w);select(w,'settling tray');print(itemopts(w),flush=True);capturetext(w,pic);game(w)
if __name__=='__main__':
 w='original';start(w,src)
 try:
  drop(w,'settling tray');n.archive(w,'room');summary('room')
  pickup(w);n.archive(w,'full');summary('full')
  check(w,'before-full')
  drop(w,'watering grimoire');n.archive(w,'held');summary('held');check(w,'before')
 finally:n.step(w,'quit')
