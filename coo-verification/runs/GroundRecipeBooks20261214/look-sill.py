from field import *
import gzip
base=r.parent
for dirname in ['SillOvenRepair20261213','SillShopAccess20261214','AffordableTrade20261214','TakeOne20261214','PickUpWeight20261201','SillGravelSieve20261128','SillEarnedMending20261129','WardOil20261214','TallySeedAccount20261214','SillHearthField20261127','PickupWeight20261201','SillCivilianAid20261128','SillSpentPocketReader20261201']:
 root=base/dirname; seen=0
 for m in sorted(root.glob('**/Quick.json'),key=lambda x:len(str(x))):
  meta=json.loads(m.read_text())
  if not meta['ActiveZoneID']=='Overworld.10.10.0' or seen>=3:continue
  a=read(m.parent.parent); b=a['player']; key=a['string']('KnowsAll'); i=b.find(key); allbooks=i>=0 and b[i+len(key)]==1
  if allbooks:continue
  known=b'make_ward_oil' in b
  print(dirname,m.parent.parent,a['metadata']['Turn'],known,[(eid,loc) for eid,loc,bp in entities(a,None) if bp=='Elder'],flush=True);seen+=1
