from inventoryfuel import *
src='../HollowLogChop20261129/archives/BeforeChop'
def visit(w):
 start(w,src)
 try:
  watch(w);m=look(w,'D','east');n.pick(w,m,'open');print('inside',n.snap(w,'inside')[:24],flush=True);game(w)
  pack(w);rows=[o.strip() for o in inventory_rows(w) if 'haft' in o.lower() or 'wood' in o.lower()];print('held',rows,flush=True)
  if rows:select(w,rows[0].split('  ')[0].lower());print('offers',itemopts(w),flush=True);capture(w,'haft')
  game(w);watch(w)
 finally:n.step(w,'quit')
if __name__=='__main__':visit('adjacent')
