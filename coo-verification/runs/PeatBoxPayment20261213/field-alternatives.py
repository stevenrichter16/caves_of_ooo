from field import *
w='walk-for-pay';start(w,'standing-by-box')
walk(w,'standing-by-box',55,6,'back-at-rig')
v=rd(r/'back-at-rig');print('walk to Ressa',v,flush=True)
assert v['buyerAt']==[55,5] and v['drams']==0
step(w,'tap C;tap W;wait 0.35')
rows=snap(w,'pay-from-ressa')
print(rows[:19],flush=True);assert any('collect clay payment' in x.lower() for x in rows)
step(w,'tap '+key(rows,'collect clay payment')+';wait 0.3');archive(w,'ressa-paid')
a=rd(r/'ressa-paid');assert a['order']['Payout']==0 and a['drams']==16
step(w,'quit')
# Exercise the new pickup-time placement stamp on an already-booked old sale.
w='new-pickup';start(w,'before-pickup')
step(w,'rep 24 Period;wait 0.3');archive(w,'new-delivery')
a=rd(r/'new-delivery');print('new pickup',a,flush=True);assert a['order']['Payout']==16 and a['custody']=='buyer'
walk(w,'new-delivery',57,14,'at-new-delivery');rows=box(w);assert any('collect clay payment' in x.lower() for x in rows)
step(w,'tap '+key(rows,'collect clay payment')+';wait 0.3');archive(w,'new-paid')
v=rd(r/'new-paid');assert v['drams']==16 and v['order']['Payout']==0
step(w,'quit')
(r/'alternatives.json').write_text(json.dumps({n:rd(r/n) for n in ('back-at-rig','ressa-paid','new-delivery','new-paid')},indent=2)+'\n')
