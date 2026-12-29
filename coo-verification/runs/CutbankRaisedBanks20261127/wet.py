from routes import *
base=current('wet-start',zone='Overworld.16.7.0',x=20,y=12,tick=7230,hp=42,mode='Normal')
keys('L')
batch('RightArrow',1)
look=call('look','look-mire')
assert (look['x'],look['y'],look['bp'])==(21,12,'MirePool'),look
keys('Enter')
menu=call('world-actions','mire-menu')
assert any(row['Command']=='Examine' for row in menu['rows']),menu
keys('X')
r=call('reader','mire-examine')
print(r,flush=True)
assert r['open'] and r['blueprint']=='MirePool',r
keys('Escape')
state=call('current')
if state['mode']=='LookMode': keys('Escape')
current('wet-before-step',x=20,y=12,mode='Normal',tick=base['tick'])
keys('RightArrow')
r=current('first-mire-step',x=21,y=12)
assert any(e['type']=='LiquidCoveredEffect' for e in r['effects']),r
batch('RightArrow',4)
current('wet-bank-approach',x=25,y=12)
batch('UpArrow',2)
a=current('before-bank-contact',x=25,y=10)
keys('RightArrow')
b=current('blocked-bank-face',x=25,y=10)
batch('DownArrow',2)
current('before-bank-opening',x=25,y=12)
keys('RightArrow')
a=current('stepped-through-opening',x=26,y=12)
assert any(e['bp']=='MirePool' for e in a['contents']),a
assert a['hp']>15,a
call('capture-wet')
batch('LeftArrow',6)
current('retreat',x=20,y=12)
call('stop','wet-cleanup')
