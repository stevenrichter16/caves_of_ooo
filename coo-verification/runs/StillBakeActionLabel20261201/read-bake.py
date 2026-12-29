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



from pathlib import Path
from re import finditer
fix = json.loads((Path(__file__).parents[1] / "BrineVesselIdentity20261201" / "fixture-ids.json").read_text())
p, position, player = locate(fix["player"])
_, _, fire = locate(fix["fire"])
fuel_key = string("FuelMass")
fuel = struct.unpack_from("<f", fire, fire.index(fuel_key) + len(fuel_key))[0]
def read_liquid(blob):
    key = string("LiquidId")
    pos = blob.index(key) + len(key)
    size = blob[pos + 1]
    return blob[pos + 2:pos + 2 + size].decode()
def name_of(blob, expected):
    return string(expected) in blob
vessels = {}
for name in ("brine", "flask", "cup"):
    _, _, blob = locate(fix[name])
    vessels[name] = {"id":fix[name], "volume":field_ref(blob, "Volume"), "capacity":field_ref(blob, "Capacity"),
                     "liquid":read_liquid(blob), "inPack":field_ref(blob, "InInventory") == p,
                     "marker":field_ref(blob, "ColorIndex"),
                     "labelSpelling":{key:name_of(blob,key) for key in ("Brine stock","Camp water")}}
box, box_position, _ = locate("15190")
clay = []
for loc in finditer(mark("Entity.Begin"), raw):
    start = loc.end()
    if raw[start] != 1: continue
    size = raw[start+1]
    slug = raw[start+2:start+2+size]
    if not slug.isalnum() or not raw.startswith(string("FireClay"),start+2+size): continue
    token, ground, obj = locate(slug.decode())
    owner = field_ref(obj,"InInventory")
    if owner in (p, box):
        clay.append({"id":slug.decode(), "quantity":field_ref(obj,"StackCount") or 1,
                     "inPack":owner == p, "inBox":owner == box})
_, _, mire = locate("9873")
print(json.dumps({"mire":field_ref(mire,"Volume"),"mireType":read_liquid(mire),"turn":metadata["Turn"],"hp":metadata["HPSummary"],"position":position,"fuel":fuel,
                  "vessels":vessels,"boxPosition":box_position,"clay":clay},indent=2))
