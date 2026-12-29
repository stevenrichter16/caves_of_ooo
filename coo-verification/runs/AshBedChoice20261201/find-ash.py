from pathlib import Path
import gzip,json,re,struct,sys
folder=Path('/Users/steven/coo-verification')
def tok(s):
 b=s.encode(); return bytes((1,len(b)))+b
def key(s):
 h=17
 for n in s.encode():h=(31*h+n)&0xffffffff
 return struct.pack('<I',h)
marker=key('Entity.Begin')
choice={}
for root in ('runs','checkpoints','baselines'):
 for p in (folder/root).rglob('Quick.json'):
  if 'private-home' in str(p):continue
  meta=json.loads(p.read_text());z=meta.get('ActiveZoneID','');turn=meta['Turn']
  if not z.startswith('Overworld.') or (depth:=int(z.split('.')[-1])):continue
  try: b=gzip.open(p.with_name('Quick.sav.gz'),'rb').read()
  except (EOFError,OSError):continue
  if b'AshBed' not in b:continue
  i_at=lambda at:struct.unpack_from('<i',b,at)[0]
  try:
   zkey=tok(z); i=b.index(zkey*2)+2*len(zkey)+28
   cells={}
   for x in range(80):
    for y in range(25):
     c=i_at(i+3)
     if not 0<=c<=200:raise ValueError(c)
     for j in range(c):cells[i_at(i+7+4*j)]=(x,y)
     i+=7+4*c
  except (ValueError,IndexError,struct.error):continue
  ash=[];actor=None;parts=[];pnum=None
  for found in re.finditer(re.escape(marker),b):
   i=found.end()
   if i+4>=len(b) or b[i]!=1 or b[i+1]>100:continue
   n=b[i+1]; name=b[i+2:i+n+2]; bp=i+2+n
   e=i_at(i-8); at=cells.get(e)
   if at and b.startswith(tok('AshBed'),bp): ash.append((name.decode(errors='replace'), *at))
   if at and b.startswith(tok('Player'),bp):actor=at;pnum=e
   if b.startswith(tok('CampStill'),bp) or b.startswith(tok('Scraper'),bp) or b.startswith(tok('LiquidFlask'),bp):
    finish=b.index(key('Entity.End'),bp)
    parts.append((name.decode(errors='replace'),b[bp+2:bp+2+b[bp+1]].decode(),b[bp:finish]))
  if not ash or actor is None:continue
  nearby=sorted(ash,key=lambda a:max(abs(a[1]-actor[0]),abs(a[2]-actor[1])))[:3]
  distance=max(abs(nearby[0][1]-actor[0]),abs(nearby[0][2]-actor[1]))
  carry=(tok('InInventory')+struct.pack('<i',pnum)) if pnum is not None else b''
  owned=[(id,bp,'mire' if b' bog-mire' in bb or tok('bog-mire') in bb else '') for id,bp,bb in parts if carry in bb]
  key1=(z,actor,tuple(nearby),tuple(owned))
  if key1 in choice:continue
  choice[key1]=(distance,turn,meta['HPSummary'],z,actor,nearby,owned,str(p.parent.parent.relative_to(folder)))
for row in sorted(choice.values())[:45]:print(row)
