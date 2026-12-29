from pathlib import Path
import sys,json,shutil,xml.etree.ElementTree as ET
p=Path(sys.argv[1])
d=Path('Docs/Verification/MachineSystems')/p.name
link='[Play evidence](Verification/MachineSystems/'+p.name+'/README.md)'
def records(name):
 return {t.get('fullname'):t.get('result') for t in ET.parse(p/(name+'.xml')).iter('test-case')}
def record(images,doc,plan,design,mapnote,following,head,quick):
 files=(p/'owned').read_text().splitlines()
 d.mkdir(exist_ok=False)
 for (src,_),name in zip(json.loads((p/'gallery-photos.json').read_text()),images,strict=True):
  shutil.copyfile(p/src,d/(name+'.png'))
 (d/'README.md').write_text(doc.strip()+'\n\n'+' · '.join('['+c+']('+name+'.png)' for name,(_,c) in zip(images,json.loads((p/'gallery-photos.json').read_text())))+'\n')
 files.extend(map(str,sorted(d.iterdir())))
 for file,note in zip(['MACHINE-SYSTEMS-EXECUTION-PLAN','MACHINE-SYSTEMS-DESIGN','WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP'],[plan,design,mapnote]):
  f=Path('Docs')/(file+'.md')
  f.write_text(note+' '+link+'\n\n'+f.read_text())
  files.append(str(f))
 f=Path('Docs/PLAYER-ACTION-AUDIT-PLAN.md')
 s=f.read_text();i=s.index('## Next checks outdoors');j=s.index('\n## ',i+4)
 f.write_text(s[:i]+'## Next checks outdoors\n\n'+following+'\n\n## '+head+'\n\n'+quick+' '+link+'\n'+s[j:])
 files.append(str(f))
 (p/'commit-files').write_text('\n'.join(files)+'\n')
