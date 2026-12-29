from pathlib import Path
import json
p=Path(__file__).parent
def txt(w,name):return (p/w/name).read_text()
def values(w):
 hits=txt(w,'hits.txt').splitlines()
 return tuple(next(json.loads(x.split(' ',1)[1]) for x in hits if x.startswith(type+' ')) for type in ('HitRoll','Penetration'))
matches={'cover':'before-cover','exposed':'before-exposed','control':'left-before','other':'right-before','torso':'body-before'}
for w,old in matches.items():
 assert 'HP 40/40   AV 1   DV 8' in txt(old,'view.labels.txt')
 assert 'HP 40/40   DV 8   AV by location 0-1' in txt(w,'view.labels.txt')
 assert txt(old,'hits.txt')==txt(w,'hits.txt'),w
 for f in ['ready.order','saved.order','report.labels.txt']:
  assert txt(w,f)==txt(old,f),(w,f)
for w in [*matches,'torso-right','bare']:
 hit,pen=values(w)
 side='left' if w in ['cover','control','torso'] else 'right' if w!='bare' else None
 loc='body' if w in ('torso','torso-right','bare') else 'left hand'
 hp={'cover':37,'exposed':36,'control':32,'other':32}.get(w,33)
 assert hit['landed'] and hit['weapon']=='dagger' and pen['weapon']=='dagger'
 assert pen['av']==int(w in ['cover','control'])
 assert hit['hitRoll']==(19 if loc=='body' else 18)
 assert '507 player=62,16/'+str(hp)+' ' in txt(w,'saved.order')
 assert loc+' for '+str(40-hp)+' damage!' in ' '.join(txt(w,'report.labels.txt').split()),w
 assert '497 player=62,16/40' in txt(w,'ready.order')
 v=txt(w,'view.labels.txt').splitlines()
 for part in ['body','left hand','right hand','head','left arm','right arm','feet']:
  assert v[v.index(part)-1]=='AV '+str(int(part==str(side)+' hand')),(w,part)
 assert v.count('AV 1')==(1 if side else 0) and v.count('AV 0')==(6 if side else 7)
 assert 'DV '+str(hit['dv'])+'   AV by location '+('0-1' if side else '0') in ' '.join(v)
 print(w,side,loc,hit['hitRoll'],hit['totalHit'],hit['dv'],pen['av'],pen['penetrations'],hp,flush=True)
assert txt('cancel','ready.order')==txt('cancel','start.order')==txt('bare','ready.order')
for base in ['cover','exposed','torso','bare','cancel']:
 w='re-'+base
 assert 'New process Continue matched' in txt(w,'match.txt')
 assert txt(w,'continued.order')==txt(base,'saved.order')
 assert [x for x in txt(w,'again.labels.txt').splitlines() if x.startswith('AV ')]==[x for x in txt(base,'view.labels.txt').splitlines() if x.startswith('AV ')]
print('All 5 branch reloads match. Cancel kept both hands free.')
