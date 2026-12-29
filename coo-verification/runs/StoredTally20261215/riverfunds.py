from shrine import *
import gzip,shutil
def supply():
 src=r.parent/'BreakPreview20261215/river-near';a=read(src)
 assert a['metadata']['Turn']==4380 and a['cells'][a['pid']]==(49,14)
 old=a['raw'];key=a['string']('Drams');p=a['player']; assert old.count(p)==1 and p.count(key)==1 and a['field_ref'](p,'Drams')==2
 off=old.index(p)+p.index(key)+len(key)
 new=old[:off]+struct.pack('<i',5)+old[off+4:];assert sum(x!=y for x,y in zip(old,new))==1 and len(new)==len(old)
 slot=next(src.glob('*/Quick.json'));dest=r/'funded'/slot.parent.name;dest.mkdir(parents=True);shutil.copy2(slot,dest/slot.name)
 (dest/'Quick.sav.gz').write_bytes(gzip.compress(new));amount('funded',5,0)
def survive(w,src):
 start(w,src)
 try:
  amount(src,0,1);rows=look(w,'Numpad3','again');game(w)
  for i in range(2):
   n.step(w,'tap Period;wait 0.30');watch(w)
   if 'hp=0 ' in state(w):break
  n.archive(w,w+'-further');a=read(r/(w+'-further'));b=a['player'];print('WALK',a['metadata']['HPSummary'],a['metadata']['Turn'],[struct.unpack_from('<i',b,m.end())[0] for m in re.finditer(b'StoneskinEffect, CavesOfOoo, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null',b)])
 finally:n.step(w,'quit')
if __name__=='__main__':
 visit('exact','funded','Numpad3',5,0,True,4380)
 survive('protected','exact-after')
