from pathlib import Path
import json,tomllib
r=Path(__file__).parent
d=tomllib.loads((Path.home()/'.codex/automations/caves-of-ooo-machine-foundations/automation.toml').read_text())
p=d['prompt'];assert "NEXT SIMPLE CHECK — Stow an item" in p
(r/'prior-schedule-at-update.txt').write_text(p)
release=(r/'release-pin').read_text().strip()
receipt=(r/'package-receipt/pushed-commit').read_text().strip()
assert (r/'verified-public.txt').is_file() and 'After drink 28867 flask volume 9 skin charges 2' in (r/'water-comparison.log').read_text()
prior='Verified remote main 6882e9029, ahead of the public Mac.'
p=p.replace(prior,'Verified remote main 6882e9029 and included in the December 14 field provisions and rentals Mac.')
i=p.index('NEXT SIMPLE CHECK');j=p.index('EARLIER COMPLETIONS',i)
p=p[:i]+f"""STOW FROM THE ITEM'S OWN INVENTORY ROW — Published {release[:9]}. A selected loose key in Sill went directly into the carried field satchel, exactly matching bag-first at 28847. At the Peat Works the traveler took up their camp box and chose between it and the wooden chest for two dried meats. Both destinations and a green text label “pantry” survived Continue with their original items. No turn or change to total burden. Native coverage 428/428, exercising 371 eligible named goods in 17 categories and all three carried storage forms. Independent source and gameplay reviews complete. The current traveler continued on a copy with 32 entries and three effects on the original sword. All four original save files matched. Docs/Verification/MachineSystems/ItemFirstStow20261214 contains the release and evidence. The gallery at ~/coo-verification/galleries/expected-actions-20261214/gallery.html now contains 81 distinct captures on 15 sheets, including two views of the next unresolved flask action.

NEXT SIMPLE CHECK — Drink fresh water directly from a carried flask. In an actual Sill playtest the liquid flask 52936 held 12/12 fresh water. It offered pouring, drenching and transfer but no Drink. The empty waterskin 2122 showed its disabled Drink action. From the same earned save a transfer put 3 units in the skin at 28857, then drinking left 9 in the flask and 2 in the skin at 28867. There was no parch in this control. See ~/coo-verification/runs/ItemFirstStow20261214/flask.log, water-comparison.log and comparison-after-drink. Independently reviewed design: a valid, personally carried measured vessel can supply one unit of fresh water to the existing drink effect. Check all comparable shipped holders, compare a parched traveler, last-unit to reusable empty, mixed or nonpotable contents, stale selection, ownership, callback rollback, time, save/reload, and existing waterskins. Use the existing water transaction rules including sound and turn costs. Try reading the item and using the normal pack action. Then move to another different everyday opportunity after verifying this one. Drinking straight from a measured flask is still open.

CURRENT PUBLIC MAC — /Users/steven/coo-builds/field-provisions-and-rentals-20261214/Caves of Ooo.app, exact source {release}. Includes snare recovery, eating loose food, packed rental returns and item-first stowing. Universal Intel/Apple silicon, original bundle identifier and strict signature verified. Four normal save hashes matched after packaging. Evidence commit {receipt[:9]}. Rollback village-repairs-and-field-guides-20261214 at 961c951ba. Preserve M3c and existing designated builds.

"""+p[j:]
(r/'verified-prompt.txt').write_text(p)
(r/'scheduler.json').write_text(json.dumps(dict(mode='update',id=d['id'],kind=d['kind'],name=d['name'],prompt=p,rrule=d['rrule'],status='ACTIVE',targetThreadId=d['target_thread_id'])))
