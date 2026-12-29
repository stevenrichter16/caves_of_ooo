from field import *
def summary(src):
 a=read(r/src); p=a['pid']
 m=next(k for k,(i,bp,b) in a['entries'].items() if k in a['cells'] and bp=='Provisioner')
 x={}
 for key in [p,m]:
  items={}
  for k,(i,bp,b) in a['entries'].items():
   if a['field_ref'](b,'InInventory')==key:items[i]=(bp,a['field_ref'](b,'StackCount') or 1)
  x['player' if key==p else 'seller']=dict(drams=a['field_ref'](a['entries'][key][2],'Drams'),held=items)
 x['loose']={i:a['cells'][k] for k,(i,bp,b) in a['entries'].items() if k in a['cells'] and bp=='TimberWallPanel'}
 return x
if __name__=='__main__':
 for label in ['exact','all','one','barter','sale']:
  src='match-'+label+'-paid' if label!='sale' else 'spare-sale'
  end='match-'+label+'-continued' if label!='sale' else 'spare-resave'
  if not (r/end).exists():continue
  a=summary(src);b=summary(end)
  print(label,'fresh save matches all direct goods and money',a==b)
  assert a==b
  for name in ['player','seller']:
   print(name,a[name]['drams'],'drams')
   for bp in ['TimberWallPanel','HingedTimberDoor','CampAwning','CampBox','TrailHutPlan','CandyCarrotSeed','WateringGrimoire','Emberwheat','CampBench']:
    print(bp,' '.join(i+(' x'+str(cnt) if cnt>1 else '') for i,(t,cnt) in a[name]['held'].items() if t==bp) or '-')
  print('Ground panels in Sill',a['loose'])
  assert not set(a['player']['held']).intersection(a['seller']['held'])
  assert len(a['loose'])==int(label in ('all','sale'))*4
  if label=='barter':assert all(i in a['seller']['held'] for i in ['2700','15393','17600'])
  if label=='one':assert '2701' not in a['player']['held'] and sum(n for bp,n in a['seller']['held'].values() if bp=='CandyCarrotSeed')==5
