from browse import *
w='inspect-new-snare';start(w,'snare-continued')
try:
 d=approach(w,'9283');q=n.cm(w,d,'new-snare');print('TARGET',q,flush=True)
 if not any('snare' in s.lower() for s in q[:2]):
  n.pick(w,q,'everything here');q=n.snap(w,'targets');n.pick(w,q,'snare');q=n.snap(w,'snare-exact');print('EXACT',q,flush=True)
 capture(w,'available-at-the-loop')
 if 'examine' in [s.lower() for s in q]:
  n.pick(w,q,'examine');q=n.snap(w,'read-it');print('READ',' '.join(q),flush=True)
 game(w);n.archive(w,'intact-after-inspection')
finally:n.step(w,'quit')
