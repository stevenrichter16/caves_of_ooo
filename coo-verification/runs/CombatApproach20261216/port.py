from meet import *
def check(w,item='healing tonic',use=False):
 with session(w,'booked-met') as j:
  a=state(w);detail(a);assert 'workshop porter at 64,17 HP 9/28' in a
  b=act(w,'tap C;tap Numpad3;wait .37','offered')
  rows=n.snap(w,'offered')
  print('choices',rows[:24],flush=True)
  assert snapshots(a)==snapshots(b)
  pick=n.key(rows,'['+item+']')
  s=re.search('forge menu cursor=(\\d+) scroll=\\d+: (.+)',b)
  print([l for l in b.splitlines() if l.startswith('forge menu')],flush=True)
  if s:
   at=int(s[1]);ix=next(i for i,l in enumerate(s[2].split(' | ')) if '['+item+']' in l);offset=ix-at
   if offset:n.step(w,'rep '+str(abs(offset))+(' Down' if offset>0 else ' Up')+';wait .35')
  else:n.step(w,'rep 5 Down;wait .31')
  capture(w,'choice')
  print('selected', (r/w/'choice.labels.txt').read_text().splitlines()[-7:],flush=True)
  s=act(w,'tap F1;wait .38','examine')
  capture(w,'f1')
  print((r/w/'f1.labels.txt').read_text()[:506],flush=True)
  b=act(w,'tap Escape;wait .37','back')
  assert snapshots(a)==snapshots(b) and mode(b)=='WorldActionMenuOpen'
  if not use:
   c=act(w,'tap Escape;wait .27','cancel');assert mode(c)=='Normal' and snapshots(a)==snapshots(c)
   return
  c=act(w,'tap '+pick+';wait .97','after',True)
  detail(c);print(brief(c)[-8:],flush=True)
  assert 'tick=7550' in c and mode(c)=='Normal'
  n.archive(w,w+'-save')
if __name__=='__main__':check(*sys.argv[1:])
