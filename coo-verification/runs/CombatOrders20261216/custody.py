from field import *
def find(a,number):
 return next((k,b) for k,(i,bp,b) in a["entries"].items() if i==number)
def inspect(w):
 a=read(r/w);f=a["field_ref"];ck,cargo=find(a,'30805');merchant,m=find(a,'33101');porter,p=find(a,'33122')
 business={k:f(m,k) for k in ['Price','Fare','Units','Escrow','Payout','Phase','Revision']}
 owner=f(cargo,'InInventory')
 stock=f(cargo,'StackCount')
 count=sum(1 for i,bp,b in a['entries'].values() if i=='30805')
 print(w,a["metadata"]["Turn"],a['cells'].get(porter),a['entries'][owner][:2],stock,business,flush=True)
 assert count==1 and f(m,'Worker')==porter
 made = [(i,bp) for i,bp,b in a['entries'].values() if f(b,'InInventory')==merchant and b'flame-quenched long sword' in b and f(b,'TemperCount')==1]
 print('Brinna special at', f(m,'LastSpecialTick'),made)
 if w=='proof-tonic-follow':
  assert f(m,'LastSpecialTick')==7900 and made==[('33217','LongSword')] and stock==2
 else:
  assert f(m,'LastSpecialTick')==6700 and not made and stock==3
 assert (business['Units'],business['Price'],business['Fare'])==(3,7,4)
 if w.endswith('-follow'):
  assert (business['Phase'],business['Escrow'],business['Payout'],owner)==(3,0,7,merchant)
 else:
  assert (business['Phase'],business['Escrow'],business['Payout'],owner)==(2,11,0,porter)
if __name__=='__main__':
 prefix=sys.argv[1]
 inspect('booked-met')
 for k in ('tonic','fish'):
  for what in ['save','resaved','follow']:inspect(prefix+'-'+k+'-'+what)
