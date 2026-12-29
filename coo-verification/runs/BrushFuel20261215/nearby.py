from dryfuel import *
from collections import Counter
def survey(src):
 a=read(r/src);pid=a['pid'];f=a['field_ref'];x,y=a['cells'][pid]
 print(src,pose(src,False))
 print('pack',', '.join(sorted({bp for i,bp,b in a['entries'].values() if f(b,'InInventory')==pid and bp})))
 print('local',Counter(bp for k,(i,bp,b) in a['entries'].items()if k in a['cells'] and max(abs(a['cells'][k][0]-x),abs(a['cells'][k][1]-y))<13).most_common(35))
for src in sys.argv[1:]:survey(src)
