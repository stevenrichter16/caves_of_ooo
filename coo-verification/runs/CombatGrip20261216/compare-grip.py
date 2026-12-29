from pathlib import Path
import hashlib,json,sys,re
from xml.etree import ElementTree as ET
r=Path(__file__).resolve().parent
q=ET.parse(r/'final.xml')
print('tests',q.getroot().attrib['passed'],'skips',[t.get('name') for t in q.iter('test-case') if t.get('result')!='Passed'][:5])
assert q.getroot().attrib['failed']=='0'
def state(branch,tag='action'):
 return (r/branch/(tag+'.order')).read_text().strip()
def logs(branch,tag='action'):
 return [s[5:] for s in (r/branch/(tag+'.txt')).read_text().splitlines() if s.startswith('log: ')]
def summary(branch,tag='action'):
 s=state(branch,tag)
 return s[:s.index(' bleed')], s.split('CanopyStrangler')[-1][-60:]
def messages(branch,key,tag='action'):
 return [x for x in logs(branch,tag) if key in x]
a=state('before','wait3')
assert '2290 player=37,9/11 grip=12619/4/-1/False' in a
for key in ['jet','zap','wait','blocked','cancel']:
 assert state(key,'loaded')==a,key
 print(key,summary(key),messages(key,'grip')[-2:],messages(key,'constriction')[-2:])
for key in ['jet','zap']:
 assert '2300 player=37,9/7 grip=12619' in state('old-'+key)
 assert '2300 player=37,9/11 grip=///' in state(key)
 assert len(messages(key,'free of the grip'))==1
assert 'is stunned and cannot act!' in ' '.join(logs('zap'))
assert 'forced=True' in (r/'jet/movements.txt').read_text()
for key in ['blocked','wait']:
 assert '2300 player=37,9/7 grip=12619' in state(key)
 assert len(messages(key,'4 constriction damage'))==1
assert state('cancel')==a
for branch in ['jet','zap','blocked','cancel','wait','haul','failure','escape','open','zap-open','clear']:
 assert (r/('re-'+branch)/'match.txt').is_file(),branch
assert state('clear','loaded')==a
assert state('clear','action')==state('re-clear','continued')
assert '2300 player=37,9/11 grip=///' in state('clear') and '12619=39,9/38' in state('clear')
assert len(messages('clear','free of the grip'))==1
print('11 matched')
fail=(r/'failed-step').read_text().strip()
win=(r/'free-step').read_text().strip()
assert state(fail)==state(fail,'repeat')==state('re-failure','next')
assert state(win).startswith('2300 player=36,10/11 grip=///')
assert len(messages(win,'free'))==1 and len(messages(fail,'next turn','repeat'))==1
of=(r/'open-failed').read_text().strip()
assert state(of)==state(of,'repeat')==state('re-open','next')==state(fail)
assert len(messages(of,'next turn','repeat'))==1
assert state('re-zap-open','next').startswith('2310 player=36,10/11 grip=///')
assert (r/'jet/movements.txt').read_text().strip().splitlines()==['12619 38,9 to 39,9 forced=True','12619 39,9 to 38,9 forced=False']
assert state('haul','saved').startswith('2300 player=39,9/36 grip=12619/0/-1/False') and 'Riverwarden#12619=40,9/52' in state('haul','saved')
assert len(messages('haul','4 drowning damage','saved'))==1
assert (r/'haul/movements.txt').read_text().count('forced=True')==2
print('escape',fail,of,win,state('re-zap-open','next'))
print('haul', state('haul','saved'),messages('haul','drowning damage','saved'))
v=json.loads((r/'rescue-final-save-compatibility.json').read_text())
pin=json.loads((r/'production-before.json').read_text())
base=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
assert len(pin)==4 and all(hashlib.sha256((base/k).read_bytes()).hexdigest()==h for k,h in pin.items())
print('production unchanged', v['tick'],v['hp'],v['drams'],len(v['inventory']))
