from pathlib import Path
import shutil,hashlib,xml.etree.ElementTree as ET,re
root=Path(__file__).parent
proof=Path('Docs/Verification/MachineSystems/HousingTrail20261217')
proof.mkdir(exist_ok=True)
out=[]
for label in ['red','green','focus','latered','lategreen','focus2']:
 p=root/(label+'.xml')
 e=ET.parse(p).getroot()
 out.append(label+'  passed, failed, skipped  '+' '.join(e.get(k) for k in ('passed','failed','skipped'))+'  SHA256 '+hashlib.sha256(p.read_bytes()).hexdigest())
 if label=='focus2':
  assert e.get('result')=='Passed'
  out += ['Elapsed seconds '+e.get('duration')]
  cases=[x for x in e.iter('test-case') if x.get('name').startswith('HousingTrail')]
  assert len(cases)==20
  for x in cases:out.append(x.get('result')+' '+x.get('name'))
def text(path):
 return (root/path).read_text()
out += ['','First attempt. Box down, next C menu at (46,13). The only kit is a panel.',text('north/cloth-menu.labels.txt').rstrip()]
for src,label in [('trials.txt','Earlier, shade first'),('reviewed.txt','Final, resume at seven panels, box first')]:
 data=text(src)
 assert 'Traceback' not in data
 out+=['',label]
 for row in data.splitlines():
  if 'zone=' in row or row.startswith(('place-','LIMIT','cloth ','awning ','boxfirst ','box ','door ','shelter ','interior ','stowed ',' log: ')):
   out.append(row.rstrip())
for w in ['clean','east','doorfirst','eastkit','doorfirstback','eastkitback','doorfirstlast','eastkitlast']:
 log=text(w+'/Player.log')
 assert not re.search('NullReferenceException|ArgumentException|IndexOutOfRangeException|Unhandled Exception',log)
 state=text(w+'/pantry.txt').splitlines()[-1]
 assert state.count('panel=')==11 and state.count('TimberWallPanelx1')==4
 assert 'overhead=True' in state and 'closed=True' in state and 'box=17597' in state
 out.append(w+' '+state.split(' pack')[0]+ ' '+ ' '.join(re.findall('(?:box=|at=|holds=|door=|closed=|awning=|overhead=|panel=)[^ ]*',state)))
 if w.endswith('last'):assert 'LakePerchx1' in state.split(' box=')[0] and 'holds=17598-LakePerchx1' in state
for src,dest in [('cleanreturn/done','north'),('eastreturn/done','east'),('doorfirst/interior-menu','cover'),('eastkitback/food','fish')]:
 shutil.copyfile(root/(src+'.png'),proof/(dest+'.png'))
out += ['',text('safe.txt').strip()]
(proof/'proof.txt').write_text('\n'.join(out)+'\n')
shutil.copyfile(root/'draft.md',proof/'README.md')
