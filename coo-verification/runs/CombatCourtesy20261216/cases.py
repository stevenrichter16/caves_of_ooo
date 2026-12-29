import xml.etree.ElementTree as e,sys
r=e.parse(sys.argv[1]).getroot()
print(*[k+'='+r.attrib[k] for k in 'total passed failed skipped inconclusive'.split()])
for a in r.iter('test-case'):
 if a.get('result')!='Passed':print(a.get('name'), ' '.join((a.findtext('failure/message') or '-').split())[:108])
