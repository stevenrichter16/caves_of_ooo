from vine import *
def bump(w):
 start(w,'reach-beside')
 try:
  for idx in range(1,18):
   n.step(w,'tap D;wait 0.13')
   last=state(w)
   tip=last.split('log: ')[-1].splitlines()[0][:100]
   print(idx,' '.join(t[:124] for t in last.splitlines() if t.startswith(('zone=','log: ')))[-256:],flush=True)
   if 'at=58,17 ' in last or 'vine wall is destroyed' in last or 'input=Normal\n' not in last:break
  game(w);n.archive(w,w+'-end');check(w+'-end')
  n.step(w,'tap F2;wait 0.27');print(capturetext(w,'attempts')[-408:])
 finally:n.step(w,'quit')
if __name__=='__main__':bump('bump')
