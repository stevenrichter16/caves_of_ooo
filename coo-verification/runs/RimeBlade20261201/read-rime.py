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
actor, at, body = locate("2699")

def string_field(data, name):
    key = string(name)
    index = data.find(key)
    if index < 0:
        return None
    pos = index + len(key)
    return data[pos+2:pos+2+data[pos+1]].decode() if data[pos] else ""

pattern = re.escape(mark("Entity.Begin")) + rb"\x01([\x01-\x7f])([0-9a-z]+)\x01([\x01-\x7f])([A-Za-z0-9_]+)"
sources = []
items = []
for m in re.finditer(pattern, raw):
    identity = m.group(2)[:m.group(1)[0]].decode()
    bp = m.group(4)[:m.group(3)[0]].decode()
    token = int_at(m.start() - 4)
    cell = cells.get(token)
    data = raw[m.start():raw.index(mark("Entity.End"), m.end())]
    if cell and bp in ("FrostVent", "IceSheet") and abs(cell[0]-62) <= 6 and abs(cell[1]-13) <= 6:
        stock = [field_ref(data, field) for field in ("Capacity", "Available", "LastTick")]
        sources.append({"id": identity, "bp": bp, "at": cell, "stock": None if stock == [None]*3 else stock})
    held = field_ref(data, "InInventory") == actor
    worn = field_ref(data, "Equipped") == actor
    if (held or worn) and bp in ("Dagger", "Scraper", "LiquidFlask", "RimeFlake", "Cloak"):
        item = {"id": identity, "bp": bp, "worn": worn}
        for field in ("Volume", "StackCount"):
            if (value := field_ref(data, field)) is not None:
                item[field] = value
        if (liquid := string_field(data, "LiquidId")) is not None:
            item["liquid"] = liquid
        if bp == "Cloak":
            item["coatData"] = sorted({match.group().decode() for match in re.finditer(rb"[A-Za-z0-9.]{3,}Proofing[A-Za-z0-9.]*", data)})
            for field in ("TurnsLeft", "TurnsTotal", "Amount"):
                if (value := field_ref(data, field)) is not None:
                    item[field] = value
        items.append(item)
print(json.dumps({"zone": metadata["ActiveZoneID"], "tick": metadata["Turn"], "hp": metadata["HPSummary"],
    "at": at, "noiseTick": field_ref(body, "NoiseTick"), "sources": sorted(sources, key=lambda source:source["at"]), "items": items}, indent=2))
