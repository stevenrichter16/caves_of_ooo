from air import *
from pathlib import Path
for sub in ['NaturalIceApproach20261201','SillGravelSieve20261128','MorrowfastHandSieve20261127','CinderholdScreenedStock20261201','CatchRain20261215','CampGarden20261213','PeatWorksBuyerPreflight20261129','TimberReader20261214','GritFooting20261215']:
 for path in (r.parent/sub).glob('*/*/Quick.json'):
  if 'private-before' in str(path):continue
  try:a=read(path.parents[1])
  except Exception:continue
  f=a['field_ref'];pos=a['cells'][a['pid']]
  sand=[(i,f(b,'StackCount'),b'TrailMarking' in b) for k,(i,bp,b) in a['entries'].items() if bp=='SilverSand' and f(b,'InInventory')==a['pid']]
  if sand:print(sub,path.parents[1].name,a['metadata']['ActiveZoneID'],a['metadata']['HPSummary'],pos,sand,[bp for k,(i,bp,b) in a['entries'].items() if a['cells'].get(k)==pos and k!=a['pid']][:5])
