from pathlib import Path
import xml.etree.ElementTree as ET
d=Path(__file__).parent
def tests(path):
 t=ET.parse(path);return {a.get('fullname'):(a.get('result'),a.findtext('failure/message','').strip(),a.findtext('failure/stack-trace','').strip()) for a in t.iter('test-case')}
prev=tests(d.parent/'UnderfootGather20261215'/'combined.xml')
now=tests(d/'final.xml')
errs={n for n in now if now[n][0]!='Passed'}
print(len(now),len(now)-len(errs),len(errs),'overlap',len(now.keys()&prev.keys()))
for n in sorted(errs):print(n,prev.get(n,('NA',))[0],prev[n][1]==now[n][1],prev[n][2]==now[n][2])
assert len(errs)==3 and all(prev[n][:2]==now[n][:2] for n in errs)
assert all(now[n][0]=='Passed' for n in now if 'StairTravel' in n or 'StairsAvoidOnly' in n or 'ANewlyDisclosedNest' in n)
