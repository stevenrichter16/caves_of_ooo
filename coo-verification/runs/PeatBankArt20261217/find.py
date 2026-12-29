from pathlib import Path
import json, subprocess,sys
seen=set()
for p in sorted(Path.home().joinpath('coo-verification/runs').glob('*/*/*/Quick.json')):
 if not any(m in p.parts[-4] for m in ('Peat','Sodden','Mire','Cutbank','Bank','Rig')):continue
 t=json.loads(p.read_text());k=t.get("Turn")
 if k in seen or t.get('ActiveZoneID')!='Overworld.17.7.0' or not (p.parent/'Quick.sav.gz').exists():continue
 seen.add(k)
 v=subprocess.run([sys.executable,str(Path(__file__).parent/'survey.py'),str(p.parents[1])],capture_output=True,text=True)
 if 'MawToad' in v.stdout:
  print(k,p.parents[1],v.stdout.splitlines()[-1],flush=True)
  if len(seen)>12:break
print("seen",len(seen),flush=True)
