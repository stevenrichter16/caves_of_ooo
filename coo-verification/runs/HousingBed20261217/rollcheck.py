from field import *
def check(name,turn,hp,coord=None,tick=-1):
 a=read(r/name)
 assert (turn,str(hp)+'/44')==(a['metadata']['Turn'],a['metadata']['HPSummary'])
 e=a['entries'];f=a['field_ref']
 def items(name):
  return [(k,i,b) for k,(i,bp,b) in e.items() if bp==name and (a['cells'].get(k) or f(b,'InInventory')==a['pid'])]
 def unique(name,expected):
  [(k,i,b)]=items(name)
  assert i==expected
  return k,b
 mat,body=unique('Bedroll','17562')
 assert a['cells'][mat]==(47,19) and b'BedPart,' in body
 assert next(i for k,(i,bp,b) in e.items() if bp=='LakePerch' and i=='fcb5d39678434365a33c08830dbf8d0b')
 if name in ('bare-day','fixedday'):
  assert not items('CampBedroll')
 else:
  cord,c=unique('KnotflaxCord','17672')
  assert f(c,'StackCount')==1 and f(c,'InInventory')==a['pid']
  k,b=unique('CampBedroll','17673')
  assert a['cells'].get(k)==coord and (f(b,'InInventory')==a['pid'])==(coord==None)
  assert f(b,'SetTick')==tick
  assert b.count(b'BedPart,')==int(tick>=0)
  if tick>=0:assert b'\x05Owner\x01\x042699\x01\x08Occupied\x00' in b
 print(name,turn,hp,coord,tick)
check('woven',5870,28)
check('asleep-ready',5890,28,(33,14),5870)
check('firstlight',6000,44,(33,14),5870)
check('yard-laid',6070,44,(35,17),6060)
check('yard-slept',6150,44,(35,18),6070)
check('rolled-up',6160,44)
check('dropped',6160,44,(35,18))
check('back-pack',6170,44)
check('bare-day',6000,28)
check('fixedday',6090,44)
