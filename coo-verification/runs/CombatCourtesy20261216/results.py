import sys,xml.etree.ElementTree as E,pathlib,collections
p=pathlib.Path(sys.argv[1])
if not p.exists():exit()
root=E.parse(p);print({k:root.getroot().get(k) for k in ('total','failed','passed','skipped')})
c=collections.defaultdict(list)
for t in root.iter('test-case'):
 if t.get('result')=='Failed':c[t.findtext('failure/message').strip().splitlines()[0][:94]].append(t.get('name').split('(')[-1])
for a,b in c.items():print(a, b[:6],len(b))
