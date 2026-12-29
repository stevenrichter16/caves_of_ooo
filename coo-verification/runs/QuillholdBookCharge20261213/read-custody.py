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



from re import finditer, escape
from pathlib import Path
fix=json.loads(Path('/Users/steven/coo-verification/runs/QuillholdInkNotes20261201/fixture-ids.json').read_text())
actor, loc, player=locate(fix['player'])
desk, shelf_at, shelf=locate(fix['shelf'])
key=string('InkNoteIssued')
where=shelf.find(key)
issued = None if where < 0 else shelf[where+len(key)] != 0
end=mark('Entity.End')
select={'InkNote','InkVial','WritingInkVial','LiquidFlask','QuillholdLoanDryingBreeze','ShatteredRimeGrimoire'}
focus=[]
for m in finditer(escape(mark('Entity.Begin'))+rb'([-])([0-9a-z]+)([-])([A-Za-z0-9_]+)',raw):
    identity=m.group(2)[:m.group(1)[0]].decode()
    bp=m.group(4)[:m.group(3)[0]].decode()
    if bp not in select: continue
    chunk=raw[m.start():raw.index(end,m.end())]
    held=field_ref(chunk,'InInventory')
    if held not in (actor,desk) and identity not in (fix['book'],fix['suppliedVial']): continue
    item={'id':identity,'bp':bp,'holder':'pack' if held==actor else 'shelf' if held==desk else held}
    for field in ('Volume','Capacity','Blots','InkPaid','Charges','MaxCharges'):
        value=field_ref(chunk,field)
        if value is not None: item[field]=value
    focus.append(item)
print(json.dumps({'tick':metadata['Turn'],'hp':metadata['HPSummary'],'at':loc,'shelf':shelf_at,'issued':issued,
                  'ink':field_ref(player,'Ink'),'drams':field_ref(player,'Drams'),'objects':focus},indent=2))
