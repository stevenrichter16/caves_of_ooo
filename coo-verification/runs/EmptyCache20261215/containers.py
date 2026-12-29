import json
x=json.load(open('Assets/Resources/Content/Blueprints/Objects.json'));x=next(l for l in x.values() if type(l)==list) if type(x)==dict else x
objs={a['Name']:a for a in x}
def parts(a):
 d,t=parts(objs[a['Inherits']]) if a.get('Inherits') in objs else ({},set())
 for p in a.get('Parts',[]):d.setdefault(p['Name'],{}).update({q['Key']:q['Value'] for q in p.get('Params',[])})
 return d,t|set(q['Key'] for q in a.get('Tags',[]))
containers={o['Name'] for o in x if 'Container' in parts(o)[0]}
if __name__=='__main__':
 for k in sorted(containers):
  d,t=parts(objs[k]);print(k,','.join(p for p in d if p not in ['Examinable','Physics','Render','Container','Material']),str(d.get('Examinable'))[:55])
