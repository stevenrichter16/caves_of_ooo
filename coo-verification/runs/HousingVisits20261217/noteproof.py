from pathlib import Path
import shutil,hashlib,xml.etree.ElementTree as ET,re
root=Path(__file__).parent
proof=Path('Docs/Verification/MachineSystems/HousingVisits20261217')
out=[]
for label in ['red2','checked','focus','labelred','labelgreen','focus2']:
 p=root/(label+'.xml')
 e=ET.parse(p).getroot()
 out.append(label+'  passed, failed, skipped  '+' '.join(e.get(k) for k in ('passed','failed','skipped'))+'  SHA256 '+hashlib.sha256(p.read_bytes()).hexdigest())
 if label=='focus2':
  assert e.get('result')=='Passed'
  out += ['Elapsed seconds '+e.get('duration')]
  cases=[x for x in e.iter('test-case') if x.get('name').startswith('HousingVisits')]
  assert len(cases)==11
  for x in cases:out.append(x.get('result')+' '+x.get('name'))
out += ['',(root/'plan.txt').read_text().strip()]
for w,f in [('past','map'),('past','revisit'),('oldlabels','ambiguous')]:
 out.append('Before '+w+' '+next(x for x in reversed((root/w/(f+'.txt')).read_text().splitlines()) if x.startswith('log: You keep')))
out += ['','Final private replay']
for line in (root/'finalvisit.txt').read_text().splitlines():
 if 'zone=' in line or line.startswith((' log:','homebox ')):out.append(line.strip())
for w in ['two','one','repack','pair','empty']:
 log=(root/w/'Player.log').read_text()
 assert not re.search('NullReferenceException|ArgumentException|IndexOutOfRangeException|Unhandled Exception',log)
 state=(root/w/'pantry.txt').read_text().splitlines()[-1]
 out.append(w+' '+state.split(' weight')[0]+ ' '+ ' '.join(re.findall('(?:box=|carried=|holds=|door=|closed=|bench=)[^ ]*',state)))
for src,dest in [('visit/beforearrival','before'),('two/away','away'),('one/one-after-load','partial'),('empty/labels','marks')]:
 shutil.copyfile(root/(src+'.png'),proof/(dest+'.png'))
out += ['',(root/'live-confirm.txt').read_text().strip()]
(proof/'proof.txt').write_text('\n'.join(out)+'\n')
