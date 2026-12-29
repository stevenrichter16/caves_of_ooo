from play import *
state=travel_map(41,12,'north-works')
assert state['zone']=='Overworld.11.9.0',state
s=call('objects','north-lichen-spots')
print([dict((k,e[k]) for k in ('ID','name','x','y')) for e in s['relevant'] if e['BlueprintName']=='FrostLichenPatch'],flush=True)
