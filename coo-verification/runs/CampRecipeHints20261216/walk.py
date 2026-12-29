import gzip
import json
import struct
import sys
from pathlib import Path

source = Path(sys.argv[1])
path = next(source.glob("*/Quick.json"))
metadata = json.loads(path.read_text())
raw = gzip.open(path.with_name("Quick.sav.gz"), "rb").read()

def string(value):
    data = value.encode()
    assert len(data) < 128, value
    return b"\x01" + bytes([len(data)]) + data

def mark(value):
    value_hash = 17
    for n in value.encode():
        value_hash = (31 * value_hash + n) & 0xffffffff
    return struct.pack("<I", value_hash)

def int_at(position):
    return struct.unpack_from("<i", raw, position)[0]

def field_ref(body, name):
    key = string(name)
    index = body.find(key)
    return None if index < 0 else struct.unpack_from("<i", body, index + len(key))[0]

zone_key = string(metadata["ActiveZoneID"])
position = raw.index(zone_key * 2) + 2 * len(zone_key) + 28
cells = {}
for x in range(80):
    for y in range(25):
        count = int_at(position + 3)
        for index in range(count):
            cells[int_at(position + 7 + index * 4)] = (x, y)
        position += 7 + count * 4

def locate(owner):
    begin = raw.index(mark("Entity.Begin") + string(owner))
    token = int_at(begin - 4)
    end = raw.index(mark("Entity.End"), begin + 6)
    return token, cells.get(token), raw[begin:end]

import re


pattern=re.escape(mark("Entity.Begin"))+rb"\x01([\x01-\x7f])"
def get_string(offset):
    assert raw[offset]==1
    length=raw[offset+1]
    return raw[offset+2:offset+2+length].decode(),offset+2+length
entries={}
for m in re.finditer(pattern,raw):
    start=m.start()
    try:
        ident,after=get_string(start+4)
        bp,_=get_string(after)
        end=raw.index(mark("Entity.End"),after)
        entries[int_at(start-4)]=(ident,bp,raw[start:end])
    except (AssertionError,ValueError,UnicodeError): pass
from collections import Counter
pid, (_,_,player) = next((key,dat) for key,dat in entries.items() if key in cells and dat[1]=="Player")
from collections import deque,defaultdict
walls=defaultdict(list)
def truth(body,field):
 pos=body.find(string(field))
 return pos>=0 and body[pos+len(string(field))]==1
for k,(ident,bp,body) in entries.items():
 if k not in cells or k==pid:continue
 if truth(body,'Solid') or bp in ('ShallowWater','DeepWater','Water','TidePool','Greatdew','MirePool','AcidPool','PeatBog') or bp in ('Innkeeper','Elder','Merchant','Villager','VillageChild'):
  walls[cells[k]].append(bp)
 if any(t in bp.lower() for t in ('fishpond','school','weir','shoal','fishing','innkeeper')):print(cells[k],bp,file=sys.stderr)
dirs=[(1,0,'D'),(-1,0,'A'),(0,1,'S'),(0,-1,'W'),(-1,-1,'Numpad7'),(1,-1,'Numpad9'),(-1,1,'Numpad1'),(1,1,'Numpad3')]
start=cells[pid];goal=tuple(map(int,sys.argv[2:4]));q=deque([(start,[])]);seen={start}
while q:
 a,keys=q.popleft()
 if a==goal:
  import itertools
  print(';'.join(f'rep {len(list(g))} {k}' for k,g in itertools.groupby(keys)));break
 for dx,dy,key in dirs:
  dest=(a[0]+dx,a[1]+dy)
  if dest not in seen and not walls.get(dest) and 0<dest[0]<79 and 0<dest[1]<24:seen.add(dest);q.append((dest,keys+[key]))
else: print('No path',walls.get(goal),file=sys.stderr)
