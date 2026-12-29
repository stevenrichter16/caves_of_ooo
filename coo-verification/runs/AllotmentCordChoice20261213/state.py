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
by_bp = ("KnotflaxCord","FireClay","KnotflaxCastNet","Hearthbulb","MendedFishTrap","WovenFishTrap")
goods=[dict(id=id,item=bp,units=field_ref(body,"StackCount") or 1) for _,(id,bp,body) in entries.items() if bp in by_bp and field_ref(body,"InInventory")==pid]
wells=[]
for key,(id,bp,body) in entries.items():
    if key not in cells or bp not in ("RepairRopeWell","RepairLinedWell"): continue
    field=string("Repaired")
    offset=body.find(field)
    assert offset >= 0
    wells.append(dict(id=id,bp=bp,cell=cells[key],repaired=bool(body[offset+len(field)])))
print(json.dumps(dict(tick=metadata["Turn"],zone=metadata["ActiveZoneID"],player_at=cells[pid],health=metadata["HPSummary"],purse=field_ref(player,"Drams"),goods=goods,wells=wells),indent=2))
