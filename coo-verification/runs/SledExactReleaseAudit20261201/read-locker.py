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
l, lcell, locker = locate("13286")
speedpos = player.index(string("Speed") * 2) + 2 * len(string("Speed"))
has_string = player[speedpos]
assert has_string in (0, 1)
speedpos += 1
if has_string:
    length = player[speedpos]
    assert length < 128
    speedpos += 1 + length
base, bonus, penalty, boost, minimum, maximum = struct.unpack_from("<6i", player, speedpos)
speed = max(minimum, min(maximum, base + bonus - penalty + boost))
print(f'{metadata["Turn"]} {metadata["HPSummary"]} player {pcell} Speed {speed} locker {lcell} grip {field_ref(player, "Dragged") == l}')
sled_id = "91c3ae47b322453a9284bc27322a327eb"
if (mark("Entity.Begin") + string(sled_id)) in raw:
    s, scell, sled = locate(sled_id)
    print(f'sled {scell} fitted {field_ref(sled, "Load") == l and field_ref(locker, "Sled") == s} pack {field_ref(sled, "InInventory") == p}')
stored = ["15125", "15126", "15130", "15131", "15132", "15133"]
print("same stock", all(field_ref(locate(item)[2], "InInventory") == l for item in stored))
