from controls import *
w='opencorner'
start(w,'../HousingRoom20261217/missing-corner')
do(w,'wait .1');turnDoor(w,'Numpad9','open','doorfirst')
lift(w,'W','lift')
panelmenu(w)
samplebuild(w,'tap Enter;tap Numpad7','firstaim',0,2,True)
samplebuild(w,'tap Enter','putone',1,1)
samplebuild(w,'tap RightArrow','secondaim',0,1,True)
samplebuild(w,'tap Enter','puttwo',1,0,True)
assert state(w).startswith('input=Normal')
turnDoor(w,'Numpad9','close','shut')
sky(w,'W','enclosed','Walls enclose')
rest(w,'putback')
sleep(1)
w='joint'
start(w,'putback')
do(w,'wait .12')
assert panels(w)==0 and held(w).count('panel=')==15
sky(w,'W','after','Walls enclose')
closebuild(w)
