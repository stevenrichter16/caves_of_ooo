from routes import *
start('start-rested')
current('rested',zone='Overworld.15.8.0',tick=6590,hp=42)
keys('LeftShift+Comma')
current('map-start',zone='WorldMap',x=45,y=11)
for _ in range(2):
    r=call('current')
    if r['y']==9: break
    batch('UpArrow',r['y']-9)
for _ in range(2):
    r=call('current')
    if r['x']==36: break
    batch('LeftArrow',r['x']-36)
current('map-cinderhold',zone='WorldMap',x=36,y=9)
keys('LeftShift+Period')
current('cinderhold-arrival',zone='Overworld.6.6.0')
