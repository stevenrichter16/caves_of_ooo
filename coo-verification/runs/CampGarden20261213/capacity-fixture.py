from pathlib import Path
import sys,struct,shutil,gzip
r=Path(__file__).resolve().parent
src=r/'first-ripe';target=r/'full-pack'
shutil.copytree(src,target)
a={};sys.argv=['',str(src)];exec((r/'walk.py').read_text().split('from collections import deque')[0],a)
f=a['field_ref'];entries=a['entries'];p=a['pid'];raw=a['raw']
pack=[(i,b,body) for i,b,body in entries.values() if p in (f(body,'InInventory'),f(body,'Equipped'))]
total=sum(f(body,'Weight')*(f(body,'StackCount') or 1) for _,_,body in pack)
i,b,body=next(row for row in pack if row[:2]==('2707','DriedMeat'))
assert total==28 and f(body,'StackCount')==2 and f(body,'Weight')==2 and f(body,'MaxStack')>=63
idx=raw.index(body)+body.index(a['string']('StackCount'))+len(a['string']('StackCount'))
change=raw[:idx]+struct.pack('<i',63)+raw[idx+4:]
assert sum(a!=b for a,b in zip(raw,change))==1
p=next(target.glob('*/Quick.sav.gz'))
p.write_bytes(gzip.compress(change));print('28 -> 150 lb; 61 supplied dried meat, one byte of decompressed private save differs; original intact')
