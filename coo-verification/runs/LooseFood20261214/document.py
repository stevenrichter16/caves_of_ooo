from pathlib import Path
import xml.etree.ElementTree as E,json,shutil,runpy
from field import read
root=Path(__file__).resolve().parent;repo=Path.cwd()
proof=repo/'Docs/Verification/MachineSystems'/root.name;proof.mkdir(exist_ok=True)
def native(name):
 node=E.parse(root/(name+'.xml')).getroot()
 return {k:int(node.get(k)) for k in ['total','passed','failed','skipped','inconclusive']}
counts={key:native(key) for key in ['red','category-red','custody-red','reviewed']}
assert counts['reviewed']['passed']==468==counts['reviewed']['total']
states={}
for name in ['floor','pack','pair','final-floor','wrapped','morsel','cooked-pile']:
 a=read(root/(name+'-continued'));p=a['pid'];f=a['field_ref'];cell=a['cells'];e=a['entries'];ids={'9284','9285'} if name in ('wrapped','morsel') else ({'12403'} if name=='cooked-pile' else {'2707'})
 states[name]=dict(tick=a['metadata']['Turn'],hp=a['metadata']['HPSummary'],cell=cell[p],
  remaining=[dict(id=i,item=bp,cell=cell[k],count=f(body,'StackCount') or 1) for k,(i,bp,body) in e.items() if k in cell and i in ids],
  carried_food=[dict(id=i,item=bp,count=f(b,'StackCount') or 1) for i,bp,b in e.values() if f(b,'InInventory')==p and bp=='DriedMeat'],
  bleeding=b'BleedingEffect' in a['player'],parched=b'ParchedEffect' in a['player'],prepared=b'PreparedMealEffect' in a['player'])
compat=json.loads((root/'final-save-compatibility.json').read_text())
photos={'eat-one-from-a-pair.png':'pair/meal-menu.png','wrapped-field-meal.png':'wrapped/food-menu.png','mending-morsel.png':'morsel/food-menu.png','cooked-meat.png':'cooked-pile/food-menu.png'}
for name,src in photos.items():shutil.copy2(root/src,proof/name)
data=dict(native=counts,continued=states,current_traveler=dict(tick=compat['tick'],hp=compat['hp'],drams=compat['drams'],carried_entries=len(compat['inventory']),tempered=compat['tempered']),production_sha256=json.loads((root/'production-before.json').read_text()),control='FieldMeal and a snack made from EmberFruit, alongside two assigned conditions, were supplied only in the isolated comparison. The Cinderhold rations and cooked-meat save were earned previously.')
(proof/'receipt.json').write_text(json.dumps(data,indent=2)+'\n')
(proof/'README.md').write_text('''# Eat food where it lies

At Cinderhold the traveler stood within reach of dried meat. The old menu offered Take and Throw. Two pounds of meat would put a 21/22 lb pack over its limit. The new **Eat one here** action lets the traveler use that food now. **Take one** still makes sense when they have room and want provisions for later.

From the same saved position at (64,7), tick 4300, the traveler ate the piece on the ground and kept the piece in their pack. Using the pack instead consumed the carried piece and left original meat 2707 on the ground. Both decisions took ten ticks. The first playtest rolled seven HP of healing and the second rolled five. A separate ground stack began with two portions. Eating one left the other at the same spot with its original ID. A fresh Continue retained all three outcomes.

The traveler also dropped cooked meat 12403 earned earlier at a burning cart. In **C → Everything here**, they picked the meat out of a pile that included a burlap sack. Eating it took one action, and the prepared-meal effect survived Continue at 2530 despite nearby snakes and bleeding. A controlled comparison at the allotment specifically supplied a wrapped field meal, a mending morsel brewed from an ember-fruit, bleeding and thirst. The wrapped meal healed the traveler from 16 to 23 HP and stopped the bleeding. From the same start the morsel healed the traveler to 18 and left them parched. Neither put a bottle in the pack. Continue preserved each result.

The native catalog exercised all 20 named ordinary food blueprints both underfoot and adjacent with a full pack, including five prepared meals and raw meat. Separate checks cover the wrapped meal, food-form brews, quantities, prepared bonuses, old food forms, the difference between a released meal and one still on the kitchen board, and refusals for locked, reserved and shop stock. The source reviewer identified an inconsistent old custody record that could list loose food in an actor’s inventory at the same time. Both the traveler and merchant countercases reproduced the issue. All 468 focused native cases passed after the correction. The main Cinderhold action and Continue were replayed on the final private Mac code. The other food comparisons preceded the inventory guard. The UI captures show menu choices. The saved games establish the effects and remaining quantities.

A copy of the current traveler continued and resaved at tick 24337, with 11/43 HP, 705 drams, 32 carried entries and three effects on short sword 2075. The four production-save files matched their original hashes. The public Mac at 961c951ba predates this change.

[Two loose portions](eat-one-from-a-pair.png) · [Wrapped meal](wrapped-field-meal.png) · [Mending morsel](mending-morsel.png) · [Cooked meat](cooked-meat.png) · [Field and native results](receipt.json)
''')
docs={'MACHINE-SYSTEMS-EXECUTION-PLAN.md':'**December 14 — Eat one portion where it lies.** At Cinderhold, eating the ground ration kept the carried one. Eating from the pack kept the original ground ration. Both cost one turn and survived Continue. Cooked meat retained its prepared-meal bonus. All 468 focused checks passed.','MACHINE-SYSTEMS-DESIGN.md':'**Use a loose portion in place.** Within reach of freely available food, travelers can choose between eating it, packing it or leaving it. Each edible family keeps its ordinary effects. Pack capacity matters when taking the item. Reserve and custody rules still decide whether it can be eaten.','WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':'**Second pass — Food on a full-pack journey.** A traveler can stop for one loose portion without rearranging cargo. Cooked food still grants its earned preparation, and a wrapped field meal can stop bleeding where it is found.'}
link=' [Play evidence](Verification/MachineSystems/'+root.name+'/README.md)\n\n'
for name,intro in docs.items():
 p=repo/'Docs'/name;s=p.read_text();assert intro not in s;p.write_text(intro+link+s)
p=repo/'Docs/PLAYER-ACTION-AUDIT-PLAN.md';s=p.read_text();k=s.index('## Take back an unused trap')
p.write_text(s[:k]+'''## Eat reachable food with a full pack

Stand over a ration or beside prepared food. Try using one portion from the world, then compare choosing food already in the pack. Verify which portion is left on return. Cover food with extra effects, ordinary liquids and a kitchen order that belongs to someone else. [Cinderhold and allotment comparisons](Verification/MachineSystems/LooseFood20261214/README.md)

'''+s[k:])
(root/'commit-files').write_text((root/'owned').read_text()+'\n'.join('Docs/'+n for n in [*docs,'PLAYER-ACTION-AUDIT-PLAN.md'])+'\n'+'\n'.join(str(p.relative_to(repo)) for p in sorted(proof.iterdir()))+'\n')
