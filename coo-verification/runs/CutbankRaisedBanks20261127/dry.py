from routes import *
start('start-fork')
a=current('dry-start',zone='Overworld.16.7.0',x=20,y=12,tick=7230,hp=42,mode='Normal')
keys('UpArrow')
b=current('first-dry-step',x=20,y=11)
assert any(e['bp']=='Duckboard' for e in b['contents']),b
assert not any(e['type']=='LiquidCoveredEffect' for e in b['effects']),b
batch('UpArrow',8)
b=current('dry-northwest-bend',x=20,y=3)
assert b['hp']>20,b
batch('RightArrow',20)
a=current('dry-midpoint',x=40,y=3)
assert a['hp']>20 and not any(e['type']=='LiquidCoveredEffect' for e in a['effects']),a
call('capture-dry')
batch('RightArrow',20)
current('dry-northeast-bend',x=60,y=3)
batch('DownArrow',9)
b=current('dry-east-fork',x=60,y=12,zone='Overworld.16.7.0')
assert not any(e['type']=='LiquidCoveredEffect' for e in b['effects']),b
keys('F5')
archive('DryEast','start-fork-receipt')
call('stop','dry-cleanup')
