from pathlib import Path
import json,shutil,re,sys,runpy,hashlib
from xml.etree.ElementTree import parse
from field import read
from PIL import Image
r=Path(__file__).parent;q=r.parent/'StoredProvisions20261214';v=r.parent/'SourceDrinkingLabels20261214'
repo=Path.cwd()
def native(p,green=False):
 a=parse(p).getroot();n={k:int(a.get(k,'0')) for k in ('total','passed','failed','skipped')}
 if green:assert n['total']==n['passed'] and n['passed']>0,(p,n)
 return n
nw,nf=native(r/'release.xml',True),native(q/'release.xml',True)
sets=(r/'owned').read_text().splitlines()+(q/'owned').read_text().splitlines()+['Assets/Scripts/Gameplay/Settlements/WellDrinkingService.cs','Assets/Tests/EditMode/Gameplay/World/MeteredHydrationTests.cs']
waterfn=runpy.run_path(str(r/'compare-flasks.py'))['saved']
def wstate(p,i):
 a=read(p);s=waterfn(a,i);return dict(zip(['tick','volume','liquid','parch','in_pack'],s))
wstates={}
for s,i in [('../PackedLoanReturns20261214/bought-satchel','52936'),('drink-in-sill-continued','52936'),('../ItemFirstStow20261214/comparison-after-drink','52936'),('wellmeet-water','14837'),('drink-at-wellmeet-continued','14837'),('empty-glass-continued','14837'),('refilled','14837'),('read-drink-here-after','14837')]:
 wstates[s]=wstate(r/s,i)
assert wstates['read-drink-here-after']==dict(tick=3200,volume=3,liquid='water',parch=0,in_pack=True)
def foodstate(n):
 a=read(n);f=a['field_ref'];e=a['entries'];ids={i:b for i,bp,b in e.values()};stock=lambda i:[e[f(ids[i],'InInventory')][0],f(ids[i],'StackCount') or 1]
 return dict(tick=a['metadata']['Turn'],hp=a['metadata']['HPSummary'],meat=stock('2707'),timber=stock('15197'))
food={k:foodstate(q/k) for k in ['../ItemFirstStow20261214/peat-chest-continued','../DrinkFreshWater20261214/unpacked-food-eaten','chest-fed-continued','campbox-fed-continued','pantry-eaten']}
assert food['chest-fed-continued']['meat']==['15199',1] and food['campbox-fed-continued']['meat']==['15194',1]
assert 'drink water here' in (v/'action.log').read_text()
compat=json.loads((q/'final-save-compatibility.json').read_text());orig=json.loads((q/'production-before.json').read_text());assert len(orig)==4 and compat['tempered']==json.loads((r/'final-save-compatibility.json').read_text())['tempered']
prod=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
assert all(hashlib.sha256((prod/k).read_bytes()).hexdigest()==h for k,h in orig.items())
base='Docs/Verification/MachineSystems'
def receipt(folder,details,photos,prose):
 out=repo/base/folder.name;out.mkdir(exist_ok=True)
 (out/'README.md').write_text(prose.strip()+'\n\n'+' · '.join('['+caption+']('+fn+')' for fn,(_,caption) in photos.items())+' · [Verification data](receipt.json)\n')
 (out/'receipt.json').write_text(json.dumps(details,indent=2)+'\n')
 for fn,(src,_) in photos.items():
  with Image.open(src) as im:im.verify()
  shutil.copy2(src,out/fn)
 sets.extend(str(p.relative_to(repo)) for p in sorted(out.iterdir()))
