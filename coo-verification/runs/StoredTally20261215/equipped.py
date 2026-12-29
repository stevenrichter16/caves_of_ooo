from collect import *
withmesh='../CatchRain20261215/vial-wet'
def equip(w,src=withmesh):
 start(w,src)
 try:
  check(src)
  d=approach(w,'7201');print('direction',d,flush=True);arch(w,'here')
  rows=n.cm(w,d,'seam');print(rows[:19],flush=True)
  if not any('gather loose' in v for v in rows):return
  n.pick(w,rows,'gather loose');game(w);watch(w);arch(w,'packet')
  inspect(w,'rain-loosened','damp');inspect(w,'hand sieve','mesh')
  pack(w);select(w,'rain-loosened');paidkeys(w,'examine');print('examine',capturetext(w,'read')[-780:],flush=True);game(w)
 finally:n.step(w,'quit')
def paidkeys(w,term):
 choose(w,term);n.step(w,'tap Enter;wait 0.28')
if __name__=='__main__': equip('early')
