from routes import *
s=current('until-depth-map',zone='WorldMap',x=36,y=5,hp=27)
batch('RightArrow',6)
keys('DownArrow')
current('lampwell-map',zone='WorldMap',x=42,y=6)
keys('LeftShift+Period')
current('lampwell-surface',zone='Overworld.12.3.0')
keys('LeftShift+Period')
for _ in range(12):
    s=call('current')
    if s['zone']=='Overworld.12.3.1': break
    time.sleep(.3)
current('lampwell-depth-one',zone='Overworld.12.3.1')
c=call('census','lampwell-depth-one-census')
print(c['relevant'],flush=True)
