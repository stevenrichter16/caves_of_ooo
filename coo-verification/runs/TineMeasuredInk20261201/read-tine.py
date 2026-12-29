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
owner = {"c6079358f8fc4e4d83fd8416612932e3": "2699", "c864550dcaa84202befdb13ec862055d": "2716"}[metadata["GameID"]]
actor, at, player = locate(owner)
items = []
inhabitants = []
pattern = re.escape(mark("Entity.Begin")) + rb"\x01([\x01-\x7f])([0-9a-z]+)\x01([\x01-\x7f])([A-Za-z0-9_]+)"
for m in re.finditer(pattern, raw):
    identity = m.group(2)[:m.group(1)[0]].decode()
    bp = m.group(4)[:m.group(3)[0]].decode()
    token = int_at(m.start() - 4)
    if token in cells and bp == "Scribe":
        inhabitants.append((identity, cells[token]))
    if bp not in {"InkVial", "WritingInkVial", "Codex05"}:
        continue
    chunk = raw[m.start():raw.index(mark("Entity.End"), m.end())]
    if field_ref(chunk, "InInventory") != actor:
        continue
    items.append({"id": identity, "bp": bp, **{
        key: field_ref(chunk, key) for key in ("Volume", "Capacity", "InkAmount", "StackCount")
        if field_ref(chunk, key) is not None
    }})
facts = {}
for name in ("concern.tine.scribe.ink.done", "concern.tine.scribe.approach", "Tine.ScribeCopyFinished"):
    phrase = string(name)
    facts[name] = [int_at(m.end()) for m in re.finditer(re.escape(phrase), raw)]
print(json.dumps({"zone": metadata["ActiveZoneID"], "tick": metadata["Turn"],
    "hp": metadata["HPSummary"], "actor": owner, "at": at, "scribes": inhabitants, "ink": field_ref(player, "Ink"),
    "drams": field_ref(player, "Drams"), "items": items, "facts": facts}, indent=2))
