from routes import *
start('start-fork')
a=current('south-start',zone='Overworld.16.7.0',x=20,y=12,tick=7230,hp=42,mode='Normal')
keys('L')
batch('LeftArrow',2)
keys('UpArrow')
look=call('look','look-notice')
assert (look['x'],look['y'],look['bp'])==(18,11,'SoddenRouteNotice'),look
keys('Enter')
keys('X')
reader=call('reader','notice-examine')
assert reader['open'] and reader['blueprint']=='SoddenRouteNotice',reader
print(reader,flush=True)
keys('Escape')
state=call('current')
if state['mode']=='LookMode': keys('Escape')
current('notice-closed',x=20,y=12,mode='Normal',tick=7230)
batch('DownArrow',9)
b=current('southwest-bend',x=20,y=21)
assert b['hp']>18 and not b['effects'],b
batch('RightArrow',20)
b=current('south-midpoint',x=40,y=21)
assert b['hp']>18 and not b['effects'],b
call('capture-south')
batch('RightArrow',20)
current('southeast-bend',x=60,y=21)
for _ in range(2):
    b=call('current')
    if b['y']==12: break
    batch('UpArrow',b['y']-12)
b=current('south-east-fork',x=60,y=12,zone='Overworld.16.7.0')
assert not any(e['type']=='LiquidCoveredEffect' for e in b['effects']),b
call('stop','south-cleanup')
