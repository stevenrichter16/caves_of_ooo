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
actor, position, _ = locate('2699')
result={'turn':metadata['Turn'],'position':position,'hp':metadata['HPSummary'],'objects':{},'flasks':{},'scale':{},'still':{},'torches':{},'clay':{}}
for loc in finditer(mark('Entity.Begin'), raw):
    start=loc.end()
    if raw[start]!=1 or raw[start+1]>100: continue
    length=raw[start+1]
    owner=raw[start+2:start+2+length]
    if not owner.isalnum():continue
    owner=owner.decode(); bp=start+2+length
    if raw[bp]!=1 or raw[bp+1]>120: continue
    blueprint=raw[bp+2:bp+2+raw[bp+1]].decode(errors='replace')
    _, ground, blob=locate(owner)
    carried=field_ref(blob,'InInventory')==actor
    if ground and 0<=ground[0]<=80 and 0<=ground[1]<=25 and blueprint not in ('Grass','CaveFloor','Dirt','CrackedDirt','Sand','LimestoneFloor'):
        result['objects'].setdefault(str(ground),[]).append(blueprint+':'+owner)
    if blueprint=='LiquidFlask' and carried:
        result['flasks'][owner]=[read_liquid(blob),field_ref(blob,'Volume')]
    if blueprint=='VentScale' and carried:
        result['scale'][owner]=field_ref(blob,'StackCount') or 1
    if blueprint=='FireClay' and carried:
        result['clay'][owner]=field_ref(blob,'StackCount') or 1
    if blueprint=='Torch' and (ground or carried or field_ref(blob,'Equipped')==actor):
        token=string('FuelMass')
        fuel=struct.unpack_from('<f',blob,blob.index(token)+len(token))[0] if token in blob else None
        result['torches'][owner]={'at':ground,'fuel':fuel,'equipped':field_ref(blob,'Equipped')==actor,'carried':carried}
    if blueprint in ('AlchemyStill','CampStill','CampHearth','AshBed','SteamVent','SpreadCookingCoals','PeatBog','MirePool') and (ground or carried):
        result['still'][owner]={'bp':blueprint,'at':ground,'carried':carried,'stock':field_ref(blob,'Available')}
print(json.dumps(result,indent=2))
