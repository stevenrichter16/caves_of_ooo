from routes import *
from walk import walk
start('start-trade')
current('ledger-continued', zone='Overworld.17.5.0',x=40,y=14,hp=31)
walk(65,5,'tinker-approach')
keys('C','RightArrow')
a=call('world-actions','tinker-interact-menu')
print(a,flush=True)
