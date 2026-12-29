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
actor, at, player = locate("2699")
buyer, buyer_at, buyer_body = locate("17837")
box, box_at, box_body = locate("17854")
cargo, cargo_at, cargo_body = locate("17855")
holder = field_ref(cargo_body, "InInventory")
pattern = re.escape(mark("Entity.Begin")) + rb"\x01([\x01-\x7f])([0-9a-z]+)\x01([\x01-\x7f])([A-Za-z0-9_]+)"
notice = None
for m in re.finditer(pattern, raw):
    bp = m.group(4)[:m.group(3)[0]].decode()
    if bp != "SoddenRouteNotice":
        continue
    if cells.get(int_at(m.start() - 4)) == (8,11):
        notice = raw[m.start():raw.index(mark("Entity.End"), m.end())]
        break
order = None
if notice is not None and b"PeatWorksClayOrderPart" in notice:
    order = {key:field_ref(notice, key) for key in ("Budget", "Escrow", "Payout", "Phase", "LoadingX", "LoadingY", "ExpiresAt", "Revision", "Cargo", "Stock")}
    order["sameCargo"] = order["Cargo"] == cargo
    order["savedRouteFirm"] = string("firm") in notice
print(json.dumps({"zone":metadata["ActiveZoneID"], "tick":metadata["Turn"], "hp":metadata["HPSummary"],
    "playerAt":at,"drams":field_ref(player,"Drams"),"buyerAt":buyer_at,"boxAt":box_at,
    "cargoID":"17855","cargoAt":cargo_at,
    "custody":"box" if holder==box else "buyer" if holder==buyer else "player" if holder==actor else holder,
    "order":order},indent=2))
