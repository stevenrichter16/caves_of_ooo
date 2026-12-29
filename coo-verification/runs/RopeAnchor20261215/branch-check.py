from verifyrope import *
from hashlib import sha256
def has(fn,substr):
 assert substr in ' '.join((r/fn).read_text().split()),fn
def quantity(s):
 v=snap(s);return (v[0],v[1],v[2],sum(q for _,q in v[3]),sum(flag for _,flag in v[4]))
def original():
 root=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
 pins=json.loads((r/'production-before.json').read_text())
 assert len(pins)==4 and all(sha256((root/k).read_bytes()).hexdigest()==v for k,v in pins.items())
if __name__=='__main__':
 original()
 for s in ['before-beside','paired-one','unpaired-three']:
  assert snap(s)==snap('proof-'+s+'-back')
 has('proof-before-beside/world.labels.txt','no matching landing')
 has('proof-unpaired-three/reader.labels.txt','no matching landing')
 has('proof-paired-one/reader.labels.txt','1 more')
 for s in ('pack','ledge'):
  assert quantity('proof-'+s+'-tied')==(9520,(50,7),'Overworld.12.3.1',1,2)
 assert quantity('proof-ledge-below')==(9540,(38,14),'Overworld.12.3.2',1,2)
 assert quantity('proof-return-back')==(9550,(51,7),'Overworld.12.3.1',1,2)
 print('Verified both choices, actual costs, round trip and production hashes')
