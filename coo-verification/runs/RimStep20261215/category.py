import json
d={e['Name']:e for e in json.load(open('Assets/Resources/Content/Blueprints/Objects.json'))['Objects']}
def props(name):
 e=d[name]
 p,t=props(e['Inherits']) if e.get('Inherits') in d else ({},set())
 t.update(k['Key'] for k in e.get('Tags',[]))
 for x in e.get('Parts',[]):p.setdefault(x['Name'],{}).update({k['Key']:k['Value'] for k in x.get('Params',[])})
 return p,t
ids=[]
for name in d:
 p,t=props(name)
 if not ('Solid' in t or p.get('Physics',{}).get('Solid')=='true') or 'Creature' in t or any(i in p for i in ['Door','Lock','SealedLibraryBarrier']) or 'Destructible' in p and p['Destructible'].get('Indestructible')!='true':continue
 ids.append(name)
print(len(ids),ids)
