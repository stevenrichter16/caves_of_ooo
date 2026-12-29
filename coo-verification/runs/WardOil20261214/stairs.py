from field import *
import subprocess
def take(w,up,goal,tag):
 key='Comma' if up else 'Period';bp='StairsUp' if up else 'StairsDown';prefix='tap LeftShift '+key
 for j in range(24):
  s=state(w)
  if ('zone='+goal+' ') in s:
   n.archive(w,tag);log(w);return
  assert s.startswith('input=Normal'),s[:250]
  n.step(w,'tap F5;wait 0.25')
  a=read(n.cur)
  here=a['cells'][a['pid']]; opts=entities(a,bp);assert opts,(bp,here)
  choices=[]
  for i,pos,_ in opts:
   move=subprocess.run([sys.executable,str(r/'walk.py'),str(n.cur),*map(str,pos)],capture_output=True,text=True)
   if not move.returncode and not move.stderr:
    keys=[k for c,k in re.findall(r'rep (\d+) (\w+)',move.stdout) for _ in range(int(c))]
    choices.append((len(keys),keys,pos))
  assert choices,(opts,here)
  _,keys,pos=min(choices)
  if here==pos:
   n.step(w,prefix+';wait 0.9')
  else:
   # Recheck when creatures move. Never toggle free travel or grant health.
   n.step(w,';'.join('tap '+k for k in keys[:5])+';wait 0.12')
 raise RuntimeError('stairs approach remained blocked at '+state(w)[:200])
if __name__=='__main__':take(sys.argv[1],sys.argv[2]=='up',sys.argv[3],sys.argv[4])
