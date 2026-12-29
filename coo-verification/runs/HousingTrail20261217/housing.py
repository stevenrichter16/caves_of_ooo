from craft import *
def step(w,keys):
 n.step(w,keys+';wait .29;pantry')
def held(w):
 return (r/w/'pantry.txt').read_text().splitlines()[-1]
def observe(w,label,keys=''):
 if keys:step(w,keys)
 s=state(w);(r/w/(label+'.txt')).write_text(s)
 print(label,s.splitlines()[0],oset(w),held(w).split('holds=')[-1],flush=True)
 print([x for x in s.splitlines() if x.startswith('log:')][-3:],flush=True)
def leave(w):
 for i in range(5):
  if state(w).startswith('input=Normal'):return
  n.step(w,'tap Escape;wait .2')
 assert state(w).startswith('input=Normal'),state(w)[:180]
def work(w):
 start(w,'../CampBoxWater20261216/bench-stock')
 menu=finding(w,'timb','quietwork;timber')
 print(menu[-13:])
 n.cmd(r/'play.py','pick',w,'Craft with')
 a=read(w,'recipes')
 a=read(w,'below','rep 17 Down')
 print(a[:a.index('SELECTED RECIPE')][-36:])
 for i in range(9):
  at=a.index('SELECTED RECIPE')
  if 'wall panel' in a[at+1].lower(): break
  a=read(w,'prev'+str(i),'tap Up')
 assert 'wall panel' in a[a.index('SELECTED RECIPE')+1].lower(),a[-17:]
 capture(w,'craft-panel')
 ls=paid(w)
 assert 'TimberWallPanelx1' in held(w) and 'SalvagedTimberx5' in held(w)
 leave(w)
 n.archive(w,'loose-'+w)
 observe(w,'loose','pantry')
 print(n.cm(w,'W','north')[:28])
def recheck(w,slot):
 start(w,slot)
 observe(w,'continued','pantry')
def arow(w,rows,what,label):
 key=n.key(rows,what)
 observe(w,label,'tap '+key)
 return n.snap(w,label+'-ui') if not state(w).startswith("input=Normal") else []
def wallring(w):
 menu=n.snap(w,'before-place')
 print(arow(w,menu,'set down','placed')[:20])
 assert '@40,11 standing=True solid=True movement=True' in held(w),held(w)[-270:]
 assert 'sightNorth=False shotBlocked=True impact=40,11' in held(w)
 n.step(w,'scene standing')
 observe(w,'bump','tap W')
 assert 'pos=40,12' in held(w)
 n.archive(w,'standing-'+w)
def turn(w,keys,label):
 observe(w,label,keys)
 print([s[:144] for s in state(w).splitlines() if ('cursor' in s.lower() or 'menu ' in s)][:4])
def plate(w):
 rows=n.cm(w,'A','box')
 print(rows[:27],flush=True)
 arow(w,rows,'make steam condenser','behind-wall')
 print(held(w))
def panelmenu(w):
 keys=';'.join('tap '+letter.upper() for letter in 'panel')
 n.step(w,'tap I;wait .2')
 rows=n.snap(w,'current')
 if 'AVAILABLE GEAR' in rows:n.step(w,'tap Tab')
 n.step(w,'tap Slash;'+keys+';tap Enter;tap Enter;wait .25')
 print(n.snap(w,'panel-options')[-19:])
 print([t[:340] for t in state(w).splitlines() if t.startswith('item menu ')])
def carry_again(w):
 recheck(w,'taken-final')
 assert '17604-TimberWallPanelx1' in held(w) and 'panel=' not in held(w)
 assert '17605-SteamCondenserx1' in held(w) and '17603-SalvagedTimberx5' in held(w)
 panelmenu(w)
 n.cmd(r/'play.py','pick',w,'Drop')
 observe(w,'dropped','pantry')
 print(held(w)[-350:])
def recover_again(w):
 leave(w)
 observe(w,'step-away','tap S')
 observe(w,'walk-onto-loose','tap W')
 assert 'pos=40,11' in held(w) and 'standing=False solid=False movement=False' in held(w)
 observe(w,'recovered','tap G')
 print(held(w)[-292:])
 assert '17604-TimberWallPanelx1' in held(w) and 'panel=' not in held(w)
 turn(w,'tap S','back-again')
 n.archive(w,'recovered-'+w)
 panelmenu(w)
def compare(w):
 recheck(w,'work-final')
 assert '17604@40,11 standing=True' in held(w) and '17605-SteamCondenserx1' in held(w)
 assert 'sightNorth=False shotBlocked=True impact=40,11 visibleBeyond=False' in held(w)
 rows=n.cm(w,'W','how')
 assert 'Take it up or move it.' in rows,rows
 print(rows)
 step(w,'tap A;tap M;tap Escape')
 leave(w);observe(w,'cancel','pantry')
 assert '4420 pos=40,12' in held(w)
 turn(w,'tap C;tap W;tap A;tap M;tap Down;tap Enter','blocked-final')
 assert '4420 pos=40,12' in held(w)
 turn(w,'pad DpadUp;pad DpadRight;pad South','moved-final')
 assert '17604@41,11 standing=True' in held(w)
 assert 'sightNorth=True shotBlocked=False' in held(w)
 n.step(w,'scene moved-final')
 turn(w,'tap W;tap C;tap D;pad South;pad South','took-final')
 assert '17604-TimberWallPanelx1' in held(w)
 rest(w,'taken-final')
def replay_site(w):
 recheck(w,'quiet-yard')
 assert '17604-TimberWallPanelx1' in held(w) and 'sightNorth=True shotBlocked=False' in held(w)
 rows=n.cm(w,'W','north-final')
 opts=arow(w,rows,'set down','kits-final')
 print(opts[:10])
 arow(w,opts,'timber wall','installed-final')
 assert '17604@40,11 standing=True solid=True movement=True' in held(w)
 assert 'sightNorth=False shotBlocked=True impact=40,11 visibleBeyond=False' in held(w)
 n.step(w,'scene north-standing')
 observe(w,'bump-final','tap W')
 assert '4330 pos=40,12' in held(w)
 observe(w,'north-of-final','tap D;rep 2 W;tap A')
 assert '4370 pos=40,10' in held(w)
 observe(w,'back-final','tap D;rep 2 S;tap A')
 assert '4410 pos=40,12' in held(w)
 rows=n.cm(w,'A','west-final')
 assert 'make steam condenser' in rows
 step(w,'rep 6 Down;tap Right')
 capture(w,'condenser')
 assert 'Leave the finished tool in the camp box.' in (r/w/'condenser.labels.txt').read_text()
 observe(w,'work-final','tap Enter')
 assert '4420 pos=40,12' in held(w) and '17605-SteamCondenserx1' in held(w).split('holds=')[-1]
 rest(w,'work-final')
def toss_flask(w,src):
 recheck(w,src)
 assert '17599-LiquidFlask' in held(w)
 step(w,'tap I;tap Tab;tap Slash;tap F;tap L;tap A;tap S;tap K;tap Enter;tap Enter')
 print([x[:230] for x in state(w).splitlines() if x.startswith('item menu')])
 n.cmd(r/'play.py','pick',w,'Throw')
 turn(w,'rep 2 Up','aiming')
 print(state(w)[:312])
def check_rest(src):
 import field
 a=field.read(r/src)
 print([(i,bp,a['cells'].get(i),a['field_ref'](body,'InInventory')) for i,bp,body in a['entries'].values() if i in ('17599','17604','17605')])
