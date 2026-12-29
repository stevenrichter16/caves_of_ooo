from pathlib import Path
import sys,shutil,gzip,struct
r=Path(__file__).parent
for src,target in [('origin','burden-origin'),('by-client','burden-client')]:
 if (r/target).exists():continue
 a={};sys.argv=['',str(r/src)];exec((r/'walk.py').read_text().split('from collections import deque')[0],a)
 f=a['field_ref'];p=a['pid']
 pack=[(i,b,body) for i,b,body in a['entries'].values() if p in (f(body,'InInventory'),f(body,'Equipped'))]
 total=sum((f(body,'Weight') or 0)*(f(body,'StackCount') or 1) for _,_,body in pack)
 _,_,body=next(row for row in pack if row[:2]==('2707','DriedMeat'))
 assert total==27 and f(body,'StackCount')==2 and f(body,'MaxStack')>=61
 raw=a['raw'];idx=raw.index(body)+body.index(a['string']('StackCount'))+len(a['string']('StackCount'))
 change=raw[:idx]+struct.pack('<i',61)+raw[idx+4:];assert sum(i!=j for i,j in zip(raw,change))==1
 shutil.copytree(r/src,r/target);next((r/target).glob('*/Quick.sav.gz')).write_bytes(gzip.compress(change))
 print(src,total,'to 145 by adding 59 dried meat on private copy')
