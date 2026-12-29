from pathlib import Path
import subprocess,hashlib,shutil,sys,json,xml.etree.ElementTree as E
r=Path(__file__).resolve().parent
out=Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/WritingVialReturn20261213')
snap={}
for state in ('sprigs-and-writing-vial','earned-writing-vial-tonic','writing-vial-after-drink','returned-shell','returned-shell-continued','rebottled-ink-vial','rebottled-continued'):
 o=json.loads(subprocess.check_output([sys.executable,str(r/'read-vial.py'),str(r/state)]))
 o['pack']={i:v for i,v in o['pack'].items() if v['blueprint'] in ('WritingInkVial','BrewedTonic','HealingTonic','SeamleafSeed','SeamleafSprig','LiquidFlask')}
 f=next((r/state).glob('*/Quick.sav.gz'));o['sha256']=hashlib.sha256(f.read_bytes()).hexdigest()
 snap[state]=o
tests={}
for n in ('vial-red','vial-green','vial-final-checks'):
 x=E.parse(r/(n+'.xml')).getroot();tests[n]={k:x.get(k) for k in ('total','passed','failed','skipped','inconclusive')}
pins=json.loads((r/'source-pins.json').read_text());assert all(hashlib.sha256(Path(p).read_bytes()).hexdigest()==h for p,h in pins.items())
for path,name in [('old-dose/vessel-agreement.png','dose.png'),('old-dose/returned-writing-vial.png','shell.png')]:
 shutil.copyfile(r/path,out/name)
(out/'observations.json').write_text(json.dumps({'run':str(r),'inputFilesMatched':len(pins),'observations':snap,'native':tests},indent=2)+'\n')
