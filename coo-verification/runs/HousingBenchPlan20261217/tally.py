from pathlib import Path
from collections import Counter
import xml.etree.ElementTree as ET
root=Path(__file__).parent
r=ET.parse(root/'broader.xml').getroot()
assert r.get('passed')=='1' and r.get('failed')=='0'
s=[line.split() for line in (root/'broader.txt').read_text().splitlines()]
assert len({(t[1],t[7]) for t in s})==len(s)
for biome in ['Spread','Sodden','Beating','Stump',None]:
 data=[t for t in s if not biome or t[0]==biome]
 counts=[sum(int(t[n])>0 for t in data) for n in range(3,7)]
 print(biome or 'Overall','zones',len(data),'with face / bench / footprint / reduced',*counts,'selected wall examples in last group',dict(Counter(t[8] for t in data if int(t[6])>0)))
for seed in ['64','23','117']:
 print('Seed',seed,'after screening')
 for t in s:
  if t[7]==seed and int(t[6]):print(' '.join(t))
