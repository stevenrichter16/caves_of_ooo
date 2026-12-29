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

actor,player_at,player=locate("2695")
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
smiths=[(token, dat) for token,dat in entries.items() if token in cells and dat[1]=="Weaponsmith"]
assert len(smiths)==1,[(token,dat[:2]) for token,dat in smiths]
smith,(sid,sbp,body)=smiths[0]
def held(token):
    return [dict(id=ident,bp=bp,count=field_ref(item,"StackCount") or 1,edge=b"EnhancementChoirIron" in item,bonus=field_ref(item,"BonusDamage")) for k,(ident,bp,item) in entries.items() if field_ref(item,"InInventory")==token and bp in ("ChoirIron","LongSword","SilverSand","FrostLichen","FireMoss","SparkRoot")]
print(json.dumps(dict(tick=metadata["Turn"],at=player_at,smith_at=cells[smith],smith=sid,player=held(actor),stock=held(smith),last=field_ref(body,"LastSpecialTick"),generation=field_ref(body,"Generation"),wallet=field_ref(player,"Drams")),indent=2))
