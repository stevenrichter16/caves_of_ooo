from pathlib import Path
import json,sys
s=json.loads(Path(sys.argv[1]).read_text())['data']['result']
lines=s['rows']
def ray(x1,y1,x2,y2):
    dx=abs(x2-x1);dy=abs(y2-y1);sx=1 if x1<x2 else -1;sy=1 if y1<y2 else -1
    err=dx-dy;cx=x1;cy=y1
    while (cx,cy)!=(x2,y2):
        e2=2*err
        if e2>-dy:err-=dy;cx+=sx
        if e2<dx:err+=dx;cy+=sy
        if (cx,cy)!=(x2,y2) and lines[cy][cx]=='#':return False
    return True
hits=[]
for i,row in enumerate(lines):
    for j,ch in enumerate(row):
        if ch not in '.@':continue
        if any((p['x'],p['y'])==(j,i) for p in s['sources']):continue
        near=sorted((p for p in s['sources'] if max(abs(j-p['x']),abs(i-p['y']))<=2),key=lambda p:(max(abs(j-p['x']),abs(i-p['y'])),p['ID']))
        if near and not ray(j,i,near[0]['x'],near[0]['y']):
            hits.append((j,i,near[0]['ID'],near[0]['name'],[(p['ID'],ray(j,i,p['x'],p['y'])) for p in near]))
print(hits[:38])
