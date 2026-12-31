"""List actual NUnit test cases and compare individual results, including inconclusives."""
import collections,sys,xml.etree.ElementTree as ET
def read(path):
    items=list(ET.parse(path).iter('test-case'))
    results=collections.Counter((c.get('fullname'),c.get('result')) for c in items)
    print(path, len(items),dict(collections.Counter(c.get('result') for c in items)))
    for c in items:
        if c.get('result')=='Passed':continue
        body=c.findtext('failure/message') or c.findtext('reason/message') or ''
        print(c.get('result'),c.get('fullname'),' '.join(body.split())[:160],sep='\t')
    return results
if __name__=='__main__':
    original=read(sys.argv[1])
    for p in sys.argv[2:]:
        new=read(p)
        delta=original-new
        print('lost or changed',*delta.elements(),sep='\n')
        print('new or changed',*(new-original).elements(),sep='\n')
        if delta or any(r!='Passed' for n,r in (new-original)): sys.exit(1)
