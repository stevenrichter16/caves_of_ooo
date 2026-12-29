from pathlib import Path
import shutil,json,xml.etree.ElementTree as ET
from field import read
r=Path(__file__).parent; repo=Path.cwd();out=repo/'Docs/Verification/MachineSystems'/r.name
def record(st):
 a=read(r/st);f=a['field_ref'];e=a['entries'];bpids={'11460':'SpareIronKey','52775':'FieldSatchel','95219':'HandSieve'} if a['metadata']['ActiveZoneID']=='Overworld.10.10.0' else {'2707':'DriedMeat','15194':'CampBox','15199':'BaseChest','15197':'SalvagedTimber'}
 items={}
 for i,bp,b in e.values():
  if bpids.get(i)!=bp:continue
  owner=e.get(f(b,'InInventory'));items[i]=dict(item=bp,holder=owner[0] if owner else None,count=f(b,'StackCount') or 1)
  if b'pantry' in b:items[i]['label']='pantry'
 return dict(tick=a['metadata']['Turn'],zone=a['metadata']['ActiveZoneID'],cell=a['cells'][a['pid']],hp=a['metadata']['HPSummary'],items=items)
t=ET.parse(r/'final.xml').getroot()
assert t.get('passed')==t.get('total')=='428' and '371 admitted named goods' in (r/'final.xml').read_text()
states={k:record(k) for k in ['../PackedLoanReturns20261214/bought-satchel','../PackedLoanReturns20261214/sill-packed-key','sill-key-continued','two-held-boxes','peat-box-continued','peat-chest-continued','pantry-continued']}
assert states['sill-key-continued']==states['../PackedLoanReturns20261214/sill-packed-key']
assert states['pantry-continued']['items']['15199']['label']=='pantry'
compat=json.loads((r/'final-save-compatibility.json').read_text())
out.mkdir(exist_ok=True)
data=dict(final_native=dict(total=428,passed=428),initial_native=dict(total=12,passed=3,failed=9),eligible_named_goods=371,eligible_categories=17,admitted_without_item_tag=14,states=states,saves=dict(tick=compat['tick'],hp=compat['hp'],inventory_entries=len(compat['inventory']),drams=compat['drams'],tempered=compat['tempered'],production_sha256=json.loads((r/'production-before.json').read_text())))
(out/'receipt.json').write_text(json.dumps(data,indent=2)+'\n')
photos={'key-in-sill.png':'sill-key/selected-item-action.png','choose-container.png':'peat-box/two-destinations.png','camp-box-packed.png':'peat-box/pack-still-open.png','choose-pantry.png':'name-the-chest/choose-the-pantry.png'}
for dest,src in photos.items():shutil.copy2(r/src,out/dest)
(out/'README.md').write_text('''# Put an item away from its own inventory row

In Sill a traveler bought a field satchel and opened the actions on a spare iron key. The old menu offered Examine, Label and Drop. Stowing the key had required finding the satchel, opening its actions and finding the key again. The new **Stow in field satchel** action puts the selected goods away in one choice. Opening the bag first still works, especially for sorting several items.

From the same Sill save, both ways left key 11460 in satchel 52775, the rented sieve loose in the pack and the clock at 28847. The inventory stayed open. Fresh Continue preserved the result. At the Peat Works the traveler used Manage box → Take up to carry their camp box along with a wooden chest they had previously made. They selected two dried meats and opened **Stow in carried storage**. Escape took them back to that meat's own item actions. On reopening, choosing either destination sent the whole stack to the named container. Total pack weight stayed 84 lb and time stayed at 5490. Continue kept original stack 2707 in box 15194 or chest 15199. Timber 15197 remained in the chest on both branches.

In another branch the traveler gave the wooden chest the green text label **pantry**, opened the meat's destination chooser and saw **wooden chest (pantry, Green)**. After they picked it, the same chest held the meat and its original timber on Continue. The two Peat Works vessels have distinct names. Two identical satchels with different labels were compared in native UI tests. Regional supplies for these trips came from earlier private saves. The older Peat Works setup had supplied timber before the original chest was crafted.

The first native run reported nine missing-action failures and three passing restriction checks. All 428 final focused checks passed. The catalog exercised 371 named goods across 17 categories through menu discovery and native deposit and withdrawal. Fourteen admitted goods lack an Item tag, including the spare iron key and frog oil. A worn dagger, reserved freight, a locked or full bag and an offered bag later put down had no successful transfer. Representative menu tests used painted controls. The Mac playtest used keyboard input. A separate copy of the current save continued and resaved at 24337 with 11/43 HP, 705 drams, 32 carried entries and all three effects on short sword 2075. Four original files matched their starting hashes.

[Key in Sill](key-in-sill.png) · [Choose a vessel](choose-container.png) · [Weight after stowing](camp-box-packed.png) · [Named pantry](choose-pantry.png) · [Saved states and coverage](receipt.json)
''')
link=' [Sill and Peat Works playtest](Verification/MachineSystems/'+r.name+'/README.md)\n\n'
docs={'MACHINE-SYSTEMS-EXECUTION-PLAN.md':'**December 14 — Stow a selected pack item.** In Sill the item-first and bag-first actions put the same key in the same satchel. At the Peat Works, choosing a wooden chest or camp box moved the original stack for free. A named pantry and its contents survived Continue. All 428 focused native tests passed.','MACHINE-SYSTEMS-DESIGN.md':'**Let the traveler start from the item they are holding.** A compatible pack item names the one bag it can enter, or offers a single chooser with the names and marks of several suitable vessels. Both routes use the same storage limits and transfer the same quantity.','WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':'**Second pass — Separate provisions while traveling.** A traveler carrying a camp box and a packed chest can choose the pantry for a stack of food and keep the other box available for work supplies. Packing goods costs no turn and leaves total weight unchanged.'}
for name,s in docs.items():
 p=repo/'Docs'/name;text=p.read_text();assert s not in text;p.write_text(s+link+text)
p=repo/'Docs/PLAYER-ACTION-AUDIT-PLAN.md';s=p.read_text();k=s.index('## Return a loan from a bag')
p.write_text(s[:k]+'## Put an item away from its own menu\n\nStart from the key or ration you want to put away. Compare one suitable bag, two suitable bags, a custom label and cancellation. Check original quantities, weight, time, custody and the bag-first alternative.'+link+s[k:])
(r/'commit-files').write_text((r/'owned').read_text()+'\n'.join('Docs/'+x for x in [*docs,'PLAYER-ACTION-AUDIT-PLAN.md'])+'\n'+'\n'.join(str(p.relative_to(repo)) for p in sorted(out.iterdir()))+'\n')
