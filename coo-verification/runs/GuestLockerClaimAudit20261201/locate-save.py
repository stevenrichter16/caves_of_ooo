import gzip
import json
from pathlib import Path
import struct
import sys

archive = Path(sys.argv[1])
path = next(archive.glob('*/Quick.json'))
metadata = json.loads(path.read_text())
raw = gzip.open(path.with_name('Quick.sav.gz'), 'rb').read()

def field(value):
    data = value.encode()
    return b'\x01' + bytes([len(data)]) + data

def mark(value):
    value_hash = 17
    for byte in value.encode():
        value_hash = (31 * value_hash + byte) & 0xffffffff
    return struct.pack('<I', value_hash)

def integer(position):
    return struct.unpack_from('<i', raw, position)[0]

key = field(metadata['ActiveZoneID'])
position = raw.index(key * 2) + 2 * len(key) + 28
anchors = {}
for x in range(80):
    for y in range(25):
        count = integer(position + 3)
        for index in range(count):
            anchors[integer(position + 7 + index * 4)] = (x, y, bool(raw[position + 1]))
        position += 7 + count * 4

print(metadata['Turn'], metadata['HPSummary'])
position = 0
marker = mark('Entity.Begin')
filters = tuple(sys.argv[2:] or ('Player', 'TentRightHost', 'WellmeetGuestLocker', 'Sari', 'Snake', 'Gnome'))
while (begin := raw.find(marker, position)) >= 0:
    position = begin + 4
    try:
        if raw[position] != 1:
            continue
        name_end = position + 2 + raw[position + 1]
        identity = raw[position + 2:name_end].decode()
        if not identity.isdigit() or raw[name_end] != 1:
            continue
        blueprint = raw[name_end + 2:name_end + 2 + raw[name_end + 1]].decode()
        anchor = anchors.get(integer(begin - 4))
        if anchor and any(part.casefold() in blueprint.casefold() for part in filters):
            print(identity, blueprint, anchor)
    except (IndexError, UnicodeError):
        continue
