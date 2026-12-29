from hold import *
def warning(w):
 start(w,'house-bank')
 try:
  z=look(w,'D','menu')
  capture(w,'warning')
  n.pick(w,z,'examine');text=' '.join(n.snap(w,'description')[:36]);print('reader',text[:370],flush=True);capture(w,'inspect');game(w)
  assert 'Stepping here can trap you' in text and 'acid' in text and 'Getting free' in text
  assert store(w,'after-read')[:3]==(2620,(58,16),'40/40')
  n.step(w,'tap D;wait 0.28');watch(w);capture(w,'entered');store(w,'step')
 finally:n.step(w,'quit')
def stuck(w):
 start(w,'house-step')
 try:
  assert store(w,'continued')[:3]==(2630,(59,16),'35/40')
  z=look(w,'Period','underfoot')
  n.pick(w,z,'examine');print('underfoot',n.snap(w,'read')[:11],flush=True);game(w)
  for j in range(4):
   n.step(w,'tap D;wait 0.22;tap D;wait 0.25');watch(w)
   print('hold',j,[l for l in state(w).splitlines() if 'Rooted' in l][-2:],flush=True)
   if j in [0,3]:capture(w,'blocked'+str(4-j))
   s=store(w,'waited'+str(j));assert s[:3]==(2630+10*j,(59,16),str(35-4*j)+'/40') and s[3]['RootedEffect'] and s[3]['AcidicEffect']
   if j<3:n.step(w,'tap Period;wait 0.25')
  pack(w);select(w,'healing tonic');print('tonic',itemopts(w))
  n.cmd(r/'play.py','pick',w,'drink');watch(w);game(w);capture(w,'after-tonic')
  s=store(w,'tonic');assert s[:2]==(2670,(59,16)) and int(s[2].split('/')[0])>23 and not s[3]['RootedEffect'] and s[3]['AcidicEffect']
 finally:n.step(w,'quit')
def free(w,source):
 start(w,source)
 try:
  s=store(w,'in');assert s==observe(source);assert s[:2]==(2670,(59,16)) and int(s[2].split('/')[0])>23 and not s[3]['RootedEffect'] and s[3]['AcidicEffect']
  n.step(w,'tap D;wait 0.31');watch(w);capture(w,'west-behind');prior=int(s[2].split('/')[0]);s=store(w,'out')
  assert s[:2]==(2680,(60,16)) and int(s[2].split('/')[0])==prior-3 and s[3]['AcidicEffect']
 finally:n.step(w,'quit')
if __name__=='__main__':
 warning('edge')
 stuck('caught')
 free('east','caught-tonic')
 route('skirt')
