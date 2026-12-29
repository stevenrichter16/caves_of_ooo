from field import read,r
import struct
def check(name,tick,hp,held,where,coin,pay,offer,food,gate,loc=(55,5)):
 d=read(r/name)
 assert d['metadata']['Turn']==tick
 e=d['entries'];f=d['field_ref']
 def one(id):
  entry,=[(k,b) for k,(i,bp,b) in e.items() if i==id]
  return entry
 def carrier(id):
  i,b=one(id)
  assert i not in d['cells']
  return e[f(b,'InInventory')][0]
 def at(id):return d['cells'][one(id)[0]]
 assert at('17836')==loc and at('17867')==(58,13) and at('17835')==(57,14) and at('17885')==(57,12)
 assert f(one('17885')[1],'IsOpen')%256==gate
 assert carrier('17868')==where
 if where=='17836':assert carrier('17888')==where
 if food: assert carrier('2707')=='17867'
 else:assert not any(i=='2707' for i,bp,b in e.values())
 b=one('17867')[1]
 assert (b'PorterMealPermit' in b)==bool(offer)
 assert (b'Ressa took one dried meat here.' in b)==(not food)
 p=one('17836')[1];spot=d['string']('Hitpoints')*2+b'\x01\x00'
 assert struct.unpack_from('<i',p,p.index(spot)+len(spot))[0]==hp
 assert (f(d['player'],'Drams') or 0)==coin
 ledger=one('16426')[1]
 assert (f(ledger,'Payout') or 0)==pay and (f(ledger,'Escrow') or 0)==held
 print(name,tick,'HP',hp,'held',held,'clay',where,'coin',coin,'pay',pay,'meal',offer,'meat',food,'door',gate,loc)
check('offered',5570,20,0,'17867',0,0,1,1,1)
check('withdrawn',5570,20,0,'17867',0,0,0,1,1)
check('promised',5660,20,0,'17867',0,0,1,1,0)
check('cancelled',5830,11,0,'17867',0,0,0,1,0)
check('before-bite',5800,11,0,'17836',0,16,1,1,1,(57,13))
check('fed',5810,16,0,'17836',0,16,0,0,1,(57,13))
check('paid',5950,16,0,'17836',16,0,0,0,0)
check('readback',6040,16,0,'17836',16,0,0,0,1)
check('healthy-home',5940,20,0,'17836',0,16,0,1,0)
check('unoffered-home',5940,11,0,'17836',0,16,0,1,0)
check('waiting',5770,11,16,'17867',0,0,1,1,1,(58,7))
check('rescinded',5770,11,16,'17867',0,0,0,1,1,(58,7))
check('deny-load',5850,11,0,'17836',0,16,0,1,1,(57,13))
check('watch-load',5850,11,0,'17836',0,16,1,1,1,(57,13))
check('deny-delivered',6010,11,0,'17836',0,16,0,1,1)
check('watch-delivered',6010,20,0,'17836',0,16,0,0,1)
check('late-home',6010,11,0,'17836',16,0,0,1,1)
