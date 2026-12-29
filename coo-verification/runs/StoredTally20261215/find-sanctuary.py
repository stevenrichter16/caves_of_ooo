from operation import *
ids=set();candidates=[]
for folder in sorted(r.parent.glob('*2026121[45]')):
 for p in folder.glob('*/*/Quick.json'):
  try:
   m=json.loads(p.read_text());z=m['ActiveZoneID']
   if not z.startswith('Overworld.'):continue
   ident=(m['GameID'],z)
   if ident in ids:continue
   ids.add(ident);a=read(p.parent.parent);f=a['field_ref'];x,y=a['cells'][a['pid']]
   for k,(i,bp,b) in a['entries'].items():
    if k in a['cells'] and bp in ['Shrine','RiverShrine']:
     xx,yy=a['cells'][k];candidates.append((max(abs(x-xx),abs(y-yy)),bp,i,(xx,yy),(x,y),f(a['player'],'Drams')or 0,m['HPSummary'],z,'../'+folder.name+'/'+p.parent.parent.name))
  except Exception as e:continue
print(len(ids),'zones,',len(candidates),'sites');print(*sorted(candidates)[:12],sep='\n')
