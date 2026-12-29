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
crop_id = fix["crops"][0]["ID"]
_, at, crop = locate(crop_id)
_, bed_at, bed = locate("5780")
print(json.dumps({"turn":metadata["Turn"], "hp":metadata["HPSummary"], "position":position,
                  "vessels":vessels, "crop":{"id":crop_id,"at":at,"moisture":field_ref(crop,"MoistureTicks"),
                                            "growth":field_ref(crop,"TicksInStage"),"stage":field_ref(crop,"GrowthStage"),"wetGround":string("^w") in crop},
                  "bed": {"id":"5780","at":bed_at,"lastRainWindow":field_ref(bed,"LastNaturalRainWindow")}}, indent=2))
