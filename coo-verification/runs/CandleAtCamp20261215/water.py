from saltfield import *
from collections import Counter
names={'Waterskin','SunbladderShell','DrawgourdShell','RaingourdCup'}
def water(loc):
 a=read(r/loc);p=a['pid'];f=a['field_ref'];q=a['cells'][p];m=a['metadata']
 stock=[(i,bp,f(b,'Charges'),f(b,'Capacity'),f(b,'InInventory')) for k,(i,bp,b) in a['entries'].items() if bp in names and f(b,'InInventory')==p]
 water=[(i,bp,xy,f(b,'Volume'),f(b,'Stock')) for k,(i,bp,b) in a['entries'].items() if (xy:=a['cells'].get(k)) and max(abs(q[0]-xy[0]),abs(q[1]-xy[1]))<3 and (b'LiquidPool' in b or b'Well' in b or b'TileStateSource' in b)]
 row=(m['Turn'],m['ActiveZoneID'],q,m['HPSummary'],stock,water)
 return row
def check(loc):
 a=read(r/loc);p=a['pid'];f=a['field_ref']
 print(loc,Counter(bp for i,bp,b in a['entries'].values() if bp in names),water(loc),flush=True)
if __name__=='__main__':
 args=sys.argv[1:]
 for loc in args:check(loc)
