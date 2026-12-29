from field import *
from collections import Counter
for save in ['../TimberReader20261214/release-traveler-copy','../WaterFromPack20261214/grove-walk-beside','../NaturalIceApproach20261201/at-ice-edge','../CampGarden20261213/dry-sprout','../StumpFoundingTrust20261214/ascent-surface','../WellmeetKeeper20261214/pad-final-reloaded','../CinderholdScreenedStock20261201/screened']:
 try:a=read(r/save)
 except Exception:continue
 p=a['cells'][a['pid']]
 wild={'DryClaySpoilHeap','MendleafPlant','GlowQuartzVein','PaleSaltVein','ChoirIronVein','BerryBush','Beehive','HollowStump','MushroomRing','Bones','Saltbriar','GroveRedGrowth','CompostCache','TepuiboneVein','StoneburrPatch','FrostLichenPatch','RepairClayBank','RepairCordBundle'}
 hits=sorted((max(abs(p[0]-c[0]),abs(p[1]-c[1])),b,i,c) for i,c,b in entities(a,None) if b in wild)
 print(save,p,hits[:6])
