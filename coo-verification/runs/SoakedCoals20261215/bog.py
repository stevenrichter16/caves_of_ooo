from dew import *
bank='../DewStep20261215/house-bank'
def see(w,key,title):
 rows=look(w,key,title)
 if 'examine' in rows:
  n.pick(w,rows,'examine');print(title,'read',' '.join(n.snap(w,title+'-read')[:26])[:797],flush=True);capture(w,title+'-reader')
 game(w)
def bag(w):
 pack(w);listed=inventory_rows(w);print('available',[v for v in listed if 'flask' in v.lower() or 'tonic' in v.lower()][:7],flush=True)
 if any('tonic flask' in v.lower() for v in listed):
  select(w,'tonic flask');print('glass',itemopts(w),flush=True);capture(w,'glass')
 game(w)
def shore(w):
 start(w,bank)
 try:
  m=n.cmd(r/'walk.py',r/bank,'16','12').strip();print('trip',m,flush=True)
  n.step(w,m+';wait 0.34');watch(w);assert store(w,'here')[1]==(16,12)
  see(w,'A','peat');see(w,'Numpad7','mire')
  pack(w);select(w,'healing tonic');n.cmd(r/'play.py','pick',w,'drink');watch(w);game(w);store(w,'drank')
  bag(w);see(w,'A','peat-with');see(w,'Numpad7','mire-with')
 finally:n.step(w,'quit')
if __name__=='__main__':shore('reedbank')
