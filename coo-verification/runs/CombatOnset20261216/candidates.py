from encounter import *
seen=set()
def visit(p):
 if any(x in p.name for x in ['traveler','personal','production','private','before','fixture','supplied','bucket','normal']):return
 try:
  m=json.loads(next(p.glob('*/Quick.json')).read_text())
  key=(m['ActiveZoneID'],m['Turn'])
  if key in seen:return
  seen.add(key)
  a=read(p)
 except Exception:return
 inv=[b for i,b,raw in a['entries'].values() if a['field_ref'](raw,'InInventory')==a['pid'] and (b'TonicPart' in raw or 'Tonic' in b or 'Pad' in b)]
 if not inv:return
 x,y=a["cells"][a["pid"]]
 near=sorted((max(abs(x-X),abs(y-Y)),b,X,Y) for k,(i,b,s) in a['entries'].items() if k in a['cells'] and b!='Player' and (b'BrainPart' in s or b'FactionPart' in s or b'Creature' in s) for X,Y in [a['cells'][k]])
 if near and near[0][0]<12:print(p.parent.name+'/'+p.name,(x,y),inv[:4],near[:3],flush=True)
for folder in ['FerrySlate','ShrineOffering','StoredTally','HaulRequirements','FarmReturn','GardenCamp','TrailNoteMenu','CampfireService','GroundFlasks','RestTiming','BrushFuel','PackCoals','ProofingFlask','FlaskBank','NetBank','CompostRow','VentCamp','CaveStairs']:
 for p in sorted((r.parent/(folder+'20261215')).glob('*/*/Quick.json'))[:27]:visit(p.parent.parent)
