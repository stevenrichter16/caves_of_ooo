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
def read_text(start):
    if raw[start] != 1 or raw[start+1] >= 128: raise ValueError(start)
    return raw[start+2:start+2+raw[start+1]].decode(), start+2+raw[start+1]
clouds=[]; local={}; pack=[]
for m in re.finditer(re.escape(mark("Entity.Begin")),raw):
    i=m.start()
    try:
        identifier, p = read_text(i+4)
        blueprint, p = read_text(p)
    except (ValueError,UnicodeDecodeError,IndexError):
        continue
    token=int_at(i-4); cell=cells.get(token)
    end=raw.index(mark("Entity.End"),p); body=raw[i:end]
    if cell and 41<=cell[0]<=52 and 8<=cell[1]<=17:
        local.setdefault(str(cell),[]).append(blueprint+":"+identifier)
    if cell and b"GasPool" in body and identifier.startswith("gas_") and 41<=cell[0]<=52:
        clouds.append({"id":identifier,"at":cell,"density":field_ref(body,"_density"),"creator":field_ref(body,"Creator")})
    if field_ref(body,"InInventory")==actor and blueprint in ("HandBellows","AcidCrust","LiquidFlask","SilverSand"):
        pack.append((identifier,blueprint,field_ref(body,"StackCount")))
effects=[name for name in ("GasPoisoned","Poisoned","Charred","Wet","Drenched") if name.encode() in player]
print(json.dumps(dict(tick=metadata["Turn"],position=at,hp=metadata["HPSummary"],clouds=clouds,pack=pack,effects=effects,nearby=local),indent=2))
