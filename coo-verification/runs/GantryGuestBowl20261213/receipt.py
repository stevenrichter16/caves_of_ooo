from pathlib import Path
import subprocess,sys,json,xml.etree.ElementTree as E,hashlib,shutil
r=Path(__file__).resolve().parent;old=r.parent/'WritingVialReturn20261213'
out=Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/GantryGuestBowl20261213');out.mkdir(exist_ok=True)
groups={}
for path in [old/'gantry-grain-in-town',old/'torn-grain-in-town',r/'bowl-active-and-supplied',old/'gantry-exchange-paid-continued',r/'gave-food',r/'bowl-settled',r/'bowl-rewarded-continued']:
 g=json.loads(subprocess.check_output([sys.executable,str(r/'read-bowl.py'),str(path)]))
 g['sha256']=hashlib.sha256(next(path.glob('*/Quick.sav.gz')).read_bytes()).hexdigest()
 groups[path.name]=g
for p,n in [(old/'torn-grain-harvest/finite-row-1.png','harvest'),(old/'grain-to-exchange/exchange-handover.png','exchange'),(r/'give-meals/bowl-terms-read.png','portions'),(r/'give-meals/bowl-report-read.png','report')]:
 if not p.exists():p=p.with_name(p.name.replace('-read',''))
 assert p.is_file(),str(p);shutil.copyfile(p,out/(n+'.png'))
checks={}
for n in ['bowl-red','bowl-green']:
 x=E.parse(r/(n+'.xml')).getroot();checks[n]={k:x.get(k) for k in ('total','passed','failed','skipped','inconclusive')}
pins=json.loads((r/'source-pins.json').read_text());assert all(hashlib.sha256(Path(p).read_bytes()).hexdigest()==h for p,h in pins.items())
(out/'observations.json').write_text(json.dumps({'run':str(r),'suppliedSources':str(old),'inputFilesMatched':len(pins),'checkpoints':groups,'native':checks},indent=2)+'\n')
