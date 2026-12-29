from pathlib import Path
from xml.etree.ElementTree import parse
import tomllib,json
r=Path(__file__).parent;q=r.parent/'StoredProvisions20261214';s=r.parent/'FurnitureAvailability20261214'
d=tomllib.loads((Path.home()/'.codex/automations/caves-of-ooo-machine-foundations/automation.toml').read_text())
p=d['prompt'];i=p.find('DRINK FROM A FLASK, EAT FROM THE PANTRY');i=p.index('NEXT SIMPLE CHECK') if i<0 else i;j=p.index('CURRENT PUBLIC MAC',i)
old=r/'prior-schedule-at-update.txt'
if not old.exists():old.write_text(p)
def counts(path):
 t=parse(path).getroot();assert t.get('failed')=='0' and t.get('passed')==t.get('total');return t.get('total')
pin=(r/'pushed-commit').read_text().strip()
info=f"""DRINK FROM A FLASK, EAT FROM THE PANTRY — Verified remote main {pin[:9]}. Drink water uses one measure and one turn in all five measured shells when the selected, personally carried vessel holds only fresh water. Ordinary Sill flask 52936 retained eleven from twelve, a turn faster than transferring to a skin first. Wellmeet tonic flask 14837 took water from well 12480, relieved one of two parch layers, went empty on the final sip, survived Continue and refilled. Well menus now distinguish drinking here from drawing into a vessel. Both labels gave the same hydration, time and remaining water in matched play. Water/well {counts(r/'release.xml')}/{counts(r/'release.xml')} native checks. At the Peat Works ordinary Eat one from a carried chest or camp box kept remaining meat 2707 stored. The green pantry kept its remaining serving selected after healing. Native {counts(q/'release.xml')}/{counts(q/'release.xml')} covers 20 named foods across all three carried storage forms and additional brews or meals. Both changes verified against an isolated current traveler and its original four hashes. Receipts in Docs/Verification/MachineSystems/DrinkFreshWater20261214, SourceDrinkingLabels20261214, StoredProvisions20261214. Screenshot gallery at ~/coo-verification/galleries/expected-actions-20261214/gallery.html.

"""
if (s/'pushed-commit').exists():
 n=counts(s/'final.xml');pin2=(s/'pushed-commit').read_text().strip();info+=f"""VILLAGE FURNITURE — {pin2[:9]}. Reviewed chair, bed and bedroll actions now preview the same placement and occupancy restrictions used when the traveler acts. Fresh Continue, normal world input, and {n}/{n} focused tests are documented under Docs/Verification/MachineSystems/FurnitureAvailability20261214. Ordinary danger still checks when resting.

NEXT SIMPLE CHECK — Inspect what a trader is lending before spending Ink. Start with the earned Tally visit and actual loan offers. Some racks already explain use, cost and refund. Compare a normal trade inspection with the rental choice itself, across tools and weapons. Ask whether the actual item and terms can be checked without committing to payment. Keep the decision small and use a different situation if it already works. Evidence in ~/coo-verification/runs/FurnitureAvailability20261214/next-counter.log and prior RegionalToolReturns20261214. On the earned Tally branch at 29237, Ossik showed a dagger for 18 with 9 back, spear for 33 with 16 back, and a longsword for 72 with 36 back (39 Ink carried). F1 left the offer unchanged. No Ink or time was spent. Prioritize readable, free inspection of exact equipment and terms from the rack. A reviewed possibility is a short review with Rent or Back, preserving selection, then rechecking the named item at payment; compare the extra step for a repeat borrower. Three weapons and three work tools use the same quartermaster dialogue; two library grimoires have a different entry point. Confirm in play and do not grant special reach from flavor text.

"""
else:info+='''NEXT SIMPLE CHECK — Finish the staged chair and bed availability slice in ~/coo-verification/runs/FurnitureAvailability20261214. Existing Sill chair and Gantry bed offered usable-looking actions and then refused. The unstaged runtime and native changes preview blocked ownership, reservations and standing position. Preserve actual rest and ordinary danger checks. Complete the live controls with an earned seated traveler, free bed, occupied furniture, fresh Continue, native results and independent review before publication. Then check a different situation at a rental counter.

'''
p=p[:i]+info+p[j:]
p=p.replace('now contains 81 distinct captures on 15 sheets','at that milestone contained 81 distinct captures on 15 sheets').replace('Drinking straight from a measured flask is still open.','Direct drinking has since been verified.')
if (s/'pushed-commit').exists():p=p.replace('Screenshot gallery at ~/coo-verification/galleries/expected-actions-20261214/gallery.html.', 'The screenshot gallery contains 95 distinct captures on 18 sheets at ~/coo-verification/galleries/expected-actions-20261214/gallery.html.')
if (s/'verified-public.txt').exists():
 i=p.index('CURRENT PUBLIC MAC');j=p.index('EARLIER COMPLETIONS',i);p=p[:i]+'CURRENT PUBLIC MAC — '+(s/'verified-public.txt').read_text().strip()+' Includes drinking from flasks, eating from carried food stores, distinct well choices and village furniture notices. Prior rollback field-provisions-and-rentals-20261214 at 9498e7355; retain M3c.\n\n'+p[j:]
(r/'scheduler.json').write_text(json.dumps(dict(mode='update',id=d['id'],kind=d['kind'],name=d['name'],prompt=p,rrule=d['rrule'],status='ACTIVE',targetThreadId=d['target_thread_id'])))
