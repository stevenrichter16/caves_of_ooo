from routes import *
a=call('census','cinderhold-census')
print({k:a[k] for k in ('zone','x','y','seed','inPack','equipped')},flush=True)
assert a['zone']=='Overworld.6.6.0'
keys('LeftShift+Comma')
current('cinderhold-map',zone='WorldMap',x=36,y=9)
keys('LeftArrow')
current('vein-map',zone='WorldMap',x=35,y=9)
keys('LeftShift+Period')
current('vein-zone',zone='Overworld.5.6.0')
a=call('census','vein-census')
print(a['relevant'],flush=True)
assert any(e['BlueprintName']=='ChoirIronVein' for e in a['relevant']),a
