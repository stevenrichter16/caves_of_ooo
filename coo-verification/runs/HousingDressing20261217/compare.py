from worktest import *
def at(name):
 a=read(r/name); pid=a['pid']; f=a['field_ref']
 cells={i:(bp,a['cells'][k]) for k,(i,bp,b) in a['entries'].items() if k in a['cells'] and bp in ('TimberWallPanel','HingedTimberDoor','CampBench','CampBox','CampAwning')}
 inpack={i:bp for k,(i,bp,b) in a['entries'].items() if f(b,"InInventory")==pid}
 print(name,a['metadata']['Turn'],a['cells'][pid],len(cells),len(inpack))
 return cells,inpack
orig,stock=at('../HousingBenchPlan20261217/ten-with-plan')
assert at('ten-viewed')==(orig,stock)
gap,loose=at('south-gap')
removed,=orig.keys()-gap.keys()
assert orig[removed]==('TimberWallPanel',(34,15))
assert loose=={**stock,removed:'TimberWallPanel'}
assert all(orig[i]==p for i,p in gap.items())
print("Lifted",removed)
final,bags=at('south-finished')
assert len(final)==len(orig)+8 and set(final.keys()-orig.keys())==set(stock.keys()-bags.keys())
assert '17653' in bags and not bags.keys()&final.keys()
assert final['17654']==('HingedTimberDoor',(34,15)) and final['17656']==('CampBox',(35,13)) and final['17600']==('CampBench',(34,12))
assert {p for bp,p in final.values() if bp=='TimberWallPanel' and p[0]<38}=={(x,y) for x in range(32,37) for y in range(11,16) if x in (32,36) or y in (11,15)}-{(34,15)}
assert all(final[i]==p for i,p in orig.items() if p[1][0]>38)
print("All ten original panels reused. Moved",[(i,orig[i],final[i]) for i in orig if orig[i]!=final[i]])
assert at('south-returned')==(final,bags)
print("Outside, return and resave retained all surveyed fittings and carried items.")
