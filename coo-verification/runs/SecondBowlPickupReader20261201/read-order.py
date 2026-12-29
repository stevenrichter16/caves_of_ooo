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

actor, player_at, player = locate("2695")
buyer, buyer_at, shelf = locate("morrowfast-owner:southern-food-vendor")
worker, worker_at, carrier = locate("morrowfast-owner:west-bank-courier")
box, box_at, storage = locate("71590")
try:
    cargo, cargo_at, fish = locate("71588")
    holder = field_ref(fish, "InInventory")
except ValueError:
    cargo, cargo_at, holder = None, None, None
pattern = re.escape(mark("Entity.Begin")) + rb"([-])([0-9a-z]+)([-])([A-Za-z0-9_]+)"
meals = []
flasks = {"player": [], "sella": []}
stock = {}
for m in re.finditer(pattern, raw):
    blueprint = m.group(4)[:m.group(3)[0]].decode()
    end = raw.index(mark("Entity.End"), m.end())
    body = raw[m.start():end]
    container = field_ref(body, "InInventory")
    identifier = m.group(2)[:m.group(1)[0]].decode()
    units = field_ref(body, "StackCount") or 1
    if container == buyer:
        stock[blueprint] = stock.get(blueprint, 0) + units
    if blueprint == "RoastedLakePerch" and container == buyer:
        meals.append(identifier)
    if blueprint == "TonicFlask" and container in (buyer, actor):
        flasks["sella" if container == buyer else "player"].append({
            "id": identifier, "count": units
        })
state = {key:field_ref(shelf,key) for key in ("Phase","Escrow","Payout","Revision","Price","Fare")}
print(json.dumps({"tick":metadata["Turn"],"hp":metadata["HPSummary"],"player":player_at,"seller":buyer_at,"mira":worker_at,
    "box":box_at,"playerDrams":field_ref(player,"Drams"),"sellaDrams":field_ref(shelf,"Drams"),"miraDrams":field_ref(carrier,"Drams"),
    "perch":"71588" if cargo is not None else None,
    "custody":"box" if holder==box else "mira" if holder==worker else "sella" if holder==buyer else holder,
    "sellaLastRestock":field_ref(shelf,"LastRestockTurn"),"sellaMealIDs":meals,"tonicFlasks":flasks,"sellaStock":stock,"order":state},indent=2))