receipt(r,dict(focused=nw,first=native(r/'red.xml'),pre_correction=native(r/'final.xml'),states=wstates,production_sha256=orig),{'flask-instructions.png':(r/'drink-in-sill/water-instructions.png','Sill flask instructions'),'drink-from-tonic-flask.png':(r/'drink-at-wellmeet/drink-option.png','Drink from the refilled tonic glass'),'refill-the-original.png':(r/'last-sip-continue/refill-original-glass.png','Refill the empty glass')},f"""
# Drink fresh water from a carried flask

In Sill, a traveler could pour their 12 measures of water onto the provisioner or transfer some into a waterskin. Drinking from the flask itself had no action. The pack now offers **Drink water** on a single carried vessel holding fresh water. One sip uses one measure and one action, relieves one layer of parch, and leaves the container. A stack of matching filled vessels offers directions to separate one first.

The Sill comparison starts beside Nerrel with flask 52936 full and waterskin 2122 empty at tick 28847. A direct drink left 11 in the flask at 28857. Transferring three then drinking from the skin left nine in the original flask and two in the skin at 28867. The same eleven measures remained either way. That traveler had no parch. In the Wellmeet oven save the traveler had three layers of parch and 23/40 HP. They drank a healing tonic, walked to well 12480 and filled the returned 14837 tonic flask through C. At 3190 the flask held four water and the traveler still had two layers of parch. One sip and Continue left three water and one layer. Subsequent sips used the last of the water. Fresh Continue retained the empty glass at 3230, and the same well refilled it to four at 3240.

Live Mac play used a liquid flask and a tonic flask. Native tests exercised all five measured shells, including a clay flask, greybladder cup and a writing-ink vial that had been emptied and filled with water. They cover separated stacks, other liquids, empty and malformed contents, and custody or contents changing during the action. Fourteen new checks originally failed. An older test assumed every filled flask lacked Drink. Its corrected assertion checks the actual liquid. The final water and well run passed {nw['passed']}/{nw['total']}. A separate copy of the current traveler continued and resaved with inventory, progress and sword effects intact. Four normal save files matched their prior hashes.
""")
receipt(q,dict(focused=nf,first=native(q/'red.xml'),before_label_assertion_correction=native(q/'final.xml'),states=food,production_sha256=orig),{'before.png':(r/'food-in-the-chest/food-in-the-chest.png','The earlier stored food menu'),'eat-one.png':(q/'eat-in-chest/eat-from-container.png','Eat one from the wooden chest'),'keep-selected.png':(q/'use-the-named-pantry/selection-after-one-portion.png','The remaining portion stays selected')},f"""
# Eat one portion from carried storage

The traveler at the Peat Works had 17/41 HP and two dried meats in a wooden chest. Opening the food inside offered **Take to pack** and **Label item**. Withdrawing the whole stack and eating from inventory used a turn and left one piece loose. The new **Eat one** action lets the traveler leave their provisions where they packed them. The food uses its ordinary healing and meal effects.

Starting at 5490, the traveler ate one portion directly from chest 15199. At 5500 they had 23/41 HP and original stack 2707 still held one in the chest. Timber 15197 remained alongside it. From the camp box branch, the same action left one portion in box 15194 and left the timber in the chest. Both outcomes survived fresh Continue. Cancelling the chest action before eating preserved the starting state. A separately replayed green-labeled pantry kept the inventory open with the remaining portion selected. Healing uses the food's ordinary roll.

Native coverage includes 20 ordinary named foods in each of three carried vessel forms, prepared meals and older food-form brews. Tests check exact quantity, food state, ownership and timing if another callback changes the transaction. Seventeen of the first 20 checks failed before the change. Four first-pass test expectations included the full stack's name in a single-serving action. The corrected tests check the singular name and separately verify the real stack remainder. The final focused run passed {nf['passed']}/{nf['total']}. Current traveler verified on an isolated copy, with all four originals intact.
""")
receipt(v,dict(first=native(v/'red.xml'),focused=nw,comparison=dict(before=wstates['drink-at-wellmeet-continued'],after=wstates['read-drink-here-after'])),{'before.png':(r/'read-draw-at-the-well/two-water-actions.png','Earlier wording'),'after.png':(r/'read-drink-here/two-water-actions.png','Drink here and fill the flask')},f"""
# Tell drinking from filling at the source

Beside Wellmeet well 12480 the older menu offered **draw water** and **draw 1 water into flask from well**. The first choice immediately cured thirst, leaving the flask alone. It now says **drink water here**. Filling continues to name the amount and container. Metered sources keep their exact quantities, costs and relief.

From the same Wellmeet checkpoint, the old and new drinking rows both cleared one remaining layer of parch for free at 3200 and left three units in flask 14837. Seven authored source blueprints were checked at the native level, including the two structural repairs before and after restoring them. Five metered price and hydration combinations kept their numeric terms. Twelve assertions reproduced the previous wording. The final water suite passed {nw['passed']}/{nw['total']}. Actual menu play covered one unmetered Wellmeet well.
""")
links=' · '.join(f'[{label}](Verification/MachineSystems/{f.name}/README.md)' for label,f in [('Flask drinking',r),('Eating from storage',q),('Well choices',v)])
for fn,s in {'MACHINE-SYSTEMS-EXECUTION-PLAN.md':'**December 14 — Water and provisions.** Sill and Wellmeet travelers drank from carried flasks, the Peat Works traveler ate one ration without unpacking, and the well now distinguishes drinking from filling. The original glass and packed portions survived Continue.', 'MACHINE-SYSTEMS-DESIGN.md':'**Use the water or food where the traveler already carries it.** One drink uses one measure of actual fresh water. One meal can be paid from a selected accessible carried container. The same food and water effects follow the paid portion. At the source, distinguish a drink from filling a vessel.', 'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':'**Second pass — Near ordinary provisions.** Water drawn at a Wellmeet well fits a returned tonic glass. At the Peat Works a traveler can eat one ration from a packed chest while its remaining food stays put.'}.items():
 p=repo/'Docs'/fn;t=p.read_text();assert s not in t;p.write_text(s+' '+links+'\n\n'+t);sets.append(str(p.relative_to(repo)))
p=repo/'Docs/PLAYER-ACTION-AUDIT-PLAN.md';t=p.read_text();i=t.index('## Put an item away from its own menu');p.write_text(t[:i]+'## Drink from the chosen source and eat one stored portion\n\nCompare flask, waterskin and well against their actual costs, including the last sip. Compare eating from the traveler’s own pantry with withdrawing the stack. Check which original vessel or remaining portion returns after Continue. '+links+'\n\n'+t[i:]);sets.append(str(p.relative_to(repo)))
(r/'commit-files').write_text('\n'.join(dict.fromkeys(sets))+'\n')
