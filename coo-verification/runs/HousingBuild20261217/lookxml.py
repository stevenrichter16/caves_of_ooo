import sys,xml.etree.ElementTree as ET
from pathlib import Path
p=Path(__file__).parent
root=ET.parse(p/(sys.argv[1]+'.xml')).getroot()
print({k:root.get(k) for k in ('total','passed','failed','inconclusive','skipped')})
for case in root.findall('.//test-case[@result="Failed"]')[:22]:
 print(case.get('name')[-28:], (case.findtext('failure/message') or '').strip().replace('\n',' ')[:113])
