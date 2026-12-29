from pathlib import Path
import sys
first=Path(__file__).parent.parent/'HousingTrail20261217'/'walk.py'
exec(first.read_text().split('from collections import deque')[0])
print(metadata["ActiveZoneID"],'player',cells[pid],field_ref(player,'Drams'))
for k,(name,bp,body) in entries.items():
 if k not in cells or not any(t in body for t in (b'TraderPart',b'StockTable',b'Trader.Stock',b'MerchantStock',b'TinkerStock')):continue
 stuff=Counter(b for id,b,o in entries.values() if field_ref(o,'InInventory')==k)
 shown={b:n for b,n in stuff.items() if b in ('CampAwning','CampBench','CampBox','HingedTimberDoor','TimberWallPanel','KnotflaxCord','SalvagedTimber','BaseChest')}
 print(cells[k],bp,name,len(stuff),'species',shown)
