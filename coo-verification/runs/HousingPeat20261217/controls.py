from shelter import *
from time import sleep
def panels(w): return held(w).count('TimberWallPanelx')
def samplebuild(w,k,tag,delta=None,count=None,picture=False):
 a=now(w)
 do(w,k+';wait .25'+(';scene '+tag if picture else ''))
 text=state(w)
 (r/w/(tag+'.txt')).write_text(text)
 print(tag,now(w),panels(w),text.splitlines()[0], next((s for s in text.splitlines() if s.startswith('placement=')),''),flush=True)
 if delta is not None:assert now(w)==a+10*delta
 if count is not None:assert panels(w)==count
 return text
def openbuild(w,source='../HousingRoom20261217/arrival-wood',button='tap Enter',shot=False):
 start(w,source);do(w,'wait .1')
 before=now(w)
 panelmenu(w)
 if shot:capture(w,'open')
 t=samplebuild(w,button,'start',0)
 assert t.startswith('input=AwaitingDirection') and 'placement=timber wall panel' in t and now(w)==before
def closebuild(w):
 n.step(w,'quit');sleep(1)
def keyboard(w):
 openbuild(w,shot=True)
 samplebuild(w,'tap Enter','self',0,15)
 samplebuild(w,'tap Escape','nomove',0,15)
 panelmenu(w)
 samplebuild(w,'tap Enter;tap Numpad7','corner',0,15,True)
 samplebuild(w,'tap Enter','first',1,14)
 assert 'panel=17604@44,12' in held(w)
 samplebuild(w,'tap Enter','blocked',0,14,True)
 samplebuild(w,'tap RightArrow','north',0,14,True)
 samplebuild(w,'tap Enter','second',1,13)
 samplebuild(w,'tap Numpad1','west',0,13)
 samplebuild(w,'tap Enter','third',1,12)
 samplebuild(w,'tap Escape','off',0,12,True)
 rest(w,'keyboard-return');sleep(1)
def after(w):
 start(w,'keyboard-return');do(w,'wait .1')
 assert panels(w)==12 and held(w).count('panel=')==3 and state(w).startswith('input=Normal')
 samplebuild(w,'tap W','wall',0,12)
 assert xy(w)==(45,13)
 lift(w,'W','takedown')
 assert panels(w)==13
 panelmenu(w)
 assert 'build with panels (13)' in state(w)
 samplebuild(w,'tap Enter;tap W;tap Enter;tap Escape','rebuild',1,12,True)
 closebuild(w)
def pad(w):
 openbuild(w,button='heldbutton')
 samplebuild(w,'pad DpadUp;heldbutton','north',1,14,True)
 samplebuild(w,'pad DpadRight;heldbutton','northeast',1,13)
 samplebuild(w,'pad East','cancel',0,13)
 closebuild(w)
def mouse(w):
 openbuild(w)
 samplebuild(w,'panelmouse 46 13','east',1,14)
 samplebuild(w,'panelmouse 46 13','same',0,14)
 samplebuild(w,'panelmouse 46 14','southeast',1,13,True)
 samplebuild(w,'tap Escape','cancel',0,13)
 closebuild(w)
