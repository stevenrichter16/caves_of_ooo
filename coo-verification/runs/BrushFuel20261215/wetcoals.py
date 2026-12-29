from dryfuel import *
w='spent-coals';old='../PackFuel20261215/b-other-spent'
def tryfire(w,old,key='D'):
 start(w,old)
 try:
  fr(old)
  rows=look(w,key,'first')
  n.pick(w,rows,'ignite'); opts=n.snap(w,'igniters');print('igniters',opts)
  assert opts[11:14]==['d','fire-moss','can spread']
  n.step(w,'tap D;wait 0.3')
  watch(w);game(w);n.archive(w,w+'-flaming');fr(w+'-flaming')
  rows=look(w,key,'hot');print('hot rows',rows[:45])
  choice=next((s for s in ('put out fire','put out campfire','douse') if any(s in l.lower() for l in rows)),None)
  if not choice:return
  n.pick(w,rows,choice);rows=n.snap(w,'douse');print('douse',rows[:34])
  if any('flask' in l for l in rows):
   c=next(l for l in rows if 'flask' in l)
   print('picked',c);n.pick(w,rows,c)
  watch(w);game(w);n.archive(w,w+'-putout');fr(w+'-putout')
  rows=look(w,key,'wet')
 finally:n.step(w,'quit')
if __name__=='__main__':tryfire(w,old)
