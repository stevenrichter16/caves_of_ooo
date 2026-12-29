from stacklight import *
def check(src,tick,lit,moss=3):
 lights(src);a=read(r/src);p=a['pid'];f=a['field_ref'];assert a['metadata']['Turn']==tick and a['cells'][p]==(15,15)
 t,=[b for i,bp,b in a['entries'].values() if bp=='Torch' and f(b,'InInventory')==p and i=='2298']
 assert f(t,'StackCount')==2 and f(t,'FuelMass')==1112014848
 m,=[b for i,bp,b in a['entries'].values() if i=='2151' and f(b,'InInventory')==p];assert f(m,'StackCount')==moss
 striker,=[b for i,bp,b in a['entries'].values() if i=='2297' and f(b,'InInventory')==p];assert f(striker,'Strikes')==12
 pit,=[b for i,bp,b in a['entries'].values() if i=='2738'];import struct
 fuel=struct.unpack('<f',struct.pack('<i',f(pit,'FuelMass')))[0];temp=struct.unpack('<f',struct.pack('<i',f(pit,'Temperature')))[0];print('PIT',fuel,temp,'moss',moss,'strikes',f(striker,'Strikes'),flush=True);assert (temp>=300)==lit; assert fuel==(9.5 if lit else 10)
def menus(w):
 rows=look(w,'D','camp');n.pick(w,rows,'ignite >>');a=n.snap(w,'ignition');print('FIRE',a[:27],flush=True)
 items=[v for v in a if v.startswith('torch')];assert len(items)==1
 i=a.index(items[0]);assert a[i+1]=='light coals';return a
def visit(w,byPack):
 start(w,source)
 try:
  check(source,4280,False)
  a=menus(w); moves=sum(len(t)==1 for t in a[:next(i for i,v in enumerate(a) if v.startswith('torch'))])-1
  for _ in range(moves):n.step(w,'tap Down;wait 0.16')
  capture(w,'choices');game(w);pack(w);select(w,'torch');print('TORCH',itemopts(w),flush=True)
  choose(w,'light coals east');capture(w,'from-pack');game(w);n.archive(w,w+'-cancel');check(w+'-cancel',4280,False)
  if byPack:
   pack(w);select(w,'torch');choose(w,'light coals east');n.step(w,'tap Enter;wait 0.38')
  else: n.pick(w,menus(w),'torch')
  watch(w);game(w);n.archive(w,w+'-after');check(w+'-after',4290,True)
  rows=look(w,'D','lit');capture(w,'lit-camp');game(w)
 finally:n.step(w,'quit')
def reopen(w,src):
 start(w,src)
 try:
  check(src,4290,True);rows=look(w,'D','lit');capture(w,'lit-again');game(w)
  pack(w);select(w,'torch');opts=itemopts(w);print('TORCH',opts,flush=True);assert not any('light coals east' in t for t in opts);game(w);n.archive(w,w+'-back');check(w+'-back',4290,True)
 finally:n.step(w,'quit')
def mossrun(w):
 start(w,source)
 try:
  check(source,4280,False);a=menus(w);index=a.index('fire-moss');assert a[index+1]=='light coals'
  n.pick(w,a,'fire-moss');watch(w);game(w);n.archive(w,w+'-after');check(w+'-after',4290,True,2)
 finally:n.step(w,'quit')
if __name__=='__main__':
 visit('camp',False);visit('pack',True);reopen('world-again','camp-after');reopen('pack-again','pack-after');mossrun('moss')
