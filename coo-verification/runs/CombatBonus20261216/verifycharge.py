from proofs import *
from xml.etree import ElementTree as ET
def text(j,f='result.txt'):return (r/j/f).read_text()
def line(j):return text(j,'charge.txt').splitlines()[-1]
def charge(j):
 z=text(j)
 parts=line(j)
 logs=[t[5:] for t in z.splitlines() if t.startswith('log:')]
 attacks=[l for l in text(j,'contacts.txt').splitlines() if l.startswith('2699 you ')] if (r/j/'contacts.txt').exists() else []
 return dict(location=place(z),log=logs,actor=parts,attacks=attacks,state=[t for t in z.splitlines() if t.startswith(('patch frame=','effects=','subject '))])
def proof():
 results={}
 for kind in ['east','pipe','north','south','cancel','missing']:
  j='live-'+kind
  if not (r/j/'result.txt').exists():continue
  result=charge(j);logs=result['log'];val=result['actor'];z=text(j)
  results[kind]=result
  print(kind,val[:115],len(result['attacks']),flush=True)
  assert len(result['attacks'])==int(kind=='north')
  if kind in ('east','pipe'):
   assert '3840 ' in val and 'frozen=True cd=28' in val and 's1hp=14' in val
   assert 'Your charge stops before you can strike.' in logs and 'momentum damage' not in z
   assert 'trap springs under you' in z and 'frame=spent ice=True' in z
  if kind=='north':assert '3830 loc=40,12' in val and 'cd=29' in val and 's0 sari-snake 40,11' in result['attacks'][0]
  if kind=='south':assert '3830 loc=40,15' in val and 'cd=29' in val and 'You finish the charge without a strike.' in logs
  if kind in ('cancel','missing'):
   assert '3820 loc=40,12 hp=29' in val and 'cd=0' in val and 'patch frame=19788' in z
   if kind=='missing':assert 'Equip a cudgel-class weapon to use Charging Strike.' in logs
  if (r/('after-'+kind+'.log')).exists():
   result['matched']='reloaded '+j+'-save' in (r/('after-'+kind+'.log')).read_text()
   if result['matched']:assert compare(j+'-save')==compare('after-'+kind+'-saved')
 (r/'verified-outcomes.json').write_text(json.dumps(results,indent=2)+'\n')
 print('outcomes',len(results),'reloaded',sum(1 for v in results.values() if v.get('matched')))
if __name__=='__main__':proof()
