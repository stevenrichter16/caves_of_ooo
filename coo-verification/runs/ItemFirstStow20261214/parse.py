import sys,xml.etree.ElementTree as E
x=E.parse(sys.argv[1]).getroot();print('total',x.get('total'),'passed',x.get('passed'),'failed',x.get('failed'))
for c in x.iter('test-case'):
 if c.get('result')!='Passed':print(c.get('name'),c.findtext('failure/message','').strip()[:230],c.findtext('failure/stack-trace','').splitlines()[:2])
