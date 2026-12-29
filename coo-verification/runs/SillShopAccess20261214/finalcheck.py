from field import *
import hashlib
p=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
q=json.loads((r/'production-before.json').read_text());assert all(hashlib.sha256((p/k).read_bytes()).hexdigest()==v for k,v in q.items())
code=(r/'check-save.py').read_text().split('original=')[0];ctx={};exec(code,ctx);f=ctx['state']
from replay import start
start('compat-final','traveler-copy');n.step('compat-final','tap F5;wait 0.4;quit');n.cmd(r/'play.py','archive','resaved-final')
old=f(r/'traveler-copy');new=f(r/'resaved-final');assert old==new;assert all(hashlib.sha256((p/k).read_bytes()).hexdigest()==v for k,v in q.items());(r/'final-compat.json').write_text(json.dumps(new,indent=2));print(new['tick'],new['hp'],new['drams'],len(new['inventory']),new['tempered'])
