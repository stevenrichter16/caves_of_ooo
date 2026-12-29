from pact import *
def offer():
 w='direction'
 with entered(w,'old-start'):
  a=n.chat(w,'Numpad3','host')
  b=n.choose(w,a,'Is something wrong','question')
  n.step(w,'wait 1.1')
  capture(w,'terms')
  n.step(w,'tap Right;wait 1.3')
  capture(w,'other')
def claim():
 w='paid'
 with entered(w,'trial-swear-oath'):
  o=readout(w,'resume')
  assert 'state=Reportable' in o and 'hosted=1' in o and 'cloth=2699' in o
  b=n.chat(w,direction(o,'TentRightHost'),'chat')
  b=n.choose(w,b,'clan at the poles','report')
  n.step(w,'wait .93')
  capture(w,'return')
  print(n.snap(w,'return-ready')[:12],flush=True)
  n.step(w,'tap A;wait .8')
  readout(w,'pay',True);print([l for l in state(w).splitlines() if l.startswith('log:')][-8:])
  clear(w);x=readout(w,'collected',True)
  n.archive(w,'paid-end')
  print(x,flush=True)
 w='paid-check'
 with entered(w,'paid-end'):
  x=readout(w,'resume',True)
  assert 'hosted=1' in x and 'cloth=2699' in x and 'state=Reportable' not in x
  a=n.chat(w,direction(x,'TentRightHost'),'revisit')
  print(a[-25:])
  assert not any('Collect reward' in l for l in a)
def look():
 w='guest-look'
 with entered(w,'trial-swear-oath'):
  n.step(w,'tap L;tap D;wait .55')
  readout(w,'focus',True)
  print([l for l in state(w).splitlines() if l.startswith('focus=')][:1])
def direct():
 w='unsworn'
 with entered(w,src):
  n.step(w,'truce-tent plain;wait .9')
  clear(w)
  o=readout(w,'arrive')
  a=n.chat(w,direction(o,'TentRightHost'),'host')
  print(a[-19:])
  b=n.choose(w,a,'Is something wrong','proposal')
  n.step(w,'wait 1.04')
  capture(w,'alternatives')
  n.step(w,'tap '+n.key(b,'see to it')+';wait .8')
  clear(w)
  o=readout(w,'accept',True)
  assert 'sworn=False' in o and 'hosted=0' in o and ident in o
if __name__=='__main__':globals()[sys.argv[1]]()
