from routes import *
start('start-fork')
current('gap-start',x=20,y=12,tick=7230,hp=42,mode='Normal')
batch('RightArrow',5)
current('gap-west-face',x=25,y=12)
keys('RightArrow')
a=current('stepped-through-opening',x=26,y=12)
assert any(e['bp']=='MirePool' for e in a['contents']),a
assert any(e['type']=='LiquidCoveredEffect' for e in a['effects']),a
call('capture-wet')
call('stop','gap-cleanup')
