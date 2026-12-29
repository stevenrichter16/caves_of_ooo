from walkroom import *
def fact(w,tag,k='wait .1'):
 do(w,k)
 text=held(w)
 print(tag,now(w),xy(w),text[text.rindex(' hp='):text.rindex(' rock=')],flush=True)
 print([t[:148] for t in state(w).splitlines() if t.startswith('log:')][-2:],flush=True)
 (r/w/(tag+'.txt')).write_text(state(w))
 return text
def sky(w,dir,label,cue=None,shot=False,check=True):
 t=now(w);rows=reveal(w,dir,label)
 chosen=[x for x in rows if any(m in x.lower() for m in ('sky above','dives','space.','doorway to','gap in the'))]
 print(label,'menu',chosen or rows[:4],flush=True)
 if shot:capture(w,label+'-menu')
 if check:
  n.step(w,'tap X;wait .3');b=n.snap(w,label+'-exam')
  a=[x for x in b if any(m in x.lower() for m in ('sky above','dives','space.','doorway to','gap in the'))]
  print(label,'exam',a[:3],flush=True)
  if shot:capture(w,label+'-exam')
  if cue:assert cue in ' '.join(b)
 leave(w);do(w,'wait .1');assert now(w)==t
 if cue:assert cue in ' '.join(rows)
 return rows
def gaze(w,tag,keys='',photo=False):
 t=now(w)
 n.step(w,'tap L;wait .2'+(';' + keys if keys else '')+';wait .25')
 (r/w/(tag+'.txt')).write_text(state(w))
 line=[s for s in state(w).splitlines() if s.startswith('focus=')]
 print(tag,line[:1],flush=True)
 if photo:n.step(w,'scene '+tag)
 leave(w);do(w,'wait .1');assert now(w)==t
 return line
def putup(w):
 place(w,0,-1,0,1,'shade awning','cover')
 assert 'roomcover=YYYYYYYYY' in held(w)
 assert 'covered=False' in held(w)
 fact(w,'covered')
 move(w,0,0)
 sky(w,'S','under','Overhead cover',True)
 n.step(w,'scene covered')
def work(w):
 opened(w,'finished-rock');fact(w,'kit','awning')
 sky(w,'S','bare','Open sky',True)
 putup(w)
 gaze(w,'lookcloth','',True)
 gaze(w,'lookdiagonal','tap Numpad7',True)
 rest(w,'pitched')
def back(w):
 start(w,'pitched');fact(w,'returned');assert 'roomcover=YYYYYYYYY' in held(w)
 sky(w,'S','under','Overhead cover')
 move(w,0,-1);turnDoor(w,'W','open','open')
 move(w,0,-2);fact(w,'threshold')
 sky(w,'A','wall',shot=True)
 gaze(w,'viewinside','tap S',True)
 move(w,0,-3);fact(w,'outside')
 move(w,0,-1)
 sky(w,'S','frame','Overhead cover')
 move(w,0,0)
 place(w,0,0,-1,0,'camp box','fitbox')
 a=menu(w,'A','work')
 choose(w,a,'make steam condenser','made')
 assert 'SteamCondenserx1' in held(w)
 fact(w,'product')
 n.step(w,'scene work')
 rest(w,'work')
def startfield(w,source='arrival-wood'):
 opened(w,source)
 fact(w,'kit','awning')
def observebird(w,nr):
 for j in range(nr):
  s=fact(w,'wait'+str(j),'tap Period;wait .35')
  if 'quarry=2699' in s or not state(w).startswith('input=Normal'):break
def bird(w,x=45,y=9):
 startfield(w)
 fact(w,'spawn',f'eagle {x} {y};watch')
 observebird(w,6)
 if 'quarry=2699' in held(w):
  n.step(w,'scene marked')
  n.archive(w,'marked-'+w)
def markonce(w,src,stop=False):
 start(w,src);fact(w,'active')
 if stop:
  place(w,0,0,0,1,'shade awning','shade')
  fact(w,'afterpitch')
 else: fact(w,'exposed','tap Period;wait .36')
 fact(w,'resolve','tap Period;wait .38')
 n.step(w,'scene finish')
 rest(w,'finished-'+w)
def torn(w):
 start(w,'pitched');fact(w,'whole');fact(w,'damage','torn')
 sky(w,'S','damaged','Shade only.',True)
 gaze(w,'damagedlook','tap Numpad9',True)
 rest(w,'torn')
def clean(w,source,direction):
 start(w,source);fact(w,'resume')
 move(w,0,-1)
 lift(w,direction,'take')
 fact(w,'recovered')
 move(w,0,0);sky(w,'S','clear','Open sky')
 rest(w,'lifted-'+w)
def onemove(w,k,tag):
 a=reveal(w,k,tag)
 if not any(x=='move' for x in a):
  send(w,a,'manage')
  a=n.snap(w,tag+'-options')
 print('move row',a[:13])
 send(w,a,'move');print(state(w).splitlines()[0])
