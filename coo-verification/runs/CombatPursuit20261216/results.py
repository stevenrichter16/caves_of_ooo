import xml.etree.ElementTree as et
from pathlib import Path
d=Path(__file__).resolve().parent
miss=set()
for tag in ['red','bottles','refusal','final']:
 t=et.parse(d/(tag+'.xml')).getroot()
 print(tag,'total',t.get('total'),'pass',t.get('passed'),'failed',t.get('failed'),'skipped',t.get('skipped'),'inc',t.get('inconclusive'))
 r={v.get('fullname'):v.get('result') for v in t.iter('test-case')}
 if tag!='final':
  miss.update(k for k,v in r.items() if v=='Failed')
 else:
  print('unique previous failures',len(miss),'not rechecked',len(miss-set(r)),'now passed',sum(r.get(k)=='Passed' for k in miss))
  print('aid previews',sum('AidPreview_' in k for k in r),'food and medicine',sum('AidPreview_EveryShared' in k for k in r))
  for k in list(miss-set(r))[:4]:print('missing',k)
  for v in list(e for e in t.iter('test-case') if e.get('result')=='Failed')[:5]:print(v.get('methodname'),v.findtext('failure/message','')[:119])
