from shop import *
goods=('HingedTimberDoor','CampAwning','CampBox','TrailHutPlan','TimberWallPanel')
def outcome(s):
 a=read(r/s);me=a['pid'];p=next(k for k,(name,bp,b) in a['entries'].items() if k in a['cells'] and bp=='Provisioner')
 own=lambda k,bp:[name for name,t,b in a['entries'].values() if t==bp and a['field_ref'](b,'InInventory')==k]
 report={}
 for label,i in [('actor',me),('merchant',p)]:
  report[label]=(a['field_ref'](a['entries'][i][2],'Drams'),{bp:own(i,bp) for bp in goods})
 print(s,report)
 return report
def compare(w,room):
 first(w,room)
 text=(r/w/'proof-all.labels.txt').read_text()
 assert '1 × hinged timber door' in text and '1 × shade awning' in text and '1 × camp box' in text and '271 drams.' in text
 if room==18:
  assert '12 lb over the pack limit' in text
  assert 'Edit offer' in text and 'Yes, confirm' not in text
  for j,command in enumerate(['tap Enter','tap Y','pad South','cook-click Edit offer','tap Escape']):
   edit=show(w,command,'edit'+str(j))
   worked=any('271 drams.' in x for x in edit) and not any('Edit offer' in x for x in edit)
   print('edit',command,worked,flush=True)
   assert 'drams=500' in state(w)
   if worked and j<4:
    offer=show(w,'tap O','again'+str(j));assert 'Edit offer' in str(offer)
   elif not worked and j==4:raise AssertionError(edit[-8:])
  edit=show(w,'tap Left;tap O','proof-pair')
  print(edit[-7:]);assert '180 drams.' in str(edit) and '83 lb' in str(edit) and '1 × camp box' not in str(edit)
 else:assert '95 lb' in text and 'over the pack limit' not in text
 q=show(w,('pad South' if room==30 else 'tap Y')+';wait .38','shelf')
 assert 'hinged timber door' not in q[:q.index('Your pack')],q[:55]
 st=show(w,'tap Escape;wait .22')
 n.archive(w,w+'-paid')
 finish(w)
 out=outcome(w+'-paid');a,b=out['actor'],out['merchant']
 assert a[0]==(320 if room==18 else 229) and a[0]+b[0]==821
 assert len(a[1]['TimberWallPanel'])==4
 assert len(b[1]['TrailHutPlan'])==1 and not a[1]['TrailHutPlan']
 for bp in goods[:3]:
  assert len(a[1][bp]+b[1][bp])==1
  assert bool(a[1][bp])==(bp!='CampBox' or room!=18)
 w2=w+'-return';launch(w2,w+'-paid')
 n.archive(w2,w+'-returned')
 finish(w2);assert out==outcome(w+'-returned')
def legacy(w):
 src='../HousingDoor20261217/loose-after'
 launch(w,src);n.archive(w,w+'-door');finish(w)
 for name in (src,w+'-door'):
  a=read(r/name);dd=[(i,a['field_ref'](b,'InInventory')==a['pid'],b'Commerce' in b) for i,bp,b in a['entries'].values() if bp=='HingedTimberDoor']
  print('legacy',name,dd);assert any(i=='17609' and held and c==(name!=src) for i,held,c in dd)
if __name__=='__main__':
 prefix=sys.argv[1];compare(prefix+'-pair',18);compare(prefix+'-full',30);legacy(prefix+'-legacy')
