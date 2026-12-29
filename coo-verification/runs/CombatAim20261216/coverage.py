from xml.etree import ElementTree as E
import sys
def cases(file):return {k.get('fullname'): k.get('result') for k in E.parse(file).iter('test-case')}
a=cases('final.xml');b=cases(sys.argv[1]+'.xml')
print('original',len(a),'repeated',len(b),'original only',len(a.keys()-b.keys()))
assert b.keys() <= a.keys()
assert all(a[k]=='Passed' and 'Throwing' in k and 'ComparisonTests' in k for k in a.keys()-b.keys())
assert all(v=='Passed' for v in b.values())
assert len(a.keys()-b.keys()) == 67
