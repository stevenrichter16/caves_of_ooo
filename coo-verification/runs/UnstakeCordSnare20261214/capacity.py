from browse import *
import struct,gzip,shutil
w='at-capacity'
a=read(r/'new-armed')
src='controlled-carry-limit';dst=r/src
assert not dst.exists();shutil.copytree(r/'new-armed',dst)
raw=a['raw'];p=a['player'];field=b'CavesOfOoo.Core.InventoryPart, CavesOfOoo, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null';assert p.count(field)==1
position=raw.index(p)+p.index(field)+len(field);assert struct.unpack_from('<i',raw,position)[0]==150
slot=next(dst.glob('*/Quick.sav.gz'));slot.write_bytes(gzip.compress(raw[:position]+struct.pack('<i',26)+raw[position+4:]))
start(w,src)
try:
 q=n.cm(w,'D','unchanged-loop');print('full',q,flush=True);assert any('room in your pack' in t for t in q),q
 capture(w,'full-pack-refusal');n.step(w,'tap U;wait .15');game(w);a=snap_save(w,'refused-full')
 assert a['metadata']['Turn']==2100 and any(b=='KnotflaxSnare' and k in a['cells'] for k,(i,b,_) in a['entries'].items())
 pack(w);select(w,'hearthbulb ');n.cmd(r/'play.py','pick',w,'drop');game(w);n.archive(w,'freed-room');print('drop',json.loads(next((r/'freed-room').glob('*/Quick.json')).read_text())['Turn'],flush=True)
 q=n.cm(w,'D','space-now');print('room',q,flush=True);assert not any('Make room' in t for t in q);n.pick(w,q,'unstake snare');game(w)
 a=snap_save(w,'fit-now');f=a['field_ref'];assert not any(b=='KnotflaxSnare' and k in a['cells'] for k,(i,b,_) in a['entries'].items());assert sum(f(b,'StackCount') or 1 for i,bp,b in a['entries'].values() if bp=='KnotflaxCord' and f(b,'InInventory')==a['pid'])==2
 print('packed at limit',a['metadata']['Turn'],flush=True)
finally:n.step(w,'quit')
