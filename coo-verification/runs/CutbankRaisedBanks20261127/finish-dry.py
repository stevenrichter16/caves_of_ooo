from routes import *
a=current('east-before-final-step',x=60,y=11,mode='Normal')
assert a['hp']>0
keys('DownArrow')
b=current('dry-east-fork',x=60,y=12,zone='Overworld.16.7.0')
assert b['hp']>0 and not any(e['type']=='LiquidCoveredEffect' for e in b['effects']),b
call('regional-weather','weather')
keys('F5')
archive('DryEast','start-fork-receipt')
call('stop','dry-cleanup')
