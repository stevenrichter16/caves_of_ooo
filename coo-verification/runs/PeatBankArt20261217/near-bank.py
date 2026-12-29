from pathlib import Path
import gzip,json,struct
seen=set()
for p in Path.home().joinpath("coo-verification/runs").glob('*/*/*/Quick.json'):
 try:t=json.loads(p.read_text())
 except:continue
 if t['ActiveZoneID'] not in ['Overworld.17.6.0','Overworld.17.8.0','Overworld.16.7.0','Overworld.18.7.0'] or not (p.parent/'Quick.sav.gz').exists(): continue
 raw=gzip.open(p.parent/'Quick.sav.gz').read()
 if raw.count(b'Overworld.17.7.0Overworld.17.7.0') or raw.count((b'\x01\x10Overworld.17.7.0')*2):continue
 k=t['GameID'][:8],t['ActiveZoneID'],t['Turn']
 if k in seen:continue
 seen.add(k)
 print(*k,t['HPSummary'],'/'.join(p.parts[-4:-2]),flush=True)
