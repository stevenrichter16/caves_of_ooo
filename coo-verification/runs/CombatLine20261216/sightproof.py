from landplay import *
def row(s,k):
 return next((l[len(k):] for l in s.splitlines() if l.startswith(k)),'')
def read_sight(w,a,slot,savepic=False):
 s=act(w,'tap Digit'+str(slot)+';wait .36','look'+str(slot),savepic)
 text=row(s,'sights=')
 print('AIM',w,slot,text,flush=True)
 assert mode(s)=='AwaitingDirection' and 'Visible targets by line' in text or ('No visible targets in line' in text and mode(s)=='AwaitingDirection'),s[:880]
 assert essentials(a)==essentials(s)
 return text
def decline(w,a,key,tag):
 b=act(w,key+';wait .25',tag)
 assert mode(b)=='Normal' and essentials(a)==essentials(b) and 'CD' not in row(b,'UI GameplayHotbarLedger:')
 return b
def trial(w,key):
 print('start',w,flush=True)
 fixture='prepare-row' if key=='row' else 'aim-sill' if key=='farmer' else 'aim-field' if key in ['oil','surge','empty'] else 'prepare-pull'
 slot={'row':4,'oil':6,'surge':5,'empty':4}.get(key,3)
 with session(w,farmer if key=='farmer' else src) as j:
  a=act(w,fixture+';wait .73','start')
  assert 'Ready | Rail Spike' in a and 'Ready | Ground Surge' in a and 'Ready | Oilmark' in a, a[-500:]
  if key=='farmer':
   for i in [4,3,5,6]:
    focus=read_sight(w,a,i,i in (3,4))
    assert 'Dovrin' in focus
    b=decline(w,a,'tap Escape','cancel'+str(i))
    assert 'Dovrin Ternfold, farmer at 69,12 HP 20/20' in b
   b=act(w,'tap C;tap Numpad6;wait .52','speak')
   capture(w,'talk')
   print('Sill',mode(b), (r/w/'talk.labels.txt').read_text()[:215],flush=True)
   return
  if key=='pad':
   read_sight(w,a,3)
   decline(w,a,'pad East','cancelpad')
  focus=read_sight(w,a,slot,key in ('pull','row','oil'))
  if key in ('pull','north','pad'):
   assert 'N 1  sari-snake (no pull)' in focus and 'E 2  sari-snake' in focus
  if key=='pull':
   decline(w,a,'tap Escape','cancelkey')
   assert focus==read_sight(w,a,slot)
  if key=='row':assert 'E 2  sari-snake' in focus and 'E 3  sari-snake' in focus
  if key in ['oil','surge']:assert 'Open ground costs a turn' in focus
  button='tap Numpad6' if key in ('pull','row') else 'tap Numpad8' if key=='north' else 'paddirected 1 0 South east-aim' if key=='pad' else 'tap Numpad4'
  b=act(w,button+';wait 1.37','outcome',key in ('row','pull','north'))
  print(w,place(b),info(b),brief(b)[-9:],row(b,'UI GameplayHotbarLedger:')[:230],flush=True)
  if key=='empty':
   assert 'tick=3820' in b and essentials(a)==essentials(b) and 'Ready | Rail Spike' in b
   return
  cd='CD'+str({3:24,4:44,5:29,6:17}[slot])
  assert mode(b)=='Normal' and cd in b and 'tick=3830' in b
  if key in ('pull','north','pad'):
   assert 'patch frame=spent ice=True' in b and 'trap springs under sari-snake (east)' in b
   assert ('hauls 0 of 1' if key=='north' else 'hauls 1 of 1') in b
  if key=='pad':return
  n.archive(w,w+'-save')
 with session(w+'-continue',w+'-save') as j:
  c=state(j);(r/j/'continued.txt').write_text(c)
  print(w,'continued',place(c),info(c),flush=True)
  assert essentials(b)==essentials(c) and cd in c
  n.archive(j,w+'-resaved')
 assert saved(w+'-save')==saved(w+'-resaved')
 print('OK',w,flush=True)
if __name__=='__main__':
 args=sys.argv[1:]
 for key in args[1:]:
  trial(args[0]+key,key)
