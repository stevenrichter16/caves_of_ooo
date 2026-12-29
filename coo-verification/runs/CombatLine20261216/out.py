from pathlib import Path
import xml.etree.ElementTree as ET,sys
a=ET.parse(Path(__file__).parent/(sys.argv[1]+'.xml')).getroot()
print({k:a.get(k) for k in ('total','passed','failed','skipped','inconclusive')})
from collections import Counter
t=[v for v in a.iter("test-case") if v.get('result')=='Failed']
for s in list(dict.fromkeys(x.get("methodname") for x in t))[:15]:
 b=[x for x in t if x.get("methodname")==s]
 print(len(b),s," ".join(b[0].findtext("failure/message","").split())[:165])
