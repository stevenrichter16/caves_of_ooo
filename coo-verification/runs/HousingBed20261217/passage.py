from peat import *
from ask import travel
def info(w):
 return (r/w/'clay.txt').read_text().splitlines()[-1]
def until(w,prov,limit=18):
 for _ in range(limit):
  if prov in info(w):return
  check(w,'tap Period')
 raise RuntimeError('no '+prov)
def speak(w):
 openat(w,'blocked-counter')
 a=reveal(w,'W','proof-offer');print(a[:25],flush=True)
 assert any('let Ressa use my door' in x for x in a) and 'Unavailable' not in a
 n.step(w,'scene permission')
 check(w,'tap V')
 assert 'escrow=16' in info(w)
def come(w):
 speak(w)
 check(w,'tap Numpad3;tap D;rep 3 S;tap Numpad3')
 assert xy(w)==(58,11)
 until(w,'at=57,11 ')
 trace(w)
 assert 'closed=True' in held(w)
 n.step(w,'scene approach')
 check(w,'tap Period');trace(w)
 assert 'at=57,11 ' in info(w) and 'closed=False' in held(w)
 n.step(w,'scene door')
 n.archive(w,'granted-open')
 check(w,'tap Period')
 assert 'at=57,12 ' in info(w)
 n.step(w,'scene enters')
 check(w,'tap Period')
 assert 'at=57,13 ' in info(w)
 n.step(w,'scene before-pickup')
 n.archive(w,'before-load')
 check(w,'tap Period')
 trace(w)
 assert '17868 phase=Returning' in info(w)
 n.step(w,'scene pickup')
 rest(w,'loaded-inside')
def out(w,close=False):
 openat(w,'loaded-inside')
 if close:
  turnDoor(w,'Numpad1','close','behind')
  check(w)
  trace(w)
 else:
  check(w,'tap Period')
 until(w,'at=57,11 ')
 check(w,'tap Period')
 trace(w)
 assert 'closed=True' in held(w)
 n.step(w,'scene leaves')
 travel(w,'Delivered')
 rest(w,w+'-paid')
if __name__=='__main__':come('entry')
