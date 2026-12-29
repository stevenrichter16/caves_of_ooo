from proofs import *
import xml.etree.ElementTree as ET
import re,json
def raw(name,base='result'):
 return (r/name/(base+'.txt')).read_text().strip()
def line(name):
 return raw(name,'vault').splitlines()[-1]
def status(name):
 s=raw(name)
 return [l for l in s.splitlines() if l.startswith(('zone=','effects=','patch frame=','subject '))]
def logs(name):
 return [l[5:] for l in raw(name).splitlines() if l.startswith('log:')]
def check(prefix):
 items=['strike','onto','over','normal','cancel']
 ledger={}
 for k in items+['hide']:
  j=prefix+'-'+k
  a=raw(j)
  rows=status(j)
  detail=line(j)
  charge=int(re.search(r'cd=(\d+)',detail)[1])
  contacts=(r/j/'contacts.txt').read_text().splitlines() if (r/j/'contacts.txt').exists() else []
  attacks=[x for x in contacts if x.startswith('2699 you ')]
  assert 'frozen=False poised=False cd=0' in raw(j,'vault').splitlines()[0]
  assert len(attacks)==int(k=='normal'),(k,attacks)
  if k in ('hide','cancel'):
   assert charge==0 and place(a)==place(raw(j,'before')) and 'frame=19788 ice=False' in a and not contacts
   if k=='hide':
    assert mode(a)=='AwaitingDirection' and 'No clear Vault landing' in logs(j)[-1] and 'sari-snake' not in logs(j)[-1] and mode(raw(j,'leave'))=='Normal'
    assert all('cursor=AbilityTarget 42,11 visible=True explored=True' in raw(j,page) for page in ('aim','reveal','conceal','result'))
    assert [s.split('s1shown=')[-1].split(' ')[0] for s in raw(j,'vault').splitlines()][:6]==['True','False','False','True','True','False']
   else:assert mode(a)=='Normal'
  elif k=='normal':
   assert 'trap springs under you' not in a and 's0 sari-snake 40,11' in attacks[0] and charge==14 and 'at=40,12' in place(a)
  elif k=='over':
   assert 'at=42,12' in place(a) and charge==14 and 'frozen=False poised=True' in detail
   assert 'trap springs under sari-snake' in a and any('s0 ' in l and 'frozen=True' in l for l in rows)
  else:
   assert 'frozen=True poised=False' in detail and 'frame=spent ice=True' in a and charge==13
   assert 'You vault to the chosen landing' not in a and 'You vault into a melee strike' not in a and 's1hp=14' in detail
   assert any('lose your footing' in l or ('You land but cannot strike' if k=='strike' else 'You land but cannot steady yourself') in l for l in logs(j))
  ledger[k]=dict(receipt=detail,state=rows,log=logs(j),contact=contacts)
  print(j,detail,'player attacks',len(attacks))
  if prefix=='live' and k!='hide':
   assert 'reloaded '+j+'-save' in (r/('after-'+k+'.log')).read_text()
   assert compare(j+'-save')==compare('after-'+k+'-saved')
   assert compare(j+'-save')['pack']==compare('earned-save')['pack']
   assert compare(j+'-save')['worn']==compare('earned-save')['worn']
 (r/(prefix+'-verified.json')).write_text(json.dumps(ledger,indent=2)+'\n')
if __name__=='__main__':check(sys.argv[1])
