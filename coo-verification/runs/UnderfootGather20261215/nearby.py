from field import *
seen=set()
for name in open('candidate.log'):
 src=name.split(" ('")[0]
 if src in seen:continue
 seen.add(src)
 a=read(r.parent/src);p=a['pid'];f=a['field_ref'];x,y=a['cells'][p]
 fires=sorted((max(abs(x-c[0]),abs(y-c[1])),bp,c)for k,(i,bp,b)in a['entries'].items() if (c:=a['cells'].get(k))and ('Hearth' in bp or b'Campfire' in b or b'Burning' in b or 'Campfire' in bp))
 print(src,(x,y),fires[:3],flush=True)
