from pathlib import Path
import xml.etree.ElementTree as E,json
r=Path(__file__).resolve().parent
def cases(file):
 doc=E.parse(r/file)
 return {x.get('fullname'):x.get('result') for x in doc.iter('test-case')}
b=cases('baseline-comparable.xml');f=cases('final-comparable.xml')
assert b.keys()==f.keys()
changed=[n for n in f if b[n]!=f[n]]
rem=[n for n in f if f[n]!='Passed']
print('Discovery',len(b),'passed',sum(v=='Passed' for v in f.values()),'changed',len(changed),'remaining',len(rem))
for n in changed: print(b[n],f[n],n.split('Tests.')[-1])
for n in rem: print('remaining',b[n],f[n],n.split('Tests.')[-1])
