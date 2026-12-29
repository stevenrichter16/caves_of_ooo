from court import *
import gzip,struct,re,hashlib
def scan():
 runs=r.parent
 # First look for previously earned wounds in this traveler's recent expeditions.
 pools=['LastCounterExpedition20261214','WardOil20261214','TallySeedAccount20261214','StumpFoundingTrust20261214']
 seen=set();found=[]
 for group in pools:
  for p in (runs/group).glob('*/*/Quick.sav.gz'):
   data=p.read_bytes();finger=hashlib.sha256(data).digest()
   if finger in seen:continue
   seen.add(finger);raw=gzip.decompress(data)
   m=re.search(rb'\x01\x06Player\x01\x06Player',raw)
   if not m:continue
   mask=17
   for ch in b'Entity.End':mask=(31*mask+ch)&0xffffffff
   end=raw.find(struct.pack('<I',mask),m.start())
   if end>=0 and b'BleedingEffect' in raw[m.start():end]:found.append((str(p),end-m.start()))
 print('unique saved states examined',len(seen),'initial player matches',found,flush=True)
if __name__=='__main__':scan()
