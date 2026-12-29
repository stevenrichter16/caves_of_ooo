from pathlib import Path
import xml.etree.ElementTree as E
from collections import Counter
import sys
for f in sys.argv[1:]:
 root=E.parse(f+'.xml').getroot()
 print(f,[(k,root.attrib[k]) for k in ('total','passed','failed','skipped','inconclusive')])
 failures=[i for i in root.iter('test-case') if i.get('result')!='Passed']
 print(Counter(i.get('classname').split('.')[-1] for i in failures))
 for i in failures[:5]:
  print(i.get('name')[:118],str(i.findtext('failure/message')).strip()[:144],str(i.findtext('failure/stack-trace')).strip().split('\n')[0][-94:])
