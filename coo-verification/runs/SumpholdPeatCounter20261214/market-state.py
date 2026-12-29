import json,sys
from pathlib import Path
r=Path(__file__).resolve().parent
def describe(src):
 a={};sys.argv=['',str(src)];exec((r/'walk.py').read_text().split('from collections import deque')[0],a)
 f=a['field_ref'];d=a['entries'];p=a['pid'];m=a['metadata']
 cutter=next((k for k,v in d.items() if v[0]=='23118' and k in a['cells']),None)
 return dict(zone=m['ActiveZoneID'],cell=a['cells'][p],hp=m['HPSummary'],turn=m['Turn'],money=f(a['player'],'Drams') or 0,
     quest='sumphold.cut' in str(a['player']), cutter=cutter is not None,
     stockStamps={k:f(d[cutter][2],k) for k in ('PlaceStock:Sumphold.EastCutCleared:DriedPeatBrick','PlaceStock:Sumphold.PestContract:DriedPeatBrick')} if cutter else {},
     bricks=sorted((i,f(b,'StackCount') or 1,'cutter' if f(b,'InInventory')==cutter and cutter is not None else 'traveler' if f(b,'InInventory')==p else 'other') for _,(i,bp,b) in d.items() if bp=='DriedPeatBrick'))
if __name__=='__main__':
 paths=list(sys.argv[1:]);print(json.dumps({Path(v).name:describe(Path(v)) for v in paths},indent=2))
