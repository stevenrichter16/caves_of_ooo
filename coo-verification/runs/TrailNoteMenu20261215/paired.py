from saltfield import *
import hashlib, gzip, shutil
src='../SecondBowlPerchSale20261130/arrival'
def pair():
 f=next((r/src).glob('*/Quick.sav.gz'));a=read(r/src);raw=a['raw']
 pin=hashlib.sha256(f.read_bytes()).hexdigest();print('ORIGINAL',pin,food(src))
 assert gzip.decompress(f.read_bytes())==raw
 b=next(b for i,bp,b in a['entries'].values() if i=='71588' and bp=='LakePerch' and a['field_ref'](b,'InInventory')==a['pid'])
 s=a['string']('StackCount')
 old=s+struct.pack('<i',1);new=s+struct.pack('<i',2)
 assert b.count(old)==1 and raw.count(b)==1
 data=raw.replace(b,b.replace(old,new)); assert sum(x!=y for x,y in zip(data,raw))==1
 d=r/'paired'/f.parent.name;d.mkdir(parents=True,exist_ok=False)
 (d/f.name).write_bytes(gzip.compress(data));shutil.copy2(f.parent/'Quick.json',d/'Quick.json')
 assert hashlib.sha256(f.read_bytes()).hexdigest()==pin
 assert food('paired')[1]==[('42025','PaleSalt',1),('71588','LakePerch',2)]
 print('nearby',[(a['cells'][k],bp) for k,(i,bp,b) in a['entries'].items() if k in a['cells'] and max(abs(a['cells'][k][0]-39),abs(a['cells'][k][1]-10))<=2][:26])
if __name__=='__main__':pair()
