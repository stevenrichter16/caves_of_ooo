import xml.etree.ElementTree as ET,sys
from pathlib import Path
base=Path(__file__).parent
def stats(name):
 xs=ET.parse(base/(name+'.xml'))
 failed={x.get('fullname') for x in xs.findall('.//test-case[@result="Failed"]')}
 print(name,len(xs.findall('.//test-case')),len(failed))
 return xs,failed
x,failed=stats('focusfinalvisit')
b,prior=stats('focusvisit')
c,cold=stats('original')
print('changed since last',prior^failed)
print('only in broad',failed-cold)
affected=[a for a in x.findall('.//test-case') if 'PeatWorks' in a.get('classname')]
print('still',len(affected),set(a.get('result') for a in affected))
assert failed==prior and len(affected)==61 and all(a.get('result')=='Passed' for a in affected)
