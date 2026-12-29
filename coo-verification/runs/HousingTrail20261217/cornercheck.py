from controls import *
w='tightcorner'
start(w,'../HousingRoom20261217/missing-corner');do(w,'wait .1');print('at',xy(w),now(w),panels(w))
assert xy(w)==(44,12)
panelmenu(w)
if 'build with panels' in state(w):
 samplebuild(w,'tap Enter;tap Numpad7','aim',0,picture=True)
 samplebuild(w,'tap Enter','refuse',0)
 leave(w)
else: leave(w)
lift(w,'W','lift')
panelmenu(w)
if 'build with panels' in state(w):
 samplebuild(w,'tap Enter;tap Numpad7','corner',0,picture=True)
 samplebuild(w,'tap Enter','corner-repair',1)
 samplebuild(w,'tap RightArrow;tap Enter','together',1,picture=True)
 assert panels(w)==0
 assert state(w).startswith('input=Normal')
 sky(w,'W','enclosed','Walls enclose')
 rest(w,'restored')
else:closebuild(w)
