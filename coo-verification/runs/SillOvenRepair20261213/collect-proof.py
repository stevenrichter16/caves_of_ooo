from pathlib import Path
import os, json, gzip, hashlib, subprocess, re, shutil, sys
from xml.etree import ElementTree as E
r=Path(__file__).resolve().parent
repo=Path('/Users/steven/caves-of-ooo')
dst=repo/'Docs/Verification/MachineSystems/SillOvenRepair20261213'
dst.mkdir(exist_ok=True)
a=r.parent/'VillageOvenHarvest20261213'
for old,new in [(a/'sill-repair-before/sill-cracked.png','before.png'),(r/'release-direct/repair-at-the-oven.png','repair.png'),(r/'release-missing/guide-required.png','missing-guide.png'),(r/'release-cook/cooking-after-continue.png','cooking.png')]:
 shutil.copyfile(old,dst/new)
checks={}
for name in ['origin','release-rebuilt','release-cooked','release-persisted','without-guide-state','refusal-confirmed','farmer-origin','farmer-fixed']:
 brief=subprocess.check_output([sys.executable,str(r/'bulb.py'),str(r/name)],text=True)
 checks[name]={'save':hashlib.sha256(next((r/name).glob('*/Quick.sav.gz')).read_bytes()).hexdigest(),'observed':list(filter(lambda l: re.match(r'(10003|12492|10263|10027|7203|7205|10264)\b|^player ',l),brief.splitlines()))}
for name in ['release-rebuilt','release-persisted','farmer-fixed']:
 s=' '.join(checks[name]['observed']);assert '10027 FireClay' not in s and '10263 OvenBuildersGuide' in s
assert '10264 RoastedHearthbulb x2' in ' '.join(checks['release-persisted']['observed'])
pins=json.loads((r/'source-pins.json').read_text())
assert all(hashlib.sha256(Path(k).read_bytes()).hexdigest()==v for k,v in pins.items())
tests={}
for name in ('red','candidate','final','release'):
 p=r/(name+'.xml')
 if not p.exists():continue
 root=E.parse(p).getroot()
 tests[name]={'total':root.get('total'),'passed':root.get('passed'),'failed':root.get('failed'),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()}
(dst/'observations.json').write_text(json.dumps({'privateRun':str(r),'checkpoints':checks,'native':tests,'inputFilesVerified':len(pins)},indent=2)+'\n')
