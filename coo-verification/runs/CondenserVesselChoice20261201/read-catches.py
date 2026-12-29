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

from re import finditer
fix = json.loads(Path(__file__).with_name("fixture-ids.json").read_text())
actor, position, _ = locate(fix["player"])
vessels = {}
for name in ("garden", "spare"):
    _, _, blob = locate(fix[name])
    vessels[name] = {"id": fix[name], "volume": field_ref(blob, "Volume"), "capacity": field_ref(blob, "Capacity"),
                     "liquid": read_liquid(blob), "inPack": field_ref(blob, "InInventory") == actor,
                     "mark": field_ref(blob, "ColorIndex"), "hasGardenLabel": string("Garden water") in blob}
vents = []
for v in fix["steam"][:2]:
    _, at, blob = locate(v["ID"])
    vents.append({"id": v["ID"], "at": at, "hasStock": field_ref(blob, "Available") is not None,
                  "available": field_ref(blob, "Available"), "capacity": field_ref(blob, "Capacity"), "last": field_ref(blob, "LastTick")})
scales = []
heat = []
for loc in finditer(mark("Entity.Begin"), raw):
    start = loc.end()
    if raw[start] != 1: continue
    size = raw[start+1]
    slug = raw[start+2:start+2+size]
    if not slug.isalnum(): continue
    is_scale = raw.startswith(string("VentScale"), start+2+size)
    is_flask = raw.startswith(string("LiquidFlask"), start+2+size)
    if not (is_scale or is_flask): continue
    _, at, blob = locate(slug.decode())
    if field_ref(blob, "InInventory") == actor and is_scale:
        scales.append({"id": slug.decode(), "count": field_ref(blob,"StackCount") or 1})
    if field_ref(blob, "InInventory") == actor and is_flask and read_liquid(blob) == "heat-proofing":
        heat.append({"id": slug.decode(), "volume": field_ref(blob,"Volume")})
print(json.dumps({"turn": metadata["Turn"], "hp": metadata["HPSummary"], "position": position,
                  "vessels": vessels, "vents": vents, "scales": scales, "heatProofing": heat}, indent=2))
