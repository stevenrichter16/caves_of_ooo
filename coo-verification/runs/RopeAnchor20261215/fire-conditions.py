from dryfuel import *
w='opposite-coals';old='../PackFuel20261215/b-other-spent'
def tryfire(w,old,key='D'):
 start(w,old)
 try:
  fr(old)
  rows=look(w,key,'first')
  if any('ignite' in line.lower() for line in rows):
   n.pick(w,rows,'ignite');print('igniters',n.snap(w,'choices'),flush=True);game(w)
   rows=look(w,key,'again')
  if not any('set campfire ablaze' in l.lower() for l in rows):return
  n.pick(w,rows,'set campfire ablaze')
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
