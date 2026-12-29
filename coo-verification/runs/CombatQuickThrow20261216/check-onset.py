from xml.etree import ElementTree as E
from pathlib import Path
import sys
x=E.parse(Path(__file__).parent/(sys.argv[1]+'.xml'))
print({k:x.getroot().get(k) for k in ['total','failed','passed','skipped']})
for c in x.findall('.//test-case[@result="Failed"]'):
 n=c.get("name");m=" ".join(c.findtext("failure/message").split())
 if n.startswith("AfterDeathOnset") and m.startswith("defeated subject"):continue
 print(n[-47:],m[:125])
