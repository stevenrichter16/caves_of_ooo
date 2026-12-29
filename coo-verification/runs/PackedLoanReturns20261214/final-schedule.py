from pathlib import Path
import json, tomllib, xml.etree.ElementTree as ET
r=Path(__file__).parent
d=tomllib.loads((Path.home()/'.codex/automations/caves-of-ooo-machine-foundations/automation.toml').read_text())
p=d['prompt']; i=p.index('NEXT SIMPLE CHECK'); j=p.index('EARLIER COMPLETIONS',i)
assert 'Can I give back a rented tool' in p[i:j]
(r/'prior-schedule-at-update.txt').write_text(p)
pin=(r/'release-pin').read_text().strip()
assert pin in (r/'public-mac-verification.txt').read_text()
t=ET.parse(r/'final.xml').getroot();assert t.get('passed')==t.get('total')
p=p[:i]+f"""RETURN A RENTAL FROM A CARRIED BAG — Shipped on main and in the signed public Mac at {pin[:9]}. A traveler rented Tine's sieve, bought a field satchel in Sill and packed it. Tally's quartermaster Ossik now sees the original 95219 inside. Direct C and dialogue each returned 3 Ink, matching manual withdrawal and keeping the purchased bag. A fresh Continue kept the original on the receiving rack and its new 8-Ink rental price. Separate matched saves let Brinna at Sill accept the same 3-Ink return. All {t.get('passed')} focused checks passed, covering eight loan types, three storage forms and stale quotes during a multi-item refund. Independent source/gameplay review, isolated current traveler and original four save hashes verified. See Docs/Verification/MachineSystems/PackedLoanReturns20261214.

NEXT SIMPLE CHECK — Open a loose item in the pack and try to put it in a carried bag. At Sill, selecting spare iron key 11460 or a rented sieve offered Examine, Label, Drop. Opening the field satchel and choosing Stow from pack succeeded for both items. Independent design critique completed. Use the existing physical deposit rule and add a single item-first action. Show the sole destination directly or a chooser when several fit. Keep labels and item identity, mass, original stack policy, no-turn rearrangement, old saves, and existing bag-first/world-container controls. Verify source and examples across all compatible goods as well as locked, full, restricted or worn comparisons. Private staging under ~/coo-verification/runs/ItemFirstStow20261214; compare from ~/coo-verification/runs/PackedLoanReturns20261214/bought-satchel. Check any staged implementation or tests there before duplicating work. Move to a distinct everyday action after acceptance.

CURRENT PUBLIC MAC — /Users/steven/coo-builds/field-provisions-and-rentals-20261214/Caves of Ooo.app at {pin[:9]}. Universal x86_64 and arm64, strict signature, original bundle ID and four production saves verified. Includes stored rental returns, eating loose food, recovering an unused snare, and prior village repair and field guide work. The previous village-repairs-and-field-guides-20261214 app at 961c951ba is the rolling backup. Keep M3c and designated historical builds.

"""+p[j:]
assert 'FIRST PRIORITY EACH RUN' in p and 'CATEGORY COVERAGE' in p
(r/'verified-prompt.txt').write_text(p)
(r/'scheduler.json').write_text(json.dumps(dict(mode='update',id=d['id'],kind=d['kind'],name=d['name'],prompt=p,rrule=d['rrule'],status='ACTIVE',targetThreadId=d['target_thread_id'])))
