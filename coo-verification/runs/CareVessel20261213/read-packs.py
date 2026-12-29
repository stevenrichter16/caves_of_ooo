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



from re import finditer, escape
actor,c,body=locate("2699")
focus=[]
for m in finditer(escape(mark("Entity.Begin"))+rb'\x01([\x01-\x7f])([0-9a-z]+)\x01([\x01-\x7f])([A-Za-z0-9_]+)',raw):
    identity=m.group(2)[:m.group(1)[0]].decode()
    bp=m.group(4)[:m.group(3)[0]].decode()
    chunk=raw[m.start():raw.index(mark("Entity.End"),m.end())]
    if field_ref(chunk,"InInventory")!=actor or bp not in ("HealingTonic","TonicFlask","ClayFlask","LiquidFlask"): continue
    focus.append({k:v for k,v in {"id":identity,"type":bp,"units":field_ref(chunk,"StackCount"),"volume":field_ref(chunk,"Volume"),"capacity":field_ref(chunk,"Capacity")}.items() if v is not None})
print(json.dumps({"tick":metadata["Turn"],"zone":metadata["ActiveZoneID"],"at":c,"purse":field_ref(body,"Drams"),"hp":metadata["HPSummary"],"pack":focus},indent=2))
