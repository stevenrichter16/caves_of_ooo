from drive import *
import runpy
f=runpy.run_path(str(r/'finish-play.py'));w='torn-host-baseline'
f['launch'](w,'torn-grain-in-town')
rows=cmd(r/'people.py',r/'torn-grain-in-town').splitlines()
id=next(s.split()[1] for s in rows if s.startswith('TentRightHost '))
d=follow(w,id,'torn-beside-host');(r/'torn-host-id').write_text(id)
rows=chat(w,d,'guest-offer');print(rows,flush=True)
rows=choose(w,rows,'something wrong','cloth-pitch');print(rows,flush=True)
rows=choose(w,rows,"see to it",'cloth-accepted');print(rows,flush=True)
if not any('About the torn' in l for l in rows):
 f['game'](w);archive(w,'accepted-work-at-gantry');d=follow(w,id,'torn-host-active');rows=chat(w,d,'accepted-visit')
rows=choose(w,rows,'About the torn','old-apple-bill');print(rows,flush=True)
assert 'four starapples' in ' '.join(rows).lower() or 'carry 0 of 4' in ' '.join(rows).lower()
f['game'](w);archive(w,'bowl-active-and-supplied');step(w,'quit')
