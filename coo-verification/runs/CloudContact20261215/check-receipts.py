import sys, xml.etree.ElementTree as et
from pathlib import Path
from marsh import gas,r
tests=et.parse(r/'final.xml');print('Tests',tests.getroot().attrib['total'])
assert tests.getroot().get('failed')=='0'
ids={i.get('name').split('"')[1] for i in tests.iter('test-case') if 'CloudShowsCurrentDensity' in i.get('name')}
assert ids=={i.stem for i in Path('Assets/Resources/Content/Data/GasDefinitions').glob('*.json')};print('Shipped',sorted(ids))
first=gas('air-first');after=gas('air-second')
assert first==gas('../LampveinFanPreview20261127/archives/Thick')
assert after==gas('air-wait')==gas('select-arrival-first')
assert gas('select-buildup-first')==gas('../StairDetour20261215/gasinspect-later')
assert gas('select-faint-first')==gas('../StairDetour20261215/gaswalk-later')
for w,tag in [('air','first'),('air','second'),('select-arrival','first'),('select-faint','first'),('select-buildup','first')]:
 take=(r/w/(tag+'-menu.labels.txt')).read_text().splitlines();body=(r/w/(tag+'-inspect.labels.txt')).read_text().splitlines()
 assert take.count('examine')==1 and 'You see a cloud of marsh gas.' in take,take
 for label in ['On the ground: bog mire','Air: poison gas (wear a filter)']:
  assert label in take and label in body,body
 for x in ['Density '+str(gas(w+'-'+tag)[-1][0][-1])]:
  assert x in take and x in body,x
 if w.startswith('select'):
  assert 'Density ' not in (r/w/(tag+'-all.labels.txt')).read_text()
 assert 'Even a thin cloud can poison you.' in body
 print('OK',w,tag)
