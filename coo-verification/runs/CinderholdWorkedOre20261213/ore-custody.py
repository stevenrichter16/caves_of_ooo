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

actor,player_at,player = locate("2695")
try:
    orrit, orrit_at, _ = locate("morrowfast-owner:southwest-craftsperson")
except ValueError:
    orrit, orrit_at = None, None
import re
matches = []
for m in re.finditer(re.escape(mark("Entity.Begin"))+rb"\x01([\x01-\x7f])([0-9a-z]+)\x01([\x01-\x7f])([A-Za-z0-9_]+)",raw):
    bp=m.group(4)[:m.group(3)[0]].decode()
    if bp not in ("SilverSand","ChoirIron","FireClay","MixedMaterialSack","IronBearingWashings"):continue
    body=raw[m.start():raw.index(mark("Entity.End"),m.end())]
    h=field_ref(body,"InInventory")
    if h==actor or (orrit is not None and h==orrit):
        matches.append([m.group(2)[:m.group(1)[0]].decode(),bp,h,field_ref(body,"StackCount") or 1])
print(json.dumps(dict(tick=metadata["Turn"],zone=metadata["ActiveZoneID"],actor=actor,at=player_at,orrit=orrit,orrit_at=orrit_at,wallet=field_ref(player,"Drams"),items=matches),indent=2))
