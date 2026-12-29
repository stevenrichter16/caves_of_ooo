from dryfuel import *
stops='../FerrySlate20261215/'
def snap(w,src):
 a=read(r/src)
 v=(a['metadata']['ActiveZoneID'],pose(src,False),[(i,bp,a['cells'][k]) for k,(i,bp,b) in a['entries'].items() if k in a['cells'] and bp in ('StairsDown','StairsUp')])
 print(w,src,v,flush=True)
 return v
def shift(w,src):
 start(w,src)
 try:
  snap(w,src);n.step(w,'tap LeftShift Period;wait 0.87');watch(w);game(w);n.archive(w,w+'-below');snap(w,w+'-below')
  n.step(w,'tap LeftShift Comma;wait 0.87');watch(w);game(w);n.archive(w,w+'-above');snap(w,w+'-above')
 finally:n.step(w,'quit')
if __name__=='__main__':shift('normal-keys',stops+'cave-stone-on')
