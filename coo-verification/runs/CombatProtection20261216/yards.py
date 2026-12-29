from chase import *
import json,sys,re
pre='../CombatPursuit20261216/fixed-regain-'
def last(j):
 return (r/j/'after.txt').read_text().strip().splitlines()[-1]
def recent(b,z):
 old=brief(b);new=brief(z)
 count=max([k for k in range(1,len(old)+1) if old[-k:]==new[:k]]or[0])
 return new[count:]
def witness(which,prefix):
 w=prefix+'-'+which
 base='seen' if which in ('seen','source') else 'hidden'
 with session(w,pre+base+'-save') as j:
  prelude='matched '+(prefix.split('_')[1] if '_' in prefix else '23')+';'+('blind-pursuer;' if which in ('source','both') else '')
  a=act(j,prelude+'check-pursuit;wait .22','before',False)
  assert 'tick=507' in a
  z=act(j,'tap Period;wait .64;check-pursuit','impact',True)
  print(w,last(j),recent(a,z),flush=True)
  assert 'tick=517' in z
  n.archive(j,w+'-save')
 with session(w+'-again',w+'-save') as j:
  c=act(j,'wait .18;check-pursuit','loaded',False)
  assert snapshots(c)==snapshots(z),(snapshots(c),snapshots(z))
  assert brief(c)==brief(z)
  assert last(w).split(' PursuitLostSight')[0]==last(j).split(' PursuitLostSight')[0],(last(w),last(j))
  n.archive(j,w+'-resaved')
 assert check(w+'-save')==check(w+'-resaved')
 lines=recent(a,z);text=' '.join(lines)
 assert 'time 517' in last(w) and 'target 64,17' in last(w)
 if which=='hidden': assert 'attacks something.' in text and 'Copperstripe' not in text and 'HP remaining' not in text and ' damage' not in text,text
 if which=='seen': assert 'Copperstripe' in text and ('HP remaining' in text or 'misses' in text or 'penetrate' in text),text
 if which=='source': assert 'Copperstripe' in text and 'marlback scrabbler' not in text and 'hand:' not in text,text
 if which=='both': assert not lines,lines
 (r/(w+'-verified.json')).write_text(json.dumps(dict(start=(r/w/'after.txt').read_text(),lines=lines,load=last(w+'-again')),indent=2)+'\n')
if __name__=='__main__':witness(sys.argv[1],sys.argv[2])
