import xml.etree.ElementTree as E
from pathlib import Path
if Path('green.xml').exists():
 t=E.parse('green.xml');print({k:t.getroot().get(k) for k in ['total','passed','failed','skipped']})
 for n in t.findall('.//test-case[@result="Failed"]')[:6]:print(n.get('name'),(n.findtext('failure/message')or'')[-181:])
