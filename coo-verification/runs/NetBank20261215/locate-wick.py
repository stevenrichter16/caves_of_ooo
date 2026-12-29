from netbank import *
from pathlib import Path
for label in ('CampGarden20261213','ReplantedRain20261215','PoolPlanting20261215','ThinGarden20261213','PackedLight20261215','SoddenReeds20261215','FieldHarvest20261215','PlantPack20261215','LateGarden20261215','CatchRain20261215','TorchReadiness20261215','SharedFlame20261215','FireCookRows20261215','PackCoals20261215','WeatherHarvest20261215','CarriedCatch20261215','StrikerAccess20261215','ClayScreening20261215'):
 root=r.parent/label
 for path in sorted(root.glob('*/*/Quick.sav.gz')):
  if any(v in path.parent.parent.name for v in ['before-','private','traveler','normal','backup']):continue
  try:a=read(path.parent.parent)
  except:continue
  p=a['pid'];f=a['field_ref']
  cand=[(i,bp,f(b,'InInventory')==p,a['cells'].get(k)) for k,(i,bp,b) in a['entries'].items() if bp in ('WickrushCandle','WickrushSeed','WickrushCrop') and (f(b,'InInventory')==p or a['cells'].get(k))]
  if cand:
   print(label,path.parent.parent.name,a['cells'][p],cand[:6],flush=True)
   if any(v[2] for v in cand):break
