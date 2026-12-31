"""Print new square-pixel plates from numerical fields, without resampling sprites."""
import struct
import zlib
from pathlib import Path
import numpy as np

ROOT=Path(__file__).resolve().parents[2]
ART=ROOT/'Assets/Resources'
def png(file, pixels):
    def ints(*a):
        return struct.pack('>'+'I'*len(a),*a)
    def chunk(tag, body):
        return ints(len(body))+tag+body+ints(zlib.crc32(tag+body))
    data=np.asarray(pixels,dtype=np.uint8)
    height,width,channels=data.shape
    raw=b''.join(b'\0'+row.tobytes() for row in data)
    header=ints(width,height)+bytes([8,{3:2,4:6}[channels],0,0,0])
    Path(file).write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',header)+chunk(b'IDAT',zlib.compress(raw,9))+chunk(b'IEND',b''))

def palette(paints):
    return np.array([tuple(bytes.fromhex(t)) for t in paints.split()],np.uint8)

def proof(file, grid, zoom=1):
    png(file,grid.repeat(zoom,axis=0).repeat(zoom,axis=1))

def color(values, swatches):
    x=np.clip(values,0.,1.)*(len(swatches)-1)
    a=np.minimum(np.floor(x).astype(int),len(swatches)-2)
    return np.rint(swatches[a].astype(float)+(swatches[a+1].astype(float)-swatches[a])*(x-a)[...,None]).astype(np.uint8)
