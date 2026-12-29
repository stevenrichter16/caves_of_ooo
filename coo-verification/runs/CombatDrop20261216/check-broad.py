from pathlib import Path
import xml.etree.ElementTree as ET
r=Path(__file__).parent
def get(w):
 tree=ET.parse(r/(w+'.xml')).getroot()
 rows=list(tree.iter('test-case'))
 assert len(rows)==int(tree.get('total')),w
 print(w,*(tree.get(k) for k in ['total','passed','failed','skipped','inconclusive']))
 assert tree.get('inconclusive')=='0'
 assert all(t.get('name')=='GenerateSavedPartContract' for t in rows if t.get('result')=='Skipped')
 return {t.get('fullname'):(t.findtext('failure/message'),t.findtext('failure/stack-trace')) for t in rows if t.get('result')=='Failed'}
a=get('final')
assert len(a)==6 and len([k for k in a if 'PublicationProtectsBothParticipantsButAllowsUnrelatedDrop' in k])==4 and len([k for k in a if 'MergeRefreshesBothActualCarriersButSameOwnerConservesPenalty' in k])==2
for f in ['prior','repeat']:
 z=get(f);assert a==z,(z.keys(),a.keys())
print('Same six failures, assertions and lines on previous commit and new source')
p=get('direct');assert not p
