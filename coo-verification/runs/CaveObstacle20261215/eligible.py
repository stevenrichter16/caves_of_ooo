import json
x=json.load(open('Assets/Resources/Content/Blueprints/Objects.json'));x=next(l for l in x.values() if type(l)==list) if type(x)==dict else x
objs={a['Name']:a for a in x}
def parts(a):
 d,t=parts(objs[a['Inherits']]) if a.get('Inherits') in objs else ({},set())
 for p in a.get('Parts',[]):d.setdefault(p['Name'],{}).update({q['Key']:q['Value'] for q in p.get('Params',[])})
 return d,t|set(q['Key'] for q in a.get('Tags',[]))
for o in x:
 d,t=parts(o)
 if ('Solid' in t or d.get('Physics',{}).get('Solid')=='true') and 'Examinable' in d and not d['Examinable'].get('Description') and 'Creature' not in t and 'Item' not in t:print(o['Name'],d['Examinable'],','.join(d.keys()),' '.join(sorted(t)))
