from xml.etree import ElementTree as et
import sys
t=et.parse(sys.argv[1]).getroot()
print({k:t.get(k) for k in ['total','passed','failed','skipped','inconclusive']})
for n in t.findall('.//test-case[@result="Failed"]')[:9]:print(n.attrib['name'],n.findtext('failure/message')[:195],n.findtext('failure/stack-trace','')[:116])
