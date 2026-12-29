import xml.etree.ElementTree as E
from collections import Counter
def rows(name):
 e=E.parse(name+'.xml')
 return [(i.get('fullname'),i.get('result')) for i in e.iter('test-case')]
final=rows('final')
passed=Counter(n for n,r in final if r=='Passed')
with open('overlap.txt','w') as f:
 for q in ('initial','red2','readred','yard','../CombatConditions20261216/checked'):
  old=rows(q);wanted=Counter(n for n,r in old)
  missing=wanted-passed
  print(q,len(old),'now pass',sum((wanted&passed).values()),'formerly failing',sum(1 for n,r in old if r=='Failed' and passed[n]),'missing',sum(missing.values()),file=f)
  for n in list(missing)[:2]:print(n[:125],file=f)
 print('final',len(final),'passed',sum(passed.values()),file=f)
print(open('overlap.txt').read())
