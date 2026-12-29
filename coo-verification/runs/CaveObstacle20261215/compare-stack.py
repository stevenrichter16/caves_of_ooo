from lend import *
from packlight import supplies
def fact(src):
 a=read(r/src);f=a['field_ref'];p=a['pid'];t,=[b for i,bp,b in a['entries'].values() if i=='2298' and f(b,'InInventory')==p]
 return a['metadata']['Turn'],a['metadata']['ActiveZoneID'],a['cells'][p],a['metadata']['HPSummary'],supplies(src),f(t,'Enabled')&255,f(t,'Temperature')
b=fact(source)
assert b==fact('camp-cancel')==fact('pack-cancel')
assert b[-2]==1
c=fact('camp-after')
assert c==fact('pack-after')==fact('world-again-back')==fact('pack-again-back')
assert c[1:]==b[1:]
m=fact('moss-after')
assert m[:4]==c[:4] and m[-2:]==c[-2:]
assert m[4]==[(i,k,count-(k=="FireMoss"),s,fuel) for i,k,count,s,fuel in c[4]]
print("Cancel",b,"\nBoth lit and reloads",c,"\nMoss",m)
