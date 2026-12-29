from yard import *
from again import check as compare
from pathlib import Path
import json
def rows_b(s):return sorted(l for l in s.splitlines() if l.startswith(('zone=','effects=','patch frame=','subject ','actor: Darret')))
def inspect(j,s):
 return (r/j/s).read_text().splitlines()
def reload(j,tag='confirmed-'):
 parent=j+'-save'
 with session(tag+j,parent) as i:
  after=act(i,'watch;charge;wait .18','continued')
  a=(r/j/'result.txt').read_text()
  assert mode(after)=='Normal' and rows_b(a)==rows_b(after),(rows_b(a),rows_b(after))
  b=inspect(j,'charge.txt')[-1];e=inspect(i,'charge.txt')[0]
  assert b==e,(b,e)
  n.archive(i,i+'-resaved')
  assert compare(parent)==compare(i+'-resaved')
  print('verified',j,place(a),who(a),b[:91],flush=True)
def alternative(j):
 with session(j,'yard-save') as i:
  a=act(i,'watch;yard near;wait .21;charge;tap Digit4;wait .23;tap Numpad4;wait .27','prompt')
  assert mode(a)=='AwaitingAttackConfirm'
  b=act(i,'tap N;wait .24;tap C;tap Numpad4;wait .33','interact')
  capture(i,'options')
  key=n.key(inspect(i,'options.labels.txt'),'ask to step aside')
  c=act(i,'tap '+key+';wait .68;charge','result',True)
  print('MOVED ASIDE',brief(c)[-5:],who(c),place(c),flush=True)
  assert mode(c)=='Normal' and tick(c)==tick(a)+10 and any('steps aside' in x for x in brief(c)[-2:])
  assert 'cd=0' in inspect(i,'charge.txt')[-1]
  n.archive(i,i+'-save')
if __name__=='__main__':
 for arg in sys.argv[1:]:
  if arg.startswith('aside'):alternative(arg)
  else:reload(arg)
