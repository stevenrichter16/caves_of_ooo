from ground import *
import traceback
def revisit(w):
 start(w,wall)
 try:
  a=pose(wall)
  rows=look(w,'Numpad9','choice');capture(w,'menu')
  assert 'You see the sand.' in ' '.join(rows) and cue in ' '.join(rows)
  n.pick(w,rows,'examine');txt=capturetext(w,'examined');assert cue in txt
  game(w)
  n.step(w,'tap F2;wait 0.28')
  first=capturetext(w,'recent')
  print('newest',first[-463:],flush=True)
  assert 'You see the sand. Shade here blocks midday glare.' in first
  n.step(w,'tap LeftArrow;wait 0.22');old=capturetext(w,'older');print('older',old[:218])
  assert old!=first
  assert 'Entry 936 of 951  (15 newer)' in (r/w/'older.labels.txt').read_text()
  assert 'Entries 937-951 of 951' in first
  n.step(w,'tap RightArrow;wait 0.22');back=capturetext(w,'again');assert first==back,(first[-104:],back[-104:])
  n.step(w,'tap Home;wait 0.21');home=capturetext(w,'oldest');assert home!=first
  n.step(w,'tap End;wait 0.21');assert capturetext(w,'last')==first
  game(w)
  rows=look(w,'W','bed');assert 'You see a bedroll.' in ' '.join(rows)
  n.pick(w,rows,'examine');txt=capturetext(w,'bedread');game(w)
  assert 'You see a bedroll.' in state(w)
  assert saved(w,w+'-same')==a
 finally:n.step(w,'quit')
if __name__=='__main__':
 for fn,args in [(revisit,('verified-sand',)),(compare,('return-sand','verified-sand-same','Numpad9','You see the sand.','You see the sand.',True,True)),(compare,('verified-grass',spread,'Period','You see the grass.','You see the grass.',False,True))]:
  try:fn(*args);print('OK',args[0],flush=True)
  except Exception:traceback.print_exc()
