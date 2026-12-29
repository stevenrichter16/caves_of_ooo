from pathlib import Path
import json,re,xml.etree.ElementTree as ET,sys
r=Path(__file__).parent
def phase(folder,line=-1):
 x=(r/folder/'phase.txt').read_text().splitlines()[line]
 return {**dict(re.findall(r'(\w+)=(\S*)',x)), 'tick':int(x.split()[0])}
def save(w): assert (r/(w+'-verified.json')).stat().st_size>0
rows=[]
for b in ['PaleStalker','PaleMatriarch']:
 for ph in [0,6]:
  for action in ['step','wait']:
   f=f'{b}-{ph}-{action}'
   old=phase('quiet-'+f);post=phase('checked-'+f)
   assert old['tick']==post['tick']==507+ph*10 and old['begins']==post['begins']
   assert old['hero']==post['hero'] and old['noise']==post['noise']
   assert (old['target']=='True')==(ph==6 and action=='step')
   assert post['target']==str(action=='step') and post['pending']=='False'
   assert post[b]==('61,13' if action=='step' else '62,12')
   rows.append((f,old['target'],post['target'],post[b]))
 w=f'checked-{b}-0-step';save(w)
 post=phase(w+'-again');assert post['searching']=='True' and post['budget']=='5'
 w='checked-'+b+('-6-felt' if b=='PaleStalker' else '-0-felt')
 save(w)
 a=phase(w);post=phase(w+'-again')
 assert a['target']=='False' and a['hush']=='True' and a['noise']=='487'
 assert post['target']=='True' and post['hush']=='False' and post['noise']==str(a['tick']) and post['remembered']=='62,15', post
 rows.append((w,a['target'],post['target'],post[b]))
for w,positive in [('checked-PaleStalker-0-pad',True),('checked-PaleMatriarch-6-padfelt',False)]:
 a=phase(w);assert a['hero']=='61,15' and a['target']==str(positive) and a['hush']==str(not positive)
save('check-racing')
for w in ['check-racing-again','check-racing-quiet']:
 a=phase(w,0);z=phase(w)
 assert a['pending']=='True' and a['tick']==502 and z['pending']=='False' and z['tick']==507
 assert z['target']==str(w.endswith('again'))
assert not any('Traceback' in x.read_text() for x in r.glob('latest-*.log'))
u=json.loads((r/'newest-save-compatibility.json').read_text())
assert u['tick']==24337 and len(u['inventory'])==32
t=ET.parse(r/'settled.xml').getroot();assert t.get("failed")=="0"
print('PASS',rows,u['tick'],u['hp'],t.get('passed'),[x.get('name') for x in t.iter('test-case') if x.get('result')!='Passed'])
(r/'final-comparison.json').write_text(json.dumps(rows,indent=2)+'\n')
