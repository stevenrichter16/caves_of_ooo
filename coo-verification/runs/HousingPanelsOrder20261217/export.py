import xml.etree.ElementTree as ET
from pathlib import Path
from shutil import copyfile
r=Path(__file__).parent
dest=Path("Docs/Verification/MachineSystems/HousingPanelsOrder20261217")
dest.mkdir(exist_ok=False)
data=[]
sl=lambda x:(r/x).read_text().strip()
for source,name in [('match-one/proof-budget','one'),('match-exact/proof-marked','seven'),('match-barter/proof-mixed','exchange'),('match-all/proof-all','all'),('building/proof-eleven','build')]:
 copyfile(r/(source+'.png'),dest/(name+'.png'))
data+=['Private GameBootstrap player in Sill, 42% trade performance','Day 5. Four older panels in the pack at tick 5290. Traveler and seller began with 2 and 321 drams.','Four runs from the same earlier private save. Only the two controlled orders have capacity and cash overrides.','']
for label in ('match-one/poor','match-one/proof-budget','match-exact/proof-over','match-exact/proof-marked','match-exact/proof-gap','match-barter/proof-mixed','match-all/proof-all','spare/spares'):
 a=sl(label+'.labels.txt').splitlines()
 ix=next((n for n,k in enumerate(a) if k in ['This load won\'t fit','Offer this deal','Sell item','Buy item']),len(a)-6)
 data.append(label)
 folder=r/label.split('/')[0]
 if (folder/'controls.txt').exists() and label in ['match-exact/proof-over','match-all/proof-all']:data.append((folder/'controls.txt').read_text().strip())
 data.extend(a[ix:])
 if label=='match-one/proof-budget':data.append('Virtual click   '+sl('match-one/pointer.txt'))
 data.append('')
assert sl('custody.txt').count('fresh save matches all direct goods and money True')==5
data+=['Custody after saving and after a separate Continue and save','Compared every direct item ID, blueprint, count and both balances. Named subset shown. CandyCarrotSeed displays as gladroot seed.','',sl('custody.txt'),'','Field placement in Overworld.12.9.0']
for tag in ['old-field/panel-options','building/proof-eleven']:
 data.append(tag+'   '+next(k for k in sl(tag+'.labels.txt').splitlines() if 'build with panels' in k))
data+=[k for k in sl('buildcheck.txt').splitlines() if 'zone=' in k or 'placement=' in k]
data+=['Original comparison counted the pre-existing hut. Rechecked that save with its 11 old panels included.',sl('later.txt'),'','Separate traveler-copy comparison',sl('safe.txt'),'Verified the 4 saved production files against the original SHA-256 record.','','Unity 6000.3.4f1 EditMode on Apple M5']
for label in ['red','reviewred','resalered','review2red','stockred','focusmatched']:
 a=ET.parse(r/(label+'.xml')).getroot()
 data.append(label+'    '+', '.join(x+' '+a.get(x) for x in ['total','passed','failed','skipped','duration']))
 if label=='focusmatched':
  assert a.get('failed')=='0'
  data.append('  HousingOrder cases   '+str(len([t for t in a.iter('test-case') if t.get('name').startswith('HousingOrder')])))
  for s in a.iter('test-suite'):
   if s.get('type')=='TestFixture' and s.get('name') in ('ProvisionerConsignmentTests','BarterScreenTests','TradeLedgerPresentationTests','SaveSystemTests','MerchantStapleLineTests','BarterDealTests'):
    data.append('  '+s.get('name')+'    '+s.get('passed')+' passed')
data.append(next(x for x in sl("matched-build.log").splitlines() if x.startswith("COO_BUILD_RESULT:")))
(dest/'proof.txt').write_text('\n'.join(x.rstrip() for x in '\n'.join(data).splitlines())+'\n')
