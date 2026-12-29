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

p, pcell, player = locate("2699")
intake_ref, intake_cell, intake = locate("15194")
guard_ref, guard_cell, guard = locate("15195")
box_ref, box_cell, box = locate("18119")
sand_ref, sand_cell, sand = locate("10241")
print(f'{metadata["Turn"]} HP {metadata["HPSummary"]} player {pcell}')
for name, cell, body in (("intake", intake_cell, intake), ("guard", guard_cell, guard), ("box", box_cell, box)):
    print(f'{name} {cell} in pack {field_ref(body, "InInventory") == p}')
print(f'guard assigned {field_ref(intake, "Defense") == guard_ref and field_ref(guard, "Site") == intake_ref}')
print("guard extended " + str(string("Extended") + bytes([1]) in guard))
print(f'sand in box {field_ref(sand, "InInventory") == box_ref} sand on ground {sand_cell is not None}')
