from field import read,r
import struct
def check(name,tick,hp,held,where,coin,pay,offer,doses,gate,loc=(55,5)):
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
 if where=='17836':assert carrier('17889')==where
 assert carrier('2707')=='17867' and carrier('17888')=='17867'
 assert (f(one('17888')[1],'StackCount') or 1)==doses
 assert (b'PoisonedEffect' in one('17836')[1])==(name=='before-treatment')
 b=one('17867')[1]
 assert (b'PorterMealPermit' in b)==bool(offer)
 assert (b'Ressa used one sumpsieve field dressing for poison.' in b)==(doses==1)
 p=one('17836')[1];spot=d['string']('Hitpoints')*2+b'\x01\x00'
 assert struct.unpack_from('<i',p,p.index(spot)+len(spot))[0]==hp
 assert (f(d['player'],'Drams') or 0)==coin
 ledger=one('16426')[1]
 assert (f(ledger,'Payout') or 0)==pay and (f(ledger,'Escrow') or 0)==held
 print(name,tick,'HP',hp,'held',held,'clay',where,'coin',coin,'pay',pay,'offer',offer,'doses',doses,'door',gate,loc)
check('aid-box',5570,20,0,'17867',0,0,0,2,1)
check('granted',5570,20,0,'17867',0,0,1,2,1)
check('dressing-counter',5660,20,0,'17867',0,0,1,2,0)
check('before-treatment',5800,15,0,'17836',0,16,1,2,1,(57,13))
check('treated',5810,12,0,'17836',0,16,0,1,1,(57,13))
check('settled',6040,12,0,'17836',16,0,0,1,1)
check('injured-done',5940,11,0,'17836',0,16,0,2,0)
check('well-done',5940,20,0,'17836',0,16,0,2,0)
check('kit-back',5570,20,0,'17867',0,0,0,2,1)
check('lapsed',6090,15,0,'17836',0,16,0,2,0)
