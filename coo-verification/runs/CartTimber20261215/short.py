from xml.etree import ElementTree as T
from sys import argv
from collections import defaultdict
t=T.parse(argv[1]+'.xml').getroot();print({k:t.get(k) for k in ['total','passed','failed','skipped','inconclusive']});d=defaultdict(list)
for e in t.iter('test-case'):
 if e.get('result')!='Passed':d[(e.get('methodname'),(e.findtext('failure/message') or '').strip().split('\n')[0][:112])].append(e.get('name').split('(')[-1].rstrip(')'))
for (k,txt),a in d.items():print(k,len(a),a[:5],txt)
