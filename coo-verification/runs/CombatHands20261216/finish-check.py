from pathlib import Path
from again import check
import sys,json,hashlib,xml.etree.ElementTree as X
r=Path(__file__).resolve().parent
def line(w,t):return (r/w/(t+'.order')).read_text().strip()
def logs(w,t):
 return [l[5:] for l in (r/w/(t+'.txt')).read_text().splitlines() if l.startswith('log: ')]
def count(w,t,needle):return sum(needle in x for x in logs(w,t))
def obs(w,t):return next(s for s in (r/w/(t+'.txt')).read_text().splitlines() if s.startswith('zone=')).strip()
def tests():
 x=X.parse(r/'final.xml')
 assert (x.getroot().get('passed'),x.getroot().get('failed'))==('910','0')
 assert [t.get('name') for t in x.iter('test-case') if t.get('result')!='Passed']==['GenerateSavedPartContract']
 red=X.parse(r/'red.xml')
 assert red.getroot().get('failed')=='10'
 assert {t.get('fullname') for t in red.iter('test-case')}<={t.get('fullname') for t in x.iter('test-case') if t.get('result')=='Passed'}
 print('910 passed, generator only skip, all 27 first tests verified', flush=True)
def saves():
 a=check('rescue-final-traveler-copy');b=check('rescue-final-traveler-resaved')
 assert a==b and len(a['worn'])==7 and a['tick']==24337
 orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
 pin=json.loads((r/'production-before.json').read_text())
 assert len(pin)==4 and all(hashlib.sha256((orig/k).read_bytes()).hexdigest()==v for k,v in pin.items())
 print('original pins match',a['tick'],a['drams'],len(a['worn']))
def main():
 tests()
 for w in ('water','mire'):
  for i in range(4):
   k='after'+str(i)
   assert obs(w,k)==obs('prior-'+w,k),(obs(w,k),obs('prior-'+w,k))
   assert count('prior-'+w,k,'damage from the bog mire coating')==0
   assert count(w,k,'You take 1 damage from the bog mire coating.')==(i+1 if w=='mire' else 0)
  print(w,line(w,'after3'))
 for w in ['mire','water','heal','loaded-mire']:
  a='loaded-'+w if w!='loaded-mire' else 'loaded-clean'
  assert (r/a/'match.txt').exists() and line(w,'saved')==line(a,'continued')
  print(a,line(a,'continued'))
 saves()
if __name__=='__main__':main()
