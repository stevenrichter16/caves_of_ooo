import sys,xml.etree.ElementTree as x
s=x.parse(sys.argv[1]);print([s.getroot().get(k) for k in ('passed','failed','skipped')])
for t in s.iter('test-case'):
 if t.get('result')!='Passed':print(t.get('name')[:66],t.findtext('failure/message','')[:97].replace('\n',' '))
