from play_helpers import *
start('start-poisoned')
raw=expect('legacy-continued',zone='WorldMap',x=45,y=11,tick=7160,hp=11)
assert raw['gas']=={'type':'PoisonedByGasEffect','Duration':9,'GasTypeKey':'MarshGas','DamagePerTurn':2,'source':None}
assert raw['pad']==[{'ID':'23316','count':1}]
call('stop','legacy-cleanup')
