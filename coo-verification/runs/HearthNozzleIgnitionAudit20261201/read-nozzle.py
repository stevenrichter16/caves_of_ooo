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
fixture = json.loads(Path(__file__).with_name("fixture-ids.json").read_text())
p, location, actor = locate(fixture["player"])
h, hearth_at, hearth = locate(fixture["hearth"])
_, _, nozzle = locate(fixture["nozzle"])
oil_key = mark("Entity.Begin") + string(fixture["oil"])
oil = None
if oil_key in raw:
    token, oil_at, body = locate(fixture["oil"])
    oil = {"position": oil_at, "inPack": field_ref(body, "InInventory") == p}

class TileStates:
    def __init__(self):
        self.offset = raw.rindex(mark("TileState.Begin")) + 4
    def number(self):
        val = int_at(self.offset)
        self.offset += 4
        return val
    def string(self):
        size = self.number()
        assert 0 <= size <= 1024, size
        val = raw[self.offset:self.offset+size].decode()
        self.offset += size
        return val
    def layers(self):
        return dict((self.string(), self.number()) for _ in range(self.number()))
    def read(self):
        assert self.number() == 1
        table = {}
        for _ in range(self.number()):
            zone_id = self.string()
            for _ in range(self.number()):
                cell_index = self.number()
                state = {"coatings":self.layers(), "residues":self.layers(), "heat":self.number(),
                         "cold":self.number(), "charge":self.number(), "cloud":self.string(),
                         "cloudTurns":self.number()}
                if zone_id == metadata["ActiveZoneID"]:
                    table[(cell_index % 80, cell_index // 80)] = state
        assert raw[self.offset:self.offset+4] == mark("TileState.End")
        return table

tiles = TileStates().read()
matches = {}
for x in range(40, 43):
    for y in range(8, 11):
        if (x, y) in tiles:
            matches[f"{x},{y}"] = tiles[(x,y)]
fuel_key = string("FuelMass")
fuel = struct.unpack_from("<f", hearth, hearth.index(fuel_key) + len(fuel_key))[0]
print(json.dumps({"tick":metadata["Turn"], "hp":metadata["HPSummary"], "actor":location,
                  "hearthAt":hearth_at, "fuel":fuel, "nozzleInPack":field_ref(nozzle,"InInventory")==p,
                  "oil":oil, "tiles":matches}, indent=2))
