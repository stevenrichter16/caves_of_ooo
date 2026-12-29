from controls import *
def after(w,k,label,shot=False):
 do(w,k+';wait .3'+(';scene '+label if shot else ''))
 text=state(w)
 (r/w/(label+'.txt')).write_text(text)
 print(label,oset(w),'\n',*[x for x in text.splitlines() if x.startswith('log:')][-3:],flush=True)
 return text
def border(w,src='stocked'):
 start(w,src)
 after(w,'wait .2','atbox')
 assert xy(w)==(38,3) and 'holds=2702-EmberwheatSeedx2' in held(w)
 after(w,'rep 3 W','edge')
 assert xy(w)==(38,0)
 after(w,'tap W;wait .45','cross')
 assert 'zone=Overworld.12.8.0' in state(w)
 n.archive(w,w+'-across')
def mapnote(w,tag='map',shot=False):
 t=after(w,'tap LeftShift Comma;wait .35',tag,shot)
 assert 'zone=WorldMap ' in t
 return next(x for x in reversed(t.splitlines()) if x.startswith('log: You keep '))
def resume(w,tag='descend',shot=False):
 t=after(w,'tap LeftShift Period;wait .35',tag,shot)
 assert 'zone=Overworld.' in t
def same(s):
 assert 'Workshop (box holds 2)' in s and 'Home (box holds 4, camp bench)' in s,s
def home(w,shot=False):
 t=after(w,'tap S;wait .45','arrival',shot)
 assert 'zone=Overworld.12.9.0' in t
 same(next(x for x in reversed(t.splitlines()) if x.startswith('log: You keep here')))
def ready(w):
 start(w,'stocked')
 after(w,'wait .14','here')
 same(mapnote(w,'local'))
 resume(w,'back')
def trip(w):
 border(w)
 note=mapnote(w,'away',True);same(note);assert '1 south' in note
 resume(w)
 home(w,True)
 after(w,'rep 3 S','walkback')
 assert xy(w)==(38,3)
 a=reveal(w,'D','second')
 send(w,a,'open')
 print(n.snap(w,'see')[:15],flush=True)
def justone(w):
 assert 'Take one' in ' '.join(n.snap(w,'choices'))
 after(w,'tap Digit1','remove')
 leave(w);do(w,'wait .2')
 assert 'EmberwheatSeedx1' in held(w).split(' box=')[0] and 'box=17621 at=39,3 holds=2702-EmberwheatSeedx1' in held(w),held(w)[:450]
 n.archive(w,'one-left')
 t=mapnote(w,'changed',True)
 assert 'Workshop (box holds 1)' in t and 'Home (box holds 4, camp bench)' in t
 resume(w,'afterwithdraw')
 rest(w,'remaining')
def takeback(w):
 start(w,'remaining')
 after(w,'wait .2','reload')
 assert xy(w)==(38,3) and 'holds=2702-EmberwheatSeedx1' in held(w)
 t=mapnote(w,'count')
 assert 'Workshop (box holds 1)' in t and 'Home (box holds 4, camp bench)' in t
 resume(w)
 lift(w,'D','collect')
 assert 'carried=17621 holds=2702-EmberwheatSeedx1' in held(w),held(w)[:418]
 t=mapnote(w,'movebox')
 assert 'Workshop' not in t and 'Home' in t and 'box holds 4' in t
 resume(w,'afterlift')
 move(w,-4,-7);move(w,0,-3)
 turnDoor(w,'S','open','return')
 move(w,0,-1)
 turnDoor(w,'W','close','secure')
 move(w,0,0)
 after(w,'wait .2','inside')
 assert held(w).count('panel=')==15 and 'box=17597 at=44,13 holds=17598-LakePerchx2,9873-LiquidFlaskx1,17602-FireClayx1' in held(w)
 assert 'carried=17621 holds=2702-EmberwheatSeedx1' in held(w)
 sky(w,'A','homebox','Walls enclose')
 rest(w,'back-home')
def label(w,name,term='box'):
 leave(w)
 ks=';'.join('tap '+k.upper() for k in term)
 n.step(w,'tap I;tap Tab;tap Slash;'+ks+';tap Enter;tap Enter;wait .3')
 print([x[:340] for x in state(w).splitlines() if x.startswith('item menu')],flush=True)
 n.cmd(r/'play.py','pick',w,'Label item')
 n.step(w,'tap Right;tap Down;tap Down;'+(';'.join('tap '+k.upper() for k in name))+';wait .3')
 ls=n.snap(w,'edit-'+name)
 print(ls[-17:],flush=True)
 assert name in ' '.join(ls).lower(),ls[-19:]
 n.step(w,'tap Enter;tap Enter;wait .3')
 leave(w)
def marks(w):
 start(w,'back-home')
 after(w,'wait .2','old')
 label(w,'seeds')
 place(w,0,0,1,0,'camp box','north-box')
 lift(w,'A','lift-home')
 label(w,'pantry')
 place(w,0,0,-1,0,'camp box','first-box')
 after(w,'wait .2','both')
 rest(w,'named-pair')
