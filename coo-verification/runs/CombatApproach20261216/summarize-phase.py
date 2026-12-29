from pathlib import Path
import re,json
r=Path(__file__).parent
rows=[]
for kind in ('PaleStalker','PaleMatriarch'):
 for phase in (0,6):
  before=None
  for action in ('step','wait'):
   w=r/f'quiet-{kind}-{phase}-{action}'
   lines=(w/'phase.txt').read_text().splitlines()
   assert len(lines)==2+(phase!=0)
   if before is None: before=lines[:-1]
   assert before==lines[:-1],(kind,phase,before,lines[:-1])
   assert all('hush=False' in line and 'enemy=True' in line and 'window=1' in line and 'visible=True' in line for line in lines)
   row=lines[-1];at=int(lines[-2].split()[0])
   fields=dict(re.findall(r'(\w+)=([^ ]*)',row))
   stamp=int(fields['noise']);turn=int(fields['begins'].split(',')[-1]);start=dict(re.findall(r'(\w+)=([^ ]*)',lines[-2]))
   assert (at,turn)==((497,506) if phase==0 else (557,558))
   assert stamp==(at if action=='step' else 487)
   assert start[kind]=='62,12' and start['target']=='False'
   assert fields['hero']== ('61,15' if action=='step' else '62,16')
   out=dict(hunter=kind,action=action,input=at,next_action=turn,age=turn-at,noise=stamp,before=start[kind],after=fields[kind],goal=fields['goal'],tracking=fields['target'],where=fields['remembered'])
   rows.append(out);print(*out.values())
(r/'measured.json').write_text(json.dumps(rows,indent=2)+'\n')
