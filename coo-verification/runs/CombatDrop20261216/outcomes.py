import sys,json,hashlib,xml.etree.ElementTree as ET,re
from pathlib import Path
r=Path(__file__).parent
def take(w,what):return (r/w/what).read_text().strip()
def line(w,s='result'):return take(w,s+'.order')
def is_log(w,text):return text in take(w,'report.labels.txt')
def emitted(w):return take(w,'hook.txt').splitlines().count('announced')
def now(w):return int(line(w).split(' ')[0])
a=ET.parse(r/'direct.xml').getroot()
print('EditMode',*[key+'='+a.get(key) for key in ['passed','failed','inconclusive','skipped']])
for t in a.iter('test-case'):
 if t.get('result')!='Passed':print(t.get('name'),t.get('result'),t.findtext('failure/message','')[:90])
assert a.get('failed')=='0' and a.get('inconclusive')=='0'
assert 'Checked 37 held melee definitions' in (r/'direct.xml').read_text()
assert 'COO_BUILD_RESULT: Succeeded errors=0' in (r/'proof-build.log').read_text()
for before,new,old,newstate in [('before-slide','shift','@64,16','at=64,16 actor=5070'),('before-redirect','handoff','@63,16','ground=5071/Dagger@62,16')]:
 assert line(before,'start')==line(new,'start')==line('ordinary','start')
 assert take(before,'hook.txt').splitlines()[0]==take(new,'hook.txt').splitlines()[0]
 assert now(before)==507 and 'cd=49' in line(before) and old in line(before)
 assert emitted(before)==1 and is_log(before,'You knock the dagger to the ground.')
 assert now(new)==497 and 'cd=0 ' in line(new) and newstate in line(new) and emitted(new)==0
 assert is_log(new,'The disarm was interrupted.') and not is_log(new,'unequips dagger') and not is_log(new,'knock the dagger')
 assert line(new).count('5071/Dagger')==1
assert 'left hand=5071/Dagger' in line('shift')
assert 'ground=5071/Dagger@63,16' in line('ordinary') and now('ordinary')==507 and 'cd=49' in line('ordinary') and emitted('ordinary')==1
assert line('cancelled','start')==line('cancelled')
assert line('re-shift','cancel')==line('shift')
for w,k in [('shift','re-shift'),('handoff','pickup-handoff'),('ordinary','pickup-ordinary'),('pickup-handoff','kept-handoff'),('pickup-ordinary','kept-ordinary')]:
 assert line(w,'saved')==line(k,'continued') and (r/k/'match.txt').exists(),k
 if k.startswith('kept-'):
  assert 'dagger (x2)' in take(k,'continued.txt') and 'ground=5071' not in line(k,'continued')
  assert int(line(k,'continued').split()[0])==10+int(line(w,'continued').split()[0])
 print(k,line(k,'continued'))
v=json.loads((r/'rescue-final-save-compatibility.json').read_text());print(v['tick'],v['hp'],v['drams'],len(v['inventory']),v['tempered'])
exec((r/'recheck.py').read_text())
