from cartwood import *
edge='../VentCamp20261215/east-built'
sumphold='../FireCookRows20261215/earlier-near'
def checkpoint(src):
 a=read(r/src);p=a['pid'];c=a['cells'];m=a['metadata'];z=m['ActiveZoneID']
 v=m['Turn'],z,c[p],m['HPSummary'];print(src,v,flush=True);return v
def bedroll(w,src=edge):
 start(w,src)
 try:
  checkpoint(src);n.walk(w,src,19,19,w+'-point')
  checkpoint(w+'-point');watch(w)
  rows=look(w,'Period','bed');capture(w,'read')
  if not any('sleep' in t for t in rows) and any('bedroll' in t for t in rows):
   n.pick(w,rows,'bedroll');print('BED',capturetext(w,'bedroll')[:440])
  game(w);n.archive(w,w+'-cancel');assert checkpoint(w+'-point')==checkpoint(w+'-cancel')
 finally:n.step(w,'quit')
if __name__=='__main__':bedroll('baseline')
