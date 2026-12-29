from basket import *
from collections import Counter
a=read(r/'grove-empty');x,y=a['cells'][a['pid']]
for key in ['StairsDown','SinkholeLip','SteamVent','CopperPipe','WineLeafSundew','PaleStalker','SariSnake','Mosshulk','CanopyStrangler','AncientGuardian']:
 hits=sorted((max(abs(xx-x),abs(yy-y)),(xx,yy),i) for i,(xx,yy),b in entities(a,key));print(key,hits[:4])
