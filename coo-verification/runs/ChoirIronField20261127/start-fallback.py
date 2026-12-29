from routes import *
start('start-archived-fungal')
current('controlled-encounter-entry',zone='Overworld.12.3.1',x=40,y=12)
c=call('census','controlled-native-fungus')
print(c,flush=True)
assert any(e['ID']=='37450' and e['BlueprintName']=='Rotling' and e['fungal'] for e in c['relevant']),c
