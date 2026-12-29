import json
from pathlib import Path
o={t["Name"]:t for t in json.loads(Path('Assets/Resources/Content/Blueprints/Objects.json').read_text())['Objects']}
def info(k):
 d=o[k];p,t=info(d['Inherits'])if d.get('Inherits') in o else ({},set())
 for i in d.get('Parts')or []:p.setdefault(i['Name'],{}).update({u['Key']:u['Value']for u in i.get('Params')or []})
 t|=set(u['Key']for u in (d.get('Tags') or []))
 return p,t
for k in o:
 p,t=info(k);m=p.get('Material',{});wall='Wall'in t
 if 'CuttingTool'in p:print('tool',k,p['CuttingTool'])
 if (m.get('MaterialID')=='Plant'or 'Vegetation'in t or 'Plant'in m.get('MaterialTagsRaw',''))and 'Destructible'in p:print('plant',k,m.get('MaterialID'),p.get('Physics',{}).get('Solid'),wall,p.get('Destructible',{}).get('HP'))
