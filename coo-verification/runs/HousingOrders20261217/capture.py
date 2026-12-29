from pathlib import Path
from shutil import copyfile
from xml.etree import ElementTree as E
r=Path(__file__).parent
dest=Path('Docs/Verification/MachineSystems/HousingOrders20261217')
dest.mkdir(exist_ok=True)
out=['Private field comparison at Sill, December 17','Source save from HousingPlan20261217/shop, pre-drawing and pre-supply.','In both comparisons only the traveler\'s budget and hard load limit were adjusted.','']
for prefix,shot,name in [('verified-pair','proof-all','01-edit'),('verified-pair','proof-pair','02-just-two'),('verified-full','proof-all','03-three')]:
 inp=r/prefix
 q=(inp/(shot+'.labels.txt')).read_text().splitlines()
 i=next(i for i,k in enumerate(q) if k in ("This load won't fit","Offer this deal"))
 out+=[name,(inp/'controls.txt').read_text().strip(),*q[i:],'']
 copyfile(inp/(shot+'.png'),dest/(name+'.png'))
log=(r/'verified.txt').read_text().splitlines()
out+=['Actions and outcomes']+[x for x in log if x.startswith(('legacy ','edit ','verified-'))]
out+=[(r/'verified-pair/pointer.txt').read_text().strip()]
assert len([x for x in out if x.startswith('edit ') and x.endswith('True')])==5
out+=['','Separate current traveler copy, then a fresh save', (r/'verified-safe.txt').read_text().strip(),'Verified four protected files against the pre-plan SHA-256 record.']
out+=['','Unity EditMode, selected tests only']
for k in ('red2','goods','loadred','loadgreen','loadedred','loadedgreen','focus2'):
 a=E.parse(r/(k+'.xml')).getroot()
 out.append(k+'    '+', '.join(x+' '+a.get(x) for x in ['total','passed','failed','skipped','duration']))
 if k=='focus2':
  assert a.get('failed')=='0'
  for suite in a.iter('test-suite'):
   if suite.get('type')=='TestFixture' and suite.get('name') in ('ProvisionerConsignmentTests','BarterScreenTests','TradeLedgerPresentationTests','SaveSystemTests','BarterDealTests','MerchantStapleLineTests'):
    out.append('  '+suite.get('name')+'    '+suite.get('passed')+' passed')
out += [next(x for x in (r/'final-build.log').read_text().splitlines() if x.startswith('COO_BUILD_RESULT:'))]
(dest/'proof.txt').write_text('\n'.join(x.rstrip() for x in out)+'\n')
print('\n'.join(out[-10:]))
