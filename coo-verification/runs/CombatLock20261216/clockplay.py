from proofs import *
from ground import src
def seen(j,tag,cmd='wait .08',picture=False):
 t=act(j,cmd+';wait .49;clock '+tag,tag,picture)
 lines=(r/j/(tag+'.clock')).read_text().splitlines()
 print(lines[0],flush=True)
 print(' '.join(' '.join(l.split(' ')[1:4]) for l in lines[1:] if ' hero ' in l)[-320:],flush=True)
 print(brief(t)[-4:],flush=True)
 return t
def trial(job):
 parts=job.split(':')
 j=parts[0]
 args=parts[1:] or ['step','wait']
 start=src
 if args[0].startswith('@'):start=args.pop(0)[1:]
 with session(j,start) as w:
  q=seen(j,'start')
  if j.startswith('re-'):
   n.archive(j,j+'-resaved')
   assert compare(start)==compare(j+'-resaved'), (j,'ledger mismatch')
   print('ledger matched',j,flush=True)
  if 'isolate' in args:assert 'keep' not in args and 'save' not in args and not j.startswith('re-')
  for i,action in enumerate(args):
   shot=action[-1]=='!'
   action=action.rstrip('!')
   if action=='keep':
    n.archive(j,j+'-save')
    continue
   commands={'rt':'padstep 0 0','isolate':'quiet-thaw','step':'tap Numpad6','south':'tap Numpad2','wait':'tap Period','back':'tap Numpad4','pad':'padstep 0 -1','stay':'tap Numpad5','save':'tap F5','read':'wait .15','escape':'tap Escape'}
   t=seen(w,str(i)+'-'+action,commands[action],shot)
   if mode(t)!='Normal' or ' hp=0 ' in t:break
if __name__=='__main__':
 for j in sys.argv[1:]:trial(j)
