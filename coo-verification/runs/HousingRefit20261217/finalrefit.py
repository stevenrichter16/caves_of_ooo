from controls import *
w='advice'
start(w,'../HousingRoom20261217/missing-corner');do(w,'wait .1')
assert xy(w)==(44,12) and now(w)==4890
panelmenu(w)
text=samplebuild(w,'tap Enter;tap Numpad7','aim',0,1,True)
assert 'north panel' in text and 'Enter to place' not in text
samplebuild(w,'tap Enter','refuse',0,1)
leave(w)
lift(w,'W','lift')
panelmenu(w)
samplebuild(w,'tap Enter;tap Numpad7','corner',0,2)
samplebuild(w,'tap Enter','corner-repair',1,1)
text=samplebuild(w,'tap RightArrow;tap Enter','together',0,1,True)
assert 'northeast door' in text and 'Enter to place' not in text
samplebuild(w,'tap Escape','stop',0)
turnDoor(w,'Numpad9','open','dooraccess')
panelmenu(w)
samplebuild(w,'tap Enter;tap W','openway',0,1,True)
samplebuild(w,'tap Enter','fit',1,0)
turnDoor(w,'Numpad9','close','close')
sky(w,'W','enclosed','Walls enclose')
rest(w,'repaired')
sleep(1)
w='return-final'
start(w,'repaired');do(w,'wait .12')
assert panels(w)==0 and held(w).count('panel=')==15 and now(w)==4940
sky(w,'W','after','Walls enclose')
closebuild(w)
