from routes import *
current('map-departure',zone='WorldMap',x=45,y=11,hp=42)
keys('UpArrow')
current('shelter-map',zone='WorldMap',x=45,y=10)
keys('LeftShift+Period')
r=current('shelter-arrival',zone='Overworld.15.7.0')
if r['y']!=12:
    batch('DownArrow' if r['y']<12 else 'UpArrow',abs(r['y']-12))
r=current('shelter-lane',zone='Overworld.15.7.0',y=12)
for _ in range(2):
    if r['zone']=='Overworld.16.7.0': break
    batch('RightArrow',80-r['x'] if r['x']>55 else 25)
    r=current('east-of-shelter')
assert r['zone']=='Overworld.16.7.0',r
r=current('crossing-entry',x=0)
assert r['hp']>30 and r['mode']=='Normal',r
if r['y']!=12:
    batch('DownArrow' if r['y']<12 else 'UpArrow',abs(r['y']-12))
batch('RightArrow',20)
current('west-fork',zone='Overworld.16.7.0',x=20,y=12)
