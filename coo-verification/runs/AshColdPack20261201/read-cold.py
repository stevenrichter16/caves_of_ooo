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


def read_liquid(blob):
    key = string("LiquidId")
    pos = blob.index(key) + len(key)
    size = blob[pos + 1]
    return blob[pos + 2:pos + 2 + size].decode()

actor, where, _ = locate("2126")
_, ground, ash = locate("2385")
from re import finditer
salts={}
for match in finditer(mark('Entity.Begin'), raw):
    start=match.end()
    if raw[start]!=1 or raw[start+1]>100: continue
    end=start+2+raw[start+1]
    if not raw.startswith(string('GlacierSalt'),end):continue
    uid=raw[start+2:end].decode()
    _, loc, blob=locate(uid)
    if field_ref(blob,'InInventory')==actor:
        salts[uid]=field_ref(blob,'StackCount') or 1
_, _, water = locate("2233")
_, still_at, still = locate("2148")
field=string("Temperature")
heat=struct.unpack_from("<f",ash,ash.index(field)+len(field))[0]
print(json.dumps({"tick":metadata["Turn"],"hp":metadata["HPSummary"],"position":where,
    "ash":{"id":"2385","at":ground,"temperature":heat,"steadyHeat":field_ref(ash,"Heat"),"scaleStock":field_ref(ash,"Available")},
    "salt":salts,
    "water":{"id":"2233","liquid":read_liquid(water),"units":field_ref(water,"Volume"),"inPack":field_ref(water,"InInventory")==actor},
    "still":{"id":"2148","at":still_at}},indent=2))
