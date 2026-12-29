from pathlib import Path
import shutil,hashlib,xml.etree.ElementTree as ET,re
root=Path(__file__).parent
proof=Path('Docs/Verification/MachineSystems/HousingRefit20261217')
proof.mkdir(exist_ok=True)
out=[]
for label in ['red2','green','reviewred','verify','focus2']:
 p=root/(label+'.xml')
 e=ET.parse(p).getroot()
 out.append(label+'  passed, failed, skipped  '+' '.join(e.get(k) for k in ('passed','failed','skipped'))+'  SHA256 '+hashlib.sha256(p.read_bytes()).hexdigest())
 if label=='focus2':
  assert e.get('result')=='Passed'
  out += ['Elapsed seconds '+e.get('duration')]
  cases=[x for x in e.iter('test-case') if x.get('name').startswith('HousingRefit')]
  assert len(cases)==21
  for x in cases:out.append(x.get('result')+' '+x.get('name'))
for label in ['matched','openfirst','pad','checked']:
 data=(root/(label+'.txt')).read_text()
 assert 'Traceback' not in data
 out.extend(['',label])
 for line in data.splitlines():
  if re.match('^[a-z-]+ [0-9]+ [0-9]+ input=',line) or 'Walls enclose' in line and 'exam [' in line or line.startswith('Verified original'): out.append(line.rstrip())
for w in ['return-final','joint']:
 state=(root/w/'pantry.txt').read_text().splitlines()[-1]
 assert state.startswith('4940 ') and state.count('panel=')==15 and 'closed=True' in state
 out.append(w+' '+state[:17]+' '+', '.join(re.findall('(?:panel|bench|door)=[^ ]+',state)))
for w in ['advice','return-final','opencorner','joint','pad']:
 log=(root/w/'Player.log').read_text()
 assert not re.search('NullReferenceException|ArgumentException|IndexOutOfRangeException|Unhandled Exception',log)
for k in ['aim','together','openway']:shutil.copyfile(root/'advice'/(k+'.png'),proof/(k+'.png'))
(proof/'proof.txt').write_text('\n'.join(out)+'\n')
