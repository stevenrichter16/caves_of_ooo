from basketcompare import *
def find():
 seen=set(); tested=0
 for d in sorted(r.parent.glob('*202612[01][0-9]'),reverse=True):
  if d.name.endswith(('20261213','20261214','20261215')):continue
  for m in d.glob('*/*/Quick.json'):
   if 'traveler' in str(m) or 'private-before-' in str(m) or m.parent.name=='d7b0103b7d1e435eb34962bece31b0bb':continue
   if m.parent.name not in {'9ba2c3d179134acc9f898addede41f94','c864550dcaa84202befdb13ec862055d','d3c56928ecec4cd0a4532b3402867974','c6079358f8fc4e4d83fd8416612932e3','50e670c30b6d48feb82756df64bd1cbc'}:continue
   try:
    meta=json.loads(m.read_text());z=meta['ActiveZoneID'];key=(z,m.parent.name)
    if key in seen:continue
    seen.add(key);a=read(m.parent.parent);p=a['pid'];f=a['field_ref'];tested+=1
    for k,(i,b,bod)in a['entries'].items():
     if b!='WovenBasket' or k not in a['cells'] or i=='morrowfast-dry-goods:cache':continue
     goods=[(j,c) for j,c,v in a['entries'].values() if f(v,'InInventory')==k]
     if any(c=='GoldCoin' for j,c in goods):
      print('candidate',m.parent.parent,z,meta['Turn'],a['cells'][p],i,a['cells'][k],goods,flush=True)
   except Exception:continue
   if tested>=130:return
 print('checked',tested)
if __name__=='__main__':find()
