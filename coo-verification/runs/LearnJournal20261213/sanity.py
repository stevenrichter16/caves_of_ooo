from pathlib import Path
from xml.etree import ElementTree as E
import sys
p=Path(__file__).parent / (sys.argv[1]+'.xml')
r=E.parse(p).getroot()
print('Passed',r.get('passed'),'of',r.get('total'))
for c in r.findall('.//test-case[@result="Failed"]'):print(c.get('name'),(c.findtext('failure/message') or '')[:460])
