from pathlib import Path
import shutil,xml.etree.ElementTree as X
m=Path(__file__).parent
docs=Path('Docs')
folder=docs/'Verification/MachineSystems/HousingDressing20261217'
tests=X.parse(m/'focuscare.xml').getroot()
assert tests.get('failed')=='0' and tests.get('passed')==tests.get('total')
count=f"{int(tests.get('passed')):,}"
folder.mkdir(exist_ok=False)
images={'offer':'grant/proof-dressing','sale':'sick/proof-quote-menu','receipt':'recovered/proof-result-menu'}
for k,v in images.items():shutil.copyfile(m/(v+'.png'),folder/(k+'.png'))
(folder/'README.md').write_text("""# Supper or first aid at Peat Works

Can a field dressing help by the time a visitor reaches my house? On this walk it depends on where the trouble starts.

## Try it

Put a sumpsieve field dressing in your planned fire clay box. Press **C** toward the box and choose **offer sumpsieve field dressing at the next clay pickup**. This offers one dressing to the clay buyer. To change your mind, withdraw the dressing at the box. You can offer food instead.

![The same box holds dried meat and two dressings. Pick either offer.](offer.png)

Ressa can use the dressing at the box for active bleeding or ordinary poison. It cannot restore lost HP or treat gas poisoning. If she uses it, allow an extra turn. Otherwise she leaves it there and moves on. The price stays at 16 drams.

![Check the offer and the door agreement with Ressa](sale.png)

## The comparison

This was a private GameBootstrap trial with the existing cutter and placed room. The materials used to build the room were supplied in an earlier trial. Two real dressings were added to the same box with the meat and clay. A test control applied the game's ordinary five-turn poison at the rig or doorway. No route hazard, extended duration or guaranteed encounter was added.

- **At the rig** the poison wore off before the buyer reached the workshop. In one play Ressa retreated to recover at 8 HP, then resumed at 15. After a fresh Continue she loaded the clay and left both dressings. Hospitality never overrode her need to retreat.
- **At the threshold** an untreated comparison had three poison turns left after pickup and two as she left the room. With the dressing, we saved just after loading at 5800. Continue retained 15 HP, three turns of poison and two dressings. One last hit brought her to 12 HP. She treated herself at 5810, leaving one dressing and the meat. A second Continue kept her at 12 HP with no poison. She returned at 5950. The traveler collected payment and came back to read the receipt. A third Continue kept 16 drams, the receipt and one dressing. Damage rolls can vary between visits.
- **Healthy or injured without poison** she returned at 5940 and left both dressings. The injured comparison began at 11 HP. The nearby dried meat was never included in that offer. In a separate comparison a withdrawal left both dressings and the meat in place.

![A local receipt records what Ressa used and why](receipt.png)

## What to keep

Offer one specific supply. Lost HP and an active wound call for different responses. The first version offered no dressing. Thirteen tests caught the missing choice. Four subsequent failures caught a comparison against a food healing value. A validated dressing now uses its own effect rules. The ordinary carried action and the guest action share effect removal and rollback. A failed treatment restores the exact stack and the original effects. The unused invitation ends as the visitor leaves.

COUNT focused native passes including 15 new cases. Coverage includes full HP, mixed bleeding and poison, gas exclusion, an expired dose, changed ownership, replacement, withdrawing, and loss of access during treatment with one or two units. The latter checks both original effects and the return of the poison aura. Independent source and play review covered the actual pickup. Ten private archives checked. The prior meal-only save at pickup still worked and restored 7 HP in a new play. A separate copy of the existing traveler continued and saved again at 24337, 11/43 HP, with 32 pack entries, equipment, currency and quench effects intact. The four original file hashes matched.

Private Apple silicon keyboard play. No public build, Intel run, full regression, general medical access, automatic healing or overnight benefit. Evidence and controls are under `~/coo-verification/runs/HousingDressing20261217`.
""".replace('COUNT',count))
rows={
'DesignLab/HOUSING-DELIVERY.md':"Choose one dressing or one serving at the same clay box. A cut or ordinary poison can make the dressing useful. Food can restore lost HP after the effect ends. The receipt records which supply actually went.",
'PLAYER-ACTION-AUDIT-PLAN.md':"Can I leave a field dressing instead of supper? Previously only a meal could be offered. The same box now offers either. Ressa used one of two dressings after a controlled doorway exposure. With low HP alone she left both and never touched the meat.",
'MACHINE-SYSTEMS-DESIGN.md':"The cutter can use a single authorized dressing after loading clay. The carried and guest actions share ordinary poison and bleeding treatment. The delivery decides whose supply may be used. A reservation never grants general medical access.",
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md':"When the same ordinary poison reached the cutter at the rig it ended before pickup. At the threshold it lasted long enough for one dressing to help. A healthy buyer, a recovered buyer and one with low HP alone all kept the stock intact.",
'MACHINE-SYSTEMS-EXECUTION-PLAN.md':f"Private buyer treatment verified through Continue with {count} focused passes, ten archives, independent review and traveler-copy checks. Check a legitimate overnight stop next. The prior rig departure was at 5660, the closed room loaded at 5800 and dawn was at 6000. A normal return arrived before dawn. Keep an ordinary visit available."
}
owned=(m/'owned').read_text().splitlines()
for relative,body in rows.items():
 p=docs/relative
 s=p.read_text()
 tag='## December 17 · One serving at Peat Works'
 assert tag in s and 'HousingDressing20261217' not in s
 if relative.startswith('DesignLab'):s=s.replace('Medicine, overnight visits and return services remain open.', 'One field dressing was an alternative. Overnight visits and return services remain open.')
 link=('../' if relative.startswith('DesignLab') else '')+'Verification/MachineSystems/HousingDressing20261217/README.md'
 p.write_text(s.replace(tag,'## December 17 · Supper or first aid\n\n'+body+' [Comparison and instructions]('+link+').\n\n'+tag,1))
 owned.append(str(p))
owned.extend(str(p) for p in sorted(folder.iterdir()))
(m/'all').write_text('\n'.join(owned)+'\n')
