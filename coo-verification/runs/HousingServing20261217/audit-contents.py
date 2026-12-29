from field import read,r
def examine(name,owner,coin,gate,loc=(55,5),pay=0,hold=0):
 data=read(r/name);e=data['entries']; f=data['field_ref']
 def entry(item):
  rows=[(k,b) for k,(i,bp,b) in e.items() if i==item]
  assert len(rows)==1,(name,item,len(rows))
  return rows[0]
 def where(item):return data['cells'].get(entry(item)[0])
 def carrier(item):
  assert not where(item)
  return e.get(f(entry(item)[1],'InInventory'),[None])[0]
 assert where('17836')==loc,(name,where('17836'))
 assert where('17867')==(58,13) and where('17835')==(57,14) and where('17885')==(57,12)
 assert f(entry('17885')[1],'IsOpen')%256==gate
 assert carrier('17868')==owner,(name,owner,carrier('17868'))
 if owner!='17867':assert carrier('17888')==owner
 assert (f(data['player'],'Drams') or 0)==coin
 ledger=entry('16426')[1]
 assert (f(ledger,'Payout') or 0)==pay and (f(ledger,'Escrow') or 0)==hold,(name,f(ledger,'Payout'),f(ledger,'Escrow'))
 print(name,data['metadata']['Turn'],loc,'open' if gate else 'closed',owner,hold,pay,coin)
for n in ('standard-counter','blocked-counter','no-sale'):examine(n,'17867',0,n=='standard-counter')
examine('granted-open','17867',0,1,(57,11),hold=16)
examine('before-load','17867',0,1,(57,13),hold=16)
for n in ('loaded-inside','loaded-shut'):examine(n,'17836',0,n=='loaded-inside',(57,13),pay=16)
for n in ('open-paid','granted-paid','interrupted-paid'):examine(n,'17836',0,n=='open-paid',pay=16)
examine('settled','17836',16,0)
examine('buyer-use','2699',16,0)
examine('at-rig',None,16,0)
examine('final-paid','17836',16,0)
examine('final-interrupted','17836',0,0,pay=16)
for n,where in (('meal-box','17867'),('meal-counter','17867'),('meal-private','17836'),('still-private','17836')):
 d=read(r/n); data=d['entries'];f=d['field_ref']
 for ident,who in (('2707','17867'),('17868',where)):
  raw,=[raw for i,b,raw in data.values() if i==ident]
  assert data[f(raw,'InInventory')][0]==who
 print(n,d['metadata']['Turn'],'meat in 17867, clay in '+where)
