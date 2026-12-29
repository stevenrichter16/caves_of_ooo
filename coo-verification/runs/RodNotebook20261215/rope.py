from vine import *
src='../CaveStairs20261215/linked-above'
def attempt(w):
 start(w,src)
 try:
  n.walk(w,src,50,7,w+'-beside');watch(w)
  rows=look(w,'D','east');capture(w,'choices')
  if 'examine' in rows:n.pick(w,rows,'examine');print('read',capturetext(w,'reader')[:860],flush=True)
  game(w);pack(w);print('inv',inventory_rows(w),flush=True);select(w,'knotflax cord');print('cord',itemopts(w),flush=True);capture(w,'cord');game(w)
  rows=look(w,'D','try')
  if 'rig rope'in str(rows).lower():n.pick(w,rows,'rig rope');print(capturetext(w,'why')[:550])
  watch(w);game(w);n.archive(w,w+'-back')
 finally:n.step(w,'quit')
if __name__=='__main__':attempt(sys.argv[1])
