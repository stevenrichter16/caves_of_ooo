from verifyspill import *
import shutil,struct,hashlib,gzip
old='../PuddleAmount20261215/'
chest=old+'field-walk-chest'
coffer=old+'field-walk-coffer'
sled='../SledExactReleaseAudit20261201/locker-sled-seed'
fitted='../SledExactReleaseAudit20261201/locker-fitted'
def seed(src,name,base,new):
 a=read(r/src)
 src=next((r/src).glob('*/Quick.sav.gz'))
 assert src.parent.name in ('50e670c30b6d48feb82756df64bd1cbc','c6079358f8fc4e4d83fd8416612932e3')
 raw=gzip.decompress(src.read_bytes());pl=a['player'];s=a['string']('Strength')*2+a['string']('');at=raw.index(pl)+pl.index(s)+len(s)
 assert struct.unpack_from('<i',raw,at)[0]==base and raw.count(pl)==1
 dest=r/name/src.parent.name;dest.mkdir(parents=True,exist_ok=False)
 fixed=raw[:at]+struct.pack('<i',new)+raw[at+4:]
 assert len(fixed)==len(raw) and sum(k!=v for k,v in zip(raw,fixed))==1
 shutil.copy2(src.parent/'Quick.json',dest/'Quick.json');(dest/src.name).write_bytes(gzip.compress(fixed))
 print(src,name,at,base,new)
def details(src):
 a=read(r/src);pl=a['player']
 def stat(k):
  s=a['string'](k)*2+a['string']('');i=pl.index(s)+len(s);b,bonus,penalty,boost=struct.unpack_from('<iiii',pl,i);return b+bonus-penalty+boost
 v=(a['metadata']['Turn'],a['metadata']['ActiveZoneID'],a['cells'][a['pid']],a['metadata']['HPSummary'],stat('Strength'),stat('Speed'),sorted((i,bp,a['cells'].get(k))for k,(i,bp,b)in a['entries'].items() if (bp in ('StoneCoffer','SoddenWorksLocker','Chest')and k in a['cells']) or bp=='CargoSled'))
 print(src,v,flush=True);return v
def view(w,src,d):
 start(w,src)
 try:
  details(src);rows=look(w,d,'look');capture(w,'actions')
  if 'examine'in rows:n.pick(w,rows,'examine');print('info',capturetext(w,'read')[:790])
  game(w);n.archive(w,w+'-back');assert details(src)==details(w+'-back')
 finally:n.step(w,'quit')
if __name__=='__main__':
 seed(coffer,'weak',18,15)
 view('before-weak','weak','D')
 view('before-locker',sled,'W')
