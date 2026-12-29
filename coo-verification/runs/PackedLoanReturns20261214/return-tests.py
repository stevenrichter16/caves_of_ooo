import runpy
from browse import *
from outfit import close
lib=runpy.run_path(str(r/'counter-trip.py'));stable=lib['stable'];now=lib['now'];return_view=lib['return_view']
def withdraw(w):
 pack(w);select(w,'field satchel');n.cmd(r/'play.py','pick',w,'Expand contents')
 select(w,'hand sieve');q=n.snap(w,'withdraw-options');assert 'Take to pack' in q,q
 n.step(w,'tap Enter;wait 0.22');game(w)
def field(w,method,src='tally-counter',desk='95125'):
 start(w,src);b=now(w,src);d=approach(w,desk)
 try:
  if method=='withdraw':
   withdraw(w);b=stable(w,w+'-withdrawn');assert b['HandSieve'][1:] == ('2703',True)
  if method=='talk':
   q=return_view(w,d);print('talk',q,flush=True);capture(w,'tell-the-quartermaster')
   term=next(s for s in q if ('return 1 loan' in s.lower()) or ('hand them' in s.lower()) or ('here you' in s.lower()))
   n.pick(w,q,term);close(w)
  else:
   q=n.cm(w,d,'before-return');print('direct',q,flush=True);term=next(s for s in q if 'return' in s.lower() and 'sieve' in s.lower());capture(w,'return-this-sieve')
   n.pick(w,q,term);game(w)
  s=stable(w,w+'-paid');print('result',s,flush=True)
  assert s['HandSieve']==('95219',desk,False) and s['FieldSatchel']==('52775','2703',False)
  assert s['ink']==b['ink']+3 and s['drams']==b['drams'] and s['at']==b['at']
 finally:n.step(w,'quit')
 start(w+'-reload',w+'-paid')
 try:
  c=stable(w+'-reload',w+'-continued');assert c==s
  if desk=='95125':
   n.chat(w+'-reload',d,'desk-again');q=lib['ready'](w+'-reload','rack-greeting');n.step(w+'-reload','tap '+n.key(q,'work tools')+';wait 0.2');q=lib['ready'](w+'-reload','rack');print('rack',q,flush=True);capture(w+'-reload','sieve-on-rack');assert any('Hand sieve | 8 Ink, 4 back' in t for t in q)
 finally:n.step(w+'-reload','quit')
if __name__=='__main__':field(sys.argv[1],sys.argv[2],*sys.argv[3:])
