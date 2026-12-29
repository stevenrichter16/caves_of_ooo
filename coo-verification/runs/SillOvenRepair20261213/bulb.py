from pathlib import Path
exec(Path(__file__).with_name('brief.py').read_text().split('print(source.name,')[0])
for k,(i,bp,b) in entries.items():
 owner=field_ref(b,'InInventory');proprietor=entries.get(owner)
 if (owner==pid or (proprietor and proprietor[0]=='12553') or k in cells) and bp in ('Hearthbulb','HearthbulbCrop','Oven','Farmer','HearthbulbSeed','KnotflaxSeed','RoastedHearthbulb','OvenBuildersGuide','FireClay'):
  print(i,bp,f"x{field_ref(b,'StackCount') or 1}",(proprietor[:2] if proprietor else cells.get(k)),('drams='+str(field_ref(b,'Drams')) if bp=='Farmer' else ''))
print('player',metadata['Turn'],cells[pid],metadata['HPSummary'],field_ref(player,'Drams'))
if b'MealBuff' in player:
 a=player.find(b'MealBuff'); print('meal',player[a:a+190])
