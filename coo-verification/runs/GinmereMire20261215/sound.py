import sys
args=list(sys.argv)
from plants import *
src='../CaveStairs20261215/normal-keys-below'
def stat(w):
 t=state(w);print(t.splitlines()[:2],[l[:205] for l in t.splitlines() if l.startswith('log:')][-3:],flush=True)
def rodopts(w):
 pack(w);select(w,'sounding rod');rows=itemopts(w);print('PACK',rows,flush=True);return rows
def setup():
 w='supply-rod';start(w,src)
 try:
  stat(w)
  n.step(w,'add-rod;wait 0.22')
  text=(r/w/'supplied.txt').read_text();print(text,flush=True);assert 'True 0' in text
  n.archive(w,w+'-start')
  rodopts(w);game(w)
  for i,key in enumerate(['D','D','D','W','A','A','A','A']):
   n.step(w,'tap '+key+';wait 0.2');stat(w)
   rows=n.cm(w,'Period','ground'+str(i));print('UNDERFOOT',rows[:26],flush=True)
   if any('sound the ground' in t.lower() for t in rows):
    n.pick(w,rows,'sound the ground')
   else:
    game(w);rodopts(w);n.cmd(r/'play.py','pick',w,'sound the ground')
   stat(w);assert 'stone rings' in state(w)
   game(w)
  n.archive(w,'eight-soundings')
  rows=rodopts(w);assert any('8 soundings' in l for l in rows)
  choose(w,'read the survey log');capture(w,'offered')
  n.step(w,'tap Enter;wait 0.3');stat(w)
  n.step(w,'labels after-reading')
  print('AFTER',state(w)[:950],flush=True)
  game(w);n.archive(w,'first-read')
 finally:n.step(w,'quit')
if __name__=='__main__':setup()
