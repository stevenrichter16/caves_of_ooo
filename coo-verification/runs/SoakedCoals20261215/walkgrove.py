from peat import *
def veins(src):
 a=read(r/src)
 print(src,a['metadata']['Turn'],a['metadata']['ActiveZoneID'],a['cells'][a['pid']],[(i,c,b) for i,c,b in entities(a,None) if b.endswith(('Vein','Patch','Seam'))],flush=True)
def east(w,src,d='D'):
 start(w,src)
 try:
  n.step(w,'tap LeftShift Comma;wait 0.55;tap '+d+';wait 0.22;tap C;tap Period;wait 0.25')
  rows=n.snap(w,'landmark');print(rows[:9],flush=True)
  n.step(w,'tap Escape;wait 0.28;tap LeftShift Period;wait 0.97')
  log(w);n.archive(w,w+'-landing');veins(w+'-landing')
 finally:n.step(w,'quit')
if __name__=='__main__':east('east','../TimberReader20261214/final-grove-cancelled')
