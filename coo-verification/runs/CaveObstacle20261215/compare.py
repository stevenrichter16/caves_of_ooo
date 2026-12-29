from xml.etree import ElementTree as ET
from pathlib import Path
import sys
def results(name):
 xml=ET.parse(name).getroot()
 rows={t.get('fullname'):(t.get('result'),(t.findtext('failure/message') or '').strip()) for t in xml.iter('test-case')}
 assert len(rows)==int(xml.get('total'))
 return rows
base=results('../NestReturn20261215/upstream.xml')
new=results('combined.xml')
affected=results('../GinmereMire20261215/red.xml')
underfoot=results('checked.xml')
diff=[k for k in base if base[k]!=new.get(k)]
still=[k for k in new if new[k][0]!='Passed']
print('prior cases',len(base),'new total',len(new),'still failing',len(still),'changed',len(diff))
print('changed',*diff,sep='\n')
print('unresolved',*still,sep='\n')
assert len(still)==4 and len(diff)==2 and all(new[k]==base.get(k) for k in still)
assert all('Adversarial_RemovedNativeWaterDries' in k and new[k][0]=='Passed' for k in diff)
assert all(new[k][0]=='Passed' for k in set(affected)|set(underfoot))
