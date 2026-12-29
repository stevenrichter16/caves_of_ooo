from sound import *
quiet=Path.home()/'coo-verification/checkpoints/SoundingRodHearing20261127/QuietWait'
def reread(w):
 rows=rodopts(w);assert any('8 soundings' in l for l in rows)
 choose(w,'read the survey log');capture(w,'offered')
 n.step(w,'tap Enter;wait 0.3');stat(w)
 n.step(w,'labels after-reading')
 print('AFTER',state(w)[:1150],flush=True)
 game(w);n.archive(w,w+'-first-read')
def gather(w):
 start(w,quiet)
 try:
  stat(w)
  n.walk(w,quiet,4,14,w+'-bottom');stat(w)
  n.step(w,'tap LeftShift Comma;wait 0.45');stat(w)
  assert 'Overworld.10.11.4 ' in state(w)
  n.archive(w,w+'-top')
  for i in range(8):
   if i:
    n.step(w,'tap '+('D' if i%2 else 'A')+';wait 0.18');stat(w)
   rows=n.cm(w,'Period','ground'+str(i));print('UNDERFOOT',rows[:26],flush=True)
   if any('sound the ground' in t.lower() for t in rows):
    n.pick(w,rows,'sound the ground')
   else:
    game(w);rodopts(w);n.cmd(r/'play.py','pick',w,'sound the ground')
   stat(w);assert 'stone rings' in state(w)
   game(w)
  n.archive(w,'eight-soundings')
  reread(w)
 finally:n.step(w,'quit')
if __name__=='__main__':gather('mine')
