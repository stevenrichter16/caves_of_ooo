from containers import containers
from field import *
import struct
def show(src):
 a=read(src);p=a['cells'][a['pid']];s=a['string']('Contents')
 hits=[]
 for k,(i,b,raw) in a['entries'].items():
  if k not in a['cells'] or b not in containers:continue
  c=a['cells'][k];h=raw.find(s);data=raw[h+len(s):h+len(s)+14]
  hits.append((max(abs(p[0]-c[0]),abs(p[1]-c[1])),b,c,i,data.hex()))
 if hits:print(str(src.relative_to(r.parent)),a['metadata']['ActiveZoneID'],p,sorted(hits)[:4],flush=True)
if __name__=='__main__':
 for src in ['CompostRow20261215/wild-basket-beside','HollowLogChop20261129/archives/BeforeChop','CampPlacement20261215/northbank-out','WaterFromPack20261214/grove-walk-beside','NaturalIceApproach20261201/at-ice-edge','CampGarden20261213/dry-sprout','StumpFoundingTrust20261214/ascent-surface','WellmeetKeeper20261214/pad-final-reloaded','UnderfootGather20261215/cavern-spire','LogCache20261215/trail-cancel']:
  try:show(r.parent/src)
  except Exception as err:print(str(err)[:40])
