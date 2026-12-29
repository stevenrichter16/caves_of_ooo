from worktest import *
def at(name):
 a=read(r/name); pid=a['pid']; f=a['field_ref']
 cells={i:(bp,a['cells'][k]) for k,(i,bp,b) in a['entries'].items() if k in a['cells'] and bp in ('TimberWallPanel','HingedTimberDoor','CampBench','CampBox','CampAwning')}
 inpack={i:bp for k,(i,bp,b) in a['entries'].items() if f(b,"InInventory")==pid}
 print(name,a['metadata']['Turn'],a['cells'][pid],len(cells),len(inpack))
 return cells,inpack
orig,stock=at('ten-with-plan')
assert len([i for i,(bp,(x,y)) in orig.items() if x<=36 and bp=='TimberWallPanel'])==10
for name,entrance,box,bench in [('east',(36,13),(34,12),(33,13)),('north',(34,11),(33,13),(34,14))]:
 final,bags=at(name+'-again')
 assert all(final[i]==v for i,v in orig.items())
 assert set(final.keys()-orig.keys())==set(stock.keys()-bags.keys())
 assert len(final)==len(orig)+8 and '17653' in bags and not (bags.keys() & final.keys())
 assert final['17654']==('HingedTimberDoor',entrance)
 assert final['17656']==('CampBox',box)
 assert final['17600']==('CampBench',bench)
 assert {p for bp,p in final.values() if bp=='TimberWallPanel' and p[0]<38}=={(x,y) for x in range(32,37) for y in range(11,16) if x in (32,36) or y in (11,15)}-{entrance}
 print(name,'all ten walls and older hut unchanged, eight parts installed, no spares, paper retained')
