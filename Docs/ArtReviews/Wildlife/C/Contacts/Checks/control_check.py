"""Read only. Run in this folder with Python 3 to verify the controlled routes and recorded action pairs."""
from pathlib import Path
import csv, json, zipfile, hashlib, collections
here=Path(__file__).resolve().parent
def rows(p):
 with p.open()as f:return list(csv.DictReader(f))
def digest(v):
 return hashlib.sha256(json.dumps(v,sort_keys=True,separators=(',',':')).encode()).hexdigest()
def require(ok,what):
 if not ok:raise ValueError(what)
def pairs(path,table,name,hashcol,count):
 with zipfile.ZipFile(path)as z:
  require(z.testzip()==None,'Error within '+path.name)
  require(len(table)==len(set(v[name] for v in table))==count,'shot list')
  for r in table:
   payload=json.loads(z.read(r[name]+'.json'))
   require(digest(payload)==r[hashcol],r[name]+' unrecognized contents')
   require(len(payload['records'])==int(r['records']) and len(payload['events'])==int(r['events']),r[name]+' recorded counts')
   require(int(payload['result']['damage'])==int(r['damage']),r[name]+' incorrect loss')
 return sum(int(v['records'])for v in table),sum(int(v['events'])for v in table)
def run():
 parent=here.parent
 a=rows(here/'Actions.csv');p=rows(here/'Receipts.csv')
 print('Matched action records and events',pairs(here/'Receipts.zip',p,'label','sha256',95))
 print('Mixed action records and events',pairs(parent/'Mix/Actions.zip',rows(parent/'Mix/Rolls.csv'),'action','trace',8))
 require(len(a)==len(p)==95 and collections.Counter(x['decision']for x in a)=={'damage':50,'miss':45},'control counts')
 require(len(set(r['row']for r in a))==10,'row coverage')
 samples=rows(here/'Submitted.csv');index=collections.defaultdict(list)
 for v in samples:index[v['case']].append(v)
 for r,rec in zip(a,p):
  k=r['case'];v=index[k];observed=' '.join(sorted(set(x['phase']for x in v)))
  require(k==rec['label'] and r['damage']==rec['damage'] and r['subject']==rec['creature'],k+' mismatch')
  require(len(v)==int(r['active']) and int(r['frames'])==92 and float(r['releaseMs'])>=299.999,k+' frames')
  require(v[0]['sample']=='18' and v[0]['phase']=='0' and observed==r['phases'],k+' sequence')
  require(all(int(q['sample'])==j+18 and q['row']==r['row'] and 0<=float(q['atMs'])<=300 for j,q in enumerate(v)),k+' missing frame')
  require(int(r['start'])-int(r['end'])==int(r['damage']),k+' health')
  if r['decision']=='miss':require(all(q['templateOverlap']=='0' for q in v),k+' miss overlaps template')
  elif int(r['distance'])>1:print('Inspect separation',k,r['distance'])
 print('Recorded',len(samples),'active samples')
 print('Original takes with unsampled phases',[(r['case'],r['unsampled'])for r in a if r['unsampled']])
 other=rows(here/'Repeats.csv') if (here/'Repeats.csv').exists()else[]
 print('Still incomplete after repeats',[r['case']for r in a if r['unsampled']and not any(s['case']==r['case']and not s['unsampled']for s in other)])
 for d in ('Before','After'):
  total=0
  for scene in sorted({r['scene']for r in p}):
   f=parent/d/scene
   t=rows(f/'RealTime.csv')
   probe=json.loads((f/'real-ffprobe.json').read_text())
   require(len(t)==460==probe['validated_timestamps'] and (f/'RealTime.mp4').stat().st_size>0,scene+' file')
   require(all(int(q['video'])==i and int(q['sample'])==i%92 for i,q in enumerate(t)),scene+' order')
   require(all(int(y['pts60000'])>int(x['pts60000']) for x,y in zip(t,t[1:])),scene+' timestamps')
   total+=len(t)
  require(total==8740,d+' duration')
  print(d,total,'timestamps')
 print('No fresh game execution or video decoding. Compare the attached films and independent observations separately.')
if __name__=='__main__':run()
