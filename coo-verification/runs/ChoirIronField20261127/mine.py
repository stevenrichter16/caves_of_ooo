from routes import *
keys('H')
a=current('harvested',zone='Overworld.5.6.0',x=4,y=3,hp=42)
print(a['log'][-9:],flush=True)
c=call('census','harvested-pack')
ore=[e for e in c['inPack'] if e['BlueprintName']=='ChoirIron']
assert len(ore)==1 and ore[0]['count']>0,ore
call('capture-ore')
keys('F5')
archive('Mined','start-rested-receipt')
keys('LeftShift+Comma')
current('return-map-west',zone='WorldMap',x=35,y=9)
keys('RightArrow')
current('return-map-cinderhold',zone='WorldMap',x=36,y=9)
keys('LeftShift+Period')
a=current('return-to-cinderhold',zone='Overworld.6.6.0')
c=call('census','forge-census')
print([e for e in c['relevant'] if 'Forge' in e['BlueprintName']],flush=True)
